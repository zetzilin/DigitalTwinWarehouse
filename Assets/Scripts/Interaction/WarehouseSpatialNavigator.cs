using UnityEngine;

[DisallowMultipleComponent]
public sealed class WarehouseSpatialNavigator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WarehouseRegistry registry;
    [SerializeField] private WarehouseSelectionService selectionService;
    [SerializeField] private WarehouseCameraController cameraController;

#if UNITY_EDITOR
    [Header("Editor Test")]
    [SerializeField] private string editorTestTargetId = "BOX-000002";
#endif

    private void Reset()
    {
        registry = GetComponent<WarehouseRegistry>();

        selectionService =
            FindFirstObjectByType<WarehouseSelectionService>();

        cameraController =
            FindFirstObjectByType<WarehouseCameraController>();
    }

    private void Awake()
    {
        if (registry == null)
        {
            Debug.LogError(
                "WarehouseSpatialNavigator requires a WarehouseRegistry.",
                this
            );
        }

        if (selectionService == null)
        {
            Debug.LogError(
                "WarehouseSpatialNavigator requires a " +
                "WarehouseSelectionService.",
                this
            );
        }

        if (cameraController == null)
        {
            Debug.LogError(
                "WarehouseSpatialNavigator requires a " +
                "WarehouseCameraController.",
                this
            );
        }
    }

    public bool TryResolveExact(
        string rawTargetId,
        out WarehouseSelection result
    )
    {
        result = WarehouseSelection.None;

        if (registry == null)
        {
            return false;
        }

        string query = NormalizeId(rawTargetId);

        if (query.Length == 0)
        {
            return false;
        }

        foreach (ShelfGroupInfo group in
            FindObjectsByType<ShelfGroupInfo>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
        {
            if (!string.Equals(
                    group.GroupId,
                    query,
                    System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            result = new WarehouseSelection(
                WarehouseSelectionType.Group,
                group.GroupId,
                group
            );

            return true;
        }

        if (registry.TryGetBox(query, out BoxIdentity box))
        {
            result = new WarehouseSelection(
                WarehouseSelectionType.Box,
                box.BoxId,
                box
            );

            return true;
        }

        if (registry.TryGetRack(query, out RackIdentity rack))
        {
            result = new WarehouseSelection(
                WarehouseSelectionType.Rack,
                rack.RackId,
                rack
            );

            return true;
        }

        if (registry.TryGetSlot(query, out SlotIdentity slot))
        {
            result = new WarehouseSelection(
                WarehouseSelectionType.Slot,
                slot.SlotId,
                slot
            );

            return true;
        }

        return false;
    }

    public bool TryNavigateToTarget(string rawTargetId)
    {
        if (!TryResolveExact(
            rawTargetId,
            out WarehouseSelection result
        ))
        {
            return false;
        }

        if (selectionService == null)
        {
            Debug.LogError(
                "Cannot navigate to target: " +
                "WarehouseSelectionService is missing.",
                this
            );

            return false;
        }

        if (cameraController == null)
        {
            Debug.LogError(
                "Cannot navigate to target: " +
                "WarehouseCameraController is missing.",
                this
            );

            return false;
        }

        switch (result.Type)
        {
            case WarehouseSelectionType.Group
                when result.Source is ShelfGroupInfo group:

                selectionService.SelectGroup(group);
                cameraController.FocusOn(group);
                return true;

            case WarehouseSelectionType.Box
                when result.Source is BoxIdentity box:

                selectionService.SelectBox(box);
                cameraController.FocusOn(
                    box,
                    GetRackViewingSide(box)
                );
                return true;

            case WarehouseSelectionType.Rack
                when result.Source is RackIdentity rack:

                selectionService.SelectRack(rack);
                cameraController.FocusOn(
                    rack,
                    GetRackViewingSide(rack)
                );
                return true;

            case WarehouseSelectionType.Slot
                when result.Source is SlotIdentity slot:

                selectionService.SelectSlot(slot);
                cameraController.FocusOn(
                    slot,
                    GetRackViewingSide(slot)
                );
                return true;

            default:
                Debug.LogError(
                    $"Unsupported target type: {result.Type}",
                    result.Source
                );

                return false;
        }
    }

    private static Vector3 GetRackViewingSide(
    Component target
)
    {
        RackIdentity rack =
            target as RackIdentity;

        if (rack == null)
        {
            rack =
                target.GetComponentInParent<RackIdentity>();
        }

        if (rack == null)
        {
            return Vector3.zero;
        }

        ShelfGroupInfo group =
            rack.GetComponentInParent<ShelfGroupInfo>();

        if (group == null)
        {
            return rack.transform.right;
        }

        RackIdentity[] groupRacks =
            group.GetComponentsInChildren<RackIdentity>(
                true
            );

        if (groupRacks.Length == 0)
        {
            return rack.transform.right;
        }

        Vector3 groupCenter = Vector3.zero;

        foreach (RackIdentity groupRack in groupRacks)
        {
            groupCenter +=
                groupRack.transform.position;
        }

        groupCenter /= groupRacks.Length;

        Vector3 sideAxis =
            Vector3.ProjectOnPlane(
                rack.transform.right,
                Vector3.up
            ).normalized;

        if (sideAxis.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        float side =
            Vector3.Dot(
                rack.transform.position - groupCenter,
                sideAxis
            );

        if (Mathf.Abs(side) < 0.001f)
        {
            bool firstSide =
                rack.RackNumber <=
                groupRacks.Length / 2;

            return firstSide
                ? -sideAxis
                : sideAxis;
        }

        return side < 0f
            ? -sideAxis
            : sideAxis;
    }

    private static string NormalizeId(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();
    }

#if UNITY_EDITOR
    [ContextMenu("Test Target Navigation")]
    private void TestTargetNavigation()
    {
        if (TryNavigateToTarget(editorTestTargetId))
        {
            return;
        }

        Debug.LogWarning(
            $"Target was not found: {editorTestTargetId}",
            this
        );
    }
#endif
}
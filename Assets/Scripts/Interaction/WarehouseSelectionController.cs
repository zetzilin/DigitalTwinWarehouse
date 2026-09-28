using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class WarehouseSelectionController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera selectionCamera;
    [SerializeField]
    private WarehouseSelectionService selectionService;

    [Header("Raycast")]
    [SerializeField] private LayerMask selectionMask = ~0;
    [SerializeField] private float maxDistance = 500f;

    public Component CurrentHoverTarget
    {
        get;
        private set;
    }

    private void Awake()
    {
        if (selectionCamera == null)
        {
            Debug.LogError(
                "Selection Camera is not assigned.",
                this
            );
        }

        if (selectionService == null)
        {
            Debug.LogError(
                "Selection Service is not assigned.",
                this
            );
        }
    }

    private void OnDisable()
    {
        CurrentHoverTarget = null;
    }

    private void Update()
    {
        if (
            selectionCamera == null ||
            selectionService == null ||
            Mouse.current == null
        )
        {
            CurrentHoverTarget = null;
            return;
        }

        if (
            EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject()
        )
        {
            CurrentHoverTarget = null;
            return;
        }

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        CurrentHoverTarget =
            ResolveTarget(mousePosition);

        if (!Mouse.current.leftButton.wasPressedThisFrame)
        {
            return;
        }

        SelectTarget(CurrentHoverTarget);
    }

    private Component ResolveTarget(
    Vector2 mousePosition
)
    {
        Ray ray =
            selectionCamera.ScreenPointToRay(
                mousePosition
            );

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            maxDistance,
            selectionMask,
            QueryTriggerInteraction.Collide
        );

        if (hits.Length == 0)
        {
            return null;
        }

        Array.Sort(
            hits,
            (first, second) =>
                first.distance.CompareTo(second.distance)
        );

        RaycastHit closestHit = hits[0];

        BoxIdentity directBox =
            closestHit.collider
                .GetComponentInParent<BoxIdentity>();

        if (directBox != null)
        {
            return directBox;
        }

        GroupSelectionTarget groupTarget =
            closestHit.collider
                .GetComponent<GroupSelectionTarget>();

        if (
            groupTarget != null &&
            groupTarget.GroupInfo != null
        )
        {
            return groupTarget;
        }

        RackIdentity closestRack =
            closestHit.collider
                .GetComponentInParent<RackIdentity>();

        if (closestRack == null)
        {
            return null;
        }

        BoxIdentity boxInsideRack =
            FindClosestBoxInRack(
                hits,
                closestRack
            );

        if (boxInsideRack != null)
        {
            return boxInsideRack;
        }

        return closestRack;
    }

    private void SelectTarget(Component target)
    {
        if (target is BoxIdentity box)
        {
            selectionService.SelectBox(box);
            return;
        }

        if (
            target is GroupSelectionTarget groupTarget &&
            groupTarget.GroupInfo != null
        )
        {
            selectionService.SelectGroup(
                groupTarget.GroupInfo
            );
            return;
        }

        if (target is RackIdentity rack)
        {
            selectionService.SelectRack(rack);
            return;
        }

        selectionService.ClearSelection();
    }

    private static BoxIdentity FindClosestBoxInRack(
        RaycastHit[] hits,
        RackIdentity targetRack
    )
    {
        foreach (RaycastHit hit in hits)
        {
            BoxIdentity box =
                hit.collider
                    .GetComponentInParent<BoxIdentity>();

            if (box == null)
            {
                continue;
            }

            RackIdentity boxRack =
                box.GetComponentInParent<RackIdentity>();

            if (boxRack == targetRack)
            {
                return box;
            }
        }

        return null;
    }
}
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(LineRenderer))]
public sealed class WarehouseHoverOutline : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private WarehouseSelectionController selectionController;

    [SerializeField]
    private WarehouseSelectionService selectionService;

    [SerializeField]
    private Material outlineMaterial;

    [Header("Appearance")]
    [SerializeField]
    private Color outlineColor = Color.green;

    [SerializeField, Min(0.001f)]
    private float lineWidth = 0.04f;

    [SerializeField, Min(0f)]
    private float padding = 0.03f;

    private static readonly int[] OutlinePath =
    {
        0, 1, 2, 3, 0,
        4, 5, 6, 7, 4,
        0, 1, 5, 6, 2, 3, 7
    };

    private readonly Vector3[] corners =
        new Vector3[8];

    private LineRenderer lineRenderer;

    private MaterialPropertyBlock materialProperties;

    private void Reset()
    {
        selectionController =
            GetComponent<WarehouseSelectionController>();

        selectionService =
            FindFirstObjectByType<WarehouseSelectionService>();
    }

    private void Awake()
    {
        lineRenderer =
            GetComponent<LineRenderer>();

        materialProperties =
            new MaterialPropertyBlock();

        ConfigureLineRenderer();
        ValidateConfiguration();
        Hide();
    }

    private void LateUpdate()
    {
        if (
            selectionController == null ||
            outlineMaterial == null
        )
        {
            Hide();
            return;
        }

        Component target =
            selectionService != null
                ? selectionService.Current.Source
                : null;

        if (target == null)
        {
            target =
                selectionController.CurrentHoverTarget;
        }

        if (target == null)
        {
            Hide();
            return;
        }

        BoxCollider targetCollider =
            target.GetComponent<BoxCollider>();

        if (targetCollider == null)
        {
            Hide();
            return;
        }

        DrawOutline(targetCollider);
    }

    private void ConfigureLineRenderer()
    {
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = false;
        lineRenderer.positionCount =
            OutlinePath.Length;

        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;

        lineRenderer.startColor = outlineColor;
        lineRenderer.endColor = outlineColor;

        lineRenderer.numCornerVertices = 2;
        lineRenderer.numCapVertices = 2;
        lineRenderer.alignment = LineAlignment.View;

        lineRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        lineRenderer.receiveShadows = false;
        lineRenderer.sharedMaterial =
            outlineMaterial;
        ApplyOutlineColor();
    }

    private void ApplyOutlineColor()
    {
        lineRenderer.GetPropertyBlock(
            materialProperties
        );

        materialProperties.SetColor(
            "_BaseColor",
            outlineColor
        );

        materialProperties.SetColor(
            "_Color",
            outlineColor
        );

        lineRenderer.SetPropertyBlock(
            materialProperties
        );
    }

    private void DrawOutline(
        BoxCollider targetCollider
    )
    {
        Vector3 halfSize =
            targetCollider.size * 0.5f +
            Vector3.one * padding;

        Vector3 center =
            targetCollider.center;

        Transform targetTransform =
            targetCollider.transform;

        corners[0] = targetTransform.TransformPoint(
            center + new Vector3(
                -halfSize.x,
                -halfSize.y,
                -halfSize.z
            )
        );

        corners[1] = targetTransform.TransformPoint(
            center + new Vector3(
                halfSize.x,
                -halfSize.y,
                -halfSize.z
            )
        );

        corners[2] = targetTransform.TransformPoint(
            center + new Vector3(
                halfSize.x,
                -halfSize.y,
                halfSize.z
            )
        );

        corners[3] = targetTransform.TransformPoint(
            center + new Vector3(
                -halfSize.x,
                -halfSize.y,
                halfSize.z
            )
        );

        corners[4] = targetTransform.TransformPoint(
            center + new Vector3(
                -halfSize.x,
                halfSize.y,
                -halfSize.z
            )
        );

        corners[5] = targetTransform.TransformPoint(
            center + new Vector3(
                halfSize.x,
                halfSize.y,
                -halfSize.z
            )
        );

        corners[6] = targetTransform.TransformPoint(
            center + new Vector3(
                halfSize.x,
                halfSize.y,
                halfSize.z
            )
        );

        corners[7] = targetTransform.TransformPoint(
            center + new Vector3(
                -halfSize.x,
                halfSize.y,
                halfSize.z
            )
        );

        for (
            int index = 0;
            index < OutlinePath.Length;
            index++
        )
        {
            lineRenderer.SetPosition(
                index,
                corners[OutlinePath[index]]
            );
        }

        lineRenderer.enabled = true;
    }

    private void Hide()
    {
        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    private void ValidateConfiguration()
    {
        if (selectionController == null)
        {
            Debug.LogError(
                "Selection Controller is not assigned.",
                this
            );
        }

        if (outlineMaterial == null)
        {
            Debug.LogError(
                "Outline Material is not assigned.",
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
}
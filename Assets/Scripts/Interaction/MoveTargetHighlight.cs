using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(LineRenderer))]
public sealed class MoveTargetHighlight : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private WarehouseMoveSelectionController moveController;

    [SerializeField]
    private Material outlineMaterial;

    [Header("Appearance")]
    [SerializeField]
    private Color outlineColor = Color.green;

    [SerializeField]
    private Vector3 targetSize =
        new Vector3(0.65f, 0.65f, 0.65f);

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

    private void Awake()
    {
        lineRenderer =
            GetComponent<LineRenderer>();

        materialProperties =
            new MaterialPropertyBlock();

        ConfigureLineRenderer();
        Hide();
    }

    private void LateUpdate()
    {
        if (
            moveController == null ||
            !moveController.IsSelecting ||
            moveController.PreviewedTarget == null
        )
        {
            Hide();
            return;
        }

        DrawMarker(
            moveController.PreviewedTarget.transform
        );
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

        lineRenderer.alignment =
            LineAlignment.View;

        lineRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        lineRenderer.receiveShadows = false;
        lineRenderer.sharedMaterial =
            outlineMaterial;

        ApplyColor();
    }

    private void ApplyColor()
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

    private void DrawMarker(Transform target)
    {
        Vector3 halfSize =
            targetSize * 0.5f +
            Vector3.one * padding;

        corners[0] = target.TransformPoint(
            new Vector3(
                -halfSize.x,
                -halfSize.y,
                -halfSize.z
            )
        );

        corners[1] = target.TransformPoint(
            new Vector3(
                halfSize.x,
                -halfSize.y,
                -halfSize.z
            )
        );

        corners[2] = target.TransformPoint(
            new Vector3(
                halfSize.x,
                -halfSize.y,
                halfSize.z
            )
        );

        corners[3] = target.TransformPoint(
            new Vector3(
                -halfSize.x,
                -halfSize.y,
                halfSize.z
            )
        );

        corners[4] = target.TransformPoint(
            new Vector3(
                -halfSize.x,
                halfSize.y,
                -halfSize.z
            )
        );

        corners[5] = target.TransformPoint(
            new Vector3(
                halfSize.x,
                halfSize.y,
                -halfSize.z
            )
        );

        corners[6] = target.TransformPoint(
            new Vector3(
                halfSize.x,
                halfSize.y,
                halfSize.z
            )
        );

        corners[7] = target.TransformPoint(
            new Vector3(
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
}
using System.Runtime.InteropServices;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class UnityWebBridge : MonoBehaviour
{

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void
        WarehouseBridge_SendMoveSelection(
            string payloadJson
        );
#endif

    [Header("References")]
    [SerializeField]
    private WarehouseMoveSelectionController moveController;

#if UNITY_EDITOR
    [Header("Editor Test")]
    [SerializeField]
    private string editorTestBoxId = "BOX-000002";

    [SerializeField]
    private string editorTestTargetSlotId =
        "G3-R05-L03-P03";
#endif

    public void FocusBox(string boxId)
    {
        WarehouseSpatialNavigator navigator =
            FindFirstObjectByType<WarehouseSpatialNavigator>();

        if (navigator == null)
        {
            Debug.LogError("WarehouseSpatialNavigator was not found.", this);
            return;
        }

        if (!navigator.TryNavigateToTarget(boxId))
        {
            Debug.LogWarning($"Could not focus box: {boxId}", this);
        }
    }

    public async void RefreshWarehouseState()
    {
        WarehouseStateController stateController =
            FindFirstObjectByType<WarehouseStateController>();

        if (stateController == null)
        {
            Debug.LogError("WarehouseStateController was not found.", this);
            return;
        }

        try
        {
            await stateController.RefreshAsync();
        }
        catch (System.OperationCanceledException)
        {
            // Scene was closed.
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    public void ReturnToOverview()
    {
        WarehouseCameraController cameraController =
            FindFirstObjectByType<WarehouseCameraController>();

        if (cameraController == null)
        {
            Debug.LogError("WarehouseCameraController was not found.", this);
            return;
        }

        cameraController.ReturnToOverview();

        WarehouseSelectionService selectionService =
            FindFirstObjectByType<WarehouseSelectionService>();

        selectionService?.ClearSelection();
    }

    public void BeginMoveSelection(string boxId)
    {
        if (!ValidateConfiguration())
        {
            return;
        }

        if (moveController.BeginSelection(boxId))
        {
            return;
        }

        Debug.LogWarning(
            $"Web bridge could not begin move selection: " +
            $"{boxId}",
            this
        );
    }

    public void PreviewMoveTarget(string slotId)
    {
        if (!ValidateConfiguration())
        {
            return;
        }

        if (moveController.TryPreviewTarget(
                slotId,
                out string error))
        {
            return;
        }

        Debug.LogWarning(
            $"Web bridge could not preview target: " +
            $"{error}",
            this
        );
    }

    public void CompleteMoveSelection(string slotId)
    {
        if (!ValidateConfiguration())
        {
            return;
        }

        if (!moveController.TryCompleteSelection(
                slotId,
                out MoveSelectionPayload payload,
                out string error))
        {
            Debug.LogWarning(
                $"Web bridge could not complete selection: " +
                $"{error}",
                this
            );

            return;
        }

        string payloadJson =
            JsonUtility.ToJson(payload);

        SendMoveSelectionToWeb(payloadJson);
    }

    public void CancelMoveSelection()
    {
        if (!ValidateConfiguration())
        {
            return;
        }

        moveController.CancelSelection();
    }

    private void SendMoveSelectionToWeb(
    string payloadJson)
    {
        Debug.Log(
            $"Unity to Web move payload: " +
            $"{payloadJson}",
            this
        );

#if UNITY_WEBGL && !UNITY_EDITOR
        WarehouseBridge_SendMoveSelection(
            payloadJson
        );
#endif
    }

    private bool ValidateConfiguration()
    {
        if (moveController != null)
        {
            return true;
        }

        Debug.LogError(
            "Move Selection Controller is not assigned.",
            this
        );

        return false;
    }

#if UNITY_EDITOR
    [ContextMenu("Web Bridge/Test Focus Box")]
    private void TestFocusBox()
    {
        FocusBox(editorTestBoxId);
    }
    [ContextMenu("Web Bridge/Test Begin")]
    private void TestBegin()
    {
        BeginMoveSelection(editorTestBoxId);
    }

    [ContextMenu("Web Bridge/Test Preview")]
    private void TestPreview()
    {
        PreviewMoveTarget(editorTestTargetSlotId);
    }

    [ContextMenu("Web Bridge/Test Complete")]
    private void TestComplete()
    {
        CompleteMoveSelection(
            editorTestTargetSlotId
        );
    }

    [ContextMenu("Web Bridge/Test Cancel")]
    private void TestCancel()
    {
        CancelMoveSelection();
    }
#endif
}
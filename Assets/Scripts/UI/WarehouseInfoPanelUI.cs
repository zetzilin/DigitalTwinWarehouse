using TMPro;
using UnityEngine;

public sealed class WarehouseInfoPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private WarehouseSelectionService selectionService;

    [SerializeField]
    private WarehouseStateController stateController;

    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailsText;

    private void Awake()
    {
        Hide();
    }

    private void OnEnable()
    {
        if (selectionService != null)
        {
            selectionService.SelectionChanged +=
                HandleSelectionChanged;
        }

        if (stateController != null)
        {
            stateController.StateChanged +=
                HandleStateChanged;
        }
    }

    private void OnDisable()
    {
        if (selectionService != null)
        {
            selectionService.SelectionChanged -=
                HandleSelectionChanged;
        }

        if (stateController != null)
        {
            stateController.StateChanged -=
                HandleStateChanged;
        }
    }

    private void HandleStateChanged()
    {
        if (selectionService == null)
        {
            return;
        }

        HandleSelectionChanged(
            selectionService.Current
        );
    }

    private void HandleSelectionChanged(
        WarehouseSelection selection
    )
    {
        switch (selection.Type)
        {
            case WarehouseSelectionType.Group:
                ShowGroup(
                    selection.Source as ShelfGroupInfo
                );
                break;

            case WarehouseSelectionType.Rack:
                ShowRack(
                    selection.Source as RackIdentity
                );
                break;

            case WarehouseSelectionType.Slot:
                ShowSlot(
                    selection.Source as SlotIdentity
                );
                break;

            case WarehouseSelectionType.Box:
                ShowBox(
                    selection.Source as BoxIdentity
                );
                break;

            default:
                Hide();
                break;
        }
    }

    private void ShowGroup(ShelfGroupInfo group)
    {
        if (group == null)
        {
            Hide();
            return;
        }

        int rackCount =
            group.GetComponentsInChildren<RackIdentity>(
                true
            ).Length;

        int totalSlots =
            group.GetComponentsInChildren<SlotIdentity>(
                true
            ).Length;

        int occupiedSlots =
            group.GetComponentsInChildren<BoxIdentity>(
                true
            ).Length;

        Show(
            $"Group {group.GroupId}",
            $"Racks: {rackCount}\n" +
            $"Total Slots: {totalSlots}\n" +
            $"Occupied: {occupiedSlots}\n" +
            $"Available: {totalSlots - occupiedSlots}"
        );
    }

    private void ShowRack(RackIdentity rack)
    {
        if (rack == null)
        {
            Hide();
            return;
        }

        int totalSlots =
            rack.GetComponentsInChildren<SlotIdentity>(
                true
            ).Length;

        int occupiedSlots =
            rack.GetComponentsInChildren<BoxIdentity>(
                true
            ).Length;

        Show(
            $"Rack {rack.RackId}",
            $"Total Slots: {totalSlots}\n" +
            $"Occupied: {occupiedSlots}\n" +
            $"Available: {totalSlots - occupiedSlots}"
        );
    }

    private void ShowSlot(SlotIdentity slot)
    {
        if (slot == null)
        {
            Hide();
            return;
        }

        BoxIdentity box =
            slot.GetComponentInChildren<BoxIdentity>(
                true
            );

        string status =
            box == null ? "Available" : "Occupied";

        string boxId =
            box == null ? "None" : box.BoxId;

        Show(
            $"Slot {slot.SlotId}",
            $"Status: {status}\n" +
            $"Box: {boxId}"
        );
    }

    private void ShowBox(BoxIdentity box)
    {
        if (box == null)
        {
            Hide();
            return;
        }

        RackIdentity rack =
            box.GetComponentInParent<RackIdentity>();

        ShelfGroupInfo group =
            box.GetComponentInParent<ShelfGroupInfo>();

        string groupId =
            group != null
                ? group.GroupId
                : "Unknown";

        string rackId =
            rack != null
                ? rack.RackId
                : "Unknown";

        string slotId =
            string.IsNullOrEmpty(box.CurrentSlotId)
                ? "Unassigned"
                : box.CurrentSlotId;

        string displayName = "Unnamed";
        string status = "Unknown";

        if (
            stateController != null &&
            stateController.TryGetBoxRecord(
                box.BoxId,
                out BoxRecord record
            )
        )
        {
            if (!string.IsNullOrWhiteSpace(record.DisplayName))
            {
                displayName = record.DisplayName;
            }

            if (!string.IsNullOrWhiteSpace(record.Status))
            {
                status = record.Status;
            }
        }

                Show(
            $"Box {box.BoxId}",
            $"Name: {displayName}\n" +
            $"Status: {status}\n" +
            $"Group: {groupId}\n" +
            $"Rack: {rackId}\n" +
            $"Current Slot: {slotId}"
        );
    }

    private void Show(
        string title,
        string details
    )
    {
        if (titleText != null)
        {
            titleText.text = title;
        }

        if (detailsText != null)
        {
            detailsText.text = details;
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    private void Hide()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }
}
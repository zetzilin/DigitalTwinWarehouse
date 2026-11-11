using System;
using UnityEngine;

[Serializable]
public sealed class BoxRecord
{
    [SerializeField] private string boxId;
    [SerializeField] private string slotId;
    [SerializeField] private string displayName;
    [SerializeField] private string status = "Stored";

    public BoxRecord()
    {
    }

    public BoxRecord(
        string boxId,
        string slotId,
        string displayName,
        string status
    )
    {
        this.boxId = boxId;
        this.slotId = slotId;
        this.displayName = displayName;
        this.status = status;
    }

    public string BoxId => boxId;
    public string SlotId => slotId;
    public string DisplayName => displayName;
    public string Status => status;

    public bool TryValidate(out string error)
    {
        if (string.IsNullOrWhiteSpace(boxId))
        {
            error = "Box ID is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(slotId))
        {
            error = $"Slot ID is required for box {boxId}.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
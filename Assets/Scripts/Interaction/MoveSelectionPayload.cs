using System;
using UnityEngine;

[Serializable]
public sealed class MoveSelectionPayload
{
    [SerializeField] private string boxId;
    [SerializeField] private string fromSlotId;
    [SerializeField] private string toSlotId;

    public string BoxId => boxId;
    public string FromSlotId => fromSlotId;
    public string ToSlotId => toSlotId;

    public MoveSelectionPayload(
        string boxId,
        string fromSlotId,
        string toSlotId)
    {
        this.boxId = NormalizeId(boxId);
        this.fromSlotId = NormalizeId(fromSlotId);
        this.toSlotId = NormalizeId(toSlotId);
    }

    private static string NormalizeId(string value)
    {
        return value?.Trim().ToUpperInvariant() ??
               string.Empty;
    }
}
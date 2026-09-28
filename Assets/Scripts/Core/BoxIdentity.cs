using UnityEngine;

[DisallowMultipleComponent]
public sealed class BoxIdentity : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private string boxId;

    public string BoxId => boxId;

    public SlotIdentity CurrentSlot =>
        GetComponentInParent<SlotIdentity>();

    public string CurrentSlotId =>
        CurrentSlot != null
            ? CurrentSlot.SlotId
            : string.Empty;

    public void Initialize(string id)
    {
        boxId = NormalizeId(id);
    }

    private void OnValidate()
    {
        boxId = NormalizeId(boxId);
    }

    private static string NormalizeId(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();
    }
}
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShelfGroupInfo : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private string groupId = "G1";

    public string GroupId => groupId;

    private void OnValidate()
    {
        groupId = string.IsNullOrWhiteSpace(groupId)
            ? string.Empty
            : groupId.Trim().ToUpperInvariant();
    }
}
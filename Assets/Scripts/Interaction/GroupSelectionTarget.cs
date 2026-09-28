using UnityEngine;

[DisallowMultipleComponent]
public sealed class GroupSelectionTarget : MonoBehaviour
{
    [SerializeField] private ShelfGroupInfo groupInfo;

    public ShelfGroupInfo GroupInfo
    {
        get
        {
            if (groupInfo != null)
            {
                return groupInfo;
            }

            return GetComponentInParent<ShelfGroupInfo>();
        }
    }

    private void Reset()
    {
        groupInfo = GetComponentInParent<ShelfGroupInfo>();
    }
}
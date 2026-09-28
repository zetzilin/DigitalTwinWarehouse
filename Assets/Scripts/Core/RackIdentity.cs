using UnityEngine;

[DisallowMultipleComponent]
public sealed class RackIdentity : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private int rackNumber = 1;

    public int RackNumber => rackNumber;

    public string RackId
    {
        get
        {
            ShelfGroupInfo groupInfo =
                GetComponentInParent<ShelfGroupInfo>();

            if (groupInfo == null)
            {
                return $"R{rackNumber:00}";
            }

            return $"{groupInfo.GroupId}-R{rackNumber:00}";
        }
    }

    private void OnValidate()
    {
        rackNumber = Mathf.Max(1, rackNumber);
    }
}
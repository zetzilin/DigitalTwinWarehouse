using UnityEngine;

[DisallowMultipleComponent]
public sealed class SlotIdentity : MonoBehaviour
{
    [Header("Slot Position")]
    [SerializeField] private int level = 1;
    [SerializeField] private int position = 1;

    public int Level => level;
    public int Position => position;

    public string SlotId
    {
        get
        {
            RackIdentity rackIdentity =
                GetComponentInParent<RackIdentity>();

            if (rackIdentity == null)
            {
                return $"L{level:00}-P{position:00}";
            }

            return
                $"{rackIdentity.RackId}-" +
                $"L{level:00}-P{position:00}";
        }
    }

    private void OnValidate()
    {
        level = Mathf.Clamp(level, 1, 5);
        position = Mathf.Clamp(position, 1, 3);
    }
}
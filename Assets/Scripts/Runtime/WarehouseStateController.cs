using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class WarehouseStateController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WarehouseRegistry registry;

    [SerializeField]
    private MonoBehaviour dataSourceBehaviour;

    [SerializeField] private GameObject boxPrefab;

    private readonly Dictionary<string, BoxIdentity>
    runtimeBoxes =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, BoxRecord>
        boxRecords =
            new(StringComparer.OrdinalIgnoreCase);

    private IWarehouseDataSource dataSource;
    private CancellationTokenSource lifetimeCancellation;

    public event Action StateChanged;

    private void Awake()
    {
        dataSource =
            dataSourceBehaviour as IWarehouseDataSource;

        lifetimeCancellation =
            new CancellationTokenSource();

        ValidateConfiguration();
    }

    private async void Start()
    {
        try
        {
            await RefreshAsync();
        }
        catch (OperationCanceledException)
        {
            // Scene was closed or the object was destroyed.
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    private void OnDestroy()
    {
        lifetimeCancellation?.Cancel();
        lifetimeCancellation?.Dispose();
    }

    public bool TryGetBoxRecord(
    string boxId,
    out BoxRecord record
)
    {
        record = null;

        if (string.IsNullOrWhiteSpace(boxId))
        {
            return false;
        }

        return boxRecords.TryGetValue(
            NormalizeId(boxId),
            out record
        );
    }

    public async Task RefreshAsync()
    {
        if (!ValidateConfiguration())
        {
            return;
        }

        IReadOnlyList<BoxRecord> records =
            await dataSource.LoadBoxesAsync(
                lifetimeCancellation.Token
            );

        lifetimeCancellation.Token
            .ThrowIfCancellationRequested();

        ApplySnapshot(
            records ?? Array.Empty<BoxRecord>()
        );
    }

    private void ApplySnapshot(
        IReadOnlyList<BoxRecord> records
    )
    {
        HashSet<string> seenBoxIds =
            new(StringComparer.OrdinalIgnoreCase);

        HashSet<string> activeBoxIds =
            new(StringComparer.OrdinalIgnoreCase);

        Dictionary<string, BoxRecord> activeBoxRecords =
    new(StringComparer.OrdinalIgnoreCase);

        foreach (BoxRecord record in records)
        {
            if (record == null)
            {
                Debug.LogError(
                    "Warehouse data contains a null box record.",
                    this
                );
                continue;
            }

            if (!record.TryValidate(out string error))
            {
                Debug.LogError(error, this);
                continue;
            }

            string boxId = NormalizeId(record.BoxId);
            string slotId = NormalizeId(record.SlotId);

            if (!seenBoxIds.Add(boxId))
            {
                Debug.LogError(
                    $"Duplicate box record: {boxId}",
                    this
                );
                continue;
            }

            if (ApplyBox(boxId, slotId))
            {
                activeBoxIds.Add(boxId);
                activeBoxRecords.Add(boxId, record);
            }
        }

        RemoveMissingBoxes(activeBoxIds);

        boxRecords.Clear();

        foreach (
            KeyValuePair<string, BoxRecord> pair
            in activeBoxRecords
        )
        {
            boxRecords.Add(pair.Key, pair.Value);
        }

        StateChanged?.Invoke();

        Debug.Log(
            $"Warehouse state applied: " +
            $"{runtimeBoxes.Count} boxes.",
            this
        );
    }

    private bool ApplyBox(
        string boxId,
        string slotId
    )
    {
        if (!registry.TryGetSlot(
            slotId,
            out SlotIdentity targetSlot
        ))
        {
            Debug.LogError(
                $"Slot not found: {slotId}",
                this
            );
            return false;
        }

        runtimeBoxes.TryGetValue(
            boxId,
            out BoxIdentity box
        );

        BoxIdentity occupant =
            targetSlot.GetComponentInChildren<BoxIdentity>(
                true
            );

        if (occupant != null && occupant != box)
        {
            Debug.LogError(
                $"Slot {slotId} is already occupied " +
                $"by {occupant.BoxId}.",
                targetSlot
            );
            return false;
        }

        if (box == null)
        {
            GameObject instance = Instantiate(
                boxPrefab,
                targetSlot.transform,
                false
            );

            instance.transform.localPosition =
                Vector3.zero;

            instance.transform.localRotation =
                Quaternion.identity;

            box =
                instance.GetComponent<BoxIdentity>();

            if (box == null)
            {
                Debug.LogError(
                    "Box Prefab requires BoxIdentity.",
                    instance
                );

                Destroy(instance);
                return false;
            }

            box.Initialize(boxId);
            instance.name = boxId;

            if (!registry.RegisterBox(box))
            {
                Destroy(instance);
                return false;
            }

            runtimeBoxes.Add(boxId, box);
        }
        else
        {
            box.transform.SetParent(
                targetSlot.transform,
                false
            );

            box.transform.localPosition =
                Vector3.zero;

            box.transform.localRotation =
                Quaternion.identity;
        }

        return true;
    }

    private void RemoveMissingBoxes(
        HashSet<string> activeBoxIds
    )
    {
        List<string> idsToRemove = new();

        foreach (
            KeyValuePair<string, BoxIdentity> pair
            in runtimeBoxes
        )
        {
            if (!activeBoxIds.Contains(pair.Key))
            {
                idsToRemove.Add(pair.Key);
            }
        }

        foreach (string boxId in idsToRemove)
        {
            BoxIdentity box = runtimeBoxes[boxId];

            registry.UnregisterBox(box);
            runtimeBoxes.Remove(boxId);

            box.transform.SetParent(null);
            Destroy(box.gameObject);
        }
    }

    private bool ValidateConfiguration()
    {
        bool valid = true;

        if (registry == null)
        {
            Debug.LogError(
                "Warehouse Registry is not assigned.",
                this
            );
            valid = false;
        }

        if (dataSourceBehaviour == null)
        {
            Debug.LogError(
                "Data Source Behaviour is not assigned.",
                this
            );
            valid = false;
        }
        else if (dataSource == null)
        {
            Debug.LogError(
                "Assigned component does not implement " +
                "IWarehouseDataSource.",
                dataSourceBehaviour
            );
            valid = false;
        }

        if (boxPrefab == null)
        {
            Debug.LogError(
                "Box Prefab is not assigned.",
                this
            );
            valid = false;
        }
        else if (
            boxPrefab.GetComponent<BoxIdentity>() == null
        )
        {
            Debug.LogError(
                "Box Prefab requires BoxIdentity.",
                boxPrefab
            );
            valid = false;
        }

        return valid;
    }

    private static string NormalizeId(string value)
    {
        return value
            .Trim()
            .ToUpperInvariant();
    }
}
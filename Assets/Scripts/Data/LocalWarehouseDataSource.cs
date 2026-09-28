using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class LocalWarehouseDataSource :
    MonoBehaviour,
    IWarehouseDataSource
{
    [SerializeField]
    private List<BoxRecord> boxes = new();

    public Task<IReadOnlyList<BoxRecord>> LoadBoxesAsync(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<BoxRecord> snapshot =
            boxes.ToArray();

        return Task.FromResult(snapshot);
    }
}
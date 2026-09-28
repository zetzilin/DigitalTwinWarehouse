using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public interface IWarehouseDataSource
{
    Task<IReadOnlyList<BoxRecord>> LoadBoxesAsync(
        CancellationToken cancellationToken
    );
}
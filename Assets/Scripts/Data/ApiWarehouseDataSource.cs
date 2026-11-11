using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public sealed class ApiWarehouseDataSource : MonoBehaviour, IWarehouseDataSource
{
    [Serializable]
    private sealed class SnapshotDto
    {
        public ApiBoxDto[] boxes;
    }

    [Serializable]
    private sealed class ApiBoxDto
    {
        public string boxId;
        public string currentSlotId;
        public string displayName;
        public string status;
    }

    public async Task<IReadOnlyList<BoxRecord>> LoadBoxesAsync(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using (UnityWebRequest request =
            UnityWebRequest.Get(GetSnapshotUrl()))
        {
            request.timeout = 15;

            UnityWebRequestAsyncOperation operation =
                request.SendWebRequest();

            while (!operation.isDone)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (request.result != UnityWebRequest.Result.Success)
            {
                throw new InvalidOperationException(
                    $"Snapshot request failed (HTTP {request.responseCode}): " +
                    request.error
                );
            }

            SnapshotDto snapshot =
                JsonUtility.FromJson<SnapshotDto>(
                    request.downloadHandler.text
                );

            if (snapshot?.boxes == null)
            {
                throw new InvalidOperationException(
                    "Snapshot response does not contain boxes."
                );
            }

            List<BoxRecord> records =
                new List<BoxRecord>(snapshot.boxes.Length);

            foreach (ApiBoxDto box in snapshot.boxes)
            {
                if (box == null)
                {
                    throw new InvalidOperationException(
                        "Snapshot contains a null box."
                    );
                }

                if (!string.Equals(
                    box.status,
                    "Stored",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(box.boxId) ||
                    string.IsNullOrWhiteSpace(box.currentSlotId))
                {
                    throw new InvalidOperationException(
                        "A stored box is missing its ID or slot."
                    );
                }

                records.Add(new BoxRecord(
                    box.boxId,
                    box.currentSlotId,
                    box.displayName,
                    box.status
                ));
            }

            return records;
        }
    }

    private static string GetSnapshotUrl()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return new Uri(
            new Uri(Application.absoluteURL),
            "/api/warehouses/WH-001/snapshot"
        ).AbsoluteUri;
#else
        return "http://localhost:5107/warehouses/WH-001/snapshot";
#endif
    }
}
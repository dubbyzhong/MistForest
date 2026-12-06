using System;
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MistForestClient.Utils;

public static class AsyncOperationHandleExtension
{
    // AsyncOperationHandle.Task is unavailable on WebGL; Completed works on all player targets.
    public static Task<T> IntoTask<T>(this AsyncOperationHandle<T> operation)
    {
        var completion = new TaskCompletionSource<T>();
        void Complete(AsyncOperationHandle<T> handle)
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
                completion.TrySetResult(handle.Result);
            else
                completion.TrySetException(
                    handle.OperationException
                        ?? new InvalidOperationException("handle operation failed.")
                );
        }

        if (operation.IsDone)
            Complete(operation);
        else
            operation.Completed += Complete;
        return completion.Task;
    }
}

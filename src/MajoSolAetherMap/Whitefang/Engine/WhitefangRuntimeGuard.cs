using System;

namespace MajoSolAetherMap.Whitefang.Engine;

public sealed class WhitefangRuntimeGuard(Action<Exception> onFailure) : IDisposable
{
    private bool failed;
    private bool disposed;

    public bool IsAvailable => !failed && !disposed;

    public bool TryExecute(Action action)
    {
        if (!IsAvailable)
            return false;

        try
        {
            action();
            return true;
        }
        catch (Exception exception)
        {
            failed = true;
            onFailure(exception);
            return false;
        }
    }

    public void Dispose() => disposed = true;
}

using System;

namespace MajoSolAetherMap.Whitefang.Engine;

public sealed class WhitefangFallbackDiagnosticException()
    : Exception("Whitefang fallback diagnostic requested by the user.");

public sealed class WhitefangRuntimeGuard(Action<Exception> onFailure, Action<Exception> resetContext) : IDisposable
{
    private bool failed;
    private bool disposed;
    private bool retryPending;

    public bool IsAvailable => !failed && !disposed;

    public void BeginSession()
    {
        if (disposed || !failed)
            return;

        failed = false;
        retryPending = false;
    }

    public bool TryExecute(Action action)
    {
        if (!IsAvailable)
            return false;

        try
        {
            action();
            retryPending = false;
            return true;
        }
        catch (Exception exception)
        {
            try
            {
                resetContext(exception);
            }
            catch (Exception resetError)
            {
                failed = true;
                onFailure(new AggregateException(exception, resetError));
                return false;
            }

            // Never repeat ImGui calls in the frame that threw.
            if (retryPending || exception is WhitefangFallbackDiagnosticException)
            {
                failed = true;
                onFailure(exception);
            }
            else
            {
                retryPending = true;
            }
            return false;
        }
    }

    public void Dispose() => disposed = true;
}

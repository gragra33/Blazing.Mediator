using Microsoft.JSInterop;

namespace OpenTelemetryExample.Client;

/// <summary>
/// Guarded JS interop helpers for the sample's best-effort browser calls (alerts, console logging, modals, clipboard).
/// </summary>
public static class JSRuntimeExtensions
{
    /// <summary>
    /// Invokes a JavaScript function that returns no value, without letting a failure escape into rendering.
    /// </summary>
    /// <remarks>
    /// A <see cref="JSException"/> (for example, the function is missing or throws) is written to the console.
    /// Cancellation and disposal during teardown are ignored, because the page is going away.
    /// </remarks>
    /// <param name="jsRuntime">The JS runtime to invoke the function on.</param>
    /// <param name="identifier">The identifier of the JavaScript function to invoke.</param>
    /// <param name="args">The JSON-serializable arguments to pass to the function.</param>
    /// <returns>A task that completes when the call has finished or failed.</returns>
    public static async Task TryInvokeVoidAsync(this IJSRuntime jsRuntime, string identifier, params object?[]? args)
    {
        try
        {
            await jsRuntime.InvokeVoidAsync(identifier, args);
        }
        catch (JSException ex)
        {
            Console.WriteLine($"JS interop call '{identifier}' failed: {ex.Message}");
        }
        catch (Exception ex) when (ex is JSDisconnectedException or OperationCanceledException or ObjectDisposedException)
        {
            // Teardown: the call was abandoned because the page or runtime is going away.
        }
    }
}

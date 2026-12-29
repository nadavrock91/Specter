using Specter.Services;

namespace Specter.Views;

internal sealed class PageResultCompletion<T> where T : struct
{
    private readonly TaskCompletionSource<T?> _result =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _closing;

    public Task<T?> WaitAsync() => _result.Task;

    public async Task CompleteAsync(INavigation navigation, T? value)
    {
        if (_closing) return;
        _closing = true;
        await DiagnosticNavigation.PopAsync(navigation);
        _result.TrySetResult(value);
    }
}

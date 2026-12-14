using Bunit;
using CampaignManager.UI.Layout;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace CampaignManager.UI.Tests;

/// <summary>Плашка связи: оболочку убрали (редирект входа), пока грузился её JS-модуль.</summary>
public sealed class ConnectionIndicatorTests : KitContext
{
    [Fact]
    public async Task Disposed_while_module_loads_releases_module_and_does_not_subscribe()
    {
        var js = new SlowModule();
        Services.AddSingleton<IJSRuntime>(js);
        Render<ConnectionIndicator>();
        Assert.Equal(["import"], js.Calls);

        await DisposeComponentsAsync();
        js.Loaded.SetResult(js);

        Assert.True(await js.Disposed.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(["import"], js.Calls);
    }

#pragma warning disable BL0016 // Это подделка самой среды JS, а не вызов: ловить здесь нечего.
    /// <summary>И среда JS, и сам модуль: import завершается, только когда скажет тест.</summary>
    private sealed class SlowModule : IJSRuntime, IJSObjectReference
    {
        public List<string> Calls { get; } = [];

        public TaskCompletionSource<IJSObjectReference> Loaded { get; } = new();

        public TaskCompletionSource<bool> Disposed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Answer<TValue>(identifier);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Answer<TValue>(identifier);

        private async ValueTask<TValue> Answer<TValue>(string identifier)
        {
            Calls.Add(identifier);
            return (TValue)await Loaded.Task;
        }

        public ValueTask DisposeAsync()
        {
            Disposed.TrySetResult(true);
            return ValueTask.CompletedTask;
        }
    }
#pragma warning restore BL0016
}

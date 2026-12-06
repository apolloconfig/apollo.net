using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Core.Utils;
using Com.Ctrip.Framework.Apollo.Internals;
using Moq;
using Xunit;

namespace Apollo.Tests;

public class RepositoryChangeListenerTest
{
    [Fact]
    public async Task AllListenersAreInvokedWhenOneThrowsSynchronously()
    {
        using var repository = new TestRepository();
        var second = new CountingListener();
        repository.AddChangeListener(new ThrowingListener());
        repository.AddChangeListener(second);

        await repository.Notify();

        Assert.Equal(1, second.Count);
    }

    [Fact]
    public async Task ListenerCanUnregisterDuringNotification()
    {
        using var repository = new TestRepository();
        var listener = new RemovingListener(repository);
        repository.AddChangeListener(listener);

        var notification = Task.Run(repository.Notify, TestContext.Current.CancellationToken);
        Assert.Same(notification, await Task.WhenAny(notification, Task.Delay(5000, TestContext.Current.CancellationToken)));
        await notification;
        await repository.Notify();
        Assert.Equal(1, listener.Count);
    }

    [Fact]
    public async Task MissingCacheWaitsUntilRecoveredValuesAreInstalled()
    {
        var (repository, upstream, directory) = CreateLocalRepository(null);
        try
        {
            var initialization = repository.Initialize();
            await AssertCompletes(upstream.ConfigRequested.Task);
            Assert.False(initialization.IsCompleted);

            await upstream.Notify(new(new Dictionary<string, string> { ["key"] = "recovered" }));
            await AssertCompletes(initialization);

            Assert.Equal("recovered", repository.GetConfig().GetProperty("key"));
        }
        finally
        {
            repository.Dispose();
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task CachedEmptyNamespaceDoesNotWaitForRemoteRecovery()
    {
        var (repository, upstream, directory) = CreateLocalRepository(new());
        try
        {
            var initialization = repository.Initialize();
            await AssertCompletes(upstream.ConfigRequested.Task);
            await AssertCompletes(initialization);
        }
        finally
        {
            repository.Dispose();
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task MissingLocalCacheFileReturnsNull()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        Assert.Null(await new LocalPlaintextCacheFileProvider().Get(path));
    }

    private static (LocalFileConfigRepository Repository, FailingUpstream Upstream, string Directory)
        CreateLocalRepository(Properties? cachedProperties)
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var options = new Mock<IApolloOptions>();
        options.SetupGet(option => option.AppId).Returns("app");
        options.SetupGet(option => option.Cluster).Returns("default");
        options.SetupGet(option => option.LocalCacheDir).Returns(directory);
        options.SetupGet(option => option.CacheFileProvider).Returns(new CacheFileProvider(cachedProperties));
        options.SetupGet(option => option.StartupTimeout).Returns(30000);
        var upstream = new FailingUpstream();

        return (new("application", options.Object, upstream), upstream, directory);
    }

    private static async Task AssertCompletes(Task task)
    {
        var timeout = Task.Delay(5000, TestContext.Current.CancellationToken);
        Assert.Same(task, await Task.WhenAny(task, timeout));
        await task;
    }

    private sealed class TestRepository() : AbstractConfigRepository("application")
    {
        public override Properties GetConfig() => new();

        public override Task Initialize() => Task.CompletedTask;

        public Task Notify() => FireRepositoryChange(Namespace, GetConfig());

        protected override void Dispose(bool disposing) { }
    }

    private sealed class RemovingListener(TestRepository repository) : IRepositoryChangeListener
    {
        public int Count { get; private set; }

        public Task OnRepositoryChange(string namespaceName, Properties newProperties)
        {
            Count++;
            repository.RemoveChangeListener(this);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingListener : IRepositoryChangeListener
    {
        public Task OnRepositoryChange(string namespaceName, Properties newProperties) =>
            throw new InvalidOperationException();
    }

    private sealed class CountingListener : IRepositoryChangeListener
    {
        public int Count { get; private set; }

        public Task OnRepositoryChange(string namespaceName, Properties newProperties)
        {
            Count++;
            return Task.CompletedTask;
        }
    }

    private sealed class FailingUpstream : IConfigRepository
    {
        private IRepositoryChangeListener? _listener;

        public TaskCompletionSource<bool> ConfigRequested { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Properties GetConfig()
        {
            ConfigRequested.TrySetResult(true);
            throw new InvalidOperationException();
        }

        public Task Initialize() => Task.CompletedTask;

        public void AddChangeListener(IRepositoryChangeListener listener) => _listener = listener;

        public void RemoveChangeListener(IRepositoryChangeListener listener) => _listener = null;

        public Task Notify(Properties properties) =>
            _listener?.OnRepositoryChange("application", properties) ?? Task.CompletedTask;

        public void Dispose() { }
    }

    private sealed class CacheFileProvider(Properties? properties) : ICacheFileProvider
    {
        public Task<Properties?> Get(string configFile) => Task.FromResult(properties);

        public Task Save(string configFile, Properties values) => Task.CompletedTask;
    }
}

using Com.Ctrip.Framework.Apollo.Core.Utils;
using Com.Ctrip.Framework.Apollo.Internals;
using Xunit;

namespace Apollo.Tests;

public class RepositoryChangeListenerTest
{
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
}

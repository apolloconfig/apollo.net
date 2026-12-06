using Com.Ctrip.Framework.Apollo.Core.Utils;
using Com.Ctrip.Framework.Apollo.Logging;

namespace Com.Ctrip.Framework.Apollo.Internals;

internal abstract class AbstractConfigRepository(string @namespace) : IConfigRepository
{
    private static readonly Func<Action<LogLevel, FormattableString, Exception?>> Logger = static () =>
        LogManager.CreateLogger(typeof(AbstractConfigRepository));

    private readonly List<IRepositoryChangeListener> _listeners = [];
    private readonly SemaphoreSlim _waitHandle = new(1, 1);

    public string Namespace { get; } = @namespace;

    public abstract Properties GetConfig();

    public abstract Task Initialize();

    public void AddChangeListener(IRepositoryChangeListener listener)
    {
        _waitHandle.Wait();

        try
        {
            if (!_listeners.Contains(listener))
                _listeners.Add(listener);
        }
        finally
        {
            _waitHandle.Release();
        }
    }

    public void RemoveChangeListener(IRepositoryChangeListener listener)
    {
        _waitHandle.Wait();

        try
        {
            _listeners.Remove(listener);
        }
        finally
        {
            _waitHandle.Release();
        }
    }

    protected async Task FireRepositoryChange(string namespaceName, Properties newProperties)
    {
        IRepositoryChangeListener[] listeners;
        await _waitHandle.WaitAsync().ConfigureAwait(false);
        try
        {
            listeners = [.. _listeners];
        }
        finally
        {
            _waitHandle.Release();
        }

        async Task Notify(IRepositoryChangeListener listener)
        {
            try
            {
                await listener.OnRepositoryChange(namespaceName, newProperties).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger().Error($"Failed to invoke repository change listener {listener.GetType()}.", ex);
            }
        }

        await Task.WhenAll(listeners.Select(Notify)).ConfigureAwait(false);
    }

    #region Dispose

    public void Dispose()
    {
        _waitHandle.Dispose();

        Dispose(true);

        GC.SuppressFinalize(this);
    }

    protected abstract void Dispose(bool disposing);

    ~AbstractConfigRepository() => Dispose(false);

    #endregion
}

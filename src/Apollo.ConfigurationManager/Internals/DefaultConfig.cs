using Com.Ctrip.Framework.Apollo.Core.Utils;
using Com.Ctrip.Framework.Apollo.Logging;

namespace Com.Ctrip.Framework.Apollo.Internals;

internal sealed class DefaultConfig(string namespaceName, IConfigRepository configRepository) : AbstractConfig, IRepositoryChangeListener
{
    private static readonly Func<Action<LogLevel, FormattableString, Exception?>> Logger = () =>
        LogManager.CreateLogger(typeof(DefaultConfig));

    private volatile Properties? _configProperties;

    public async Task Initialize()
    {
        await configRepository.Initialize().ConfigureAwait(false);

        try
        {
            _configProperties = configRepository.GetConfig();
        }
        catch (Exception ex)
        {
            Logger().Warn($"Init Apollo Local Config failed - namespace: {namespaceName}", ex);
        }
        finally
        {
            // register the change listener no matter config repository is working or not
            // so that whenever config repository is recovered, config could get changed
            configRepository.AddChangeListener(this);
        }
    }

    public override bool TryGetProperty(string key, [NotNullWhen(true)] out string? value)
    {
        value = _configProperties?.GetProperty(key);

        if (value == null)
            Logger().Debug(
                $"Could not load config {key} for namespace {namespaceName} from Apollo, please check whether the configs are released in Apollo! Return default value now!");

        return value != null;
    }

    public Task OnRepositoryChange(string namespaceName, Properties newProperties)
    {
        _configProperties = newProperties;
        FireConfigChange();

        return Task.CompletedTask;
    }

    public override IEnumerable<string> GetPropertyNames() =>
        _configProperties?.GetPropertyNames() ?? Enumerable.Empty<string>();
}

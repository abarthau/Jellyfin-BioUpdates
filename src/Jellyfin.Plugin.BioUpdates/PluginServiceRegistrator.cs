using Jellyfin.Plugin.BioUpdates.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.BioUpdates;

/// <summary>
/// Enregistre les services du plugin.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<TmdbClient>();
        serviceCollection.AddSingleton<WikiClient>();
        serviceCollection.AddSingleton<UpdateStateStore>();
        serviceCollection.AddSingleton<PersonUpdater>();
    }
}

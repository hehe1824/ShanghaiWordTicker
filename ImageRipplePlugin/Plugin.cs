using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Extensions.Registry;
using ImageRipplePlugin.Services;
using ImageRipplePlugin.Views.SettingsPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ImageRipplePlugin;

[PluginEntrance]
public sealed class Plugin : PluginBase
{
    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        var settings = new ImageRippleSettingsStore(PluginConfigFolder);
        ImageRippleRuntime.Settings = settings;
        services.AddSingleton(settings);

        // MainWindowLine resolves ITopmostEffectPlayer from the host container.
        // Replace only the adapter; the real TopmostEffectWindow remains the renderer.
        services.Replace(ServiceDescriptor.Transient<ITopmostEffectPlayer, ImageRippleEffectPlayer>());
        services.AddSettingsPage<ImageRippleSettingsPage>();
    }
}
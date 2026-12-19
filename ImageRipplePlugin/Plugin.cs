using System.Reflection;
using ClassIsland.Core.Abstractions;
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
    private const string PlayerInterfaceName = "ClassIsland.Core.Abstractions.Services.ITopmostEffectPlayer";

    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        var settings = new ImageRippleSettingsStore(PluginConfigFolder);
        ImageRippleRuntime.Settings = settings;
        services.AddSingleton(settings);

        // The SDK's compile-time reference surface omits this host service interface
        // on some 2.0.0.* package builds. Resolve its runtime type and install a proxy.
        var playerInterface = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(PlayerInterfaceName, false))
            .FirstOrDefault(type => type is { IsInterface: true })
            ?? throw new InvalidOperationException("当前 ClassIsland 未提供 ITopmostEffectPlayer 接口。");

        services.Replace(new ServiceDescriptor(playerInterface, provider =>
        {
            var proxy = (ImageRippleEffectPlayer)DispatchProxy.Create(playerInterface, typeof(ImageRippleEffectPlayer));
            proxy.Configure(provider, settings);
            return proxy;
        }, ServiceLifetime.Transient));

        services.AddSettingsPage<ImageRippleSettingsPage>();
    }
}
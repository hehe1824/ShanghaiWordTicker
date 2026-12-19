using System.Reflection;
using Avalonia;
using ClassIsland.Shared.Interfaces.Controls;

namespace ImageRipplePlugin.Services;

/// <summary>
/// Runtime proxy for ClassIsland's ITopmostEffectPlayer. It intercepts only
/// native RippleEffect instances and forwards everything to TopmostEffectWindow.
/// </summary>
public class ImageRippleEffectPlayer : DispatchProxy
{
    private const string NativeRippleTypeName = "ClassIsland.Controls.NotificationEffects.RippleEffect";
    private const string NativeWindowTypeName = "ClassIsland.Views.TopmostEffectWindow";

    private IServiceProvider _serviceProvider = null!;
    private ImageRippleSettingsStore _settings = null!;

    public void Configure(IServiceProvider serviceProvider, ImageRippleSettingsStore settings)
    {
        _serviceProvider = serviceProvider;
        _settings = settings;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod?.Name != "PlayEffect" || args is not { Length: 1 } ||
            args[0] is not INotificationEffectControl effect)
            throw new NotSupportedException("不支持的顶层特效播放器调用。");

        if (effect.GetType().FullName == NativeRippleTypeName &&
            _settings.ImagePath is { } path && File.Exists(path))
        {
            try
            {
                var centerProperty = effect.GetType().GetProperty("CenterPoint", BindingFlags.Instance | BindingFlags.NonPublic);
                if (centerProperty?.GetValue(effect) is PixelPoint center)
                {
                    PlayOnNativeWindow(new ImageRippleEffect(center, path));
                    return null;
                }
            }
            catch
            {
                // If interception fails, preserve the built-in effect rather than losing the reminder.
            }
        }

        PlayOnNativeWindow(effect);
        return null;
    }

    private void PlayOnNativeWindow(INotificationEffectControl effect)
    {
        var windowType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(NativeWindowTypeName, false))
            .FirstOrDefault(type => type is not null)
            ?? throw new InvalidOperationException("找不到 ClassIsland 原生顶层特效窗口。");

        var window = _serviceProvider.GetService(windowType)
            ?? throw new InvalidOperationException("无法解析 ClassIsland 原生顶层特效窗口。");
        var method = windowType.GetMethod("PlayEffect", [typeof(INotificationEffectControl)])
            ?? throw new MissingMethodException(NativeWindowTypeName, "PlayEffect");
        method.Invoke(window, [effect]);
    }
}
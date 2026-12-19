using System.Reflection;
using Avalonia;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Shared.Interfaces.Controls;

namespace ImageRipplePlugin.Services;

/// <summary>
/// Intercepts only ClassIsland's native RippleEffect and forwards all effects
/// through the original TopmostEffectWindow instance.
/// </summary>
public sealed class ImageRippleEffectPlayer(IServiceProvider serviceProvider, ImageRippleSettingsStore settings)
    : ITopmostEffectPlayer
{
    private const string NativeRippleTypeName = "ClassIsland.Controls.NotificationEffects.RippleEffect";
    private const string NativeWindowTypeName = "ClassIsland.Views.TopmostEffectWindow";

    public void PlayEffect(INotificationEffectControl effect)
    {
        if (effect.GetType().FullName == NativeRippleTypeName &&
            settings.ImagePath is { } path && File.Exists(path))
        {
            try
            {
                var centerProperty = effect.GetType().GetProperty("CenterPoint", BindingFlags.Instance | BindingFlags.NonPublic);
                if (centerProperty?.GetValue(effect) is PixelPoint center)
                {
                    PlayOnNativeWindow(new ImageRippleEffect(center, path));
                    return;
                }
            }
            catch
            {
                // If interception fails, preserve the built-in effect rather than losing the reminder.
            }
        }

        PlayOnNativeWindow(effect);
    }

    private void PlayOnNativeWindow(INotificationEffectControl effect)
    {
        var windowType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(NativeWindowTypeName, false))
            .FirstOrDefault(type => type is not null)
            ?? throw new InvalidOperationException("找不到 ClassIsland 原生顶层特效窗口。");

        var window = serviceProvider.GetService(windowType)
            ?? throw new InvalidOperationException("无法解析 ClassIsland 原生顶层特效窗口。");
        var method = windowType.GetMethod("PlayEffect", [typeof(INotificationEffectControl)])
            ?? throw new MissingMethodException(NativeWindowTypeName, "PlayEffect");
        method.Invoke(window, [effect]);
    }
}
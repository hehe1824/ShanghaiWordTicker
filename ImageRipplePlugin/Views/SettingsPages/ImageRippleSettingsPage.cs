using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using ImageRipplePlugin.Services;

namespace ImageRipplePlugin.Views.SettingsPages;

[SettingsPageInfo("image-ripple-reminder.settings", "图片涟漪提醒")]
public sealed class ImageRippleSettingsPage : SettingsPageBase
{
    private readonly TextBlock _status;
    private readonly Image _preview;
    private Bitmap? _previewBitmap;

    public ImageRippleSettingsPage()
    {
        var store = ImageRippleRuntime.Settings ?? throw new InvalidOperationException("插件设置尚未初始化。");
        var root = new StackPanel { Spacing = 12, Margin = new Avalonia.Thickness(20) };
        root.Children.Add(new TextBlock
        {
            Text = "上下课提醒图片",
            FontSize = 20,
            FontWeight = Avalonia.Media.FontWeight.SemiBold
        });
        root.Children.Add(new TextBlock
        {
            Text = "选择图片后，ClassIsland 原生上下课涟漪提醒会使用这张图片。触发规则、顶层窗口和动画时序保持原样。支持 PNG、JPG、WEBP、BMP。",
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        });

        _preview = new Image { Width = 360, Height = 200, Stretch = Avalonia.Media.Stretch.Uniform, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        root.Children.Add(_preview);
        _status = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        root.Children.Add(_status);

        var buttons = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8 };
        var choose = new Button { Content = "选择图片" };
        choose.Click += async (_, _) => await ChooseImageAsync(store);
        var clear = new Button { Content = "恢复原生纯色效果" };
        clear.Click += (_, _) =>
        {
            store.ClearImage();
            RefreshPreview(store);
        };
        buttons.Children.Add(choose);
        buttons.Children.Add(clear);
        root.Children.Add(buttons);
        root.Children.Add(new TextBlock
        {
            Text = "图片会复制到插件配置目录，不依赖原始文件的位置。修改后立即生效，无需重启。",
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Opacity = 0.7
        });

        Content = root;
        RefreshPreview(store);
    }

    private async Task ChooseImageAsync(ImageRippleSettingsStore store)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择上下课提醒图片",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("图片")
                {
                    Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"]
                }
            ]
        });

        if (files.Count == 0) return;
        if (!files[0].Path.IsFile)
        {
            _status.Text = "所选文件不是本地文件，请先保存到本机再选择。";
            return;
        }

        try
        {
            store.SetImage(files[0].Path.LocalPath);
            RefreshPreview(store);
        }
        catch (Exception ex)
        {
            _status.Text = "图片设置失败：" + ex.Message;
        }
    }

    private void RefreshPreview(ImageRippleSettingsStore store)
    {
        _previewBitmap?.Dispose();
        _previewBitmap = null;
        if (store.ImagePath is { } path && File.Exists(path))
        {
            try
            {
                _previewBitmap = new Bitmap(path);
                _preview.Source = _previewBitmap;
                _status.Text = "当前图片：" + Path.GetFileName(path);
                return;
            }
            catch (Exception ex)
            {
                _status.Text = "图片无法读取：" + ex.Message;
            }
        }
        _preview.Source = null;
        if (string.IsNullOrWhiteSpace(_status.Text) || _status.Text.StartsWith("当前图片："))
            _status.Text = "当前使用 ClassIsland 原生纯色涟漪效果。";
    }

    protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _previewBitmap?.Dispose();
        _previewBitmap = null;
    }
}
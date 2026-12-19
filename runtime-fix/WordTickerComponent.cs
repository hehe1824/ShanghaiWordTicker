using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace ShanghaiWordTicker;

[ComponentInfo("D39A6E3C-5E31-4D3B-9B7C-7B2C2C0E61A1", "上海高中英语词汇", "按设定间隔轮换显示单词、词性和中文释义。")]
public sealed class WordTickerComponent : ComponentBase<WordTickerSettings>
{
    private readonly DispatcherTimer _timer;
    private readonly TextBlock _wordText;
    private readonly TextBlock _posText;
    private readonly TextBlock _meaningText;
    private int _index;
    private readonly Random _random = new();

    public WordTickerComponent()
    {
        _wordText = new TextBlock
        {
            FontSize = 28,
            FontWeight = FontWeight.Bold,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
        };
        _posText = new TextBlock
        {
            FontSize = 13,
            Opacity = 0.78,
            Margin = new Thickness(0, 2, 0, 0)
        };
        _meaningText = new TextBlock
        {
            FontSize = 17,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 5, 0, 0)
        };

        // Update Text directly: the host may replace DataContext after construction.
        Content = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Children = { _wordText, _posText, _meaningText }
        };
        ShowCurrentWord();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += (_, _) => AdvanceWord();
        AttachedToVisualTree += OnAttached;
        DetachedFromVisualTree += OnDetached;
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        Settings.PropertyChanged += OnSettingsChanged;
        UpdateTimerInterval();
        _timer.Start();
        ShowCurrentWord();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _timer.Stop();
        Settings.PropertyChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WordTickerSettings.IntervalSeconds))
            UpdateTimerInterval();
    }

    private void UpdateTimerInterval() =>
        _timer.Interval = TimeSpan.FromSeconds(Math.Clamp(Settings.IntervalSeconds, 3, 3600));

    private void AdvanceWord()
    {
        if (WordData.Items.Count < 2) return;
        if (Settings.Shuffle)
        {
            var next = _index;
            while (next == _index) next = _random.Next(WordData.Items.Count);
            _index = next;
        }
        else
        {
            _index = (_index + 1) % WordData.Items.Count;
        }
        ShowCurrentWord();
    }

    private void ShowCurrentWord()
    {
        if (WordData.Items.Count == 0)
        {
            _wordText.Text = "词库暂不可用";
            _posText.Text = string.Empty;
            _meaningText.Text = "请检查插件安装包中的词库文件。";
            return;
        }

        var item = WordData.Items[Math.Clamp(_index, 0, WordData.Items.Count - 1)];
        _wordText.Text = item.Word;
        _posText.Text = item.PartOfSpeech;
        _meaningText.Text = item.Meaning;
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace ShanghaiWordTicker;

[ComponentInfo("D39A6E3C-5E31-4D3B-9B7C-7B2C2C0E61A1", "上海高中英语词汇", "按设定间隔轮换显示大号英文单词及多行中文释义。")]
public sealed class WordTickerComponent : ComponentBase<WordTickerSettings>
{
    private readonly DispatcherTimer _timer;
    private readonly TextBlock _wordText;
        private readonly TextBlock _meaningText;
    private int _index;
    private readonly Random _random = new();

    public WordTickerComponent()
    {
        _wordText = new TextBlock
        {
            FontSize = 34,
            FontWeight = FontWeight.Bold,
            TextWrapping = TextWrapping.NoWrap,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 18, 0)
        };
        _meaningText = new TextBlock
        {
            FontSize = 17,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Left,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
        };

        // Keep the large headword and the multi-line meanings vertically centered as one row.
        Content = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            Children =
            {
                _wordText,
                _meaningText
            }
        };
        Grid.SetColumn(_meaningText, 1);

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

    private void UpdateTimerInterval()
    {
        var seconds = Math.Clamp(Settings.IntervalSeconds, 3, 3600);
        _timer.Stop();
        _timer.Interval = TimeSpan.FromSeconds(seconds);
        _timer.Start();
    }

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
                        _meaningText.Text = "请检查插件安装包中的词库文件。";
            return;
        }

        var item = WordData.Items[Math.Clamp(_index, 0, WordData.Items.Count - 1)];
        _wordText.Text = item.Word;
        _meaningText.Text = string.IsNullOrWhiteSpace(item.PartOfSpeech)
            ? item.Meaning
            : $"{item.PartOfSpeech} {item.Meaning}";
    }
}

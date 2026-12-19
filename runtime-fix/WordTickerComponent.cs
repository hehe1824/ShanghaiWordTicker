using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace ShanghaiWordTicker;

[ComponentInfo("D39A6E3C-5E31-4D3B-9B7C-7B2C2C0E61A1", "上海高中英语词汇", "按设定间隔轮换显示词头及其多词性、多义项释义。")]
public sealed class WordTickerComponent : ComponentBase<WordTickerSettings>
{
    private readonly DispatcherTimer _timer;
    private readonly TextBlock _wordText;
    private readonly TextBlock _meaningText;
    private readonly Random _random = new();
    private int _index;
    private bool _attached;

    public WordTickerComponent()
    {
        _wordText = new TextBlock
        {
            FontSize = 34,
            FontWeight = FontWeight.Bold,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
        };
        _meaningText = new TextBlock
        {
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Left,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
        };

        Content = new Border
        {
            Padding = new Thickness(8, 6),
            Child = new StackPanel
            {
                Spacing = 8,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                Children = { _wordText, _meaningText }
            }
        };

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        _timer.Tick += OnTimerTick;
        AttachedToVisualTree += OnAttached;
        DetachedFromVisualTree += OnDetached;
        ShowCurrentWord();
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_attached) return;
        _attached = true;
        Settings.PropertyChanged += OnSettingsChanged;
        RestartTimer();
        ShowCurrentWord();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (!_attached) return;
        _attached = false;
        Settings.PropertyChanged -= OnSettingsChanged;
        _timer.Stop();
    }

    private void OnSettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WordTickerSettings.IntervalSeconds))
            RestartTimer();
    }

    private void RestartTimer()
    {
        _timer.Stop();
        _timer.Interval = TimeSpan.FromSeconds(Math.Clamp(Settings.IntervalSeconds, 3, 3600));
        if (_attached) _timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e) => AdvanceWord();

    private void AdvanceWord()
    {
        var cards = WordData.Cards;
        if (cards.Count < 2) return;

        if (Settings.Shuffle)
        {
            var candidate = _random.Next(cards.Count - 1);
            _index = candidate >= _index ? candidate + 1 : candidate;
        }
        else
        {
            _index = (_index + 1) % cards.Count;
        }

        ShowCurrentWord();
    }

    private void ShowCurrentWord()
    {
        var cards = WordData.Cards;
        if (cards.Count == 0)
        {
            _wordText.Text = "词库暂不可用";
            _meaningText.Text = "请检查插件安装包中的 Data/words.json。";
            return;
        }

        _index = Math.Clamp(_index, 0, cards.Count - 1);
        var card = cards[_index];
        _wordText.Text = card.Word;
        _meaningText.Text = card.Meaning;
    }
}
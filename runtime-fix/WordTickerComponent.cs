using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace ShanghaiWordTicker;

[ComponentInfo("D39A6E3C-5E31-4D3B-9B7C-7B2C2C0E61A1", "上海高中英语词汇", "按设定间隔轮换显示词头及其多词性、多义项释义。")]
public sealed class WordTickerComponent : ComponentBase<WordTickerSettings>
{
    private readonly DispatcherTimer _timer;
    private readonly TextBlock _wordText;
    private readonly TextBlock _meaningText;
    private int _index;
    private readonly Random _random = new();
    private bool _isAttached;
    private bool _isUpdatingInterval;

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
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Left,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
        };

        Content = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            Children = { _wordText, _meaningText }
        };
        Grid.SetColumn(_meaningText, 1);

        _timer = new DispatcherTimer();
        _timer.Tick += (_, _) => AdvanceWord();
        AttachedToVisualTree += OnAttached;
        DetachedFromVisualTree += OnDetached;
        ShowCurrentWord();
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_isAttached) return;
        _isAttached = true;
        Settings.PropertyChanged += OnSettingsChanged;
        ApplyTimerInterval(restart: false);
        _timer.Start();
        ShowCurrentWord();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        Settings.PropertyChanged -= OnSettingsChanged;
        _timer.Stop();
    }

    private void OnSettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WordTickerSettings.IntervalSeconds))
            ApplyTimerInterval(restart: true);
        else if (e.PropertyName == nameof(WordTickerSettings.Shuffle))
            _index = Math.Clamp(_index, 0, Math.Max(0, WordData.Cards.Count - 1));
    }

    private void ApplyTimerInterval(bool restart)
    {
        var seconds = Math.Clamp(Settings.IntervalSeconds, 3, 3600);
        if (_timer.Interval == TimeSpan.FromSeconds(seconds))
        {
            if (restart && _isAttached && !_timer.IsEnabled) _timer.Start();
            return;
        }

        _timer.Stop();
        _timer.Interval = TimeSpan.FromSeconds(seconds);
        if (_isAttached) _timer.Start();
    }

    private void AdvanceWord()
    {
        var count = WordData.Cards.Count;
        if (count < 2) return;

        if (Settings.Shuffle)
        {
            var next = _index;
            while (next == _index) next = _random.Next(count);
            _index = next;
        }
        else
        {
            _index = (_index + 1) % count;
        }

        ShowCurrentWord();
    }

    private void ShowCurrentWord()
    {
        var cards = WordData.Cards;
        if (cards.Count == 0)
        {
            _wordText.Text = "词库暂不可用";
            _meaningText.Text = "请检查插件安装包中的词库文件。";
            return;
        }

        _index = Math.Clamp(_index, 0, cards.Count - 1);
        var card = cards[_index];
        _wordText.Text = card.Word;
        _meaningText.Text = card.Meaning;
    }
}

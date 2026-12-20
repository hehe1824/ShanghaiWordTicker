using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace ShanghaiWordTicker;

[ComponentInfo("D39A6E3C-5E31-4D3B-9B7C-7B2C2C0E61A1", "上海高中英语词汇", "英文词头与中文释义自适应排版，按设定间隔轮换。")]
public sealed class WordTickerComponent : ComponentBase<WordTickerSettings>
{
    private readonly DispatcherTimer _timer;
    private readonly Grid _contentGrid;
    private readonly StackPanel _wordPanel;
    private readonly TextBlock _meaningText;
    private readonly Random _random = new();
    private int _index;
    private bool _attached;
    private CancellationTokenSource? _transitionCts;

    public WordTickerComponent()
    {
        _wordPanel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Margin = new Thickness(0, -3, 0, 0)
        };
        _meaningText = new TextBlock
        {
            FontSize = 14,
            FontWeight = FontWeight.Normal,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.None,
            Margin = new Thickness(9, 0, 0, 0)
        };
        _contentGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        Grid.SetColumn(_wordPanel, 0);
        Grid.SetColumn(_meaningText, 1);
        _contentGrid.Children.Add(_wordPanel);
        _contentGrid.Children.Add(_meaningText);

        Content = new Border
        {
            Padding = new Thickness(8, 5),
            Child = _contentGrid
        };

        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += OnTimerTick;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        _ = ShowCurrentWord(false);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (_attached) return;
        _attached = true;
        Settings.PropertyChanged += OnSettingsChanged;
        RestartTimer();
        _ = ShowCurrentWord(false);
    }

    private void OnUnloaded(object? sender, RoutedEventArgs e)
    {
        if (!_attached) return;
        _attached = false;
        Settings.PropertyChanged -= OnSettingsChanged;
        _timer.Stop();
        _transitionCts?.Cancel();
    }

    private void OnSettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WordTickerSettings.IntervalSeconds)) RestartTimer();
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

        _ = ShowCurrentWord(true);
    }

    private async Task ShowCurrentWord(bool animate)
    {
        _transitionCts?.Cancel();
        _transitionCts?.Dispose();
        var cts = new CancellationTokenSource();
        _transitionCts = cts;

        var cards = WordData.Cards;
        WordCard? card = cards.Count == 0 ? null : cards[Math.Clamp(_index, 0, cards.Count - 1)];
        var word = card?.Word ?? "词库";
        _meaningText.Text = card?.Meaning ?? "词库暂不可用";

        // Approximate a letter-reassembly effect: glyphs enter individually and settle into the word.
        _wordPanel.Children.Clear();
        var glyphs = new List<TextBlock>();
        foreach (var character in word)
        {
            var glyph = new TextBlock
            {
                Text = character.ToString(),
                FontSize = 30,
                FontWeight = FontWeight.Bold,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                Opacity = animate ? 0 : 1,
                RenderTransform = new TranslateTransform(0, animate ? 5 : 0),
                Transitions = new Transitions
                {
                    new DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(130) }
                }
            };
            glyphs.Add(glyph);
            _wordPanel.Children.Add(glyph);
        }

        if (!animate) return;
        for (var i = 0; i < glyphs.Count; i++)
        {
            try { await Task.Delay(28, cts.Token); }
            catch (OperationCanceledException) { return; }
            if (cts.IsCancellationRequested) return;
            glyphs[i].Opacity = 1;
            if (glyphs[i].RenderTransform is TranslateTransform transform)
                transform.Y = 0;
        }
    }
}

using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Transitions;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace ShanghaiWordTicker;

[ComponentInfo("D39A6E3C-5E31-4D3B-9B7C-7B2C2C0E61A1", "上海高中英语词汇", "单行显示英文词头及中文释义，按设定间隔轮换。")]
public sealed class WordTickerComponent : ComponentBase<WordTickerSettings>
{
    private readonly DispatcherTimer _timer;
    private readonly TextBlock _line;
    private readonly Random _random = new();
    private int _index;
    private bool _attached;
    private CancellationTokenSource? _transitionCts;

    public WordTickerComponent()
    {
        _line = new TextBlock
        {
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = Visual.OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(180)
                }
            }
        };
        Content = new Border
        {
            Padding = new Thickness(8, 5),
            Child = new StackPanel
            {
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                Children = { _line }
            }
        };
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += OnTimerTick;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ShowCurrentWord(false);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (_attached) return;
        _attached = true;
        Settings.PropertyChanged += OnSettingsChanged;
        RestartTimer();
        ShowCurrentWord(false);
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
        else _index = (_index + 1) % cards.Count;
        _ = ShowCurrentWord(true);
    }

    private async Task ShowCurrentWord(bool animate)
    {
        _transitionCts?.Cancel();
        _transitionCts?.Dispose();
        var cts = new CancellationTokenSource();
        _transitionCts = cts;

        if (animate)
        {
            _line.Opacity = 0;
            try
            {
                await Task.Delay(190, cts.Token);
            }
            catch (OperationCanceledException) { return; }
        }

        if (cts.IsCancellationRequested) return;
        var cards = WordData.Cards;
        _line.Inlines!.Clear();
        if (cards.Count == 0)
        {
            _line.Inlines.Add(new Run("词库暂不可用") { FontSize = 20, FontWeight = FontWeight.SemiBold });
        }
        else
        {
            _index = Math.Clamp(_index, 0, cards.Count - 1);
            var card = cards[_index];
            _line.Inlines.Add(new Run(card.Word) { FontSize = 30, FontWeight = FontWeight.Bold });
            var meaning = (card.Meaning ?? string.Empty)
                .Replace("\\r\\n", "；").Replace("\\n", "；").Replace("\\r", "；").Trim();
            if (meaning.Length > 0)
                _line.Inlines.Add(new Run("  " + meaning) { FontSize = 14, FontWeight = FontWeight.Normal });
        }
        _line.Opacity = 1;
    }
}
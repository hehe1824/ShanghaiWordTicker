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
    private readonly TextBlock _wordText;
    private readonly TextBlock _meaningText;
    private readonly Random _random = new();
    private int _index;
    private bool _attached;
    private CancellationTokenSource? _transitionCts;

    public WordTickerComponent()
    {
        _wordText = new TextBlock
        {
            FontSize = 30,
            FontWeight = FontWeight.Bold,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap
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
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = Visual.OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(180)
                }
            }
        };
        Grid.SetColumn(_wordText, 0);
        Grid.SetColumn(_meaningText, 1);
        _contentGrid.Children.Add(_wordText);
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

        if (animate)
        {
            _contentGrid.Opacity = 0;
            try
            {
                await Task.Delay(190, cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        if (cts.IsCancellationRequested) return;

        var cards = WordData.Cards;
        if (cards.Count == 0)
        {
            _wordText.Text = "词库";
            _meaningText.Text = "词库暂不可用";
        }
        else
        {
            _index = Math.Clamp(_index, 0, cards.Count - 1);
            var card = cards[_index];
            _wordText.Text = card.Word;
            _meaningText.Text = card.Meaning;
        }

        _contentGrid.Opacity = 1;
    }
}

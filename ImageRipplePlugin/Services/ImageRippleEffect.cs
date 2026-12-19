using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.Composition;
using Avalonia.VisualTree;
using ClassIsland.Shared.Interfaces.Controls;

namespace ImageRipplePlugin.Services;

/// <summary>
/// Image-filled equivalent of ClassIsland's native RippleEffect.
/// The native 600 ms scale/fade curves and 750 ms completion window are retained.
/// </summary>
public sealed class ImageRippleEffect : UserControl, INotificationEffectControl
{
    private readonly PixelPoint _centerPoint;
    private readonly Canvas _canvas;
    private Bitmap? _bitmap;
    private bool _completed;

    public event EventHandler? EffectCompleted;

    public ImageRippleEffect(PixelPoint centerPoint, string imagePath)
    {
        _centerPoint = centerPoint;
        _bitmap = new Bitmap(imagePath); // Validate before interception; invalid images fall back to native color.
        _canvas = new Canvas { ClipToBounds = true };
        Content = _canvas;
        IsHitTestVisible = false;
    }

    public async void Play()
    {
        try
        {
            var (cx, cy) = this.PointToClient(_centerPoint);
            var topLevel = TopLevel.GetTopLevel(this);
            var width = topLevel?.Width ?? 0;
            var height = topLevel?.Height ?? 0;

            // Match the native RippleEffect's screen-covering radius calculation.
            var r11 = Math.Sqrt(Math.Pow(cx, 2) + Math.Pow(cy, 2));
            var r12 = Math.Sqrt(Math.Pow(width - cx, 2) + Math.Pow(cy, 2));
            var r21 = Math.Sqrt(Math.Pow(cx, 2) + Math.Pow(height - cy, 2));
            var r22 = Math.Sqrt(Math.Pow(width - cx, 2) + Math.Pow(height - cy, 2));
            var radius = Math.Ceiling(new[] { r11, r12, r21, r22 }.Max());

            var ellipse = new Ellipse
            {
                Width = radius * 2,
                Height = radius * 2,
                StrokeThickness = 200,
                Fill = new ImageBrush(_bitmap!) { Stretch = Stretch.UniformToFill },
                RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                RenderTransform = new TranslateTransform(-radius, -radius)
            };
            Canvas.SetLeft(ellipse, cx);
            Canvas.SetTop(ellipse, cy);
            _canvas.Children.Add(ellipse);

            var visual = ElementComposition.GetElementVisual(ellipse);
            if (visual is null)
                return;

            visual.Scale = new Vector3D(0, 0, 0);
            visual.Opacity = 1.0f;
            var compositor = visual.Compositor;

            var animationScale = compositor.CreateVector3DKeyFrameAnimation();
            animationScale.InsertKeyFrame(0f, new Vector3D(0, 0, 0));
            animationScale.InsertKeyFrame(1f, new Vector3D(1, 1, 1), new QuadraticEaseIn());
            animationScale.Duration = TimeSpan.FromMilliseconds(600);
            visual.StartAnimation(nameof(visual.Scale), animationScale);

            var animationOpacity = compositor.CreateScalarKeyFrameAnimation();
            animationOpacity.InsertKeyFrame(0f, 1f);
            animationOpacity.InsertKeyFrame(1f, 0f, new SineEaseIn());
            animationOpacity.Duration = TimeSpan.FromMilliseconds(600);
            visual.StartAnimation(nameof(visual.Opacity), animationOpacity);

            await Task.Delay(750);
        }
        catch
        {
            // The native player will remove the control when completion is signalled.
        }
        finally
        {
            Complete();
        }
    }

    private void Complete()
    {
        if (_completed) return;
        _completed = true;
        EffectCompleted?.Invoke(this, EventArgs.Empty);
        _bitmap?.Dispose();
        _bitmap = null;
    }
}
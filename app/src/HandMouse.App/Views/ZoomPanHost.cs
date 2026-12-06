using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using HandMouse.Core.Viewers;

namespace HandMouse.App.Views;

/// <summary>
/// Shows its child zoomed and panned by a <see cref="ZoomPanState"/> (frame gesture, wheel, drag;
/// ADR 0025). The child is laid out to fit; the state's scale / offset are applied as a transform,
/// approached smoothly on every screen frame (ADR 0028) - a mouse drag is shown at once.
/// </summary>
public sealed class ZoomPanHost : Decorator
{
    public static readonly StyledProperty<ZoomPanState?> StateProperty =
        AvaloniaProperty.Register<ZoomPanHost, ZoomPanState?>(nameof(State));

    private readonly ZoomPanAnimation _shown = new();
    private Point? _dragFrom;
    private bool _animating;
    private TimeSpan? _lastFrame;

    static ZoomPanHost()
    {
        ClipToBoundsProperty.OverrideDefaultValue<ZoomPanHost>(true);
        StateProperty.Changed.AddClassHandler<ZoomPanHost>((host, e) => host.OnStateChanged(e));
    }

    public ZoomPanHost()
    {
        Background = Brushes.Transparent; // receive wheel / drag on empty areas
    }

    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        Border.BackgroundProperty.AddOwner<ZoomPanHost>();

    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public ZoomPanState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Background is { } brush)
            context.FillRectangle(brush, new Rect(Bounds.Size));
        base.Render(context);
    }

    private void OnStateChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is ZoomPanState state)
        {
            state.Changed += OnStateValuesChanged;
            _shown.SnapTo(state);
        }

        if (e.OldValue is ZoomPanState previous)
            previous.Changed -= OnStateValuesChanged;
        Apply();
    }

    private void OnStateValuesChanged()
    {
        if (State is null)
            return;
        if (_dragFrom is not null)
        {
            _shown.SnapTo(State);
            Apply();
            return;
        }

        if (_animating)
            return;
        _animating = true;
        _lastFrame = null;
        RequestFrame();
    }

    private void RequestFrame()
    {
        if (TopLevel.GetTopLevel(this) is { } top)
            top.RequestAnimationFrame(OnFrame);
        else
            _animating = false;
    }

    private void OnFrame(TimeSpan time)
    {
        var elapsed = _lastFrame is { } last ? (time - last).TotalMilliseconds : 16;
        _lastFrame = time;
        if (State is null || !_shown.Step(State, elapsed))
        {
            _animating = false;
            Apply();
            return;
        }

        Apply();
        RequestFrame();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        Apply();
        return size;
    }

    private void Apply()
    {
        if (Child is null)
            return;
        var s = _shown;
        Child.RenderTransformOrigin = RelativePoint.Center;
        Child.RenderTransform = State is null
            ? null
            : new TransformGroup
            {
                Children =
                {
                    new ScaleTransform(s.Scale, s.Scale),
                    new TranslateTransform(s.OffsetX * Bounds.Width, s.OffsetY * Bounds.Height),
                },
            };
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (State is null)
            return;
        State.ZoomBy(e.Delta.Y > 0 ? 1.15 : 1 / 1.15);
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _dragFrom = e.GetPosition(this);
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragFrom is not { } from || State is null || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;
        var p = e.GetPosition(this);
        State.PanBy((p.X - from.X) / Bounds.Width, (p.Y - from.Y) / Bounds.Height);
        _dragFrom = p;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragFrom = null;
        e.Pointer.Capture(null);
    }
}

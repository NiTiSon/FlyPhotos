using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace FlyPhotos.UI.Behaviors;

/// <summary>
///     Fades in the left/right edge hover highlight while the pointer is within the configured
///     edge zone (Ref #243). The highlights are visual only; navigation happens through the zone
///     click (see <c>PhotoDisplayWindow.IsInEdgeNavZone</c>).
/// </summary>
/// <remarks>
///     While <see cref="Enabled"/> is <see langword="false"/> the highlights are collapsed and no
///     pointer handler is attached, so the feature costs nothing. The fade itself is the elements'
///     XAML <c>OpacityTransition</c>; this class only flips <see cref="UIElement.Opacity"/> and
///     keeps their width in sync with the zone setting.
/// </remarks>
internal sealed class EdgeNavHoverFader
{
    /// <summary>Top strip left to <see cref="WindowCaptionButtonFader"/>'s title bar zone.</summary>
    private const double TopExclusionHeight = 40;

    private readonly UIElement _rootElement;
    private readonly FrameworkElement _prevHighlight;
    private readonly FrameworkElement _nextHighlight;
    private readonly Func<double> _zoneWidth;
    private readonly PointerEventHandler _onPointerMoved;
    private readonly PointerEventHandler _onPointerExited;

    // Last applied states, so pointer moves inside a zone don't re-set Opacity every time.
    private bool _prevShown;
    private bool _nextShown;
    private double _appliedWidth = -1;

    /// <summary>
    ///     Gets or sets whether the highlights are active. Toggling attaches/detaches the pointer
    ///     handlers and shows/collapses both highlights.
    /// </summary>
    internal bool Enabled
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            if (value)
            {
                // handledEventsToo: the pointer is often over the canvas,
                // which may mark the event handled before it bubbles up here.
                _rootElement.AddHandler(UIElement.PointerMovedEvent, _onPointerMoved, true);
                _rootElement.AddHandler(UIElement.PointerExitedEvent, _onPointerExited, true);
            }
            else
            {
                _rootElement.RemoveHandler(UIElement.PointerMovedEvent, _onPointerMoved);
                _rootElement.RemoveHandler(UIElement.PointerExitedEvent, _onPointerExited);
                Apply(false, false);
            }
            _prevHighlight.Visibility = _nextHighlight.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    /// <param name="rootElement">Full-window element whose pointer moves are observed.</param>
    /// <param name="prevHighlight">Left-edge highlight; should start with Opacity 0.</param>
    /// <param name="nextHighlight">Right-edge highlight; should start with Opacity 0.</param>
    /// <param name="enabled">Initial value for <see cref="Enabled"/>.</param>
    /// <param name="zoneWidth">Width of the edge zone in logical pixels, read live.</param>
    public EdgeNavHoverFader(UIElement rootElement, FrameworkElement prevHighlight, FrameworkElement nextHighlight,
        bool enabled, Func<double> zoneWidth)
    {
        _rootElement = rootElement;
        _prevHighlight = prevHighlight;
        _nextHighlight = nextHighlight;
        _zoneWidth = zoneWidth;
        _onPointerMoved = OnPointerMoved;
        _onPointerExited = (_, _) => Apply(false, false);
        _prevHighlight.Visibility = _nextHighlight.Visibility = Visibility.Collapsed;
        Enabled = enabled;
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var pos = e.GetCurrentPoint(_rootElement).Position;
        var width = _rootElement.ActualSize.X;
        var zoneWidth = _zoneWidth();
        if (zoneWidth != _appliedWidth)
        {
            _appliedWidth = zoneWidth;
            _prevHighlight.Width = _nextHighlight.Width = zoneWidth;
        }
        var inBand = pos.Y > TopExclusionHeight;
        Apply(inBand && pos.X <= zoneWidth, inBand && pos.X >= width - zoneWidth);
    }

    private void Apply(bool showPrev, bool showNext)
    {
        if (showPrev != _prevShown)
        {
            _prevShown = showPrev;
            _prevHighlight.Opacity = showPrev ? 1 : 0;
        }
        if (showNext != _nextShown)
        {
            _nextShown = showNext;
            _nextHighlight.Opacity = showNext ? 1 : 0;
        }
    }
}

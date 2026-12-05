using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

/// <summary>
/// The NCDXF beacon propagation map: the 18 International Beacon Project stations drawn at
/// their real locations on the shared world map, each dot colored by the best signal heard
/// from it this session (green = strong, amber = fair, red = weak, gray = not heard). The
/// beacon transmitting on the tuned band right now gets a bright ring and its callsign, and
/// it roves around the map every 10 seconds as the schedule steps. The operator's own
/// station is a red diamond. Read-only — it draws, it drives nothing.
///
/// Coastline + projection come from <see cref="WorldMapProjection"/> (shared with the
/// satellite map). The bound collections are mutated in place each tick, so — per the
/// CLAUDE.md custom-control rule — we repaint on CollectionChanged AND on each row's
/// PropertyChanged, not on AffectsRender alone.
/// </summary>
public sealed class NcdxfMapControl : Control
{
    public static readonly StyledProperty<IEnumerable?> BeaconsProperty =
        AvaloniaProperty.Register<NcdxfMapControl, IEnumerable?>(nameof(Beacons));
    public static readonly StyledProperty<IEnumerable?> ObserverPointProperty =
        AvaloniaProperty.Register<NcdxfMapControl, IEnumerable?>(nameof(ObserverPoint));

    public IEnumerable? Beacons { get => GetValue(BeaconsProperty); set => SetValue(BeaconsProperty, value); }
    public IEnumerable? ObserverPoint { get => GetValue(ObserverPointProperty); set => SetValue(ObserverPointProperty, value); }

    private static readonly IBrush ObserverBrush = new SolidColorBrush(Color.FromRgb(0xff, 0x55, 0x55));
    private static readonly IBrush CurrentRing = new SolidColorBrush(Color.FromRgb(0xff, 0xff, 0xff));
    private static readonly IBrush CurrentGlow = new SolidColorBrush(Color.FromArgb(0x55, 0xff, 0xff, 0xff));
    private static readonly IBrush LabelBrush = new SolidColorBrush(Color.FromRgb(0xff, 0xff, 0xff));
    private static readonly IBrush DotOutline = new SolidColorBrush(Color.FromArgb(0xcc, 0x00, 0x00, 0x00));
    private static readonly IPen DotPen = new Pen(DotOutline, 1);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Hook(Beacons);
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Unhook(Beacons);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BeaconsProperty)
        {
            if (((Visual)this).IsAttachedToVisualTree())
            {
                Unhook(change.OldValue as IEnumerable);
                Hook(change.NewValue as IEnumerable);
            }
            InvalidateVisual();
        }
        else if (change.Property == ObserverPointProperty)
        {
            if (change.OldValue is INotifyCollectionChanged oldC) oldC.CollectionChanged -= OnCollectionChanged;
            if (change.NewValue is INotifyCollectionChanged newC) newC.CollectionChanged += OnCollectionChanged;
            InvalidateVisual();
        }
    }

    private void Hook(IEnumerable? beacons)
    {
        if (beacons is INotifyCollectionChanged c) c.CollectionChanged += OnCollectionChanged;
        if (beacons is null) return;
        foreach (object? o in beacons)
            if (o is INotifyPropertyChanged p) p.PropertyChanged += OnRowChanged;
    }

    private void Unhook(IEnumerable? beacons)
    {
        if (beacons is INotifyCollectionChanged c) c.CollectionChanged -= OnCollectionChanged;
        if (beacons is null) return;
        foreach (object? o in beacons)
            if (o is INotifyPropertyChanged p) p.PropertyChanged -= OnRowChanged;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();
    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w < 20 || h < 10) return;

        WorldMapProjection.DrawBackdrop(ctx, w, h);

        // Observer (red diamond), drawn under the beacon dots.
        if (ObserverPoint is not null)
            foreach (object? o in ObserverPoint)
                if (o is GeoPoint obs)
                {
                    double ox = WorldMapProjection.ProjX(obs.Lon, w), oy = WorldMapProjection.ProjY(obs.Lat, h);
                    var dia = new StreamGeometry();
                    using (var g = dia.Open())
                    {
                        g.BeginFigure(new Point(ox, oy - 6), true);
                        g.LineTo(new Point(ox + 6, oy));
                        g.LineTo(new Point(ox, oy + 6));
                        g.LineTo(new Point(ox - 6, oy));
                        g.EndFigure(true);
                    }
                    ctx.DrawGeometry(ObserverBrush, null, dia);
                    break;
                }

        if (Beacons is null) return;

        BeaconRow? current = null;
        foreach (object? o in Beacons)
        {
            if (o is not BeaconRow row) continue;
            if (row.IsCurrent) { current = row; continue; } // draw the active one last, on top
            DrawBeacon(ctx, row, w, h, active: false);
        }
        if (current is not null) DrawBeacon(ctx, current, w, h, active: true);
    }

    private static void DrawBeacon(DrawingContext ctx, BeaconRow row, double w, double h, bool active)
    {
        double x = WorldMapProjection.ProjX(row.Longitude, w);
        double y = WorldMapProjection.ProjY(row.Latitude, h);
        var center = new Point(x, y);

        if (active)
        {
            ctx.DrawEllipse(CurrentGlow, null, center, 11, 11);
            ctx.DrawEllipse(null, new Pen(CurrentRing, 2), center, 8, 8);
        }

        ctx.DrawEllipse(row.SignalColor, DotPen, center, active ? 5.5 : 4, active ? 5.5 : 4);

        if (active)
        {
            var text = new FormattedText(row.Callsign, System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 12, LabelBrush);
            // Keep the label on-screen: flip to the left of the dot near the right edge.
            double tx = x + 9;
            if (tx + text.Width > w) tx = x - 9 - text.Width;
            ctx.DrawText(text, new Point(tx, y - text.Height / 2));
        }
    }
}

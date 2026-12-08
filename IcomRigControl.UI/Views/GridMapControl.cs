using System;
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
/// The worked-grid-squares (VUCC) map: every Maidenhead grid square in your log drawn as a
/// filled 2°×1° cell on the shared world map, with your own station as a red diamond.
/// Read-only — it draws, it drives nothing.
///
/// Coastline + projection come from <see cref="WorldMapProjection"/> (shared with the
/// satellite and NCDXF maps). The bound collections can change when the log is refreshed, so
/// — per the CLAUDE.md custom-control rule — we repaint on CollectionChanged, not on
/// AffectsRender alone. Grid cells are static records (no per-row PropertyChanged needed).
/// </summary>
public sealed class GridMapControl : Control
{
    public static readonly StyledProperty<IEnumerable?> CellsProperty =
        AvaloniaProperty.Register<GridMapControl, IEnumerable?>(nameof(Cells));
    public static readonly StyledProperty<IEnumerable?> ObserverPointProperty =
        AvaloniaProperty.Register<GridMapControl, IEnumerable?>(nameof(ObserverPoint));

    public IEnumerable? Cells { get => GetValue(CellsProperty); set => SetValue(CellsProperty, value); }
    public IEnumerable? ObserverPoint { get => GetValue(ObserverPointProperty); set => SetValue(ObserverPointProperty, value); }

    private static readonly IBrush CellFill = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0xcc, 0x66));
    private static readonly IPen CellPen = new Pen(new SolidColorBrush(Color.FromArgb(0xcc, 0x00, 0xff, 0x88)), 1);
    private static readonly IBrush ObserverBrush = new SolidColorBrush(Color.FromRgb(0xff, 0x55, 0x55));

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Hook(Cells); Hook(ObserverPoint);
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Unhook(Cells); Unhook(ObserverPoint);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CellsProperty || change.Property == ObserverPointProperty)
        {
            if (((Visual)this).IsAttachedToVisualTree())
            {
                Unhook(change.OldValue as IEnumerable);
                Hook(change.NewValue as IEnumerable);
            }
            InvalidateVisual();
        }
    }

    private void Hook(IEnumerable? src) { if (src is INotifyCollectionChanged c) c.CollectionChanged += OnCollectionChanged; }
    private void Unhook(IEnumerable? src) { if (src is INotifyCollectionChanged c) c.CollectionChanged -= OnCollectionChanged; }
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w < 20 || h < 10) return;

        WorldMapProjection.DrawBackdrop(ctx, w, h);

        if (Cells is not null)
            foreach (object? o in Cells)
            {
                if (o is not GridCell cell) continue;
                // Equirectangular: a grid square is an axis-aligned rectangle. North has the
                // smaller y (ProjY is top-down), West the smaller x.
                double x0 = WorldMapProjection.ProjX(cell.West, w);
                double x1 = WorldMapProjection.ProjX(cell.East, w);
                double y0 = WorldMapProjection.ProjY(cell.North, h);
                double y1 = WorldMapProjection.ProjY(cell.South, h);
                var rect = new Rect(Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0), Math.Abs(y1 - y0));
                ctx.FillRectangle(CellFill, rect);
                ctx.DrawRectangle(null, CellPen, rect);
            }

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
    }
}

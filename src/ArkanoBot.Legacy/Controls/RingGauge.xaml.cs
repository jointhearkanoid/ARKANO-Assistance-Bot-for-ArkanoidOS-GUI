using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ArkanoBot.Controls;

public partial class RingGauge : UserControl
{
    private const double Thickness = 12;

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(RingGauge), new PropertyMetadata(0d, (d, _) => ((RingGauge)d).Redraw()));

    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.Register(nameof(Unit), typeof(string), typeof(RingGauge), new PropertyMetadata(string.Empty, (d, _) => ((RingGauge)d).Redraw()));

    public RingGauge()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Redraw();
        Loaded += (_, _) => Redraw();
    }

    /// <summary>Porcentaje entre 0 y 100.</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Texto pequeño bajo el porcentaje (p. ej. "en uso").</summary>
    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    private void Redraw()
    {
        var value = double.IsNaN(Value) ? 0 : Math.Max(0, Math.Min(100, Value));
        ValueText.Text = $"{value:0}%";
        UnitText.Text = Unit;

        var size = Math.Min(ActualWidth > 0 ? ActualWidth : Width, ActualHeight > 0 ? ActualHeight : Height);
        var radius = (size - Thickness) / 2;
        var center = size / 2;
        Track.Margin = new Thickness((size - (radius * 2 + Thickness)) / 2);
        if (value <= 0 || radius <= 0)
        {
            Arc.Data = null;
            return;
        }
        // Un arco de 360° exactos no se dibuja: se limita a 359,9°.
        var angle = Math.Min(value, 99.99) / 100 * 360;
        var rad = (angle - 90) * Math.PI / 180;
        var figure = new PathFigure { StartPoint = new Point(center, center - radius), IsClosed = false };
        figure.Segments.Add(new ArcSegment
        {
            Point = new Point(center + radius * Math.Cos(rad), center + radius * Math.Sin(rad)),
            Size = new Size(radius, radius),
            IsLargeArc = angle > 180,
            SweepDirection = SweepDirection.Clockwise,
        });
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        Arc.Data = geometry;
    }
}

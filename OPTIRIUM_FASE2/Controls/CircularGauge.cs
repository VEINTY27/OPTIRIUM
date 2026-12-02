using System;
using System.Windows;
using System.Windows.Media;

namespace OPTIRIUM_FASE2.Controls
{
    /// <summary>Anillo de progreso (0-100) dibujado directamente, sin dependencias externas.</summary>
    public class CircularGauge : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(CircularGauge),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
            "Thickness", typeof(double), typeof(CircularGauge),
            new FrameworkPropertyMetadata(10.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
            "TrackBrush", typeof(Brush), typeof(CircularGauge),
            new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty ProgressBrushProperty = DependencyProperty.Register(
            "ProgressBrush", typeof(Brush), typeof(CircularGauge),
            new FrameworkPropertyMetadata(Brushes.DodgerBlue, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Value { get { return (double)GetValue(ValueProperty); } set { SetValue(ValueProperty, value); } }
        public double Thickness { get { return (double)GetValue(ThicknessProperty); } set { SetValue(ThicknessProperty, value); } }
        public Brush TrackBrush { get { return (Brush)GetValue(TrackBrushProperty); } set { SetValue(TrackBrushProperty, value); } }
        public Brush ProgressBrush { get { return (Brush)GetValue(ProgressBrushProperty); } set { SetValue(ProgressBrushProperty, value); } }

        protected override void OnRender(DrawingContext dc)
        {
            double size = Math.Min(ActualWidth, ActualHeight);
            if (size <= 0) return;
            double t = Thickness;
            double r = (size - t) / 2;
            var c = new Point(ActualWidth / 2, ActualHeight / 2);

            dc.DrawEllipse(null, new Pen(TrackBrush, t), c, r, r);

            double v = Math.Max(0, Math.Min(100, Value));
            if (v <= 0.1) return;
            var pen = new Pen(ProgressBrush, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (v >= 99.9) { dc.DrawEllipse(null, pen, c, r, r); return; }

            double angle = v / 100.0 * 360.0;
            double rad = (-90 + angle) * Math.PI / 180.0;
            var start = new Point(c.X, c.Y - r);
            var end = new Point(c.X + r * Math.Cos(rad), c.Y + r * Math.Sin(rad));
            var fig = new PathFigure { StartPoint = start, IsClosed = false };
            fig.Segments.Add(new ArcSegment(end, new Size(r, r), 0, angle > 180, SweepDirection.Clockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            dc.DrawGeometry(null, pen, geo);
        }
    }
}

using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FapeXPlus.Controls
{
    public sealed class RingChart : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(RingChart),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
            "Thickness", typeof(double), typeof(RingChart),
            new FrameworkPropertyMetadata(10.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        public double Thickness
        {
            get { return (double)GetValue(ThicknessProperty); }
            set { SetValue(ThicknessProperty, value); }
        }

        public void AnimateTo(double value)
        {
            DoubleAnimation animation = new DoubleAnimation();
            animation.To = Math.Max(0, Math.Min(100, value));
            animation.Duration = TimeSpan.FromMilliseconds(900);
            animation.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(ValueProperty, animation);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            double size = Math.Min(ActualWidth, ActualHeight);
            if (size <= 4)
            {
                return;
            }

            double thickness = Math.Max(2, Math.Min(Thickness, size / 3));
            double radius = (size - thickness) / 2.0;
            Point center = new Point(ActualWidth / 2.0, ActualHeight / 2.0);
            Pen trackPen = new Pen(GetBrush("Surface3Brush", Color.FromRgb(24, 37, 61)), thickness);
            drawingContext.DrawEllipse(null, trackPen, center, radius, radius);

            double value = Math.Max(0, Math.Min(100, Value));
            if (value <= 0.1)
            {
                return;
            }

            double sweep = value / 100.0 * 360.0;
            if (sweep > 359.9)
            {
                sweep = 359.9;
            }

            Point start = PointOnCircle(center, radius, -90);
            Point end = PointOnCircle(center, radius, -90 + sweep);
            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(start, false, false);
                context.ArcTo(end, new Size(radius, radius), 0, sweep > 180,
                    SweepDirection.Clockwise, true, false);
            }

            geometry.Freeze();
            Pen arcPen = new Pen(GetBrush("AccentBrush", Color.FromRgb(79, 140, 255)), thickness);
            arcPen.StartLineCap = PenLineCap.Round;
            arcPen.EndLineCap = PenLineCap.Round;
            drawingContext.DrawGeometry(null, arcPen, geometry);

            Pen glowPen = new Pen(GetBrush("CyanBrush", Color.FromRgb(56, 225, 255)), Math.Max(1, thickness / 4.0));
            glowPen.StartLineCap = PenLineCap.Round;
            glowPen.EndLineCap = PenLineCap.Round;
            drawingContext.DrawGeometry(null, glowPen, geometry);
        }

        private Brush GetBrush(string key, Color fallback)
        {
            Brush brush = TryFindResource(key) as Brush;
            return brush ?? new SolidColorBrush(fallback);
        }

        private static Point PointOnCircle(Point center, double radius, double angle)
        {
            double radians = angle * Math.PI / 180.0;
            return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
        }
    }
}

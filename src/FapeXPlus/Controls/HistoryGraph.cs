using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace FapeXPlus.Controls
{
    public sealed class HistoryGraph : FrameworkElement
    {
        private readonly List<double> _values = new List<double>();
        private const int Capacity = 48;

        public void Add(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return;
            }

            _values.Add(Math.Max(0, Math.Min(100, value)));
            while (_values.Count > Capacity)
            {
                _values.RemoveAt(0);
            }

            InvalidateVisual();
        }

        public void Clear()
        {
            _values.Clear();
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 2 || height <= 2)
            {
                return;
            }

            Pen gridPen = new Pen(new SolidColorBrush(Color.FromArgb(0x22, 0xA8, 0xB8, 0xD4)), 1);
            for (int i = 1; i < 4; i++)
            {
                double y = height * i / 4.0;
                drawingContext.DrawLine(gridPen, new Point(0, y), new Point(width, y));
            }

            if (_values.Count < 2)
            {
                return;
            }

            double step = width / (Capacity - 1);
            StreamGeometry line = new StreamGeometry();
            StreamGeometry area = new StreamGeometry();
            using (StreamGeometryContext lineContext = line.Open())
            using (StreamGeometryContext areaContext = area.Open())
            {
                Point first = new Point(0, height - _values[0] / 100.0 * height);
                lineContext.BeginFigure(first, false, false);
                areaContext.BeginFigure(new Point(0, height), true, true);
                areaContext.LineTo(first, true, false);
                for (int i = 1; i < _values.Count; i++)
                {
                    Point point = new Point(i * step, height - _values[i] / 100.0 * height);
                    lineContext.LineTo(point, true, false);
                    areaContext.LineTo(point, true, false);
                }

                areaContext.LineTo(new Point((_values.Count - 1) * step, height), true, false);
            }

            line.Freeze();
            area.Freeze();
            Color accent = Colors.DodgerBlue;
            Brush accentBrush = TryFindResource("AccentBrush") as Brush;
            SolidColorBrush solid = accentBrush as SolidColorBrush;
            if (solid != null)
            {
                accent = solid.Color;
            }

            LinearGradientBrush fill = new LinearGradientBrush(
                Color.FromArgb(0x66, accent.R, accent.G, accent.B),
                Color.FromArgb(0x00, accent.R, accent.G, accent.B), 90);
            drawingContext.DrawGeometry(fill, null, area);
            Pen pen = new Pen(new SolidColorBrush(accent), 1.8);
            pen.StartLineCap = PenLineCap.Round;
            pen.EndLineCap = PenLineCap.Round;
            drawingContext.DrawGeometry(null, pen, line);
        }
    }
}

// The note at the mouse while a text is read (4252A, 28 Dec 2026): Roda's wheel rolls beside the elapsed time in large
// type, with what is being done on a line of its own below, as every wait in Roda.

using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Fanum.Engine
{
    /// <summary>Shows after a quarter of a second, so a short wait does not blink; gone when disposed.</summary>
    public sealed class WaitNote : IDisposable
    {
        private readonly DispatcherTimer _tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private readonly Stopwatch _since = Stopwatch.StartNew();
        private Bubble _bubble;

        internal WaitNote(string text, System.Drawing.Point at)
        {
            var time = new TextBlock { FontSize = 22, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            var clock = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            clock.Children.Add(new Wheel { Margin = new Thickness(0, 0, 10, 0) });
            clock.Children.Add(time);
            _tick.Tick += (s, e) =>
            {
                time.Text = _since.Elapsed.ToString("m':'ss");
                if (_bubble != null) return;
                _bubble = new Bubble(14, clock) { Text = text };
                _bubble.ShowNear(at, 16, 16);
            };
            _tick.Start();
        }

        public void Dispose()
        {
            _tick.Stop();
            _bubble?.Close();
        }

        // Roda's wheel (src/Roda.Common/Loading/WheelArt.cs), on the same grid
        private sealed class Wheel : FrameworkElement
        {
            private static readonly Brush Amber = new SolidColorBrush(Color.FromRgb(0xE8, 0xA3, 0x3D));

            public Wheel()
            {
                Width = Height = 28;
                RenderTransformOrigin = new Point(0.5, 0.5);
                var turn = new RotateTransform();
                RenderTransform = turn;
                turn.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(0, 360, TimeSpan.FromSeconds(4)) { RepeatBehavior = RepeatBehavior.Forever });
            }

            protected override void OnRender(DrawingContext dc)
            {
                const double grid = 34.5;
                dc.PushTransform(new MatrixTransform(Width / 2 / grid, 0, 0, Width / 2 / grid, Width / 2, Width / 2));
                dc.DrawEllipse(null, new Pen(Amber, 7), new Point(), 31, 31);
                for (int i = 0; i < 8; i++)
                {
                    double a = (i + 0.5) * Math.PI / 4;
                    dc.DrawLine(new Pen(Amber, 4.2), new Point(), new Point(29 * Math.Cos(a), 29 * Math.Sin(a)));
                }
                dc.DrawEllipse(Amber, null, new Point(), 8, 8);
                dc.Pop();
            }
        }
    }
}

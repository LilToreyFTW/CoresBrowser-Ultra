using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace UltraChromiumBrowser.UI
{
    public class ParticleSystem : IDisposable
    {
        private readonly Canvas _canvas;
        private readonly DispatcherTimer _animationTimer;
        private readonly List<Particle> _particles;
        private readonly Random _random;
        private bool _isRunning;

        public bool IsRunning => _isRunning;

        public ParticleSystem(Canvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
            _particles = new List<Particle>();
            _random = new Random();

            _animationTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(16) // ~60 FPS
            };
            _animationTimer.Tick += AnimationTimer_Tick;
        }

        public void StartAnimation()
        {
            if (_isRunning)
                return;

            _isRunning = true;
            _animationTimer.Start();

            // Create initial particles
            for (int i = 0; i < 50; i++)
            {
                CreateParticle();
            }
        }

        public void StopAnimation()
        {
            _isRunning = false;
            _animationTimer.Stop();

            // Clear particles
            _canvas.Children.Clear();
            _particles.Clear();
        }

        private void CreateParticle()
        {
            var particle = new Particle
            {
                Element = new Ellipse
                {
                    Width = _random.Next(2, 6),
                    Height = _random.Next(2, 6),
                    Fill = GetRandomParticleBrush(),
                    Opacity = _random.NextDouble() * 0.6 + 0.2
                },
                Position = new Point(_random.NextDouble() * _canvas.ActualWidth,
                                   _random.NextDouble() * _canvas.ActualHeight),
                Velocity = new Vector((_random.NextDouble() - 0.5) * 2,
                                    (_random.NextDouble() - 0.5) * 2),
                LifeTime = _random.Next(300, 600), // 5-10 seconds at 60fps
                MaxLifeTime = _random.Next(300, 600)
            };

            _particles.Add(particle);
            _canvas.Children.Add(particle.Element);
            Canvas.SetLeft(particle.Element, particle.Position.X);
            Canvas.SetTop(particle.Element, particle.Position.Y);
        }

        private Brush GetRandomParticleBrush()
        {
            var brushes = new[]
            {
                Brushes.Cyan,
                Brushes.Magenta,
                Brushes.Yellow,
                new SolidColorBrush(Color.FromRgb(255, 107, 0)), // Orange
                new SolidColorBrush(Color.FromRgb(157, 78, 221))  // Purple
            };

            return brushes[_random.Next(brushes.Length)];
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            if (!_isRunning)
                return;

            // Update particles
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var particle = _particles[i];

                // Update position
                particle.Position += particle.Velocity;
                particle.LifeTime--;

                // Update opacity based on lifetime
                particle.Element.Opacity = (double)particle.LifeTime / particle.MaxLifeTime * 0.6 + 0.2;

                // Wrap around edges
                if (particle.Position.X < 0)
                    particle.Position = new Point(_canvas.ActualWidth, particle.Position.Y);
                else if (particle.Position.X > _canvas.ActualWidth)
                    particle.Position = new Point(0, particle.Position.Y);

                if (particle.Position.Y < 0)
                    particle.Position = new Point(particle.Position.X, _canvas.ActualHeight);
                else if (particle.Position.Y > _canvas.ActualHeight)
                    particle.Position = new Point(particle.Position.X, 0);

                // Update element position
                Canvas.SetLeft(particle.Element, particle.Position.X);
                Canvas.SetTop(particle.Element, particle.Position.Y);

                // Remove dead particles
                if (particle.LifeTime <= 0)
                {
                    _canvas.Children.Remove(particle.Element);
                    _particles.RemoveAt(i);
                    CreateParticle(); // Create new particle to maintain count
                }
            }

            // Ensure we maintain particle count
            while (_particles.Count < 50 && _canvas.ActualWidth > 0 && _canvas.ActualHeight > 0)
            {
                CreateParticle();
            }
        }

        public void Dispose()
        {
            StopAnimation();
        }

        private class Particle
        {
            public Ellipse Element { get; set; }
            public Point Position { get; set; }
            public Vector Velocity { get; set; }
            public int LifeTime { get; set; }
            public int MaxLifeTime { get; set; }
        }
    }
}

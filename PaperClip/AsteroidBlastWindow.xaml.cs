using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PaperClip
{
    public sealed class AsteroidArenaCanvas : FrameworkElement
    {
        private sealed class VectorAsteroid
        {
            public Point Position;
            public Vector Velocity;
            public double AngleDeg;
            public double SpinDegPerSec;
            public double Radius;
            public int Tier; // 3 = Large, 2 = Medium, 1 = Small
            public Point[] LocalPolygon = Array.Empty<Point>();
        }

        private sealed class LaserBolt
        {
            public Point Position;
            public Vector Velocity;
            public double LifeRemaining;
        }

        private sealed class ExplosionShard
        {
            public Point Position;
            public Vector Velocity;
            public double Life;
            public double MaxLife;
        }

        private readonly List<VectorAsteroid> _asteroids = new List<VectorAsteroid>(32);
        private readonly List<LaserBolt> _lasers = new List<LaserBolt>(64);
        private readonly List<ExplosionShard> _shards = new List<ExplosionShard>(96);
        private readonly Point[] _starfield = new Point[70];
        private readonly Random _rng = new Random();

        private double _shipAngleDeg;
        private double _shipSpinVelDeg = 165.0;
        private double _spinDirectionTimer = 2.4;
        private double _fireCooldown;
        private double _soundPewCooldown;
        private double _time;

        private readonly Pen _asteroidGlowPen;
        private readonly Pen _asteroidCorePen;
        private readonly Pen _shipGlowPen;
        private readonly Pen _shipCorePen;
        private readonly Pen _thrusterPen;
        private readonly Pen _laserPen;
        private readonly Pen _clippyWireDarkPen;
        private readonly Pen _clippyWireSilverPen;
        private readonly Pen _clippyBrowPen;
        private readonly Brush _starBrush;

        public event Action<int>? ScoreEarned;
        public event Action? LaserFiredSound;
        public event Action? AsteroidBoomSound;

        public AsteroidArenaCanvas()
        {
            _asteroidGlowPen = CreateFrozenPen(Color.FromArgb(65, 110, 220, 255), 4.5);
            _asteroidCorePen = CreateFrozenPen(Color.FromRgb(238, 246, 255), 1.8);
            _shipGlowPen = CreateFrozenPen(Color.FromArgb(95, 0, 229, 255), 6.0);
            _shipCorePen = CreateFrozenPen(Colors.White, 2.3);
            _thrusterPen = CreateFrozenPen(Color.FromRgb(255, 174, 0), 2.0);
            _laserPen = CreateFrozenPen(Colors.White, 2.4);
            _clippyWireDarkPen = CreateFrozenPen(Color.FromRgb(75, 82, 104), 4.4);
            _clippyWireSilverPen = CreateFrozenPen(Color.FromRgb(220, 228, 248), 2.5);
            _clippyBrowPen = CreateFrozenPen(Colors.White, 2.0);

            SolidColorBrush star = new SolidColorBrush(Color.FromArgb(145, 200, 220, 255));
            star.Freeze();
            _starBrush = star;

            for (int i = 0; i < _starfield.Length; i++)
            {
                _starfield[i] = new Point(_rng.NextDouble(), _rng.NextDouble());
            }
        }

        public void PopulateInitialWave(double width, double height)
        {
            _asteroids.Clear();
            Point center = new Point(width * 0.5, height * 0.5);

            for (int i = 0; i < 14; i++)
            {
                SpawnEdgeAsteroid(width, height, center, tier: (i % 3 == 0) ? 2 : 3);
            }
        }

        private void SpawnEdgeAsteroid(double width, double height, Point shipCenter, int tier)
        {
            Point pos;
            do
            {
                pos = new Point(_rng.NextDouble() * width, _rng.NextDouble() * height);
            }
            while ((pos - shipCenter).Length < 210.0);

            double speed = (4 - tier) * 52.0 + _rng.NextDouble() * 48.0;
            double dir = _rng.NextDouble() * Math.PI * 2.0;
            Vector vel = new Vector(Math.Cos(dir) * speed, Math.Sin(dir) * speed);
            _asteroids.Add(CreateAsteroid(pos, vel, tier));
        }

        private VectorAsteroid CreateAsteroid(Point pos, Vector vel, int tier)
        {
            double radius = tier switch
            {
                3 => 52.0,
                2 => 30.0,
                _ => 16.0
            };

            int vertexCount = tier switch
            {
                3 => 11,
                2 => 9,
                _ => 7
            };

            Point[] poly = new Point[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                double a = (i * Math.PI * 2.0) / vertexCount;
                double jag = radius * (0.72 + _rng.NextDouble() * 0.42);
                poly[i] = new Point(Math.Cos(a) * jag, Math.Sin(a) * jag);
            }

            double spin = (_rng.NextDouble() * 95.0 + 28.0) * (_rng.Next(2) == 0 ? 1.0 : -1.0);
            return new VectorAsteroid
            {
                Position = pos,
                Velocity = vel,
                AngleDeg = _rng.NextDouble() * 360.0,
                SpinDegPerSec = spin,
                Radius = radius,
                Tier = tier,
                LocalPolygon = poly
            };
        }

        public void StepArena(double dt)
        {
            double w = ActualWidth > 100 ? ActualWidth : SystemParameters.PrimaryScreenWidth;
            double h = ActualHeight > 100 ? ActualHeight : SystemParameters.PrimaryScreenHeight;

            if (_asteroids.Count == 0)
            {
                PopulateInitialWave(w, h);
            }

            _time += dt;
            Point center = new Point(w * 0.5, h * 0.5);

            // Spin the center triangle spaceship wildly (varying direction/speed for dynamic arcade chaos!)
            _spinDirectionTimer -= dt;
            if (_spinDirectionTimer <= 0.0)
            {
                _spinDirectionTimer = 1.4 + _rng.NextDouble() * 2.2;
                double sign = _rng.NextDouble() < 0.7 ? -Math.Sign(_shipSpinVelDeg) : Math.Sign(_shipSpinVelDeg);
                _shipSpinVelDeg = sign * (135.0 + _rng.NextDouble() * 115.0);
            }
            _shipAngleDeg = (_shipAngleDeg + _shipSpinVelDeg * dt) % 360.0;

            // Rapidly shoot crisp little white laser lines out of the nose of the spinning triangle!
            _fireCooldown -= dt;
            _soundPewCooldown -= dt;
            if (_fireCooldown <= 0.0)
            {
                _fireCooldown = 0.11;
                double rad = (_shipAngleDeg - 90.0) * Math.PI / 180.0;
                Vector dir = new Vector(Math.Cos(rad), Math.Sin(rad));
                Point nosePos = center + dir * 48.0;

                _lasers.Add(new LaserBolt
                {
                    Position = nosePos,
                    Velocity = dir * 680.0,
                    LifeRemaining = 1.35
                });

                if (_soundPewCooldown <= 0.0)
                {
                    _soundPewCooldown = 0.28;
                    LaserFiredSound?.Invoke();
                }
            }

            // Move & wrap spinning asteroids
            for (int i = 0; i < _asteroids.Count; i++)
            {
                VectorAsteroid ast = _asteroids[i];
                ast.Position += ast.Velocity * dt;
                ast.AngleDeg = (ast.AngleDeg + ast.SpinDegPerSec * dt) % 360.0;

                double margin = ast.Radius + 10.0;
                if (ast.Position.X < -margin) ast.Position.X = w + margin;
                else if (ast.Position.X > w + margin) ast.Position.X = -margin;

                if (ast.Position.Y < -margin) ast.Position.Y = h + margin;
                else if (ast.Position.Y > h + margin) ast.Position.Y = -margin;
            }

            // Move white laser bolts & check asteroid hits
            for (int i = _lasers.Count - 1; i >= 0; i--)
            {
                LaserBolt bolt = _lasers[i];
                bolt.Position += bolt.Velocity * dt;
                bolt.LifeRemaining -= dt;

                if (bolt.LifeRemaining <= 0.0 ||
                    bolt.Position.X < -20 || bolt.Position.X > w + 20 ||
                    bolt.Position.Y < -20 || bolt.Position.Y > h + 20)
                {
                    _lasers.RemoveAt(i);
                    continue;
                }

                for (int a = _asteroids.Count - 1; a >= 0; a--)
                {
                    VectorAsteroid ast = _asteroids[a];
                    if ((bolt.Position - ast.Position).Length <= ast.Radius * 0.95)
                    {
                        _lasers.RemoveAt(i);
                        ExplodeAndSplitAsteroid(a, w, h, center);
                        break;
                    }
                }
            }

            // Keep plenty of spinning asteroids on screen!
            while (_asteroids.Count < 11)
            {
                SpawnEdgeAsteroid(w, h, center, tier: 3);
            }

            // Step vector explosion shards
            for (int i = _shards.Count - 1; i >= 0; i--)
            {
                ExplosionShard shard = _shards[i];
                shard.Position += shard.Velocity * dt;
                shard.Life -= dt;
                if (shard.Life <= 0.0)
                {
                    _shards.RemoveAt(i);
                }
            }

            InvalidateVisual();
        }

        private void ExplodeAndSplitAsteroid(int index, double w, double h, Point shipCenter)
        {
            VectorAsteroid hit = _asteroids[index];
            _asteroids.RemoveAt(index);

            AsteroidBoomSound?.Invoke();
            int points = hit.Tier == 3 ? 250 : (hit.Tier == 2 ? 500 : 1000);
            ScoreEarned?.Invoke(points);

            // Spawn retro vector starburst shrapnel
            for (int s = 0; s < 12; s++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                double spd = 55.0 + _rng.NextDouble() * 175.0;
                double maxL = 0.35 + _rng.NextDouble() * 0.35;
                _shards.Add(new ExplosionShard
                {
                    Position = hit.Position,
                    Velocity = new Vector(Math.Cos(ang) * spd, Math.Sin(ang) * spd),
                    Life = maxL,
                    MaxLife = maxL
                });
            }

            if (hit.Tier > 1 && _asteroids.Count < 24)
            {
                int nextTier = hit.Tier - 1;
                for (int c = 0; c < 2; c++)
                {
                    double ang = _rng.NextDouble() * Math.PI * 2.0;
                    double spd = 75.0 + _rng.NextDouble() * 75.0;
                    _asteroids.Add(CreateAsteroid(hit.Position, new Vector(Math.Cos(ang) * spd, Math.Sin(ang) * spd), nextTier));
                }
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double w = ActualWidth > 100 ? ActualWidth : SystemParameters.PrimaryScreenWidth;
            double h = ActualHeight > 100 ? ActualHeight : SystemParameters.PrimaryScreenHeight;
            Point center = new Point(w * 0.5, h * 0.5);

            // 1. Subtle retro CRT starfield
            for (int i = 0; i < _starfield.Length; i++)
            {
                Point s = new Point(_starfield[i].X * w, _starfield[i].Y * h);
                dc.DrawEllipse(_starBrush, null, s, 1.2, 1.2);
            }

            // 2. Spinning jagged vector asteroids
            for (int i = 0; i < _asteroids.Count; i++)
            {
                VectorAsteroid ast = _asteroids[i];
                if (ast.LocalPolygon.Length < 3)
                {
                    continue;
                }

                StreamGeometry poly = new StreamGeometry();
                using (StreamGeometryContext ctx = poly.Open())
                {
                    ctx.BeginFigure(ast.LocalPolygon[0], isFilled: false, isClosed: true);
                    for (int p = 1; p < ast.LocalPolygon.Length; p++)
                    {
                        ctx.LineTo(ast.LocalPolygon[p], isStroked: true, isSmoothJoin: false);
                    }
                }
                poly.Freeze();

                TransformGroup tg = new TransformGroup();
                tg.Children.Add(new RotateTransform(ast.AngleDeg));
                tg.Children.Add(new TranslateTransform(ast.Position.X, ast.Position.Y));

                dc.PushTransform(tg);
                dc.DrawGeometry(null, _asteroidGlowPen, poly);
                dc.DrawGeometry(null, _asteroidCorePen, poly);
                dc.Pop();
            }

            // 3. Little white vector laser lines!
            for (int i = 0; i < _lasers.Count; i++)
            {
                LaserBolt bolt = _lasers[i];
                Vector unit = bolt.Velocity;
                if (unit.Length > 0.001)
                {
                    unit.Normalize();
                }
                Point tail = bolt.Position - unit * 18.0;
                dc.DrawLine(_laserPen, tail, bolt.Position);
            }

            // 4. Vector explosion shrapnel lines
            for (int i = 0; i < _shards.Count; i++)
            {
                ExplosionShard shard = _shards[i];
                double alphaFrac = Math.Max(0.0, shard.Life / shard.MaxLife);
                Pen shardPen = CreateFrozenPen(Color.FromArgb((byte)(255 * alphaFrac), 255, 255, 255), 1.8);
                Vector dir = shard.Velocity;
                if (dir.Length > 0.001)
                {
                    dir.Normalize();
                }
                dc.DrawLine(shardPen, shard.Position, shard.Position + dir * 10.0);
            }

            // 5. Center Spinning Triangle Spaceship WITH CLIPPY INSIDE IT!
            DrawSpinningClippyTriangleShip(dc, center);
        }

        private void DrawSpinningClippyTriangleShip(DrawingContext dc, Point center)
        {
            TransformGroup shipTransform = new TransformGroup();
            shipTransform.Children.Add(new RotateTransform(_shipAngleDeg));
            shipTransform.Children.Add(new TranslateTransform(center.X, center.Y));

            dc.PushTransform(shipTransform);

            // Flickering retro thruster jet out the back of the triangle
            if (((int)(_time * 24.0)) % 2 == 0)
            {
                StreamGeometry flame = new StreamGeometry();
                using (StreamGeometryContext fctx = flame.Open())
                {
                    fctx.BeginFigure(new Point(-12.0, 30.0), isFilled: false, isClosed: false);
                    fctx.LineTo(new Point(0.0, 52.0 + (_time * 97.0 % 9.0)), isStroked: true, isSmoothJoin: false);
                    fctx.LineTo(new Point(12.0, 30.0), isStroked: true, isSmoothJoin: false);
                }
                flame.Freeze();
                dc.DrawGeometry(null, _thrusterPen, flame);
            }

            // Classic crisp retro vector Triangle Ship surrounding Clippy
            StreamGeometry shipGeom = new StreamGeometry();
            using (StreamGeometryContext sctx = shipGeom.Open())
            {
                sctx.BeginFigure(new Point(0.0, -48.0), isFilled: false, isClosed: true);
                sctx.LineTo(new Point(34.0, 36.0), isStroked: true, isSmoothJoin: false);
                sctx.LineTo(new Point(15.0, 26.0), isStroked: true, isSmoothJoin: false);
                sctx.LineTo(new Point(-15.0, 26.0), isStroked: true, isSmoothJoin: false);
                sctx.LineTo(new Point(-34.0, 36.0), isStroked: true, isSmoothJoin: false);
            }
            shipGeom.Freeze();

            dc.DrawGeometry(null, _shipGlowPen, shipGeom);
            dc.DrawGeometry(null, _shipCorePen, shipGeom);

            // Miniature Pilot Clippy sitting right inside the spinning triangle cockpit!
            StreamGeometry miniClippy = new StreamGeometry();
            using (StreamGeometryContext cctx = miniClippy.Open())
            {
                cctx.BeginFigure(new Point(-7.0, 20.0), isFilled: false, isClosed: false);
                cctx.LineTo(new Point(-8.0, -10.0), isStroked: true, isSmoothJoin: true);
                cctx.BezierTo(new Point(-8.0, -22.0), new Point(8.0, -22.0), new Point(8.0, -10.0), isStroked: true, isSmoothJoin: true);
                cctx.LineTo(new Point(9.0, 18.0), isStroked: true, isSmoothJoin: true);
                cctx.BezierTo(new Point(9.0, 26.0), new Point(-11.0, 26.0), new Point(-11.0, 16.0), isStroked: true, isSmoothJoin: true);
                cctx.LineTo(new Point(-11.0, 2.0), isStroked: true, isSmoothJoin: true);
            }
            miniClippy.Freeze();

            dc.DrawGeometry(null, _clippyWireDarkPen, miniClippy);
            dc.DrawGeometry(null, _clippyWireSilverPen, miniClippy);

            // Pilot Clippy's two big excited googly eyes staring forward out the nose of the ship!
            Pen eyeRim = CreateFrozenPen(Colors.Black, 1.2);
            dc.DrawEllipse(Brushes.White, eyeRim, new Point(-7.5, -5.0), 6.2, 6.2);
            dc.DrawEllipse(Brushes.White, eyeRim, new Point(7.5, -4.0), 6.2, 6.2);
            dc.DrawEllipse(Brushes.Black, null, new Point(-7.5, -7.2), 2.8, 2.8);
            dc.DrawEllipse(Brushes.Black, null, new Point(7.5, -6.2), 2.8, 2.8);
            dc.DrawEllipse(Brushes.White, null, new Point(-8.4, -8.0), 1.0, 1.0);
            dc.DrawEllipse(Brushes.White, null, new Point(6.6, -7.0), 1.0, 1.0);

            // Determined pilot eyebrows!
            dc.DrawLine(_clippyBrowPen, new Point(-13.0, -14.0), new Point(-3.0, -11.5));
            dc.DrawLine(_clippyBrowPen, new Point(3.0, -11.5), new Point(13.0, -14.0));

            dc.Pop();
        }

        private static Pen CreateFrozenPen(Color color, double thickness)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            Pen pen = new Pen(brush, thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            return pen;
        }
    }

    public sealed partial class AsteroidBlastWindow : Window
    {
        private static readonly string[] CockpitRadioQuips =
        {
            "[CLIPPY COCKPIT RADIO]: \"PEW PEW PEW!! HEY BOSS, PULL UP A CHAIR — YOU'VE GOT NEXT GAME!!\"",
            "[CLIPPY COCKPIT RADIO]: \"DON'T WORRY, I HID YOUR BORING SPREADSHEET SO YOUR BOSS CAN WATCH THIS SICK COMBO!!\"",
            "[CLIPPY COCKPIT RADIO]: \"SPIN TO WIN, BABY!! WHO NEEDS QUARTERLY REPORTS WHEN YOU HAVE LASERS?!\"",
            "[CLIPPY COCKPIT RADIO]: \"TELL MANAGEMENT THIS IS AN INTERACTIVE VECTOR GEOMETRY BENCHMARK!!\"",
            "[CLIPPY COCKPIT RADIO]: \"EAT PHOTON TORPEDOES, SPACE ROCKS!! BEST WORKDAY EVER!!\"",
            "[CLIPPY COCKPIT RADIO]: \"IF YOUR BOSS ASKS, WE'RE STRESS-TESTING DIRECTX FOR FINANCE!!\"",
            "[CLIPPY COCKPIT RADIO]: \"DIZZY?! ME?! MY GOOGLY EYES WERE BUILT FOR ZERO-GRAVITY G-FORCES!!\"",
            "[CLIPPY COCKPIT RADIO]: \"QUICK, PUT YOUR INITIALS IN AS 'ASS' OR 'POO' LIKE A REAL 1984 ARCADEPRO!!\"",
            "[CLIPPY COCKPIT RADIO]: \"NO SAVING WORK ALLOWED UNTIL WE CLEAR SECTOR 9!!\""
        };

        private readonly SoundEffects _sounds;
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private double _lastTime;
        private int _score = 48250;
        private double _blinkTimer;
        private double _quipTimer;
        private int _quipIndex;

        internal AsteroidBlastWindow(SoundEffects sounds)
        {
            InitializeComponent();
            _sounds = sounds;

            ArenaCanvas.ScoreEarned += pts =>
            {
                _score += pts;
                Player1ScoreText.Text = _score.ToString("N0");
            };
            ArenaCanvas.LaserFiredSound += () => _sounds.PlayRetroLaserPew();
            ArenaCanvas.AsteroidBoomSound += () => _sounds.PlayRetroAsteroidBoom();

            Loaded += AsteroidBlastWindow_Loaded;
            Closed += AsteroidBlastWindow_Closed;
        }

        private void AsteroidBlastWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Activate();
            Focus();
            ArenaCanvas.PopulateInitialWave(ActualWidth, ActualHeight);

            _stopwatch.Start();
            _lastTime = _stopwatch.Elapsed.TotalSeconds;
            CompositionTarget.Rendering += CompositionTarget_Rendering;
        }

        private void AsteroidBlastWindow_Closed(object? sender, EventArgs e)
        {
            CompositionTarget.Rendering -= CompositionTarget_Rendering;
        }

        private void CompositionTarget_Rendering(object? sender, EventArgs e)
        {
            double now = _stopwatch.Elapsed.TotalSeconds;
            double dt = now - _lastTime;
            _lastTime = now;

            if (dt <= 0.0)
            {
                return;
            }
            if (dt > 0.05)
            {
                dt = 0.05;
            }

            ArenaCanvas.StepArena(dt);

            _blinkTimer += dt;
            InsertCoinText.Opacity = ((int)(_blinkTimer * 2.2) % 2 == 0) ? 1.0 : 0.25;

            _quipTimer += dt;
            if (_quipTimer >= 4.2)
            {
                _quipTimer = 0.0;
                _quipIndex++;
                CockpitQuipText.Text = CockpitRadioQuips[_quipIndex % CockpitRadioQuips.Length];
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    // =========================================================================
    // 1. MINI UFO ALIEN ABDUCTION
    // =========================================================================
    internal sealed class UfoAbductionOverlayEffect : IOverlayEffect
    {
        private sealed class FloatingCow
        {
            public double OffsetX, Y, Speed, Spin;
            public bool IsCow;
        }

        private const double TotalDuration = 7.4;
        private readonly List<FloatingCow> _extras = new List<FloatingCow>(4);
        private double _targetX;
        private double _targetY;
        private double _elapsed;
        private Color _beamColor;
        private Color _hullColor;
        private bool _fromLeft;
        private bool _isActive;

        public string EffectId => "UfoAbduction";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 90;

        public double UfoX { get; private set; }
        public double UfoY => 96.0 + Math.Sin(_elapsed * 3.8) * 10.0;
        public double BeamIntensity { get; private set; }

        public void Begin(double width, double height, Point clippyCenterOverlay, Random rng)
        {
            _extras.Clear();
            _targetX = Math.Max(140.0, Math.Min(width - 140.0, clippyCenterOverlay.X));
            _targetY = clippyCenterOverlay.Y;
            _fromLeft = rng.Next(2) == 0;
            Color[] beams = { Color.FromRgb(64, 255, 134), Color.FromRgb(68, 232, 255), Color.FromRgb(188, 102, 255) };
            Color[] hulls = { Color.FromRgb(186, 196, 212), Color.FromRgb(146, 186, 224), Color.FromRgb(166, 214, 178) };
            _beamColor = beams[rng.Next(beams.Length)];
            _hullColor = hulls[rng.Next(hulls.Length)];

            for (int i = 0; i < 3; i++)
            {
                _extras.Add(new FloatingCow
                {
                    OffsetX = (i - 1) * 44.0 + (rng.NextDouble() - 0.5) * 18.0,
                    Y = height - 40.0 + i * 24.0,
                    Speed = 140.0 + rng.NextDouble() * 55.0,
                    Spin = (i % 2 == 0 ? 1.0 : -1.0) * (90.0 + rng.NextDouble() * 90.0),
                    IsCow = i != 1
                });
            }

            _elapsed = 0.0;
            BeamIntensity = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            double startX = _fromLeft ? -160.0 : width + 160.0;
            double exitX = _fromLeft ? width + 180.0 : -180.0;

            if (_elapsed < 1.35)
            {
                double t = OverlayDrawUtil.SmoothStep(_elapsed / 1.35);
                UfoX = startX + (_targetX - startX) * t;
                BeamIntensity = 0.0;
            }
            else if (_elapsed < 5.35)
            {
                UfoX = _targetX + Math.Sin((_elapsed - 1.35) * 2.4) * 14.0;
                double bt = _elapsed < 1.75 ? (_elapsed - 1.35) / 0.40 : (_elapsed > 4.95 ? (5.35 - _elapsed) / 0.40 : 1.0);
                BeamIntensity = Math.Max(0.0, Math.Min(1.0, bt));

                if (BeamIntensity > 0.35)
                {
                    for (int i = 0; i < _extras.Count; i++)
                    {
                        _extras[i].Y -= _extras[i].Speed * dt;
                        if (_extras[i].Y < UfoY + 18.0) _extras[i].Y = height + 35.0;
                    }
                }
            }
            else
            {
                double t = OverlayDrawUtil.SmoothStep((_elapsed - 5.35) / 1.65);
                UfoX = _targetX + (exitX - _targetX) * (t * t);
                BeamIntensity = 0.0;
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            Point ufo = new Point(UfoX, UfoY);

            // Shimmering translucent green/cyan tractor beam cone!
            if (BeamIntensity > 0.02)
            {
                double beamBottom = Math.Min(height, _targetY + 85.0);
                double halfW = 122.0 * BeamIntensity;
                StreamGeometry cone = new StreamGeometry();
                using (StreamGeometryContext ctx = cone.Open())
                {
                    ctx.BeginFigure(new Point(ufo.X - 24.0, ufo.Y + 14.0), true, true);
                    ctx.LineTo(new Point(ufo.X + 24.0, ufo.Y + 14.0), true, false);
                    ctx.LineTo(new Point(ufo.X + halfW, beamBottom), true, false);
                    ctx.LineTo(new Point(ufo.X - halfW, beamBottom), true, false);
                }
                cone.Freeze();

                LinearGradientBrush beamBrush = new LinearGradientBrush
                {
                    StartPoint = new Point(0.5, 0.0),
                    EndPoint = new Point(0.5, 1.0),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb((byte)(175 * BeamIntensity), _beamColor.R, _beamColor.G, _beamColor.B), 0.0),
                        new GradientStop(Color.FromArgb((byte)(95 * BeamIntensity), _beamColor.R, _beamColor.G, _beamColor.B), 0.68),
                        new GradientStop(Color.FromArgb(0, _beamColor.R, _beamColor.G, _beamColor.B), 1.0)
                    }
                };
                beamBrush.Freeze();
                dc.DrawGeometry(beamBrush, null, cone);

                // Rising concentric sci-fi energy rings inside the beam
                Pen ringPen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(155 * BeamIntensity), 235, 255, 245), 2.2);
                for (int r = 0; r < 5; r++)
                {
                    double frac = 1.0 - ((_elapsed * 0.72 + r * 0.20) % 1.0);
                    double ry = ufo.Y + 26.0 + frac * (beamBottom - ufo.Y - 40.0);
                    double rx = 24.0 + frac * (halfW - 24.0);
                    dc.DrawEllipse(null, ringPen, new Point(ufo.X, ry), rx, 9.0 + frac * 10.0);
                }

                // Tiny floating cartoon cows & paperclips getting beamed up alongside Clippy!
                for (int i = 0; i < _extras.Count; i++)
                {
                    FloatingCow item = _extras[i];
                    if (item.Y < ufo.Y + 28.0 || item.Y > height - 10.0) continue;
                    Point p = new Point(ufo.X + item.OffsetX * ((item.Y - ufo.Y) / Math.Max(100.0, beamBottom - ufo.Y)), item.Y);
                    dc.PushTransform(new RotateTransform(_elapsed * item.Spin, p.X, p.Y));
                    if (item.IsCow) DrawMiniCow(dc, p);
                    else DrawMiniPaperclip(dc, p);
                    dc.Pop();
                }
            }

            // Classic retro flying saucer with glass dome & rotating rainbow rim lights!
            Pen outline = OverlayDrawUtil.CreatePen(Color.FromRgb(22, 26, 36), 2.0);
            // Glass cockpit dome with tiny green alien silhouette inside
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(205, 162, 236, 255)), outline, new Point(ufo.X, ufo.Y - 12.0), 34.0, 22.0);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(92, 218, 86)), null, new Point(ufo.X, ufo.Y - 14.0), 8.5, 10.0);
            dc.DrawEllipse(Brushes.Black, null, new Point(ufo.X - 3.2, ufo.Y - 15.0), 2.3, 3.0);
            dc.DrawEllipse(Brushes.Black, null, new Point(ufo.X + 3.2, ufo.Y - 15.0), 2.3, 3.0);

            // Metallic saucer rim
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(_hullColor), outline, ufo, 74.0, 20.0);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(74, 82, 98)), outline, new Point(ufo.X, ufo.Y + 12.0), 36.0, 9.0);

            // Blinking spinning rim bulbs
            Color[] bulbs = { Colors.Yellow, Colors.Magenta, Colors.Cyan, Colors.Lime };
            int phase = (int)(_elapsed * 9.0);
            for (int b = -3; b <= 3; b++)
            {
                Color c = bulbs[(b + 4 + phase) % bulbs.Length];
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(c), null, new Point(ufo.X + b * 19.0, ufo.Y + 2.0), 4.6, 3.4);
            }
        }

        private static void DrawMiniCow(DrawingContext dc, Point c)
        {
            Pen p = OverlayDrawUtil.CreatePen(Color.FromRgb(24, 24, 30), 1.3);
            dc.DrawRoundedRectangle(Brushes.White, p, new Rect(c.X - 13.0, c.Y - 7.0, 24.0, 14.0), 5.0, 5.0);
            dc.DrawEllipse(Brushes.Black, null, new Point(c.X - 4.0, c.Y - 2.0), 4.2, 3.2);
            dc.DrawEllipse(Brushes.Black, null, new Point(c.X + 5.0, c.Y + 2.5), 3.4, 2.5);
            dc.DrawEllipse(Brushes.White, p, new Point(c.X + 13.0, c.Y - 4.0), 6.5, 5.5);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 178, 196)), null, new Point(c.X + 16.5, c.Y - 2.5), 3.4, 2.6);
        }

        private static void DrawMiniPaperclip(DrawingContext dc, Point c)
        {
            Pen wire = OverlayDrawUtil.CreatePen(Color.FromRgb(220, 228, 240), 2.8);
            dc.DrawRoundedRectangle(null, wire, new Rect(c.X - 6.0, c.Y - 12.0, 12.0, 24.0), 6.0, 6.0);
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class UfoAbductionAnnoyance : IAnnoyanceModule
    {
        private UfoAbductionOverlayEffect? _effect;
        private double _startLeft, _startTop;
        private double _elapsed;
        private double _nextThereminAt;

        public string Id => "UfoAbduction";
        public string MenuTitle => "Mini UFO Alien Abduction";
        public string ToggleTitle => "Mini UFO Alien Abduction";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => false;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank) return false;

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            Point clippyCenter = ctx.Overlay.Canvas.PointFromScreen(ctx.Clippy.PointToScreen(new Point(85.0, 95.0)));

            _startLeft = ctx.WindowLeft;
            _startTop = ctx.WindowTop;
            _elapsed = 0.0;
            _nextThereminAt = 0.25;

            _effect = new UfoAbductionOverlayEffect();
            _effect.Begin(w, h, clippyCenter, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.MoveWindowAtomically(_startLeft, _startTop);
                ctx.SetWindowVisible(true);
                ctx.Clippy.ClearAmbientOverrides();
                ctx.ResetClippyProps();
                ctx.Sounds.PlayEntranceBoing();
                ctx.Clippy.Expression = ClippyExpression.Surprised;
                ctx.ShowFollowUpQuip(
                    "Whoa!! 🛸👽 They beamed me up, asked if I knew how to format a Martian tax return, and immediately dropped me back off! 😅",
                    "Welcome back, Clippy!");
                return false;
            }

            _elapsed += dt;
            if (_elapsed >= _nextThereminAt && _elapsed < 5.2)
            {
                ctx.Sounds.PlayUfoTheremin();
                _nextThereminAt = _elapsed + 2.3;
            }

            if (_elapsed >= 1.75 && _elapsed < 4.55)
            {
                // Levitate Clippy spinning up into the UFO beam!
                double lift = OverlayDrawUtil.SmoothStep((_elapsed - 1.75) / 2.40);
                double targetTop = ctx.Overlay.Top + _effect.UfoY - ctx.WindowHeight + 135.0;
                ctx.MoveWindowAtomically(_startLeft + Math.Sin(_elapsed * 9.0) * 14.0, _startTop + (targetTop - _startTop) * lift);
                ctx.Clippy.AmbientTiltOffsetDeg = (_elapsed - 1.75) * 320.0;
                double shrink = 1.0 - lift * 0.72;
                ctx.Clippy.AmbientHorizontalScale = shrink;
                ctx.Clippy.AmbientVerticalScale = shrink;
                if (lift > 0.96) ctx.SetWindowVisible(false);
            }
            else if (_elapsed >= 4.55 && _elapsed < 5.65)
            {
                ctx.SetWindowVisible(false);
            }
            else if (_elapsed >= 5.65)
            {
                // Plummets back onto his yellow notepad!
                ctx.SetWindowVisible(true);
                double fall = Math.Min(1.0, (_elapsed - 5.65) / 0.85);
                double topY = ctx.Overlay.Top + 40.0;
                ctx.MoveWindowAtomically(_startLeft, topY + (_startTop - topY) * (fall * fall));
                ctx.Clippy.AmbientTiltOffsetDeg = (1.0 - fall) * 360.0;
                ctx.Clippy.AmbientHorizontalScale = 1.0;
                ctx.Clippy.AmbientVerticalScale = 1.0;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("UfoAbduction");
            if (_effect != null)
            {
                ctx.MoveWindowAtomically(_startLeft, _startTop);
                ctx.SetWindowVisible(true);
                ctx.Clippy.ClearAmbientOverrides();
                _effect = null;
            }
        }
    }

    // =========================================================================
    // 2. AQUARIUM FLOOD & SCUBA CLIPPY
    // =========================================================================
    internal sealed class AquariumFloodOverlayEffect : IOverlayEffect
    {
        private sealed class Fish
        {
            public double X, Y, Speed, Size, Phase;
            public Color BodyCol, FinCol;
            public bool FacingRight;
        }

        private sealed class WaterBubble
        {
            public double X, Y, R, Speed, Phase;
        }

        private const double TotalDuration = 8.4;
        private readonly List<Fish> _fish = new List<Fish>(14);
        private readonly List<WaterBubble> _bubbles = new List<WaterBubble>(42);
        private double _crabX;
        private double _crabDir = 1.0;
        private double _elapsed;
        private Color _waterTop, _waterDeep;
        private bool _isActive;

        public string EffectId => "AquariumFlood";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 102;

        public void Begin(double width, double height, Random rng)
        {
            _fish.Clear();
            _bubbles.Clear();

            // 2 randomized aquarium tints (Tropical Reef Turquoise vs Deep Ocean Azure)
            if (rng.Next(2) == 0)
            {
                _waterTop = Color.FromArgb(92, 42, 198, 224);
                _waterDeep = Color.FromArgb(148, 12, 92, 146);
            }
            else
            {
                _waterTop = Color.FromArgb(90, 52, 162, 242);
                _waterDeep = Color.FromArgb(146, 16, 62, 138);
            }

            (Color Body, Color Fin)[] fishPalettes =
            {
                (Color.FromRgb(255, 136, 36), Color.FromRgb(255, 246, 232)), // Clownfish
                (Color.FromRgb(42, 152, 248), Color.FromRgb(255, 218, 42)),  // Royal Tang
                (Color.FromRgb(255, 214, 48), Color.FromRgb(255, 126, 48)),  // Yellow Tang
                (Color.FromRgb(242, 74, 156), Color.FromRgb(126, 224, 255))  // Coral Reef Fish
            };

            int fishCount = 9 + rng.Next(5);
            for (int i = 0; i < fishCount; i++)
            {
                bool right = rng.Next(2) == 0;
                var pal = fishPalettes[rng.Next(fishPalettes.Length)];
                _fish.Add(new Fish
                {
                    X = right ? -60.0 - rng.NextDouble() * 320.0 : width + 60.0 + rng.NextDouble() * 320.0,
                    Y = height * (0.38 + rng.NextDouble() * 0.50),
                    Speed = 115.0 + rng.NextDouble() * 115.0,
                    Size = 18.0 + rng.NextDouble() * 14.0,
                    Phase = rng.NextDouble() * Math.PI * 2.0,
                    BodyCol = pal.Body,
                    FinCol = pal.Fin,
                    FacingRight = right
                });
            }

            for (int i = 0; i < 38; i++)
            {
                _bubbles.Add(new WaterBubble
                {
                    X = rng.NextDouble() * width,
                    Y = height * (0.30 + rng.NextDouble() * 0.70),
                    R = 3.0 + rng.NextDouble() * 7.5,
                    Speed = 80.0 + rng.NextDouble() * 110.0,
                    Phase = rng.NextDouble() * Math.PI * 2.0
                });
            }

            _crabX = width * (0.25 + rng.NextDouble() * 0.50);
            _crabDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _elapsed = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            for (int i = 0; i < _fish.Count; i++)
            {
                Fish f = _fish[i];
                f.X += (f.FacingRight ? 1.0 : -1.0) * f.Speed * dt;
                f.Y += Math.Sin(_elapsed * 3.2 + f.Phase) * 22.0 * dt;
                if (f.FacingRight && f.X > width + 80.0) f.X = -70.0;
                if (!f.FacingRight && f.X < -80.0) f.X = width + 70.0;
            }

            for (int i = 0; i < _bubbles.Count; i++)
            {
                WaterBubble b = _bubbles[i];
                b.Y -= b.Speed * dt;
                b.X += Math.Sin(_elapsed * 4.0 + b.Phase) * 18.0 * dt;
                if (b.Y < height * 0.20) b.Y = height + 10.0;
            }

            _crabX += _crabDir * 72.0 * dt;
            if (_crabX < 80.0) _crabDir = 1.0;
            if (_crabX > width - 80.0) _crabDir = -1.0;

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double fillLevel = _elapsed < 1.85
                ? OverlayDrawUtil.SmoothStep(_elapsed / 1.85) * 0.78
                : _elapsed < TotalDuration - 1.70
                    ? 0.78
                    : (1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 1.70)) / 1.70)) * 0.78;
            if (fillLevel <= 0.01) return;

            double surfaceY = height * (1.0 - fillLevel);

            // Rippling translucent water volume with animated sine wave top surface
            StreamGeometry waterGeo = new StreamGeometry();
            using (StreamGeometryContext ctx = waterGeo.Open())
            {
                ctx.BeginFigure(new Point(0, surfaceY), true, true);
                const int steps = 28;
                for (int s = 1; s <= steps; s++)
                {
                    double x = (width * s) / steps;
                    double wave = Math.Sin(_elapsed * 3.6 + s * 0.65) * 9.0 + Math.Cos(_elapsed * 2.1 + s * 0.4) * 4.5;
                    ctx.LineTo(new Point(x, surfaceY + wave), true, true);
                }
                ctx.LineTo(new Point(width, height), true, false);
                ctx.LineTo(new Point(0, height), true, false);
            }
            waterGeo.Freeze();

            LinearGradientBrush waterBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0.5, 0.0),
                EndPoint = new Point(0.5, 1.0),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(_waterTop, 0.0),
                    new GradientStop(_waterDeep, 1.0)
                }
            };
            waterBrush.Freeze();

            dc.DrawGeometry(waterBrush, OverlayDrawUtil.CreatePen(Color.FromArgb(185, 204, 246, 255), 3.0), waterGeo);

            // Clip underwater life cleanly beneath the water line!
            dc.PushClip(waterGeo);

            // Swaying green kelp/seaweed along bottom taskbar edge
            Pen kelpPen = OverlayDrawUtil.CreatePen(Color.FromArgb(175, 34, 168, 86), 7.0);
            for (int k = 0; k < 12; k++)
            {
                double kx = width * (0.04 + k * 0.084);
                double kh = 75.0 + (k % 3) * 35.0;
                double sway = Math.Sin(_elapsed * 2.4 + k * 1.1) * 18.0;
                StreamGeometry kelp = new StreamGeometry();
                using (StreamGeometryContext ctx = kelp.Open())
                {
                    ctx.BeginFigure(new Point(kx, height), false, false);
                    ctx.QuadraticBezierTo(new Point(kx + sway, height - kh * 0.55), new Point(kx - sway * 0.6, height - kh), true, true);
                }
                kelp.Freeze();
                dc.DrawGeometry(null, kelpPen, kelp);
            }

            // Swimming colorful tropical fish
            for (int i = 0; i < _fish.Count; i++)
            {
                Fish f = _fish[i];
                double dir = f.FacingRight ? 1.0 : -1.0;
                Point c = new Point(f.X, f.Y);
                Pen outPen = OverlayDrawUtil.CreatePen(Color.FromArgb(200, 18, 24, 34), 1.4);

                // Wagging tail fin
                double wag = Math.Sin(_elapsed * 12.0 + f.Phase) * 4.0;
                StreamGeometry tail = new StreamGeometry();
                using (StreamGeometryContext ctx = tail.Open())
                {
                    ctx.BeginFigure(new Point(c.X - dir * f.Size * 0.75, c.Y), true, true);
                    ctx.LineTo(new Point(c.X - dir * f.Size * 1.45, c.Y - f.Size * 0.55 + wag), true, false);
                    ctx.LineTo(new Point(c.X - dir * f.Size * 1.45, c.Y + f.Size * 0.55 + wag), true, false);
                }
                tail.Freeze();
                dc.DrawGeometry(OverlayDrawUtil.CreateBrush(f.FinCol), outPen, tail);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(f.BodyCol), outPen, c, f.Size, f.Size * 0.62);
                dc.DrawEllipse(Brushes.White, outPen, new Point(c.X + dir * f.Size * 0.45, c.Y - f.Size * 0.14), f.Size * 0.20, f.Size * 0.20);
                dc.DrawEllipse(Brushes.Black, null, new Point(c.X + dir * f.Size * 0.50, c.Y - f.Size * 0.14), f.Size * 0.10, f.Size * 0.10);
            }

            // Scuttling grumpy red crab along the bottom!
            Point crab = new Point(_crabX, height - 24.0 + Math.Abs(Math.Sin(_elapsed * 12.0)) * -4.0);
            Brush crabRed = OverlayDrawUtil.CreateBrush(Color.FromRgb(234, 56, 48));
            Pen crabPen = OverlayDrawUtil.CreatePen(Color.FromRgb(124, 22, 18), 1.6);
            dc.DrawEllipse(crabRed, crabPen, crab, 18.0, 12.0);
            dc.DrawEllipse(crabRed, crabPen, new Point(crab.X - 22.0, crab.Y - 12.0), 7.5, 6.0);
            dc.DrawEllipse(crabRed, crabPen, new Point(crab.X + 22.0, crab.Y - 12.0), 7.5, 6.0);
            dc.DrawEllipse(Brushes.White, crabPen, new Point(crab.X - 6.0, crab.Y - 11.0), 3.5, 4.0);
            dc.DrawEllipse(Brushes.White, crabPen, new Point(crab.X + 6.0, crab.Y - 11.0), 3.5, 4.0);
            dc.DrawEllipse(Brushes.Black, null, new Point(crab.X - 6.0, crab.Y - 11.0), 1.6, 1.8);
            dc.DrawEllipse(Brushes.Black, null, new Point(crab.X + 6.0, crab.Y - 11.0), 1.6, 1.8);

            // Rising translucent oxygen bubbles
            Pen bubPen = OverlayDrawUtil.CreatePen(Color.FromArgb(195, 225, 250, 255), 1.2);
            Brush bubFill = OverlayDrawUtil.CreateBrush(Color.FromArgb(55, 225, 250, 255));
            for (int i = 0; i < _bubbles.Count; i++)
            {
                WaterBubble b = _bubbles[i];
                dc.DrawEllipse(bubFill, bubPen, new Point(b.X, b.Y), b.R, b.R);
                dc.DrawEllipse(Brushes.White, null, new Point(b.X - b.R * 0.3, b.Y - b.R * 0.3), b.R * 0.25, b.R * 0.25);
            }

            // Giant black bathtub drain plug popping up when draining!
            if (_elapsed > TotalDuration - 2.1)
            {
                double pull = OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 2.1)) / 0.45);
                Point plug = new Point(width * 0.5, height - 18.0 - pull * 48.0);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(40, 44, 52)), OverlayDrawUtil.CreatePen(Colors.White, 1.5), plug, 24.0, 10.0);
                dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromRgb(210, 218, 232), 2.5), new Point(plug.X, plug.Y - 8.0), new Point(plug.X, plug.Y - 58.0));
            }

            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class AquariumFloodAnnoyance : IAnnoyanceModule
    {
        private AquariumFloodOverlayEffect? _effect;
        private double _elapsed;
        private double _nextBubbleSoundAt;

        public string Id => "AquariumFlood";
        public string MenuTitle => "Aquarium Flood & Scuba Clippy";
        public string ToggleTitle => "Aquarium Flood & Scuba Clippy";
        public AnnoyanceCategory Category => AnnoyanceCategory.ScreenGlass;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank) return false;

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor(overlayAboveClippy: true);

            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            _effect = new AquariumFloodOverlayEffect();
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _elapsed = 0.0;
            _nextBubbleSoundAt = 0.35;
            ctx.Clippy.CustomPropDrawer = DrawScubaGear;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.Clippy.ClearAmbientOverrides();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Blub blub!! 🐠🤿 Don't worry — your pixels are 100% waterproof! I pulled the drain plug just in time! 😄",
                    "Dry off, Clippy!");
                return false;
            }

            _elapsed += dt;
            // Gentle floating underwater bob
            ctx.Clippy.AmbientOffsetY = Math.Sin(_elapsed * 2.4) * 9.0;
            ctx.Clippy.AmbientTiltOffsetDeg = Math.Sin(_elapsed * 1.8) * 8.0;

            if (_elapsed >= _nextBubbleSoundAt && _elapsed < 6.8)
            {
                ctx.Sounds.PlayUnderwaterBubbles();
                _nextBubbleSoundAt = _elapsed + 1.95;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("AquariumFlood");
            ctx.Clippy.ClearAmbientOverrides();
            _effect = null;
        }

        private static void DrawScubaGear(DrawingContext dc, Point handPt)
        {
            // Bright yellow scuba snorkel + translucent aqua diving goggles right over Clippy's eyes!
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(22, 26, 34), 1.6);
            Brush yellow = OverlayDrawUtil.CreateBrush(Color.FromRgb(252, 214, 38));
            Brush glass = OverlayDrawUtil.CreateBrush(Color.FromArgb(115, 168, 240, 255));

            // Snorkel tube rising up on Clippy's right side
            StreamGeometry tube = new StreamGeometry();
            using (StreamGeometryContext ctx = tube.Open())
            {
                ctx.BeginFigure(new Point(94.0, 106.0), false, false);
                ctx.QuadraticBezierTo(new Point(126.0, 108.0), new Point(126.0, 46.0), true, true);
                ctx.LineTo(new Point(132.0, 38.0), true, true);
            }
            tube.Freeze();
            dc.DrawGeometry(null, OverlayDrawUtil.CreatePen(Color.FromRgb(22, 26, 34), 8.2), tube);
            dc.DrawGeometry(null, OverlayDrawUtil.CreatePen(Color.FromRgb(252, 214, 38), 5.2), tube);

            // Diving mask frame over both eyes
            dc.PushTransform(new RotateTransform(11.0, 87.0, 77.5));
            dc.DrawRoundedRectangle(yellow, outline, new Rect(51.0, 62.0, 72.0, 31.0), 10.0, 10.0);
            dc.DrawRoundedRectangle(glass, outline, new Rect(56.0, 66.0, 62.0, 23.0), 7.0, 7.0);
            dc.Pop();
        }
    }

    // =========================================================================
    // 3. 1998 FLASHING POP-UP AD AVALANCHE
    // =========================================================================
    internal sealed class RetroPopupAdsOverlayEffect : IOverlayEffect
    {
        private sealed class FakeBannerAd
        {
            public Rect Bounds;
            public string Title = string.Empty;
            public string Headline = string.Empty;
            public string Subline = string.Empty;
            public Color BgA, BgB;
            public double SpawnAt;
            public bool SoundPlayed;
        }

        private static readonly (string Title, string Headline, string Subline)[] AdTemplates =
        {
            ("CONGRATULATIONS!!", "YOU ARE THE 1,000,000th PAPERCLIP!", "CLICK HERE TO CLAIM 0 FREE FLOPPY DISKS!!"),
            ("HOT OFFERS '98", "HOT SINGLE STAPLERS IN YOUR AREA!", "ONLY 0.2 DESKS AWAY — ACT NOW!!"),
            ("FREE UPGRADE!", "DOWNLOAD MORE WINDOWS 95 TODAY!", "100% GENUINE VIRTUAL PIXELS — NO CATCH!"),
            ("WINNER ALERT!!", "PUNCH THE CLIPPY TO WIN $0.00!!", "LIMITED TIME OFFER EXPIRES IN 1999!"),
            ("MEGA DEALZ.COM", "TURN YOUR 56K MODEM INTO 57K!!", "SCIENTISTS HATE THIS ONE WEIRD WIRE!"),
            ("OFFICE PRO 97", "IS YOUR FONT TOO BORING?!", "TRY COMIC SANS DELUXE EDITION NOW!!"),
            ("URGENT PRIZE!", "YOU WON A BRAND NEW BEIGE CRT!!", "ONLY 48 POUNDS — SHIPPING NOT INCLUDED!")
        };

        private const double TotalDuration = 7.4;
        private readonly List<FakeBannerAd> _ads = new List<FakeBannerAd>(8);
        private readonly Action _onAdPop;
        private double _elapsed;
        private bool _blockerSlammed;
        private bool _isActive;

        public RetroPopupAdsOverlayEffect(Action onAdPop) => _onAdPop = onAdPop;

        public string EffectId => "RetroPopupAds";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 89;

        public void Begin(double width, double height, Random rng)
        {
            _ads.Clear();
            Color[][] pairs =
            {
                new[] { Color.FromRgb(255, 232, 36), Color.FromRgb(255, 62, 132) },
                new[] { Color.FromRgb(56, 242, 118), Color.FromRgb(38, 134, 255) },
                new[] { Color.FromRgb(255, 134, 36), Color.FromRgb(186, 56, 255) },
                new[] { Color.FromRgb(42, 236, 248), Color.FromRgb(255, 224, 42) }
            };

            // Shuffle templates and place 6-7 scattered retro 98 pop-up ad windows!
            List<int> idxs = new List<int> { 0, 1, 2, 3, 4, 5, 6 };
            for (int i = idxs.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (idxs[i], idxs[j]) = (idxs[j], idxs[i]); }

            int count = 6 + rng.Next(2);
            for (int i = 0; i < count; i++)
            {
                var tpl = AdTemplates[idxs[i % idxs.Count]];
                var pair = pairs[rng.Next(pairs.Length)];
                double bw = 315.0 + rng.NextDouble() * 55.0;
                double bh = 104.0 + rng.NextDouble() * 18.0;
                double x = 45.0 + rng.NextDouble() * Math.Max(120.0, width - bw - 90.0);
                double y = 45.0 + rng.NextDouble() * Math.Max(120.0, height - bh - 120.0);

                _ads.Add(new FakeBannerAd
                {
                    Bounds = new Rect(x, y, bw, bh),
                    Title = tpl.Title,
                    Headline = tpl.Headline,
                    Subline = tpl.Subline,
                    BgA = pair[0],
                    BgB = pair[1],
                    SpawnAt = i * 0.42
                });
            }

            _elapsed = 0.0;
            _blockerSlammed = false;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            for (int i = 0; i < _ads.Count; i++)
            {
                if (!_ads[i].SoundPlayed && _elapsed >= _ads[i].SpawnAt)
                {
                    _ads[i].SoundPlayed = true;
                    _onAdPop();
                }
            }

            if (!_blockerSlammed && _elapsed >= TotalDuration - 1.55)
            {
                _blockerSlammed = true;
                _onAdPop();
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            bool flash = ((int)(_elapsed * 6.5) % 2) == 0;
            Typeface boldTf = new Typeface(new FontFamily("Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            double banishAlpha = _blockerSlammed ? Math.Max(0.0, 1.0 - (_elapsed - (TotalDuration - 1.55)) / 0.55) : 1.0;

            if (banishAlpha > 0.02)
            {
                dc.PushOpacity(banishAlpha);
                for (int i = 0; i < _ads.Count; i++)
                {
                    FakeBannerAd ad = _ads[i];
                    if (_elapsed < ad.SpawnAt) continue;

                    double popScale = Math.Min(1.0, (_elapsed - ad.SpawnAt) / 0.14);
                    Point center = new Point(ad.Bounds.X + ad.Bounds.Width * 0.5, ad.Bounds.Y + ad.Bounds.Height * 0.5);
                    dc.PushTransform(new ScaleTransform(0.6 + 0.4 * popScale, 0.6 + 0.4 * popScale, center.X, center.Y));

                    // Classic Windows 98 beveled frame
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(192, 192, 192)), OverlayDrawUtil.CreatePen(Colors.Black, 2.0), ad.Bounds);
                    // Classic navy title bar
                    Rect titleBar = new Rect(ad.Bounds.X + 2.0, ad.Bounds.Y + 2.0, ad.Bounds.Width - 4.0, 21.0);
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(0, 0, 128)), null, titleBar);
                    FormattedText titleFt = new FormattedText(ad.Title, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, boldTf, 11.0, Brushes.White, 1.0);
                    dc.DrawText(titleFt, new Point(titleBar.X + 6.0, titleBar.Y + 3.5));

                    // Fake 'X' button
                    Rect xBox = new Rect(titleBar.Right - 18.0, titleBar.Y + 3.0, 15.0, 15.0);
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(192, 192, 192)), OverlayDrawUtil.CreatePen(Colors.Black, 1.0), xBox);
                    FormattedText xFt = new FormattedText("X", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, boldTf, 10.0, Brushes.Black, 1.0);
                    dc.DrawText(xFt, new Point(xBox.X + 4.0, xBox.Y + 1.0));

                    // Flashing neon 1998 banner interior!
                    Rect body = new Rect(ad.Bounds.X + 4.0, ad.Bounds.Y + 25.0, ad.Bounds.Width - 8.0, ad.Bounds.Height - 29.0);
                    Color bg = (flash ^ (i % 2 == 0)) ? ad.BgA : ad.BgB;
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(bg), OverlayDrawUtil.CreatePen(Colors.Red, 2.0), body);

                    FormattedText hFt = new FormattedText(ad.Headline, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, boldTf, 12.5, Brushes.Black, 1.0);
                    FormattedText sFt = new FormattedText(ad.Subline, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, boldTf, 10.0, OverlayDrawUtil.CreateBrush(Color.FromRgb(20, 20, 90)), 1.0);
                    dc.DrawText(hFt, new Point(body.X + (body.Width - hFt.Width) * 0.5, body.Y + 14.0));
                    dc.DrawText(sFt, new Point(body.X + (body.Width - sFt.Width) * 0.5, body.Y + 42.0));
                    dc.Pop();
                }
                dc.Pop();
            }

            // Heroic "POP-UP BLOCKER '98 ACTIVATED!" banner stamp!
            if (_blockerSlammed)
            {
                double bt = (_elapsed - (TotalDuration - 1.55)) / 1.55;
                double op = bt > 0.72 ? Math.Max(0.0, 1.0 - (bt - 0.72) / 0.28) : 1.0;
                dc.PushOpacity(op);
                Rect badge = new Rect(width * 0.5 - 210.0, height * 0.44, 420.0, 68.0);
                dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(24, 152, 68)), OverlayDrawUtil.CreatePen(Colors.White, 3.2), badge, 10.0, 10.0);
                FormattedText bFt = new FormattedText("POP-UP BLOCKER '98 ACTIVATED!", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, boldTf, 20.0, Brushes.White, 1.0);
                dc.DrawText(bFt, new Point(badge.X + (badge.Width - bFt.Width) * 0.5, badge.Y + 20.0));
                dc.Pop();
            }
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class RetroPopupAdsAnnoyance : IAnnoyanceModule
    {
        private RetroPopupAdsOverlayEffect? _effect;

        public string Id => "RetroPopupAds";
        public string MenuTitle => "1998 Flashing Pop-Up Ad Flood";
        public string ToggleTitle => "1998 Flashing Pop-Up Ad Flood";
        public AnnoyanceCategory Category => AnnoyanceCategory.Retro90s;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank) return false;
            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new RetroPopupAdsOverlayEffect(() => ctx.Sounds.PlayBubblePop());
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "PHEW!! 🛡️😂 Good thing I installed Pop-Up Blocker '98! Those 100% fake retro ads almost gave me nostalgia overload!",
                    "Thanks, Clippy!");
                return false;
            }
            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("RetroPopupAds");
            _effect = null;
        }
    }

    // =========================================================================
    // 4. DESKTOP GRAVITY COLLAPSE (Classic 90s Shortcut Icons Tumbling Down!)
    // =========================================================================
    internal sealed class DesktopGravityOverlayEffect : IOverlayEffect
    {
        private sealed class FallingIcon
        {
            public string Label = string.Empty;
            public int Kind; // 0=MyComputer, 1=RecycleBin, 2=YellowFolder, 3=WordDoc, 4=Minesweeper, 5=ExcelSheet
            public double HomeX, HomeY, X, Y, Vx, Vy, RotDeg, Spin;
            public double Delay;
        }

        private static readonly (string Label, int Kind)[] IconCatalog =
        {
            ("My Computer", 0), ("Recycle Bin", 1), ("New Folder (47)", 2), ("DO_NOT_OPEN.DOC", 3),
            ("Minesweeper", 4), ("Budget_FINAL_v9", 5), ("Clippy.exe", 3), ("Taxes_1998.xls", 5),
            ("Stuff", 2), ("Stuff (2)", 2), ("Notes.txt", 3), ("README_PLS.DOC", 3),
            ("Secret_Memes", 2), ("Encarta '98", 0), ("Solitaire", 4), ("Old Backup", 2)
        };

        private const double TotalDuration = 7.6;
        private readonly List<FallingIcon> _icons = new List<FallingIcon>(18);
        private readonly Action _onBounce;
        private double _elapsed;
        private double _bounceSoundCooldown;
        private bool _isActive;

        public DesktopGravityOverlayEffect(Action onBounce) => _onBounce = onBounce;

        public string EffectId => "DesktopGravity";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 83;

        public void Begin(double width, double height, Random rng)
        {
            _icons.Clear();
            int count = 13 + rng.Next(4);
            for (int i = 0; i < count; i++)
            {
                var item = IconCatalog[i % IconCatalog.Length];
                int col = i / 6;
                int row = i % 6;
                double hx = 44.0 + col * 98.0 + (rng.NextDouble() - 0.5) * 14.0;
                double hy = 46.0 + row * 94.0 + (rng.NextDouble() - 0.5) * 10.0;
                _icons.Add(new FallingIcon
                {
                    Label = item.Label,
                    Kind = item.Kind,
                    HomeX = hx,
                    HomeY = hy,
                    X = hx,
                    Y = hy,
                    Vx = (rng.NextDouble() - 0.3) * 140.0,
                    Vy = -40.0 - rng.NextDouble() * 80.0,
                    RotDeg = 0.0,
                    Spin = (rng.Next(2) == 0 ? 1.0 : -1.0) * (110.0 + rng.NextDouble() * 190.0),
                    Delay = 0.25 + rng.NextDouble() * 0.65
                });
            }
            _elapsed = 0.0;
            _bounceSoundCooldown = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;
            if (_bounceSoundCooldown > 0.0) _bounceSoundCooldown -= dt;

            bool undoGravity = _elapsed > TotalDuration - 1.55;
            double floorY = height - 66.0;

            for (int i = 0; i < _icons.Count; i++)
            {
                FallingIcon ic = _icons[i];
                if (_elapsed < ic.Delay) continue;

                if (!undoGravity)
                {
                    ic.Vy += 1280.0 * dt;
                    ic.X += ic.Vx * dt;
                    ic.Y += ic.Vy * dt;
                    ic.RotDeg += ic.Spin * dt;

                    if (ic.Y >= floorY)
                    {
                        ic.Y = floorY;
                        if (Math.Abs(ic.Vy) > 120.0 && _bounceSoundCooldown <= 0.0)
                        {
                            _onBounce();
                            _bounceSoundCooldown = 0.08;
                        }
                        ic.Vy = -Math.Abs(ic.Vy) * 0.48;
                        ic.Vx *= 0.78;
                        ic.Spin *= 0.62;
                    }
                    if (ic.X < 36.0) { ic.X = 36.0; ic.Vx = Math.Abs(ic.Vx) * 0.6; }
                    if (ic.X > width - 64.0) { ic.X = width - 64.0; ic.Vx = -Math.Abs(ic.Vx) * 0.6; }
                }
                else
                {
                    // Float smoothly back up into neat desktop rows!
                    double pull = Math.Min(1.0, dt * 5.2);
                    ic.X += (ic.HomeX - ic.X) * pull;
                    ic.Y += (ic.HomeY - ic.Y) * pull;
                    ic.RotDeg *= (1.0 - pull);
                }
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double env = _elapsed < 0.25 ? _elapsed / 0.25 : (_elapsed > TotalDuration - 0.55 ? Math.Max(0.0, (TotalDuration - _elapsed) / 0.55) : 1.0);
            dc.PushOpacity(env);

            Typeface tf = new Typeface(new FontFamily("Tahoma"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            Pen outPen = OverlayDrawUtil.CreatePen(Color.FromRgb(26, 28, 36), 1.4);

            for (int i = 0; i < _icons.Count; i++)
            {
                FallingIcon ic = _icons[i];
                dc.PushTransform(new RotateTransform(ic.RotDeg, ic.X, ic.Y));

                if (ic.Kind == 2)
                {
                    // Classic golden Windows 95 yellow folder
                    dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(246, 206, 82)), outPen, new Rect(ic.X - 18.0, ic.Y - 18.0, 15.0, 6.0), 1.5, 1.5);
                    dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 224, 108)), outPen, new Rect(ic.X - 18.0, ic.Y - 14.0, 36.0, 26.0), 2.0, 2.0);
                }
                else if (ic.Kind == 0)
                {
                    // Beige CRT My Computer
                    dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(222, 218, 204)), outPen, new Rect(ic.X - 16.0, ic.Y - 18.0, 32.0, 24.0), 2.5, 2.5);
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(32, 134, 178)), outPen, new Rect(ic.X - 12.0, ic.Y - 14.0, 24.0, 16.0));
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(192, 188, 176)), outPen, new Rect(ic.X - 12.0, ic.Y + 6.0, 24.0, 6.0));
                }
                else if (ic.Kind == 1)
                {
                    // Recycle Bin
                    dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(208, 218, 228)), outPen, new Rect(ic.X - 13.0, ic.Y - 16.0, 26.0, 28.0), 3.0, 3.0);
                    dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(42, 168, 86)), null, new Point(ic.X, ic.Y - 2.0), 6.5, 6.5);
                }
                else if (ic.Kind == 4)
                {
                    // Minesweeper naval mine
                    dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(36, 40, 48)), outPen, new Point(ic.X, ic.Y - 3.0), 12.0, 12.0);
                    dc.DrawEllipse(Brushes.White, null, new Point(ic.X - 4.0, ic.Y - 7.0), 3.0, 3.0);
                }
                else
                {
                    // Word / Excel document page
                    dc.DrawRectangle(Brushes.White, outPen, new Rect(ic.X - 14.0, ic.Y - 18.0, 28.0, 32.0));
                    Brush badgeCol = ic.Kind == 5 ? OverlayDrawUtil.CreateBrush(Color.FromRgb(32, 148, 68)) : OverlayDrawUtil.CreateBrush(Color.FromRgb(32, 92, 206));
                    dc.DrawRectangle(badgeCol, null, new Rect(ic.X - 10.0, ic.Y - 12.0, 20.0, 9.0));
                }

                // Classic icon caption pill
                FormattedText lbl = new FormattedText(ic.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 10.0, Brushes.White, 1.0);
                Rect bgR = new Rect(ic.X - lbl.Width * 0.5 - 3.0, ic.Y + 15.0, lbl.Width + 6.0, lbl.Height + 2.0);
                dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(175, 16, 46, 118)), null, bgR);
                dc.DrawText(lbl, new Point(ic.X - lbl.Width * 0.5, ic.Y + 16.0));
                dc.Pop();
            }

            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class DesktopGravityAnnoyance : IAnnoyanceModule
    {
        private DesktopGravityOverlayEffect? _effect;
        private double _elapsed;

        public string Id => "DesktopGravity";
        public string MenuTitle => "Desktop Gravity Collapse";
        public string ToggleTitle => "Desktop Gravity Collapse";
        public AnnoyanceCategory Category => AnnoyanceCategory.ScreenGlass;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank) return false;
            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new DesktopGravityOverlayEffect(() => ctx.Sounds.PlaySolitaireBounce());
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _elapsed = 0.0;
            ctx.Sounds.PlayLaserClick();
            ctx.Clippy.CustomPropDrawer = DrawGravitySwitch;
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Oops!! 🍎😅 Accidentally flipped the desktop gravity switch! Good thing I hit Undo — your real icons weren't touched!",
                    "Leave physics alone!");
                return false;
            }
            _elapsed += dt;
            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("DesktopGravity");
            _effect = null;
        }

        private void DrawGravitySwitch(DrawingContext dc, Point handPt)
        {
            bool gravityOn = _elapsed < 6.0;
            Pen outPen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(24, 26, 34), 1.5);
            dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(78, 84, 96)), outPen, new Rect(handPt.X - 6.0, handPt.Y - 14.0, 24.0, 28.0), 4.0, 4.0);
            Point pivot = new Point(handPt.X + 6.0, handPt.Y);
            Point knob = new Point(pivot.X + (gravityOn ? 8.0 : -8.0), pivot.Y + (gravityOn ? 10.0 : -10.0));
            dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromRgb(210, 218, 228), 3.4), pivot, knob);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(gravityOn ? Color.FromRgb(236, 42, 46) : Color.FromRgb(42, 198, 92)), outPen, knob, 5.5, 5.5);
        }
    }
}

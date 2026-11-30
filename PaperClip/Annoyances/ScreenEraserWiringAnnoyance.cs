using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class ScreenEraserOverlayEffect : IOverlayEffect
    {
        private sealed class RubShaving
        {
            public Point Pos;
            public Vector Vel;
            public double Age;
            public double Lifetime;
            public double Size;
        }

        private sealed class WireSmoke
        {
            public Point Pos;
            public Vector Vel;
            public double Radius;
            public double Age;
            public double Lifetime;
            public double SwayPhase;
        }

        private readonly List<RubShaving> _shavings = new List<RubShaving>(48);
        private readonly List<WireSmoke> _smoke = new List<WireSmoke>(40);
        private readonly Random _rng = new Random();

        private readonly SolidColorBrush _pinkShavingBrush;
        private readonly RadialGradientBrush _smokeBrush;
        private readonly Pen _sparkGlowPen;
        private readonly Pen _sparkCorePen;
        private readonly SolidColorBrush _cavityBrush;
        private readonly Pen _bezelPen;
        private readonly SolidColorBrush _pcbBrush;
        private readonly Pen _pcbTracePen;
        private readonly SolidColorBrush _chipBrush;
        private readonly SolidColorBrush _goldPadBrush;

        private Point _holeCenter;
        private double _rubProgress; // 0 -> 1
        private double _elapsed;
        private double _smokeTimer;
        private double _squeegeeWipeFraction;
        private bool _isActive;
        private StreamGeometry? _holeClip;
        private StreamGeometry? _outerScuffGeom;

        public ScreenEraserOverlayEffect()
        {
            _pinkShavingBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(242, 138, 162));
            _smokeBrush = new RadialGradientBrush(
                Color.FromArgb(115, 118, 122, 132),
                Color.FromArgb(0, 72, 74, 82));
            _smokeBrush.Freeze();

            _sparkGlowPen = OverlayDrawUtil.CreatePen(Color.FromArgb(165, 58, 196, 255), 5.2);
            _sparkCorePen = OverlayDrawUtil.CreatePen(Color.FromArgb(250, 232, 250, 255), 1.8);
            _cavityBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(20, 22, 28));
            _bezelPen = OverlayDrawUtil.CreatePen(Color.FromRgb(96, 102, 116), 3.0);
            _pcbBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(22, 92, 48));
            _pcbTracePen = OverlayDrawUtil.CreatePen(Color.FromArgb(175, 86, 198, 116), 1.6);
            _chipBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(28, 30, 36));
            _goldPadBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(226, 186, 62));
        }

        public string EffectId => "ScreenEraserWiring";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => _isActive;
        public bool WantsCursorTracking => false;
        public int ZOrder => 26;

        private Color _liveWireColor = Color.FromRgb(32, 134, 246);

        public void BeginHole(Point center)
        {
            Clear();
            _holeCenter = center;
            double rx = 86.0 + _rng.NextDouble() * 28.0;
            double ry = 58.0 + _rng.NextDouble() * 22.0;
            Color[] liveChoices =
            {
                Color.FromRgb(32, 134, 246),
                Color.FromRgb(236, 46, 42),
                Color.FromRgb(246, 198, 28),
                Color.FromRgb(42, 206, 98)
            };
            _liveWireColor = liveChoices[_rng.Next(liveChoices.Length)];
            _holeClip = BuildJaggedHole(center, rx, ry, 20, 0.24);
            _outerScuffGeom = BuildJaggedHole(center, rx + 22.0, ry + 18.0, 20, 0.22);
            _rubProgress = 0.0;
            _elapsed = 0.0;
            _isActive = true;
        }

        public void SetRubProgress(double progress, bool spawnShavings)
        {
            _rubProgress = Math.Max(_rubProgress, Math.Min(1.0, progress));
            if (spawnShavings && _shavings.Count < 42)
            {
                for (int i = 0; i < 2; i++)
                {
                    _shavings.Add(new RubShaving
                    {
                        Pos = new Point(
                            _holeCenter.X + (_rng.NextDouble() - 0.5) * 95.0 * _rubProgress,
                            _holeCenter.Y + (_rng.NextDouble() - 0.5) * 58.0 * _rubProgress),
                        Vel = new Vector((_rng.NextDouble() - 0.5) * 55.0, 40.0 + _rng.NextDouble() * 95.0),
                        Age = 0.0,
                        Lifetime = 0.9 + _rng.NextDouble() * 0.9,
                        Size = 2.0 + _rng.NextDouble() * 2.8
                    });
                }
            }
        }

        public void SetSqueegeeWipeFraction(double fraction) => _squeegeeWipeFraction = fraction;

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            // Once scrubbed through to the live wiring (> 0.52), curl gray electrical smoke upward!
            if (_rubProgress > 0.52)
            {
                _smokeTimer -= dt;
                if (_smokeTimer <= 0.0 && _smoke.Count < 32)
                {
                    _smokeTimer = 0.11;
                    _smoke.Add(new WireSmoke
                    {
                        Pos = new Point(_holeCenter.X + (_rng.NextDouble() - 0.5) * 32.0, _holeCenter.Y - 6.0),
                        Vel = new Vector((_rng.NextDouble() - 0.5) * 18.0, -(38.0 + _rng.NextDouble() * 44.0)),
                        Radius = 9.0 + _rng.NextDouble() * 12.0,
                        Age = 0.0,
                        Lifetime = 1.5 + _rng.NextDouble() * 1.2,
                        SwayPhase = _rng.NextDouble() * Math.PI * 2.0
                    });
                }
            }

            for (int i = _shavings.Count - 1; i >= 0; i--)
            {
                RubShaving s = _shavings[i];
                s.Age += dt;
                if (s.Age >= s.Lifetime)
                {
                    _shavings.RemoveAt(i);
                    continue;
                }
                s.Vel = new Vector(s.Vel.X * 0.96, s.Vel.Y + 340.0 * dt);
                s.Pos = new Point(s.Pos.X + s.Vel.X * dt, s.Pos.Y + s.Vel.Y * dt);
            }

            for (int i = _smoke.Count - 1; i >= 0; i--)
            {
                WireSmoke w = _smoke[i];
                w.Age += dt;
                if (w.Age >= w.Lifetime)
                {
                    _smoke.RemoveAt(i);
                    continue;
                }
                w.Pos = new Point(w.Pos.X + (w.Vel.X + Math.Sin(w.Age * 3.5 + w.SwayPhase) * 16.0) * dt, w.Pos.Y + w.Vel.Y * dt);
                w.Radius += dt * 15.0;
            }

            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive || _holeClip == null || _outerScuffGeom == null || _rubProgress <= 0.02)
            {
                return;
            }

            bool clippedWipe = _squeegeeWipeFraction > 0.001;
            double wipeLineY = height * _squeegeeWipeFraction;

            if (clippedWipe)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, wipeLineY, width, Math.Max(0.0, height - wipeLineY))));
            }

            double scale = 0.28 + 0.72 * OverlayDrawUtil.SmoothStep(_rubProgress);

            dc.PushTransform(new ScaleTransform(scale, scale, _holeCenter.X, _holeCenter.Y));

            // 1. Scuffed pale-gray rubbed LCD rim around the torn hole
            SolidColorBrush scuffBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(175, 205, 208, 214));
            dc.DrawGeometry(scuffBrush, null, _outerScuffGeom);

            // 2. Torn hole exposing dark inner monitor chassis, green PCB, chips & colorful wiring!
            if (_rubProgress > 0.25)
            {
                double depthAlpha = Math.Min(1.0, (_rubProgress - 0.25) / 0.35);
                dc.PushOpacity(depthAlpha);
                dc.DrawGeometry(_cavityBrush, _bezelPen, _holeClip);

                dc.PushClip(_holeClip);

                // Inner green motherboard / LCD driver PCB
                double x = _holeCenter.X;
                double y = _holeCenter.Y;
                dc.DrawRoundedRectangle(_pcbBrush, OverlayDrawUtil.CreatePen(Color.FromRgb(12, 54, 28), 2.0), new Rect(x - 78, y - 48, 156, 96), 4, 4);

                // PCB copper traces & IC microchips
                dc.DrawLine(_pcbTracePen, new Point(x - 70, y - 24), new Point(x + 68, y - 24));
                dc.DrawLine(_pcbTracePen, new Point(x - 70, y + 18), new Point(x + 70, y + 18));
                dc.DrawLine(_pcbTracePen, new Point(x - 32, y - 44), new Point(x - 32, y + 44));
                dc.DrawLine(_pcbTracePen, new Point(x + 36, y - 44), new Point(x + 36, y + 44));

                dc.DrawRectangle(_chipBrush, OverlayDrawUtil.CreatePen(Color.FromRgb(168, 174, 184), 1.0), new Rect(x - 54, y - 34, 34, 24));
                dc.DrawRectangle(_chipBrush, OverlayDrawUtil.CreatePen(Color.FromRgb(168, 174, 184), 1.0), new Rect(x + 22, y + 8, 36, 22));
                for (int p = 0; p < 5; p++)
                {
                    dc.DrawEllipse(_goldPadBrush, null, new Point(x - 48 + p * 6, y - 8), 1.8, 1.8);
                    dc.DrawEllipse(_goldPadBrush, null, new Point(x + 26 + p * 6, y + 3), 1.8, 1.8);
                }

                // Tangled colorful insulated monitor wires looping across the cavity!
                DrawCable(dc, Color.FromRgb(226, 46, 38), new Point(x - 96, y - 16), new Point(x - 26, y - 40), new Point(x + 28, y + 36), new Point(x + 98, y + 12));
                DrawCable(dc, Color.FromRgb(242, 198, 34), new Point(x - 94, y + 26), new Point(x - 16, y - 28), new Point(x + 30, y - 36), new Point(x + 96, y - 18));
                DrawCable(dc, Color.FromRgb(48, 198, 88), new Point(x - 92, y + 4), new Point(x - 20, y + 44), new Point(x + 34, y - 14), new Point(x + 94, y + 32));

                // Snapped / frayed live wire right in the center that shoots sparks!
                DrawCable(dc, _liveWireColor, new Point(x - 96, y + 10), new Point(x - 52, y + 8), new Point(x - 24, y - 8), new Point(x - 8, y - 2));
                DrawCable(dc, _liveWireColor, new Point(x + 12, y + 4), new Point(x + 36, y + 12), new Point(x + 62, y - 6), new Point(x + 96, y - 4));

                // Exposed shiny copper wire filaments at the snapped ends
                Pen copperPen = OverlayDrawUtil.CreatePen(Color.FromRgb(236, 152, 74), 1.6);
                dc.DrawLine(copperPen, new Point(x - 8, y - 2), new Point(x - 1, y - 5));
                dc.DrawLine(copperPen, new Point(x - 8, y - 2), new Point(x - 2, y + 3));
                dc.DrawLine(copperPen, new Point(x + 12, y + 4), new Point(x + 5, y + 1));
                dc.DrawLine(copperPen, new Point(x + 12, y + 4), new Point(x + 6, y + 7));

                dc.Pop(); // holeClip
                dc.Pop(); // depthAlpha
            }

            dc.Pop(); // scale

            // 3. Crackling electric-blue sparks arcing off the frayed wire!
            if (_rubProgress > 0.52)
            {
                int tick = (int)(_elapsed * 22.0);
                // Intermittent crackling bursts so it feels genuinely electrical!
                if ((tick % 5) < 3)
                {
                    Random sparkRng = new Random(tick * 4099 + 77);
                    Point sparkOrigin = new Point(_holeCenter.X + 2.0, _holeCenter.Y + 1.0);
                    for (int a = 0; a < 3; a++)
                    {
                        double angle = sparkRng.NextDouble() * Math.PI * 2.0;
                        double len = 20.0 + sparkRng.NextDouble() * 44.0;
                        Point p1 = new Point(sparkOrigin.X + Math.Cos(angle) * len * 0.45 + (sparkRng.NextDouble() - 0.5) * 14.0,
                                             sparkOrigin.Y + Math.Sin(angle) * len * 0.45 + (sparkRng.NextDouble() - 0.5) * 14.0);
                        Point p2 = new Point(sparkOrigin.X + Math.Cos(angle) * len,
                                             sparkOrigin.Y + Math.Sin(angle) * len);

                        StreamGeometry bolt = new StreamGeometry();
                        using (StreamGeometryContext ctx = bolt.Open())
                        {
                            ctx.BeginFigure(sparkOrigin, isFilled: false, isClosed: false);
                            ctx.LineTo(p1, isStroked: true, isSmoothJoin: false);
                            ctx.LineTo(p2, isStroked: true, isSmoothJoin: false);
                        }
                        bolt.Freeze();
                        dc.DrawGeometry(null, _sparkGlowPen, bolt);
                        dc.DrawGeometry(null, _sparkCorePen, bolt);
                    }
                    dc.DrawEllipse(Brushes.White, null, sparkOrigin, 5.5, 5.5);
                }
            }

            // 4. Rising electrical smoke wisps
            for (int i = 0; i < _smoke.Count; i++)
            {
                WireSmoke w = _smoke[i];
                double p = w.Age / w.Lifetime;
                double alpha = Math.Sin(p * Math.PI) * 0.72;
                if (alpha <= 0.02) continue;
                dc.PushOpacity(alpha);
                dc.DrawEllipse(_smokeBrush, null, w.Pos, w.Radius, w.Radius * 0.85);
                dc.Pop();
            }

            // 5. Falling pink rubber eraser shavings
            for (int i = 0; i < _shavings.Count; i++)
            {
                RubShaving s = _shavings[i];
                double alpha = Math.Max(0.0, 1.0 - s.Age / s.Lifetime);
                dc.PushOpacity(alpha);
                dc.DrawEllipse(_pinkShavingBrush, null, s.Pos, s.Size, s.Size * 0.65);
                dc.Pop();
            }

            if (clippedWipe)
            {
                dc.Pop();
                if (_squeegeeWipeFraction < 0.995)
                {
                    Pen foamPen = OverlayDrawUtil.CreatePen(Color.FromArgb(215, 225, 248, 255), 8.0);
                    Pen bladePen = OverlayDrawUtil.CreatePen(Color.FromArgb(230, 30, 136, 229), 4.0);
                    dc.DrawLine(foamPen, new Point(0, wipeLineY - 3.0), new Point(width, wipeLineY - 3.0));
                    dc.DrawLine(bladePen, new Point(0, wipeLineY), new Point(width, wipeLineY));
                }
            }
        }

        private static void DrawCable(DrawingContext dc, Color color, Point p0, Point c1, Point c2, Point p1)
        {
            Pen shadow = OverlayDrawUtil.CreatePen(Color.FromArgb(145, 0, 0, 0), 7.4);
            Pen wire = OverlayDrawUtil.CreatePen(color, 5.2);
            Pen shine = OverlayDrawUtil.CreatePen(Color.FromArgb(120, 255, 255, 255), 1.5);

            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext ctx = g.Open())
            {
                ctx.BeginFigure(p0, isFilled: false, isClosed: false);
                ctx.BezierTo(c1, c2, p1, isStroked: true, isSmoothJoin: true);
            }
            g.Freeze();
            dc.DrawGeometry(null, shadow, g);
            dc.DrawGeometry(null, wire, g);
            dc.DrawGeometry(null, shine, g);
        }

        private StreamGeometry BuildJaggedHole(Point center, double rx, double ry, int points, double jitter)
        {
            Point[] verts = new Point[points];
            for (int i = 0; i < points; i++)
            {
                double a = (Math.PI * 2.0 * i) / points;
                double f = 1.0 - jitter * 0.5 + _rng.NextDouble() * jitter;
                verts[i] = new Point(center.X + Math.Cos(a) * rx * f, center.Y + Math.Sin(a) * ry * f);
            }

            StreamGeometry geom = new StreamGeometry();
            using (StreamGeometryContext ctx = geom.Open())
            {
                ctx.BeginFigure(verts[0], isFilled: true, isClosed: true);
                for (int i = 1; i < points; i++)
                {
                    ctx.LineTo(verts[i], isStroked: true, isSmoothJoin: true);
                }
            }
            geom.Freeze();
            return geom;
        }

        public void Clear()
        {
            _shavings.Clear();
            _smoke.Clear();
            _holeClip = null;
            _outerScuffGeom = null;
            _rubProgress = 0.0;
            _elapsed = 0.0;
            _squeegeeWipeFraction = 0.0;
            _isActive = false;
        }
    }

    internal sealed class ScreenEraserWiringAnnoyance : IAnnoyanceModule
    {
        private ScreenEraserOverlayEffect? _effect;
        private double _homeLeft;
        private double _homeTop;
        private double _workLeft;
        private double _workTop;
        private double _elapsed;
        private double _scrubSoundTimer;
        private bool _holeBegun;
        private bool _sparkSoundPlayed;

        public string Id => "ScreenEraserWiring";
        public string MenuTitle => "Screen Eraser (Through to Wiring)";
        public string ToggleTitle => "Screen Eraser (Through to Wiring)";
        public AnnoyanceCategory Category => AnnoyanceCategory.ScreenGlass;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank)
            {
                return false;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            _homeLeft = ctx.WindowLeft;
            _homeTop = ctx.WindowTop;

            double overlayL = ctx.Overlay.Left;
            double overlayT = ctx.Overlay.Top;
            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            double cursorDipX = overlayL + overlayW * 0.5;
            double cursorDipY = overlayT + overlayH * 0.5;
            if (NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                DpiScale dpi = ctx.GetDpi();
                double sx = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
                double sy = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;
                double dx = cx / sx;
                double dy = cy / sy;
                if (dx >= overlayL && dx <= overlayL + overlayW && dy >= overlayT && dy <= overlayT + overlayH)
                {
                    cursorDipX = dx;
                    cursorDipY = dy;
                }
            }

            // Position Clippy neatly to the left of the target spot so his eraser scrubs right next to the cursor
            _workLeft = Math.Max(overlayL + 16.0, Math.Min(overlayL + overlayW - ctx.WindowWidth - 16.0, cursorDipX - 185.0));
            _workTop = Math.Max(overlayT + 16.0, Math.Min(overlayT + overlayH - ctx.WindowHeight - 16.0, cursorDipY - 355.0));

            _effect = null;
            _elapsed = 0.0;
            _scrubSoundTimer = 0.0;
            _holeBegun = false;
            _sparkSoundPlayed = false;

            ctx.Clippy.SetTapPose(1.06, 0.85, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawRubberEraserProp;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Sounds.PlayHopWhoosh();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;

            // Act 1 (0..0.55s): Hop cheerfully over to the cursor
            if (_elapsed < 0.55)
            {
                double p = _elapsed / 0.55;
                double smooth = OverlayDrawUtil.SmoothStep(p);
                double nx = _homeLeft + (_workLeft - _homeLeft) * smooth;
                double ny = _homeTop + (_workTop - _homeTop) * smooth - Math.Sin(Math.PI * p) * 75.0;
                ctx.MoveWindowAtomically(nx, ny);
                ctx.Clippy.SetBouncePose(0.0, 1.0 + 0.10 * Math.Sin(Math.PI * p));
                return true;
            }

            // Act 2 (0.55..3.35s): Scrub enthusiastically right through the screen into the circuit wiring!
            if (_elapsed < 3.35)
            {
                double scrubT = _elapsed - 0.55;
                double progress = Math.Min(1.0, scrubT / 2.60);

                if (!_holeBegun)
                {
                    _holeBegun = true;
                    Point tipScreenPx = ctx.Clippy.PointToScreen(new Point(156.0, 108.0));
                    Point holePt = ctx.Overlay.Canvas.PointFromScreen(tipScreenPx);
                    _effect = new ScreenEraserOverlayEffect();
                    _effect.BeginHole(holePt);
                    ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
                }

                // Energetic back-and-forth rubbing motion!
                double rubX = Math.Sin(scrubT * 24.0) * 18.0;
                double rubY = Math.Cos(scrubT * 18.0) * 7.0;
                ctx.MoveWindowAtomically(_workLeft + rubX * 0.45, _workTop + rubY * 0.35);
                ctx.Clippy.OverrideArmTipPoint = new Point(144.0 + rubX, 102.0 + rubY);

                _effect?.SetRubProgress(progress, spawnShavings: true);
                ctx.Overlay.Canvas.InvalidateVisual();

                _scrubSoundTimer -= dt;
                if (_scrubSoundTimer <= 0.0)
                {
                    ctx.Sounds.PlayEraserScrub();
                    _scrubSoundTimer = 0.36;
                }

                // Trigger electric short-circuit crackle as soon as he hits the live blue wire!
                if (!_sparkSoundPlayed && progress > 0.56)
                {
                    _sparkSoundPlayed = true;
                    ctx.Sounds.PlayElectricShortCircuit();
                    ctx.Clippy.Expression = ClippyExpression.Surprised;
                }

                return true;
            }

            // Act 3 (3.35..3.95s): Hop nervously back to corner in wide-eyed shock!
            if (_elapsed < 3.95)
            {
                ctx.Clippy.OverrideArmTipPoint = null;
                ctx.Clippy.CustomPropDrawer = null;
                double p = (_elapsed - 3.35) / 0.60;
                double smooth = OverlayDrawUtil.SmoothStep(p);
                double nx = _workLeft + (_homeLeft - _workLeft) * smooth;
                double ny = _workTop + (_homeTop - _workTop) * smooth - Math.Sin(Math.PI * p) * 70.0;
                ctx.MoveWindowAtomically(nx, ny);
                return true;
            }

            ctx.MoveWindowAtomically(_homeLeft, _homeTop);
            ctx.Clippy.SetBouncePose(0.0, 1.0);
            ctx.ResetClippyProps();
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            ctx.ShowFollowUpQuip(
                "\"I see you've made some mistakes — let me rub that out...\" OH NO!! I scrubbed straight through your display panel into the live wiring!! Whatever you do, don't touch the blue wire!",
                "Stop helping, Clippy!",
                autoWipePaintSeconds: 11.0);
            return false;
        }

        public void Stop(AnnoyanceContext ctx) => _effect = null;

        private void DrawRubberEraserProp(DrawingContext dc, Point handPt)
        {
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(42, 34, 44), 1.35);
            SolidColorBrush pinkBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(242, 126, 152));
            SolidColorBrush blueBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(82, 146, 214));
            SolidColorBrush sleeveBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(244, 242, 232));

            dc.PushTransform(new TranslateTransform(handPt.X + 2.0, handPt.Y));
            dc.PushTransform(new RotateTransform(-22.0));

            // Iconic two-tone pink (pencil) / blue (ink) school rubber eraser!
            dc.DrawRoundedRectangle(pinkBrush, outline, new Rect(-16.0, -7.0, 22.0, 14.0), 2.5, 2.5);
            dc.DrawRoundedRectangle(blueBrush, outline, new Rect(4.0, -7.0, 13.0, 14.0), 2.5, 2.5);
            // Paper cardboard center sleeve
            dc.DrawRectangle(sleeveBrush, outline, new Rect(-4.0, -7.4, 10.0, 14.8));

            dc.Pop();
            dc.Pop();
        }
    }
}

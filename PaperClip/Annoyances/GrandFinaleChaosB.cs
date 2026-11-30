using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    // =========================================================================
    // 5. RIGGED ARCADE CLAW MACHINE
    // =========================================================================
    internal sealed class ArcadeClawOverlayEffect : IOverlayEffect
    {
        private const double TotalDuration = 7.2;
        private double _targetX;
        private double _targetGrabY;
        private double _elapsed;
        private Color _gantryColor;
        private bool _isActive;

        public string EffectId => "ArcadeClawMachine";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 92;

        public double ClawX { get; private set; }
        public double ClawY { get; private set; }
        public double ClawOpenAmount { get; private set; } // 0 = closed, 1 = wide open
        public bool IsHoldingClippy { get; private set; }

        public void Begin(double width, double height, Point clippyTopOverlay, Random rng)
        {
            _targetX = Math.Max(90.0, Math.Min(width - 90.0, clippyTopOverlay.X));
            _targetGrabY = Math.Max(160.0, Math.Min(height - 90.0, clippyTopOverlay.Y));
            Color[] colors = { Color.FromRgb(234, 48, 62), Color.FromRgb(42, 138, 236), Color.FromRgb(246, 178, 32) };
            _gantryColor = colors[rng.Next(colors.Length)];
            ClawX = width * 0.20;
            ClawY = 64.0;
            ClawOpenAmount = 0.85;
            IsHoldingClippy = false;
            _elapsed = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            if (_elapsed < 1.55)
            {
                // Phase 1: Motorized gantry rolls across top rail to align directly above Clippy!
                double t = OverlayDrawUtil.SmoothStep(_elapsed / 1.55);
                ClawX = width * 0.20 + (_targetX - width * 0.20) * t;
                ClawY = 64.0;
                ClawOpenAmount = 0.90;
                IsHoldingClippy = false;
            }
            else if (_elapsed < 2.95)
            {
                // Phase 2: Lowers steel claw down onto Clippy's top loop
                double t = OverlayDrawUtil.SmoothStep((_elapsed - 1.55) / 1.40);
                ClawX = _targetX;
                ClawY = 64.0 + (_targetGrabY - 64.0) * t;
                ClawOpenAmount = 0.95;
                IsHoldingClippy = false;
            }
            else if (_elapsed < 3.45)
            {
                // Phase 3: Clamps shut on Clippy!
                double t = OverlayDrawUtil.SmoothStep((_elapsed - 2.95) / 0.50);
                ClawX = _targetX;
                ClawY = _targetGrabY;
                ClawOpenAmount = 0.95 - t * 0.80;
                IsHoldingClippy = t > 0.65;
            }
            else if (_elapsed < 4.95)
            {
                // Phase 4: Lifts Clippy halfway up the screen...
                double t = OverlayDrawUtil.SmoothStep((_elapsed - 3.45) / 1.50);
                ClawX = _targetX + Math.Sin((_elapsed - 3.45) * 8.0) * 6.0;
                ClawY = _targetGrabY - (_targetGrabY - height * 0.34) * t;
                ClawOpenAmount = 0.15;
                IsHoldingClippy = true;
            }
            else if (_elapsed < 5.35)
            {
                // Phase 5: Classic rigged seaside pier claw suddenly slackens & DROPS him!!
                double t = OverlayDrawUtil.SmoothStep((_elapsed - 4.95) / 0.40);
                ClawX = _targetX;
                ClawOpenAmount = 0.15 + t * 0.85;
                IsHoldingClippy = false;
            }
            else
            {
                // Phase 6: Retracts back up out of sight
                double t = OverlayDrawUtil.SmoothStep((_elapsed - 5.35) / 1.65);
                ClawY = height * 0.34 * (1.0 - t) - 90.0 * t;
                IsHoldingClippy = false;
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.35);
            double outro = _elapsed > TotalDuration - 0.55 ? Math.Max(0.0, (TotalDuration - _elapsed) / 0.55) : 1.0;
            dc.PushOpacity(intro * outro);

            Pen outPen = OverlayDrawUtil.CreatePen(Color.FromRgb(22, 24, 30), 2.0);
            Brush chrome = OverlayDrawUtil.CreateBrush(Color.FromRgb(208, 216, 228));
            Brush gantryB = OverlayDrawUtil.CreateBrush(_gantryColor);

            // Overhead steel track beam
            dc.DrawRectangle(gantryB, outPen, new Rect(0, 0, width, 16.0));
            // Motorized trolley carriage
            dc.DrawRoundedRectangle(chrome, outPen, new Rect(ClawX - 32.0, 6.0, 64.0, 24.0), 5.0, 5.0);
            // Tension cable
            dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromRgb(56, 62, 74), 4.0), new Point(ClawX, 30.0), new Point(ClawX, ClawY));

            // Chrome claw hub + 3 articulated steel prongs!
            dc.DrawEllipse(gantryB, outPen, new Point(ClawX, ClawY), 16.0, 12.0);
            double spread = 14.0 + ClawOpenAmount * 26.0;
            Pen prongPen = OverlayDrawUtil.CreatePen(Color.FromRgb(206, 214, 226), 5.2);
            Pen prongOut = OverlayDrawUtil.CreatePen(Color.FromRgb(24, 26, 34), 7.6);

            foreach (double dir in new[] { -1.0, 1.0 })
            {
                StreamGeometry prong = new StreamGeometry();
                using (StreamGeometryContext ctx = prong.Open())
                {
                    ctx.BeginFigure(new Point(ClawX + dir * 10.0, ClawY + 6.0), false, false);
                    ctx.LineTo(new Point(ClawX + dir * (spread + 10.0), ClawY + 34.0), true, true);
                    ctx.LineTo(new Point(ClawX + dir * (spread * 0.52), ClawY + 62.0), true, true);
                }
                prong.Freeze();
                dc.DrawGeometry(null, prongOut, prong);
                dc.DrawGeometry(null, prongPen, prong);
            }
            // Center back prong
            dc.DrawLine(prongOut, new Point(ClawX, ClawY + 8.0), new Point(ClawX, ClawY + 54.0));
            dc.DrawLine(prongPen, new Point(ClawX, ClawY + 8.0), new Point(ClawX, ClawY + 54.0));

            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class ArcadeClawMachineAnnoyance : IAnnoyanceModule
    {
        private ArcadeClawOverlayEffect? _effect;
        private double _startLeft, _startTop;
        private double _elapsed;
        private bool _droppedSoundPlayed;

        public string Id => "ArcadeClawMachine";
        public string MenuTitle => "Rigged Arcade Claw Machine";
        public string ToggleTitle => "Rigged Arcade Claw Machine";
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
            Point clippyTop = ctx.Overlay.Canvas.PointFromScreen(ctx.Clippy.PointToScreen(new Point(86.0, 26.0)));

            _startLeft = ctx.WindowLeft;
            _startTop = ctx.WindowTop;
            _elapsed = 0.0;
            _droppedSoundPlayed = false;

            _effect = new ArcadeClawOverlayEffect();
            _effect.Begin(w, h, clippyTop, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            ctx.Sounds.PlayArcadeClawJingle();
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.MoveWindowAtomically(_startLeft, _startTop);
                ctx.Clippy.ClearAmbientOverrides();
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.ShowFollowUpQuip(
                    "RIGGED!! 🕹️😤 Those seaside arcade claws ALWAYS let go halfway up!! That's 50p I'll never see again!",
                    "Better luck next time!");
                return false;
            }

            _elapsed += dt;
            if (_effect.IsHoldingClippy)
            {
                double grabOffsetY = _startTop - (ctx.Overlay.Top + (_effect.ClawY + 26.0));
                double newTop = ctx.Overlay.Top + _effect.ClawY - ctx.WindowHeight + 178.0;
                ctx.MoveWindowAtomically(_startLeft + (_effect.ClawX - (ctx.Overlay.Canvas.PointFromScreen(ctx.Clippy.PointToScreen(new Point(86.0, 26.0))).X)) * 0.25, Math.Min(_startTop, newTop));
                ctx.Clippy.AmbientTiltOffsetDeg = Math.Sin(_elapsed * 18.0) * 14.0;
                _ = grabOffsetY;
            }
            else if (_elapsed >= 4.95)
            {
                if (!_droppedSoundPlayed)
                {
                    _droppedSoundPlayed = true;
                    ctx.Sounds.PlayMetallicSlipScreech();
                }
                double fallT = Math.Min(1.0, (_elapsed - 4.95) / 0.58);
                double curTop = ctx.WindowTop;
                double nextTop = curTop + (_startTop - curTop) * Math.Min(1.0, dt * (7.0 + fallT * 14.0));
                ctx.MoveWindowAtomically(_startLeft, nextTop);
                ctx.Clippy.AmbientTiltOffsetDeg = (1.0 - fallT) * 22.0;
                if (fallT >= 0.96 && Math.Abs(ctx.WindowTop - _startTop) < 3.0)
                {
                    ctx.MoveWindowAtomically(_startLeft, _startTop);
                    ctx.Clippy.AmbientTiltOffsetDeg = 0.0;
                }
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("ArcadeClawMachine");
            if (_effect != null)
            {
                ctx.MoveWindowAtomically(_startLeft, _startTop);
                ctx.Clippy.ClearAmbientOverrides();
                _effect = null;
            }
        }
    }

    // =========================================================================
    // 6. ETCH-A-SKETCH MONITOR FRAME
    // =========================================================================
    internal sealed class EtchASketchOverlayEffect : IOverlayEffect
    {
        private const double TotalDuration = 7.8;
        private Point[] _sketchPoints = Array.Empty<Point>();
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "EtchASketch";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 87;

        public void Begin(double width, double height, Random rng)
        {
            int drawing = rng.Next(3); // 0 = Giant Clippy, 1 = Rocket Ship, 2 = House & Sun
            double cx = width * 0.5;
            double cy = height * 0.48;
            double s = Math.Min(width, height) * 0.22;

            if (drawing == 0)
            {
                // Retro continuous-line Etch-A-Sketch Clippy doodle!
                _sketchPoints = new[]
                {
                    new Point(cx - s * 0.4, cy + s * 0.9),
                    new Point(cx - s * 0.4, cy - s * 0.8),
                    new Point(cx + s * 0.4, cy - s * 0.8),
                    new Point(cx + s * 0.4, cy + s * 0.7),
                    new Point(cx - s * 0.2, cy + s * 0.7),
                    new Point(cx - s * 0.2, cy - s * 0.5),
                    new Point(cx + s * 0.2, cy - s * 0.5),
                    new Point(cx + s * 0.2, cy + s * 0.35),
                    new Point(cx - s * 0.35, cy - s * 0.2),
                    new Point(cx - s * 0.1, cy - s * 0.2),
                    new Point(cx - s * 0.1, cy - s * 0.35),
                    new Point(cx + s * 0.35, cy - s * 0.35),
                    new Point(cx + s * 0.35, cy - s * 0.2)
                };
            }
            else if (drawing == 1)
            {
                // Continuous-line Rocket Ship!
                _sketchPoints = new[]
                {
                    new Point(cx - s * 0.45, cy + s * 0.75),
                    new Point(cx - s * 0.25, cy + s * 0.35),
                    new Point(cx - s * 0.25, cy - s * 0.45),
                    new Point(cx, cy - s * 0.95),
                    new Point(cx + s * 0.25, cy - s * 0.45),
                    new Point(cx + s * 0.25, cy + s * 0.35),
                    new Point(cx + s * 0.45, cy + s * 0.75),
                    new Point(cx + s * 0.15, cy + s * 0.55),
                    new Point(cx - s * 0.15, cy + s * 0.55),
                    new Point(cx - s * 0.45, cy + s * 0.75),
                    new Point(cx - s * 0.15, cy + s * 0.95),
                    new Point(cx, cy + s * 0.70),
                    new Point(cx + s * 0.15, cy + s * 0.95)
                };
            }
            else
            {
                // Classic continuous-line House & Sun!
                _sketchPoints = new[]
                {
                    new Point(cx - s * 0.75, cy + s * 0.65),
                    new Point(cx - s * 0.75, cy - s * 0.15),
                    new Point(cx, cy - s * 0.78),
                    new Point(cx + s * 0.75, cy - s * 0.15),
                    new Point(cx + s * 0.75, cy + s * 0.65),
                    new Point(cx - s * 0.75, cy + s * 0.65),
                    new Point(cx - s * 0.18, cy + s * 0.65),
                    new Point(cx - s * 0.18, cy + s * 0.12),
                    new Point(cx + s * 0.18, cy + s * 0.12),
                    new Point(cx + s * 0.18, cy + s * 0.65),
                    new Point(cx + s * 0.95, cy - s * 0.55),
                    new Point(cx + s * 1.15, cy - s * 0.55),
                    new Point(cx + s * 1.15, cy - s * 0.75),
                    new Point(cx + s * 0.95, cy - s * 0.75),
                    new Point(cx + s * 0.95, cy - s * 0.55)
                };
            }

            _elapsed = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;
            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.50);
            double outro = _elapsed > TotalDuration - 0.70 ? Math.Max(0.0, (TotalDuration - _elapsed) / 0.70) : 1.0;
            dc.PushOpacity(intro * outro);

            // Violent side-to-side shake-to-erase phase!
            bool shaking = _elapsed > TotalDuration - 2.15 && _elapsed < TotalDuration - 0.70;
            double shakeX = shaking ? Math.Sin(_elapsed * 48.0) * 26.0 : 0.0;
            double shakeY = shaking ? Math.Cos(_elapsed * 42.0) * 14.0 : 0.0;
            dc.PushTransform(new TranslateTransform(shakeX, shakeY));

            const double border = 56.0;
            const double bottomBar = 88.0;

            // Translucent silvery-gray magnetic powder drawing glass
            Rect screenRect = new Rect(border, border, Math.Max(40.0, width - border * 2.0), Math.Max(40.0, height - border - bottomBar));
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(105, 198, 202, 204)), null, screenRect);

            // Iconic cherry-red plastic frame around the monitor perimeter!
            Brush redPlastic = OverlayDrawUtil.CreateBrush(Color.FromRgb(208, 26, 36));
            Pen darkRed = OverlayDrawUtil.CreatePen(Color.FromRgb(124, 12, 18), 3.0);
            Geometry outer = new RectangleGeometry(new Rect(0, 0, width, height));
            Geometry inner = new RectangleGeometry(screenRect, 14.0, 14.0);
            Geometry frame = Geometry.Combine(outer, inner, GeometryCombineMode.Exclude, null);
            frame.Freeze();
            dc.DrawGeometry(redPlastic, darkRed, frame);

            // Gold embossed retro title along top bezel
            Typeface goldTf = new Typeface(new FontFamily("Georgia"), FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);
            FormattedText logo = new FormattedText("CLIPPY-A-SKETCH", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, goldTf, 22.0, OverlayDrawUtil.CreateBrush(Color.FromRgb(248, 214, 96)), 1.0);
            dc.DrawText(logo, new Point(width * 0.5 - logo.Width * 0.5, 14.0));

            // Two spinning white ridged knobs in bottom corners!
            double knobAngle = _elapsed < 5.3 ? _elapsed * 210.0 : 0.0;
            DrawKnob(dc, new Point(54.0, height - 44.0), knobAngle);
            DrawKnob(dc, new Point(width - 54.0, height - 44.0), -knobAngle * 1.25);

            // Mechanically sketched continuous gray stylus line fading away as frame shakes!
            double drawProg = Math.Max(0.0, Math.Min(1.0, (_elapsed - 0.55) / 4.45));
            double eraseAlpha = shaking ? Math.Max(0.0, 1.0 - (_elapsed - (TotalDuration - 2.15)) / 1.15) : (_elapsed >= TotalDuration - 0.70 ? 0.0 : 1.0);
            if (drawProg > 0.01 && eraseAlpha > 0.02 && _sketchPoints.Length >= 2)
            {
                int totalSegs = _sketchPoints.Length - 1;
                double exactSeg = drawProg * totalSegs;
                int fullSegs = Math.Min(totalSegs, (int)Math.Floor(exactSeg));
                double frac = exactSeg - fullSegs;

                StreamGeometry path = new StreamGeometry();
                Point stylusTip = _sketchPoints[0];
                using (StreamGeometryContext ctx = path.Open())
                {
                    ctx.BeginFigure(_sketchPoints[0], false, false);
                    for (int i = 0; i < fullSegs; i++)
                    {
                        ctx.LineTo(_sketchPoints[i + 1], true, true);
                        stylusTip = _sketchPoints[i + 1];
                    }
                    if (fullSegs < totalSegs && frac > 0.001)
                    {
                        Point a = _sketchPoints[fullSegs];
                        Point b = _sketchPoints[fullSegs + 1];
                        stylusTip = new Point(a.X + (b.X - a.X) * frac, a.Y + (b.Y - a.Y) * frac);
                        ctx.LineTo(stylusTip, true, true);
                    }
                }
                path.Freeze();

                Pen stylusPen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(eraseAlpha * 230), 46, 50, 54), 4.2);
                dc.DrawGeometry(null, stylusPen, path);
                if (drawProg < 1.0 && !shaking)
                {
                    dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(28, 32, 36)), null, stylusTip, 4.5, 4.5);
                }
            }

            dc.Pop();
            dc.Pop();
        }

        private static void DrawKnob(DrawingContext dc, Point c, double angleDeg)
        {
            dc.PushTransform(new RotateTransform(angleDeg, c.X, c.Y));
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(242, 244, 248)), OverlayDrawUtil.CreatePen(Color.FromRgb(92, 98, 108), 2.2), c, 32.0, 32.0);
            Pen ridge = OverlayDrawUtil.CreatePen(Color.FromRgb(186, 192, 202), 2.0);
            for (int r = 0; r < 8; r++)
            {
                double a = r * Math.PI * 0.25;
                dc.DrawLine(ridge, new Point(c.X + Math.Cos(a) * 18.0, c.Y + Math.Sin(a) * 18.0), new Point(c.X + Math.Cos(a) * 30.0, c.Y + Math.Sin(a) * 30.0));
            }
            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class EtchASketchAnnoyance : IAnnoyanceModule
    {
        private EtchASketchOverlayEffect? _effect;
        private double _elapsed;
        private double _nextClickAt;

        public string Id => "EtchASketch";
        public string MenuTitle => "Etch-A-Sketch Monitor Frame";
        public string ToggleTitle => "Etch-A-Sketch Monitor Frame";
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
            _effect = new EtchASketchOverlayEffect();
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _elapsed = 0.0;
            _nextClickAt = 0.6;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Pure magnetic artistry!! 🎨😄 And if you don't like my masterpiece, I already shook the screen to erase it!",
                    "Keep practicing, Clippy!");
                return false;
            }

            _elapsed += dt;
            if (_elapsed >= _nextClickAt && _elapsed < 5.0)
            {
                ctx.Sounds.PlayHddDefragTick();
                _nextClickAt = _elapsed + 0.34;
            }
            else if (_elapsed >= 5.65 && _elapsed < 6.0 && _nextClickAt < 5.65)
            {
                ctx.Sounds.PlaySprayCanRattle();
                _nextClickAt = 99.0;
            }
            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("EtchASketch");
            _effect = null;
        }
    }

    // =========================================================================
    // 7. TINY LEAF BLOWER CHAOS
    // =========================================================================
    internal sealed class LeafBlowerOverlayEffect : IOverlayEffect
    {
        private sealed class BlownDebris
        {
            public Point Pos;
            public Vector Vel;
            public double Rot, Spin, Size;
            public int Kind; // 0 = autumn leaf, 1 = yellow sticky note, 2 = stray paperclip
            public Color Color;
        }

        private const double TotalDuration = 6.8;
        private readonly List<BlownDebris> _debris = new List<BlownDebris>(72);
        private readonly Random _rng = new Random();
        private double _windDir = -1.0;
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "LeafBlowerChaos";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 88;

        public void Begin(double width, double height, Point clippyOverlayCenter, Random rng)
        {
            _debris.Clear();
            _windDir = clippyOverlayCenter.X > width * 0.5 ? -1.0 : 1.0;
            _elapsed = 0.0;
            _isActive = true;

            Color[] leafColors =
            {
                Color.FromRgb(234, 96, 26),
                Color.FromRgb(218, 46, 38),
                Color.FromRgb(246, 178, 32),
                Color.FromRgb(176, 114, 34),
                Color.FromRgb(108, 168, 46)
            };

            int count = 52 + rng.Next(14);
            for (int i = 0; i < count; i++)
            {
                int kind = rng.NextDouble() < 0.62 ? 0 : (rng.NextDouble() < 0.65 ? 1 : 2);
                double spawnX = _windDir < 0 ? width + rng.NextDouble() * width * 0.75 : -rng.NextDouble() * width * 0.75;
                _debris.Add(new BlownDebris
                {
                    Pos = new Point(spawnX, 60.0 + rng.NextDouble() * Math.Max(160.0, height - 110.0)),
                    Vel = new Vector(_windDir * (460.0 + rng.NextDouble() * 520.0), (rng.NextDouble() - 0.5) * 180.0),
                    Rot = rng.NextDouble() * 360.0,
                    Spin = (rng.Next(2) == 0 ? 1.0 : -1.0) * (160.0 + rng.NextDouble() * 320.0),
                    Size = 11.0 + rng.NextDouble() * 11.0,
                    Kind = kind,
                    Color = kind == 0 ? leafColors[rng.Next(leafColors.Length)] : (kind == 1 ? Color.FromRgb(255, 244, 138) : Color.FromRgb(210, 218, 230))
                });
            }
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            for (int i = 0; i < _debris.Count; i++)
            {
                BlownDebris d = _debris[i];
                double gust = Math.Sin(_elapsed * 5.2 + i * 0.7) * 165.0;
                d.Pos = new Point(d.Pos.X + d.Vel.X * dt, d.Pos.Y + (d.Vel.Y + gust) * dt);
                d.Rot += d.Spin * dt;

                if (_elapsed < TotalDuration - 1.5)
                {
                    if (_windDir < 0 && d.Pos.X < -60.0) { d.Pos = new Point(width + 45.0, 50.0 + _rng.NextDouble() * (height - 100.0)); }
                    if (_windDir > 0 && d.Pos.X > width + 60.0) { d.Pos = new Point(-45.0, 50.0 + _rng.NextDouble() * (height - 100.0)); }
                }
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double env = _elapsed < 0.35 ? _elapsed / 0.35 : (_elapsed > TotalDuration - 0.85 ? Math.Max(0.0, (TotalDuration - _elapsed) / 0.85) : 1.0);
            dc.PushOpacity(env);

            // Translucent howling horizontal wind-stream ribbons
            Pen windPen = OverlayDrawUtil.CreatePen(Color.FromArgb(110, 236, 248, 255), 3.0);
            for (int w = 0; w < 6; w++)
            {
                double wy = height * (0.14 + w * 0.15);
                double offset = ((_elapsed * 950.0 + w * 230.0) % (width + 400.0));
                double startX = _windDir < 0 ? (width + 200.0 - offset) : (offset - 200.0);
                dc.DrawLine(windPen, new Point(startX, wy), new Point(startX + _windDir * 190.0, wy + Math.Sin(_elapsed * 6.0 + w) * 12.0));
            }

            Pen outline = OverlayDrawUtil.CreatePen(Color.FromRgb(42, 32, 24), 1.2);
            for (int i = 0; i < _debris.Count; i++)
            {
                BlownDebris d = _debris[i];
                dc.PushTransform(new RotateTransform(d.Rot, d.Pos.X, d.Pos.Y));
                if (d.Kind == 0)
                {
                    // Autumn leaf shape
                    dc.DrawEllipse(OverlayDrawUtil.CreateBrush(d.Color), outline, d.Pos, d.Size, d.Size * 0.56);
                    dc.DrawLine(outline, new Point(d.Pos.X - d.Size * 0.9, d.Pos.Y), new Point(d.Pos.X + d.Size * 1.1, d.Pos.Y));
                }
                else if (d.Kind == 1)
                {
                    // Tumbling yellow Post-It note!
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(d.Color), outline, new Rect(d.Pos.X - d.Size * 0.8, d.Pos.Y - d.Size * 0.8, d.Size * 1.6, d.Size * 1.6));
                }
                else
                {
                    // Stray tumbling paperclip
                    dc.DrawRoundedRectangle(null, OverlayDrawUtil.CreatePen(d.Color, 2.4), new Rect(d.Pos.X - 4.5, d.Pos.Y - 9.0, 9.0, 18.0), 4.5, 4.5);
                }
                dc.Pop();
            }

            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class LeafBlowerChaosAnnoyance : IAnnoyanceModule
    {
        private LeafBlowerOverlayEffect? _effect;
        private Color _blowerColor;
        private double _elapsed;
        private double _nextRoarAt;
        private bool _aimLeft = true;

        public string Id => "LeafBlowerChaos";
        public string MenuTitle => "Tiny Leaf Blower Chaos";
        public string ToggleTitle => "Tiny Leaf Blower Chaos";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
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
            Point clippyCenter = ctx.Overlay.Canvas.PointFromScreen(ctx.Clippy.PointToScreen(new Point(85.0, 95.0)));
            _aimLeft = clippyCenter.X > w * 0.5;

            Color[] colors = { Color.FromRgb(242, 114, 24), Color.FromRgb(226, 42, 46), Color.FromRgb(248, 202, 32), Color.FromRgb(46, 178, 86) };
            _blowerColor = colors[ctx.Rng.Next(colors.Length)];

            _effect = new LeafBlowerOverlayEffect();
            _effect.Begin(w, h, clippyCenter, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _elapsed = 0.0;
            _nextRoarAt = 0.05;
            ctx.Clippy.SetTapPose(1.06, 0.88, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawLeafBlowerProp;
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
                    "VROOOOM!! 🍂💨 Just clearing out some virtual autumn clutter from your desktop! You're welcome! 😄",
                    "Turn that thing off!");
                return false;
            }

            _elapsed += dt;
            // Motor vibration & backward air-thrust recoil!
            ctx.Clippy.AmbientOffsetX = (_aimLeft ? 5.0 : -5.0) + Math.Sin(_elapsed * 48.0) * 2.2;
            ctx.Clippy.AmbientTiltOffsetDeg = (_aimLeft ? 10.0 : -10.0) + Math.Cos(_elapsed * 42.0) * 2.5;

            if (_elapsed >= _nextRoarAt && _elapsed < 5.6)
            {
                ctx.Sounds.PlayLeafBlowerRoar();
                _nextRoarAt = _elapsed + 2.25;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("LeafBlowerChaos");
            ctx.Clippy.ClearAmbientOverrides();
            _effect = null;
        }

        private void DrawLeafBlowerProp(DrawingContext dc, Point handPt)
        {
            TransformGroup tg = new TransformGroup();
            if (_aimLeft) tg.Children.Add(new ScaleTransform(-1.0, 1.0));
            tg.Children.Add(new TranslateTransform(handPt.X + (_aimLeft ? -16.0 : 4.0), handPt.Y + 4.0));
            dc.PushTransform(tg);

            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(24, 26, 32), 1.6);
            Brush bodyB = OverlayDrawUtil.CreateBrush(_blowerColor);
            Brush darkB = OverlayDrawUtil.CreateBrush(Color.FromRgb(42, 46, 54));

            // Motor housing & handle
            dc.DrawEllipse(bodyB, outline, new Point(-4.0, 0.0), 14.0, 12.0);
            dc.DrawEllipse(darkB, outline, new Point(-4.0, 0.0), 6.0, 6.0);
            // Long tapered blower nozzle
            dc.DrawRoundedRectangle(darkB, outline, new Rect(8.0, -5.0, 38.0, 10.0), 3.0, 3.0);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(18, 20, 26)), outline, new Point(46.0, 0.0), 3.0, 5.2);

            // Gust burst lines shooting out of the nozzle
            Pen gust = OverlayDrawUtil.CreatePen(Color.FromArgb(175, 236, 248, 255), 2.0);
            double wave = Math.Sin(_elapsed * 26.0) * 4.0;
            dc.DrawLine(gust, new Point(52.0, -4.0), new Point(72.0, -9.0 + wave));
            dc.DrawLine(gust, new Point(52.0, 0.0), new Point(76.0, wave));
            dc.DrawLine(gust, new Point(52.0, 4.0), new Point(72.0, 9.0 + wave));

            dc.Pop();
        }
    }
}

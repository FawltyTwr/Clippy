using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// GPU-accelerated live desktop column melt + roaring flamethrower plasma jet &amp; embers.
    /// Captures the live monitor snapshot into vertical strips that sag and liquefy downward
    /// wherever Clippy sweeps the flamethrower beam!
    /// </summary>
    internal sealed class FlamethrowerMeltOverlayEffect : IOverlayEffect
    {
        private sealed class FlamePuff
        {
            public Point Pos;
            public Vector Vel;
            public double Radius, Life, MaxLife;
            public bool IsEmber;
        }

        private const int ColumnCount = 72;
        private const double TotalDuration = 8.4;

        private readonly List<FlamePuff> _puffs = new List<FlamePuff>(120);
        private readonly Random _rng = new Random();
        private CroppedBitmap?[] _columns = Array.Empty<CroppedBitmap?>();
        private double[] _colDropY = new double[ColumnCount];
        private double[] _colDropVel = new double[ColumnCount];
        private double[] _colHeat = new double[ColumnCount];
        private double[] _colViscosity = new double[ColumnCount];

        private Color _flameCore, _flameMid, _flameOuter;
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "FlamethrowerMelt";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 84;

        public bool BeginWithSnapshot(BitmapSource snapshot, int flameTheme, Random rng)
        {
            _puffs.Clear();
            int pxW = snapshot.PixelWidth;
            int pxH = snapshot.PixelHeight;
            if (pxW < ColumnCount || pxH < 16) return false;

            _columns = new CroppedBitmap?[ColumnCount];
            _colDropY = new double[ColumnCount];
            _colDropVel = new double[ColumnCount];
            _colHeat = new double[ColumnCount];
            _colViscosity = new double[ColumnCount];

            for (int c = 0; c < ColumnCount; c++)
            {
                int x0 = (c * pxW) / ColumnCount;
                int x1 = ((c + 1) * pxW) / ColumnCount;
                int cw = Math.Max(1, x1 - x0);
                CroppedBitmap strip = new CroppedBitmap(snapshot, new Int32Rect(x0, 0, cw, pxH));
                strip.Freeze();
                _columns[c] = strip;
                _colDropY[c] = 0.0;
                _colDropVel[c] = 0.0;
                _colHeat[c] = 0.0;
                // Multi-frequency organic wave viscosity so adjacent columns drip like real wax!
                _colViscosity[c] = 0.65 + 0.55 * (0.5 + 0.5 * Math.Sin(c * 0.45 + rng.NextDouble() * 0.8)) + rng.NextDouble() * 0.35;
            }

            if (flameTheme == 1)
            {
                // Blue-hot plasma torch
                _flameCore = Color.FromRgb(235, 252, 255);
                _flameMid = Color.FromRgb(78, 198, 255);
                _flameOuter = Color.FromRgb(42, 86, 236);
            }
            else if (flameTheme == 2)
            {
                // Toxic emerald dragonfire
                _flameCore = Color.FromRgb(242, 255, 206);
                _flameMid = Color.FromRgb(94, 244, 118);
                _flameOuter = Color.FromRgb(28, 152, 68);
            }
            else
            {
                // Classic roaring orange-gold napalm
                _flameCore = Color.FromRgb(255, 252, 204);
                _flameMid = Color.FromRgb(255, 148, 32);
                _flameOuter = Color.FromRgb(224, 42, 18);
            }

            _elapsed = 0.0;
            _isActive = true;
            return true;
        }

        public void EmitFlameStream(Point nozzlePt, Point targetPt, double width)
        {
            Vector dir = targetPt - nozzlePt;
            if (dir.LengthSquared < 1.0) dir = new Vector(-1.0, -0.35);
            dir.Normalize();

            // Heat columns near the flame target point
            int centerCol = (int)Math.Floor((targetPt.X / Math.Max(1.0, width)) * ColumnCount);
            for (int c = Math.Max(0, centerCol - 9); c <= Math.Min(ColumnCount - 1, centerCol + 9); c++)
            {
                double dist = Math.Abs(c - centerCol) / 9.0;
                _colHeat[c] = Math.Min(1.0, _colHeat[c] + (1.0 - dist) * 0.16);
            }

            // Spawn turbulent plasma flame puffs + glowing sparks along the jet
            for (int k = 0; k < 4; k++)
            {
                double spread = (_rng.NextDouble() - 0.5) * 0.28;
                double cos = Math.Cos(spread);
                double sin = Math.Sin(spread);
                Vector v = new Vector(dir.X * cos - dir.Y * sin, dir.X * sin + dir.Y * cos);
                double spd = 760.0 + _rng.NextDouble() * 520.0;
                _puffs.Add(new FlamePuff
                {
                    Pos = nozzlePt,
                    Vel = v * spd,
                    Radius = 11.0 + _rng.NextDouble() * 14.0,
                    Life = 0.0,
                    MaxLife = 0.34 + _rng.NextDouble() * 0.24,
                    IsEmber = false
                });
            }

            if (_rng.NextDouble() < 0.7)
            {
                double spread = (_rng.NextDouble() - 0.5) * 0.55;
                double cos = Math.Cos(spread);
                double sin = Math.Sin(spread);
                Vector v = new Vector(dir.X * cos - dir.Y * sin, dir.X * sin + dir.Y * cos);
                _puffs.Add(new FlamePuff
                {
                    Pos = nozzlePt,
                    Vel = v * (520.0 + _rng.NextDouble() * 480.0),
                    Radius = 2.6 + _rng.NextDouble() * 2.5,
                    Life = 0.0,
                    MaxLife = 0.55 + _rng.NextDouble() * 0.45,
                    IsEmber = true
                });
            }
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            bool coolingPhase = _elapsed > TotalDuration - 1.85;
            for (int c = 0; c < ColumnCount; c++)
            {
                if (!coolingPhase)
                {
                    if (_colHeat[c] > 0.12)
                    {
                        _colDropVel[c] = Math.Min(420.0, _colDropVel[c] + _colHeat[c] * _colViscosity[c] * 260.0 * dt);
                        _colDropY[c] = Math.Min(height * 0.92, _colDropY[c] + _colDropVel[c] * dt);
                        _colHeat[c] = Math.Max(0.0, _colHeat[c] - dt * 0.14);
                    }
                }
                else
                {
                    // Magically re-solidify & pull melted desktop cleanly back into place!
                    double coolT = Math.Min(1.0, (_elapsed - (TotalDuration - 1.85)) / 1.55);
                    _colDropY[c] *= Math.Max(0.0, 1.0 - dt * (3.5 + coolT * 6.0));
                    _colHeat[c] = Math.Max(0.0, _colHeat[c] - dt * 1.4);
                }
            }

            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                FlamePuff p = _puffs[i];
                p.Life += dt;
                if (p.IsEmber)
                {
                    p.Vel = new Vector(p.Vel.X * (1.0 - dt * 1.2), p.Vel.Y - 220.0 * dt); // Embers float up!
                }
                else
                {
                    p.Vel = new Vector(p.Vel.X * (1.0 - dt * 1.8), p.Vel.Y * (1.0 - dt * 1.8) - 180.0 * dt);
                    p.Radius += dt * 42.0;
                }
                p.Pos = new Point(p.Pos.X + p.Vel.X * dt, p.Pos.Y + p.Vel.Y * dt);
                if (p.Life >= p.MaxLife) _puffs.RemoveAt(i);
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive || _columns.Length == 0) return;

            double outro = _elapsed > TotalDuration - 0.65 ? Math.Max(0.0, (TotalDuration - _elapsed) / 0.65) : 1.0;
            dc.PushOpacity(outro);

            // Scorching molten dark ember backdrop revealed behind melted-away columns!
            double maxDrop = 0.0;
            for (int c = 0; c < ColumnCount; c++) if (_colDropY[c] > maxDrop) maxDrop = _colDropY[c];
            if (maxDrop > 2.0)
            {
                LinearGradientBrush scorch = new LinearGradientBrush
                {
                    StartPoint = new Point(0.5, 0.0),
                    EndPoint = new Point(0.5, 1.0),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(240, 18, 10, 8), 0.0),
                        new GradientStop(Color.FromArgb(230, 56, 18, 10), 0.55),
                        new GradientStop(Color.FromArgb(220, _flameOuter.R, _flameOuter.G, _flameOuter.B), 1.0)
                    }
                };
                scorch.Freeze();
                dc.DrawRectangle(scorch, null, new Rect(0, 0, width, Math.Min(height, maxDrop + 16.0)));
            }

            // Draw each melting vertical desktop strip + glowing molten top rim!
            double colW = width / ColumnCount;
            for (int c = 0; c < ColumnCount; c++)
            {
                CroppedBitmap? strip = _columns[c];
                if (strip == null) continue;
                double x = c * colW;
                double drop = _colDropY[c];
                dc.DrawImage(strip, new Rect(x, drop, colW + 1.2, height));

                if (drop > 3.0)
                {
                    Brush moltenRim = OverlayDrawUtil.CreateBrush(Color.FromArgb(215, _flameMid.R, _flameMid.G, _flameMid.B));
                    dc.DrawRectangle(moltenRim, null, new Rect(x, drop - 4.0, colW + 1.2, 7.0));
                }
            }

            // Draw roaring layered flamethrower puffs & rising embers
            for (int i = 0; i < _puffs.Count; i++)
            {
                FlamePuff p = _puffs[i];
                double t = p.Life / p.MaxLife;
                double alpha = Math.Max(0.0, 1.0 - t);

                if (p.IsEmber)
                {
                    dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(alpha * 255), _flameCore.R, _flameCore.G, _flameCore.B)), null, p.Pos, p.Radius, p.Radius);
                }
                else
                {
                    Color col = t < 0.28 ? _flameCore : (t < 0.65 ? _flameMid : _flameOuter);
                    RadialGradientBrush fb = new RadialGradientBrush
                    {
                        Center = new Point(0.5, 0.5),
                        GradientOrigin = new Point(0.5, 0.5),
                        RadiusX = 0.5,
                        RadiusY = 0.5,
                        GradientStops = new GradientStopCollection
                        {
                            new GradientStop(Color.FromArgb((byte)(alpha * 220), col.R, col.G, col.B), 0.0),
                            new GradientStop(Color.FromArgb((byte)(alpha * 130), _flameOuter.R, _flameOuter.G, _flameOuter.B), 0.55),
                            new GradientStop(Color.FromArgb(0, _flameOuter.R, _flameOuter.G, _flameOuter.B), 1.0)
                        }
                    };
                    fb.Freeze();
                    dc.DrawEllipse(fb, null, p.Pos, p.Radius, p.Radius);
                }
            }

            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class FlamethrowerMeltAnnoyance : IAnnoyanceModule
    {
        private FlamethrowerMeltOverlayEffect? _effect;
        private Color _bodyColor;
        private int _flameTheme;
        private int _sweepMode; // 0 = L->R, 1 = R->L, 2 = sweeping zig-zag
        private double _aimAngleDeg = -150.0;
        private double _elapsed;
        private double _nextRoarAt;
        private bool _firing;

        public string Id => "FlamethrowerMelt";
        public string MenuTitle => "Flamethrower Screen Melt";
        public string ToggleTitle => "Flamethrower Screen Melt";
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

            BitmapSource? snapshot = SlidingPuzzleOverlayEffect.CaptureOverlayMonitorSnapshot(ctx);
            if (snapshot == null) return false;

            Color[] bodyColors = { Color.FromRgb(236, 186, 32), Color.FromRgb(218, 46, 46), Color.FromRgb(94, 118, 66) };
            _bodyColor = bodyColors[ctx.Rng.Next(bodyColors.Length)];
            _flameTheme = ctx.Rng.Next(3);
            _sweepMode = ctx.Rng.Next(3);
            _elapsed = 0.0;
            _nextRoarAt = 0.25;
            _firing = false;

            _effect = new FlamethrowerMeltOverlayEffect();
            if (!_effect.BeginWithSnapshot(snapshot, _flameTheme, ctx.Rng))
            {
                _effect = null;
                return false;
            }

            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            ctx.Sounds.PlayLighterFlick();
            ctx.Clippy.SetTapPose(1.06, 0.88, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawFlamethrowerProp;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.Surprised;
                ctx.ShowFollowUpQuip(
                    "WHOA!! 🔥😅 Good thing monitors have an automatic re-solidify warranty! Let's never speak of that flamethrower again!",
                    "Put the torch down!");
                return false;
            }

            _elapsed += dt;
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            Point handOverlayPt = ctx.Overlay.Canvas.PointFromScreen(ctx.Clippy.PointToScreen(new Point(136.0, 108.0)));

            _firing = _elapsed >= 0.35 && _elapsed <= 5.65;
            if (_firing)
            {
                double t = (_elapsed - 0.35) / 5.30;
                double sweepX = _sweepMode == 0
                    ? w * (0.08 + t * 0.84)
                    : _sweepMode == 1
                        ? w * (0.92 - t * 0.84)
                        : w * (0.50 + Math.Sin(t * Math.PI * 2.5) * 0.42);
                double sweepY = h * (0.22 + 0.16 * Math.Sin(t * Math.PI * 3.0));

                double rad = Math.Atan2(sweepY - handOverlayPt.Y, sweepX - handOverlayPt.X);
                _aimAngleDeg = rad * 180.0 / Math.PI;
                Point nozzleOverlayPt = new Point(handOverlayPt.X + Math.Cos(rad) * 58.0, handOverlayPt.Y + Math.Sin(rad) * 58.0);

                _effect.EmitFlameStream(nozzleOverlayPt, new Point(sweepX, sweepY), w);
                ctx.Clippy.ApplyDragImpulse(new Vector(-Math.Cos(rad) * 2.5, -Math.Sin(rad) * 2.0));

                if (_elapsed >= _nextRoarAt)
                {
                    ctx.Sounds.PlayFlamethrowerRoar();
                    _nextRoarAt = _elapsed + 2.35;
                }
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("FlamethrowerMelt");
            _effect = null;
        }

        private void DrawFlamethrowerProp(DrawingContext dc, Point handPt)
        {
            bool aimingLeft = _aimAngleDeg > 90.0 || _aimAngleDeg < -90.0;
            TransformGroup tg = new TransformGroup();
            if (aimingLeft) tg.Children.Add(new ScaleTransform(1.0, -1.0));
            if (_firing) tg.Children.Add(new TranslateTransform(-Math.Sin(_elapsed * 42.0) * 2.5 - 3.5, 0.0));
            tg.Children.Add(new RotateTransform(_aimAngleDeg));
            tg.Children.Add(new TranslateTransform(handPt.X, handPt.Y));
            dc.PushTransform(tg);

            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(22, 24, 30), 1.6);
            Brush bodyB = OverlayDrawUtil.CreateBrush(_bodyColor);
            Brush steelB = OverlayDrawUtil.CreateBrush(Color.FromRgb(118, 126, 140));
            Brush tankB = OverlayDrawUtil.CreateBrush(Color.FromRgb(218, 52, 42));

            // Underslung pressurized red fuel canister
            dc.DrawRoundedRectangle(tankB, outline, new Rect(-6.0, 6.0, 26.0, 11.0), 5.0, 5.0);
            // Main receiver & perforated heat-shield barrel
            dc.DrawRoundedRectangle(bodyB, outline, new Rect(-14.0, -7.0, 34.0, 13.0), 3.0, 3.0);
            dc.DrawRoundedRectangle(steelB, outline, new Rect(19.0, -4.5, 34.0, 8.5), 2.5, 2.5);
            for (int v = 0; v < 4; v++) dc.DrawEllipse(Brushes.Black, null, new Point(26.0 + v * 6.0, -0.2), 1.4, 1.4);

            // Glowing blue pilot flame right under the nozzle tip!
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(86, 206, 255)), null, new Point(55.0, 4.5), 3.8, 2.6);
            dc.DrawEllipse(Brushes.White, null, new Point(54.5, 4.5), 1.6, 1.2);

            dc.Pop();
        }
    }
}

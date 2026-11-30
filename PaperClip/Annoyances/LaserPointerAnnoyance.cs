using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class LaserPointerOverlayEffect : IOverlayEffect
    {
        private readonly struct RaySpoke
        {
            public readonly double AngleRad;
            public readonly double LengthFactor;
            public readonly double Thickness;
            public readonly double PhaseOffset;

            public RaySpoke(double angleRad, double lengthFactor, double thickness, double phaseOffset)
            {
                AngleRad = angleRad;
                LengthFactor = lengthFactor;
                Thickness = thickness;
                PhaseOffset = phaseOffset;
            }
        }

        private readonly RaySpoke[] _spokes;

        private Color _laserColor = Color.FromRgb(255, 22, 36);
        private Point _originPoint;
        private Point _dotPoint;
        private bool _beamOn;
        private bool _eyeFlashActive;
        private double _eyeFlashElapsed;
        private double _eyeFlashDuration = 2.45;
        private bool _isActive;

        public LaserPointerOverlayEffect()
        {
            Random rng = new Random(1997);
            const int spokeCount = 30;
            _spokes = new RaySpoke[spokeCount];
            for (int i = 0; i < spokeCount; i++)
            {
                double baseAngle = (Math.PI * 2.0 * i) / spokeCount + (rng.NextDouble() - 0.5) * 0.14;
                // Mix long dramatic eye-refraction spikes with tighter shimmering streaks
                double len = (i % 3 == 0)
                    ? 0.52 + rng.NextDouble() * 0.42
                    : 0.18 + rng.NextDouble() * 0.34;
                double thick = (i % 3 == 0) ? 2.8 + rng.NextDouble() * 2.0 : 1.1 + rng.NextDouble() * 1.3;
                _spokes[i] = new RaySpoke(baseAngle, len, thick, rng.NextDouble() * Math.PI * 2.0);
            }
        }

        public string EffectId => "LaserPointer";
        public bool IsActive => _isActive;
        public bool IsEyeFlashRunning => _eyeFlashActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 64;

        public void Begin(Color laserColor, Point originPoint, Point initialDot)
        {
            _laserColor = laserColor;
            _originPoint = originPoint;
            _dotPoint = initialDot;
            _beamOn = true;
            _eyeFlashActive = false;
            _eyeFlashElapsed = 0.0;
            _isActive = true;
        }

        public void UpdateBeam(Point originPoint, Point dotPoint, bool beamOn)
        {
            _originPoint = originPoint;
            _dotPoint = dotPoint;
            _beamOn = beamOn;
        }

        public void TriggerCenterEyeFlash(Point centerPoint, double durationSeconds = 2.45)
        {
            _dotPoint = centerPoint;
            _beamOn = false;
            _eyeFlashActive = true;
            _eyeFlashElapsed = 0.0;
            _eyeFlashDuration = durationSeconds;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive)
            {
                return false;
            }

            if (_eyeFlashActive)
            {
                _eyeFlashElapsed += dt;
                if (_eyeFlashElapsed >= _eyeFlashDuration)
                {
                    _eyeFlashActive = false;
                    _isActive = false;
                }
                return true;
            }

            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive)
            {
                return;
            }

            Point screenCenter = new Point(width * 0.5, height * 0.5);
            double maxDist = Math.Sqrt(screenCenter.X * screenCenter.X + screenCenter.Y * screenCenter.Y);
            if (maxDist < 1.0) maxDist = 1.0;

            if (_beamOn && !_eyeFlashActive)
            {
                // 1. Pale transparent atmospheric laser beam from Clippy's pointer tip to the dot
                Pen outerBeamPen = OverlayDrawUtil.CreatePen(Color.FromArgb(36, _laserColor.R, _laserColor.G, _laserColor.B), 7.5);
                Pen midBeamPen = OverlayDrawUtil.CreatePen(Color.FromArgb(78, _laserColor.R, _laserColor.G, _laserColor.B), 2.8);
                Pen coreBeamPen = OverlayDrawUtil.CreatePen(Color.FromArgb(120, 255, 255, 255), 0.95);

                dc.DrawLine(outerBeamPen, _originPoint, _dotPoint);
                dc.DrawLine(midBeamPen, _originPoint, _dotPoint);
                dc.DrawLine(coreBeamPen, _originPoint, _dotPoint);

                // 2. Dynamic dot size: crisp & small near edges, dramatically bigger & hotter near screen center!
                double distFromCenter = (_dotPoint - screenCenter).Length;
                double normDist = Math.Max(0.0, Math.Min(1.0, distFromCenter / maxDist));
                double centerProximity = Math.Pow(1.0 - normDist, 1.35);

                double coreRadius = 3.2 + centerProximity * 9.5;
                double outerGlowRadius = 11.0 + centerProximity * 38.0;

                RadialGradientBrush dotGlow = new RadialGradientBrush(
                    Color.FromArgb((byte)(215 + centerProximity * 35), _laserColor.R, _laserColor.G, _laserColor.B),
                    Color.FromArgb(0, _laserColor.R, _laserColor.G, _laserColor.B));
                dotGlow.GradientStops.Add(new GradientStop(Color.FromArgb(145, _laserColor.R, _laserColor.G, _laserColor.B), 0.42));
                dotGlow.Freeze();

                dc.DrawEllipse(dotGlow, null, _dotPoint, outerGlowRadius, outerGlowRadius);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(245, 255, 255, 255)), null, _dotPoint, coreRadius * 0.62, coreRadius * 0.62);

                // Subtle emerging cross-glint lines once the dot gets close to the center
                if (centerProximity > 0.55)
                {
                    double glintStrength = (centerProximity - 0.55) / 0.45;
                    Pen preGlintPen = OverlayDrawUtil.CreatePen(
                        Color.FromArgb((byte)(130 * glintStrength), _laserColor.R, _laserColor.G, _laserColor.B),
                        1.4);
                    double glintLen = 18.0 + glintStrength * 34.0;
                    dc.DrawLine(preGlintPen, new Point(_dotPoint.X - glintLen, _dotPoint.Y), new Point(_dotPoint.X + glintLen, _dotPoint.Y));
                    dc.DrawLine(preGlintPen, new Point(_dotPoint.X, _dotPoint.Y - glintLen), new Point(_dotPoint.X, _dotPoint.Y + glintLen));
                }
            }

            if (_eyeFlashActive)
            {
                double p = Math.Max(0.0, Math.Min(1.0, _eyeFlashElapsed / _eyeFlashDuration));
                // Fast dazzling attack, lingering optical afterimage fade
                double attack = Math.Min(1.0, _eyeFlashElapsed / 0.055);
                double fade = Math.Pow(1.0 - p, 1.55);
                double intensity = attack * fade;

                // 1. Whole-screen transparent laser-color flash!
                byte screenAlpha = (byte)Math.Round(132.0 * intensity);
                dc.DrawRectangle(
                    OverlayDrawUtil.CreateBrush(Color.FromArgb(screenAlpha, _laserColor.R, _laserColor.G, _laserColor.B)),
                    null,
                    new Rect(0, 0, width, height));

                // 2. Massive radial eye-dazzle wash centered on the monitor
                double washRadius = maxDist * (0.62 + p * 0.25);
                RadialGradientBrush centerWash = new RadialGradientBrush(
                    Color.FromArgb((byte)(235 * intensity), 255, 255, 255),
                    Color.FromArgb(0, _laserColor.R, _laserColor.G, _laserColor.B));
                centerWash.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(210 * intensity), _laserColor.R, _laserColor.G, _laserColor.B), 0.28));
                centerWash.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(95 * intensity), _laserColor.R, _laserColor.G, _laserColor.B), 0.62));
                centerWash.Freeze();
                dc.DrawEllipse(centerWash, null, _dotPoint, washRadius, washRadius);

                // 3. Shooting refraction / eyelash diffraction starburst lines radiating from the blinding center dot!
                double shimmerTime = _eyeFlashElapsed * 9.0;
                for (int i = 0; i < _spokes.Length; i++)
                {
                    RaySpoke s = _spokes[i];
                    double pulse = 0.78 + 0.22 * Math.Sin(shimmerTime + s.PhaseOffset);
                    double angle = s.AngleRad + Math.Sin(_eyeFlashElapsed * 1.8 + s.PhaseOffset) * 0.018;
                    double length = maxDist * s.LengthFactor * (0.72 + 0.35 * attack) * pulse;
                    Point endPt = new Point(
                        _dotPoint.X + Math.Cos(angle) * length,
                        _dotPoint.Y + Math.Sin(angle) * length);

                    // Colored refractive streak + bright hot white core spike
                    LinearGradientBrush streakBrush = new LinearGradientBrush(
                        Color.FromArgb((byte)(235 * intensity), _laserColor.R, _laserColor.G, _laserColor.B),
                        Color.FromArgb(0, _laserColor.R, _laserColor.G, _laserColor.B),
                        _dotPoint,
                        endPt)
                    {
                        MappingMode = BrushMappingMode.Absolute
                    };
                    streakBrush.Freeze();
                    Pen streakPen = new Pen(streakBrush, s.Thickness * (1.2 + intensity * 0.8))
                    {
                        StartLineCap = PenLineCap.Round,
                        EndLineCap = PenLineCap.Round
                    };
                    streakPen.Freeze();
                    dc.DrawLine(streakPen, _dotPoint, endPt);

                    Point innerEnd = new Point(
                        _dotPoint.X + Math.Cos(angle) * (length * 0.56),
                        _dotPoint.Y + Math.Sin(angle) * (length * 0.56));
                    LinearGradientBrush whiteSpike = new LinearGradientBrush(
                        Color.FromArgb((byte)(250 * intensity), 255, 255, 255),
                        Color.FromArgb(0, 255, 255, 255),
                        _dotPoint,
                        innerEnd)
                    {
                        MappingMode = BrushMappingMode.Absolute
                    };
                    whiteSpike.Freeze();
                    Pen whitePen = new Pen(whiteSpike, Math.Max(0.9, s.Thickness * 0.45))
                    {
                        StartLineCap = PenLineCap.Round,
                        EndLineCap = PenLineCap.Round
                    };
                    whitePen.Freeze();
                    dc.DrawLine(whitePen, _dotPoint, innerEnd);
                }

                // 4. Concentric optical lens-refraction rings
                Pen ringPen1 = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(145 * intensity), 255, 255, 255), 2.4);
                Pen ringPen2 = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(110 * intensity), _laserColor.R, _laserColor.G, _laserColor.B), 3.6);
                double ring1 = 58.0 + p * 64.0;
                double ring2 = 112.0 + p * 115.0;
                dc.DrawEllipse(null, ringPen1, _dotPoint, ring1, ring1);
                dc.DrawEllipse(null, ringPen2, _dotPoint, ring2, ring2);

                // 5. Blinding giant center dot
                double bigDotRadius = 32.0 + intensity * 46.0;
                RadialGradientBrush coreDot = new RadialGradientBrush(
                    Color.FromArgb((byte)(255 * Math.Min(1.0, intensity * 1.25)), 255, 255, 255),
                    Color.FromArgb(0, _laserColor.R, _laserColor.G, _laserColor.B));
                coreDot.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(245 * intensity), 255, 255, 255), 0.44));
                coreDot.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(220 * intensity), _laserColor.R, _laserColor.G, _laserColor.B), 0.72));
                coreDot.Freeze();
                dc.DrawEllipse(coreDot, null, _dotPoint, bigDotRadius, bigDotRadius);
            }
        }

        public void Clear()
        {
            _isActive = false;
            _beamOn = false;
            _eyeFlashActive = false;
            _eyeFlashElapsed = 0.0;
        }
    }

    internal sealed class LaserPointerAnnoyance : IAnnoyanceModule
    {
        private static readonly (Color Color, string Name)[] LaserChoices =
        {
            (Color.FromRgb(255, 22, 36), "red"),
            (Color.FromRgb(26, 255, 76), "green"),
            (Color.FromRgb(16, 188, 255), "neon blue")
        };

        private LaserPointerOverlayEffect? _effect;
        private readonly List<Point> _waypoints = new List<Point>(12);
        private Color _laserColor = LaserChoices[0].Color;
        private string _laserColorName = LaserChoices[0].Name;
        private int _segmentIndex;
        private double _segmentElapsed;
        private double _segmentDuration;
        private double _totalElapsed;
        private double _aimAngleDeg;
        private bool _flashedCenter;
        private double _flickerTimer;

        public string Id => "LaserPointer";
        public string MenuTitle => "Laser Pointer Prank";
        public string ToggleTitle => "Laser Pointer Prank";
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

            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            var chosen = LaserChoices[ctx.Rng.Next(LaserChoices.Length)];
            _laserColor = chosen.Color;
            _laserColorName = chosen.Name;

            BuildWaypoints(ctx.Rng, overlayW, overlayH);

            _segmentIndex = 0;
            _segmentElapsed = 0.0;
            _segmentDuration = 0.48;
            _totalElapsed = 0.0;
            _flashedCenter = false;
            _flickerTimer = 0.0;

            Point muzzlePt = GetLaserTipOverlayPoint(ctx, _waypoints[0]);

            _effect = new LaserPointerOverlayEffect();
            _effect.Begin(_laserColor, muzzlePt, _waypoints[0]);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            ctx.Clippy.SetTapPose(1.06, 0.88, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawLaserPointerProp;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;

            ctx.Sounds.PlayLaserClick();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }

            _totalElapsed += dt;

            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            if (!_flashedCenter)
            {
                _segmentElapsed += dt;
                if (_segmentElapsed >= _segmentDuration)
                {
                    _segmentElapsed = 0.0;
                    _segmentIndex++;

                    if (_segmentIndex >= _waypoints.Count - 1)
                    {
                        // Reached dead-center: BLINDING EYE HIT!
                        _flashedCenter = true;
                        Point centerPt = new Point(overlayW * 0.5, overlayH * 0.5);
                        _effect.TriggerCenterEyeFlash(centerPt, durationSeconds: 2.45);
                        ctx.Overlay.Canvas.InvalidateVisual();

                        ctx.Sounds.PlayLaserEyeFlash();
                        ctx.Clippy.CustomPropDrawer = null;
                        ctx.Clippy.SetTapPose(1.0, 0.0, 0.0);
                        ctx.Clippy.Expression = ClippyExpression.Surprised;
                        ctx.Clippy.ApplyDragImpulse(new Vector(0.0, -18.0));
                        return true;
                    }

                    // Vary speed between darting sweeps and mischievous pauses; slow slightly on the final approach to center
                    bool finalApproach = (_segmentIndex == _waypoints.Count - 2);
                    _segmentDuration = finalApproach
                        ? 0.62
                        : 0.34 + ctx.Rng.NextDouble() * 0.36;

                    if (ctx.Rng.NextDouble() < 0.30)
                    {
                        ctx.Sounds.PlayLaserClick();
                    }
                }

                Point from = _waypoints[_segmentIndex];
                Point to = _waypoints[_segmentIndex + 1];
                double p = OverlayDrawUtil.SmoothStep(_segmentElapsed / _segmentDuration);
                double wobble = Math.Sin(_totalElapsed * 14.0) * 9.0 * (1.0 - p);
                Point currentDot = new Point(
                    from.X + (to.X - from.X) * p + wobble,
                    from.Y + (to.Y - from.Y) * p + Math.Cos(_totalElapsed * 11.5) * 7.0 * (1.0 - p));

                // Brief mischievous flashing/blinking while sweeping, always solid on final approach to the user's eye
                _flickerTimer += dt;
                bool finalRun = (_segmentIndex >= _waypoints.Count - 2);
                bool beamOn = finalRun || ((int)(_flickerTimer * 7.5) % 9 != 0);

                Point muzzlePt = GetLaserTipOverlayPoint(ctx, currentDot);
                _effect.UpdateBeam(muzzlePt, currentDot, beamOn);
                ctx.Overlay.Canvas.InvalidateVisual();
                return true;
            }

            // Wait for the blinding eye-flash afterimage to fade before delivering Clippy's guilty apology
            if (!_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.Surprised;
                ctx.ShowFollowUpQuip(
                    $"WHOA!! Sorry about the {_laserColorName} laser! The warning sticker said 'Do NOT shine into eyes' so obviously I had to see why. Blink twice — you're probably fine!",
                    "My retinas, Clippy!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("LaserPointer");
            _effect = null;
        }

        private void BuildWaypoints(Random rng, double w, double h)
        {
            _waypoints.Clear();

            // Start near an outer edge so the dot starts small and tight!
            double edgeMarginX = w * 0.08;
            double edgeMarginY = h * 0.10;
            _waypoints.Add(new Point(
                rng.Next(2) == 0 ? edgeMarginX + rng.NextDouble() * w * 0.14 : w - edgeMarginX - rng.NextDouble() * w * 0.14,
                edgeMarginY + rng.NextDouble() * (h - edgeMarginY * 2.0)));

            // 6–8 erratic random hops bouncing between edges and mid-screen
            int hops = rng.Next(6, 9);
            for (int i = 0; i < hops; i++)
            {
                double x;
                double y;
                if (i % 2 == 0)
                {
                    // Near outer perimeter (small dot)
                    bool horizEdge = rng.Next(2) == 0;
                    x = horizEdge ? w * (0.07 + rng.NextDouble() * 0.86) : (rng.Next(2) == 0 ? w * (0.06 + rng.NextDouble() * 0.12) : w * (0.82 + rng.NextDouble() * 0.12));
                    y = horizEdge ? (rng.Next(2) == 0 ? h * (0.07 + rng.NextDouble() * 0.14) : h * (0.79 + rng.NextDouble() * 0.14)) : h * (0.10 + rng.NextDouble() * 0.80);
                }
                else
                {
                    // Closer toward middle (dot blooms bigger!)
                    x = w * (0.28 + rng.NextDouble() * 0.44);
                    y = h * (0.26 + rng.NextDouble() * 0.48);
                }

                _waypoints.Add(new Point(x, y));
            }

            // Final target: exact dead-center of the monitor (straight into the user's eye!)
            _waypoints.Add(new Point(w * 0.5, h * 0.5));
        }

        private Point GetLaserTipOverlayPoint(AnnoyanceContext ctx, Point targetOverlayPt)
        {
            Point handScreenPx = ctx.Clippy.PointToScreen(new Point(142.0, 108.0));
            Point handOverlayPt = ctx.Overlay.Canvas.PointFromScreen(handScreenPx);
            double rad = Math.Atan2(targetOverlayPt.Y - handOverlayPt.Y, targetOverlayPt.X - handOverlayPt.X);
            _aimAngleDeg = rad * 180.0 / Math.PI;
            return new Point(handOverlayPt.X + Math.Cos(rad) * 32.0, handOverlayPt.Y + Math.Sin(rad) * 32.0);
        }

        private void DrawLaserPointerProp(DrawingContext dc, Point handPt)
        {
            bool aimingLeft = _aimAngleDeg > 90.0 || _aimAngleDeg < -90.0;

            TransformGroup tg = new TransformGroup();
            if (aimingLeft) tg.Children.Add(new ScaleTransform(1.0, -1.0));
            tg.Children.Add(new RotateTransform(_aimAngleDeg));
            tg.Children.Add(new TranslateTransform(handPt.X, handPt.Y));
            dc.PushTransform(tg);

            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(26, 30, 38), 1.4);
            LinearGradientBrush bodyBrush = new LinearGradientBrush(
                Color.FromRgb(224, 230, 240),
                Color.FromRgb(128, 136, 152),
                new Point(0.0, 0.0),
                new Point(0.0, 1.0));
            bodyBrush.Freeze();

            SolidColorBrush gripBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(42, 46, 56));
            SolidColorBrush brassTipBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(218, 178, 72));
            SolidColorBrush buttonBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(64, 68, 80));

            // Sleek metallic pen cylinder
            dc.DrawRoundedRectangle(bodyBrush, outlinePen, new Rect(-14.0, -4.0, 40.0, 8.0), 3.2, 3.2);
            // Rubberized grip band
            dc.DrawRectangle(gripBrush, null, new Rect(-2.0, -3.5, 11.0, 7.0));
            // Pocket clip along top
            dc.DrawRoundedRectangle(bodyBrush, outlinePen, new Rect(-12.0, -6.5, 14.0, 2.5), 1.0, 1.0);
            // Tactile thumb button
            dc.DrawRoundedRectangle(buttonBrush, outlinePen, new Rect(11.0, -6.0, 6.0, 2.6), 1.0, 1.0);
            // Brass emitter cap
            dc.DrawRoundedRectangle(brassTipBrush, outlinePen, new Rect(24.0, -3.2, 6.5, 6.4), 1.6, 1.6);

            // Glowing colored laser emitter diode at the tip
            RadialGradientBrush tipGlow = new RadialGradientBrush(
                Color.FromArgb(245, 255, 255, 255),
                Color.FromArgb(0, _laserColor.R, _laserColor.G, _laserColor.B));
            tipGlow.GradientStops.Add(new GradientStop(_laserColor, 0.45));
            tipGlow.Freeze();
            dc.DrawEllipse(tipGlow, null, new Point(32.0, 0.0), 6.5, 6.5);

            dc.Pop();
        }
    }
}

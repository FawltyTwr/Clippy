using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip
{
    public enum ClippyExpression
    {
        Neutral,
        Curious,
        ImpatientTap,
        EagerHelpful,
        Skeptical,
        Surprised
    }

    /// <summary>
    /// Custom vector renderer for Clippy (Clippit), complete with his curled yellow lined notepad backdrop,
    /// cast shadow, 3D shaded metallic bent wire body, glass-tapping wire arm, screen impact ripples,
    /// metallic eyelids, expressive eyebrows, and big spring-physics googly eyes that track the mouse cursor.
    /// </summary>
    public sealed class ClippyCanvas : FrameworkElement
    {
        // Local coordinate canvas dimensions: 200 x 220
        public const double RigWidth = 200.0;
        public const double RigHeight = 220.0;

        // Eye centers in base rig coordinates (before lean/bounce transform)
        private static readonly Point BaseLeftEyeCenter = new Point(69.0, 74.0);
        private static readonly Point BaseRightEyeCenter = new Point(105.0, 81.0);

        // Googly pupil physics state (offset from each eye center)
        private Vector _leftPupilPos;
        private Vector _leftPupilVel;
        private Vector _rightPupilPos;
        private Vector _rightPupilVel;

        // Animation state
        private double _idleTime;
        private double _blinkAmount; // 0 = open, 1 = closed
        private double _nextBlinkCountdown = 2.8;
        private double _blinkTimer = -1.0;

        // Tap animation state
        private double _leanScale = 1.0;       // >1 when leaning forward to tap glass
        private double _armTapExtension;       // 0 = resting wire, 1 = extended out to tap glass
        private double _tapContactStrike;      // 0..1 forward strike toward glass
        private double _rippleProgress = -1.0; // 0..1 expanding glass knock ring
        private Point _lastTapPoint = new Point(142.0, 108.0);

        // Entrance / bounce offset
        private double _bounceOffsetY;
        private double _squashStretch = 1.0;
        private double _dragSwayAngle;

        // Eyebrow smoothed pose
        private double _leftBrowLift;
        private double _leftBrowTilt;
        private double _rightBrowLift;
        private double _rightBrowTilt;

        // Cached brushes & pens for crisp 60fps rendering
        private readonly Brush _hitTestBrush;
        private readonly LinearGradientBrush _paperBrush;
        private readonly Pen _paperBorderPen;
        private readonly Pen _paperRulePen;
        private readonly Pen _shadowWirePen;
        private readonly Pen _wireOuterPen;
        private readonly Pen _wireMidPen;
        private readonly Pen _wireInnerTonePen;
        private readonly Pen _wireHighlightPen;
        private readonly RadialGradientBrush _scleraBrush;
        private readonly Pen _eyeOutlinePen;
        private readonly Brush _pupilBrush;
        private readonly Brush _glintBrush;
        private readonly LinearGradientBrush _eyelidBrush;
        private readonly Pen _eyelidRimPen;
        private readonly Pen _eyebrowPen;

        public bool ShowPaperBackdrop { get; set; } = true;
        public bool IsSleeping { get; set; }
        public bool IsSparkingMalfunction { get; set; }
        public double RightEyeForceCloseAmount { get; set; }
        public bool TerminatorRedEye { get; set; }
        public Action<DrawingContext, Point>? CustomPropDrawer { get; set; }
        public Action<DrawingContext>? CustomBodyMorphDrawer { get; set; }
        public ClippyExpression Expression { get; set; } = ClippyExpression.Neutral;

        // Lightweight silent ambient-habit overrides (all zero/null when idle)
        public double AmbientHorizontalScale { get; set; } = 1.0;
        public double AmbientVerticalScale { get; set; } = 1.0;
        public double AmbientTiltOffsetDeg { get; set; }
        public double AmbientOffsetX { get; set; }
        public double AmbientOffsetY { get; set; }
        public double AmbientSquintAmount { get; set; }
        public Vector? OverrideLeftPupil { get; set; }
        public Vector? OverrideRightPupil { get; set; }
        public double? OverrideLeftBrowLift { get; set; }
        public double? OverrideLeftBrowTilt { get; set; }
        public double? OverrideRightBrowLift { get; set; }
        public double? OverrideRightBrowTilt { get; set; }
        public Point? OverrideArmTipPoint { get; set; }
        public Action<DrawingContext>? AmbientBackdropDrawer { get; set; }
        public Action<DrawingContext, Point>? AmbientForegroundDrawer { get; set; }
        public Action<DrawingContext>? AmbientWorldForegroundDrawer { get; set; }

        public void ClearAmbientOverrides()
        {
            AmbientHorizontalScale = 1.0;
            AmbientVerticalScale = 1.0;
            AmbientTiltOffsetDeg = 0.0;
            AmbientOffsetX = 0.0;
            AmbientOffsetY = 0.0;
            AmbientSquintAmount = 0.0;
            OverrideLeftPupil = null;
            OverrideRightPupil = null;
            OverrideLeftBrowLift = null;
            OverrideLeftBrowTilt = null;
            OverrideRightBrowLift = null;
            OverrideRightBrowTilt = null;
            OverrideArmTipPoint = null;
            AmbientBackdropDrawer = null;
            AmbientForegroundDrawer = null;
            AmbientWorldForegroundDrawer = null;
        }

        public ClippyCanvas()
        {
            Width = RigWidth;
            Height = RigHeight;
            Focusable = false;

            // Alpha=1 makes Clippy's silhouette hit-testable for dragging/clicking without visible tint,
            // while everything outside Clippy's silhouette remains Alpha=0 (100% click-through to desktop).
            SolidColorBrush hitBrush = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            hitBrush.Freeze();
            _hitTestBrush = hitBrush;

            _paperBrush = new LinearGradientBrush(
                Color.FromRgb(244, 243, 180),
                Color.FromRgb(210, 210, 138),
                new Point(0.15, 0.05),
                new Point(0.85, 0.95));
            _paperBrush.GradientStops.Add(new GradientStop(Color.FromRgb(234, 233, 162), 0.5));
            _paperBrush.Freeze();

            _paperBorderPen = CreateFrozenPen(Color.FromArgb(150, 148, 146, 92), 1.0);
            _paperRulePen = CreateFrozenPen(Color.FromArgb(115, 150, 158, 102), 0.9);
            _shadowWirePen = CreateFrozenPen(Color.FromArgb(72, 45, 48, 35), 7.5);

            _wireOuterPen = CreateFrozenPen(Color.FromRgb(52, 56, 72), 8.6);

            LinearGradientBrush midGrad = new LinearGradientBrush(
                Color.FromRgb(138, 145, 168),
                Color.FromRgb(108, 114, 138),
                new Point(0.0, 0.0),
                new Point(1.0, 1.0));
            midGrad.GradientStops.Add(new GradientStop(Color.FromRgb(168, 175, 196), 0.35));
            midGrad.Freeze();
            _wireMidPen = new Pen(midGrad, 6.2)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            _wireMidPen.Freeze();

            _wireInnerTonePen = CreateFrozenPen(Color.FromRgb(192, 198, 216), 3.4);
            _wireHighlightPen = CreateFrozenPen(Color.FromArgb(235, 246, 248, 255), 1.6);

            _scleraBrush = new RadialGradientBrush(
                Color.FromRgb(255, 255, 255),
                Color.FromRgb(202, 207, 220))
            {
                Center = new Point(0.38, 0.35),
                GradientOrigin = new Point(0.32, 0.28),
                RadiusX = 0.65,
                RadiusY = 0.65
            };
            _scleraBrush.Freeze();

            _eyeOutlinePen = CreateFrozenPen(Color.FromRgb(48, 52, 66), 1.6);

            SolidColorBrush pupil = new SolidColorBrush(Color.FromRgb(16, 18, 24));
            pupil.Freeze();
            _pupilBrush = pupil;

            SolidColorBrush glint = new SolidColorBrush(Colors.White);
            glint.Freeze();
            _glintBrush = glint;

            _eyelidBrush = new LinearGradientBrush(
                Color.FromRgb(210, 215, 232),
                Color.FromRgb(118, 124, 148),
                new Point(0.3, 0.0),
                new Point(0.7, 1.0));
            _eyelidBrush.Freeze();

            _eyelidRimPen = CreateFrozenPen(Color.FromRgb(58, 62, 78), 1.35);
            _eyebrowPen = CreateFrozenPen(Color.FromRgb(34, 36, 46), 3.8);
        }

        internal static Pen CreateFrozenPen(Color color, double thickness)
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

        public void TriggerGlassKnockRipple()
        {
            _rippleProgress = 0.0;
        }

        public void SetTapPose(double leanScale, double armExtension, double strikeImpulse)
        {
            _leanScale = leanScale;
            _armTapExtension = armExtension;
            _tapContactStrike = strikeImpulse;
        }

        public void SetBouncePose(double offsetY, double squashStretch)
        {
            _bounceOffsetY = offsetY;
            _squashStretch = squashStretch;
        }

        public void ApplyDragImpulse(Vector windowDelta)
        {
            // Feed inertia into the googly eyes and subtle wire sway when dragged across desktop!
            _leftPupilVel -= windowDelta * 1.9;
            _rightPupilVel -= windowDelta * 1.75;
            double targetSway = Math.Max(-14.0, Math.Min(14.0, -windowDelta.X * 0.65));
            _dragSwayAngle = _dragSwayAngle * 0.7 + targetSway * 0.3;
        }

        public void StepSimulation(double dt, Point screenCursorPx, bool hasCursor)
        {
            if (dt <= 0.0 || dt > 0.1)
            {
                dt = 1.0 / 60.0;
            }

            _idleTime += dt;
            _dragSwayAngle *= Math.Exp(-dt * 10.0);

            UpdateBlinking(dt);
            UpdateEyebrows(dt);
            UpdateRipples(dt);
            UpdateGooglyEyes(dt, screenCursorPx, hasCursor);

            InvalidateVisual();
        }

        private void UpdateBlinking(double dt)
        {
            if (IsSleeping)
            {
                _blinkTimer = -1.0;
                _blinkAmount += (1.0 - _blinkAmount) * (1.0 - Math.Exp(-dt * 9.0));
                return;
            }

            if (_blinkTimer >= 0.0)
            {
                _blinkTimer += dt;
                const double blinkDuration = 0.15;
                if (_blinkTimer >= blinkDuration)
                {
                    _blinkTimer = -1.0;
                    _blinkAmount = 0.0;
                }
                else
                {
                    // Smooth close-and-open triangle/sine curve
                    _blinkAmount = Math.Sin(Math.PI * (_blinkTimer / blinkDuration));
                }
            }
            else
            {
                _nextBlinkCountdown -= dt;
                if (_nextBlinkCountdown <= 0.0)
                {
                    _blinkTimer = 0.0;
                    // Occasional double-blink for personality!
                    double cycle = Math.Abs(Math.Sin(_idleTime * 7.13));
                    _nextBlinkCountdown = cycle > 0.82 ? 0.26 : 2.4 + 2.8 * cycle;
                }
            }
        }

        private void UpdateEyebrows(double dt)
        {
            double targetLeftLift = 0.0;
            double targetLeftTilt = 0.0;
            double targetRightLift = 0.0;
            double targetRightTilt = 0.0;

            switch (Expression)
            {
                case ClippyExpression.Neutral:
                    targetLeftLift = Math.Sin(_idleTime * 1.7) * 1.2;
                    targetRightLift = Math.Sin(_idleTime * 1.7 + 0.4) * 1.2;
                    break;

                case ClippyExpression.Curious:
                    targetLeftLift = -4.5;
                    targetLeftTilt = -8.0;
                    targetRightLift = 1.0;
                    targetRightTilt = -4.0;
                    break;

                case ClippyExpression.ImpatientTap:
                    targetLeftLift = -6.0;
                    targetLeftTilt = -12.0;
                    targetRightLift = 2.2;
                    targetRightTilt = -10.0;
                    break;

                case ClippyExpression.EagerHelpful:
                    targetLeftLift = -6.5;
                    targetLeftTilt = -8.0;
                    targetRightLift = -6.0;
                    targetRightTilt = 8.0;
                    break;

                case ClippyExpression.Skeptical:
                    targetLeftLift = 2.8;
                    targetLeftTilt = 10.0;
                    targetRightLift = -5.5;
                    targetRightTilt = 10.0;
                    break;

                case ClippyExpression.Surprised:
                    targetLeftLift = -8.5;
                    targetRightLift = -8.5;
                    break;
            }

            double blend = 1.0 - Math.Exp(-dt * 14.0);
            _leftBrowLift += (targetLeftLift - _leftBrowLift) * blend;
            _leftBrowTilt += (targetLeftTilt - _leftBrowTilt) * blend;
            _rightBrowLift += (targetRightLift - _rightBrowLift) * blend;
            _rightBrowTilt += (targetRightTilt - _rightBrowTilt) * blend;
        }

        private void UpdateRipples(double dt)
        {
            if (_rippleProgress >= 0.0)
            {
                _rippleProgress += dt * 2.6;
                if (_rippleProgress >= 1.0)
                {
                    _rippleProgress = -1.0;
                }
            }
        }

        private void UpdateGooglyEyes(double dt, Point screenCursorPx, bool hasCursor)
        {
            Point localCursor = new Point(RigWidth * 0.5, RigHeight * 0.5);
            if (hasCursor && PresentationSource.FromVisual(this) != null)
            {
                localCursor = PointFromScreen(screenCursorPx);
            }

            Point leftEyeActual = TransformRigPoint(BaseLeftEyeCenter);
            Point rightEyeActual = TransformRigPoint(BaseRightEyeCenter);

            Vector leftTarget = ComputeEyeTargetOffset(leftEyeActual, localCursor, maxRx: 6.8, maxRy: 6.8);
            Vector rightTarget = ComputeEyeTargetOffset(rightEyeActual, localCursor, maxRx: 6.8, maxRy: 6.8);

            // Spring-damper physics so eyes track crisply AND jiggle like real googly eyes when shaken!
            const double stiffness = 340.0;
            const double damping = 21.0;

            Vector leftAccel = (leftTarget - _leftPupilPos) * stiffness - _leftPupilVel * damping;
            _leftPupilVel += leftAccel * dt;
            _leftPupilPos += _leftPupilVel * dt;
            _leftPupilPos = ClampToEllipse(_leftPupilPos, 7.2, 7.2);

            Vector rightAccel = (rightTarget - _rightPupilPos) * stiffness - _rightPupilVel * damping;
            _rightPupilVel += rightAccel * dt;
            _rightPupilPos += _rightPupilVel * dt;
            _rightPupilPos = ClampToEllipse(_rightPupilPos, 7.2, 7.2);
        }

        private static Vector ComputeEyeTargetOffset(Point eyeCenter, Point cursorLocal, double maxRx, double maxRy)
        {
            double dx = cursorLocal.X - eyeCenter.X;
            double dy = cursorLocal.Y - eyeCenter.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < 0.001)
            {
                return new Vector(0.0, 0.0);
            }

            // Smooth saturation: allows cross-eyed convergence when mouse is right between his eyes,
            // and full rim tracking across the entire desktop.
            double t = 1.0 - Math.Exp(-dist / 38.0);
            double ux = dx / dist;
            double uy = dy / dist;
            return new Vector(ux * maxRx * t, uy * maxRy * t);
        }

        private static Vector ClampToEllipse(Vector v, double rx, double ry)
        {
            double norm = (v.X * v.X) / (rx * rx) + (v.Y * v.Y) / (ry * ry);
            if (norm <= 1.0)
            {
                return v;
            }

            double scale = 1.0 / Math.Sqrt(norm);
            return v * scale;
        }

        private Point TransformRigPoint(Point pt)
        {
            Point pivot = new Point(92.0, 125.0);
            double bobY = Math.Sin(_idleTime * 2.6) * 2.2 + _bounceOffsetY;
            double scaleX = _leanScale / Math.Sqrt(_squashStretch);
            double scaleY = _leanScale * _squashStretch;

            double x = pivot.X + (pt.X - pivot.X) * scaleX;
            double y = pivot.Y + (pt.Y - pivot.Y) * scaleY + bobY;
            return new Point(x, y);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            // 1. Tight invisible hit-test capsule around Clippy so clicks/drags never slip between wires,
            //    while keeping the rest of the overlay window 100% click-through!
            dc.DrawEllipse(_hitTestBrush, null, new Point(98.0, 124.0), 62.0, 84.0);

            // 2. Classic wavy yellow ruled Office 97 notepad sheet behind Clippy
            if (ShowPaperBackdrop)
            {
                DrawCurledYellowNotepad(dc);
            }

            // Build Clippy's dynamic wire geometry (with bendable tapping arm)
            StreamGeometry wireGeometry = BuildClippyWireGeometry(out Point tapTipPoint);
            _lastTapPoint = tapTipPoint;

            // Compute Clippy's body transform (idle bob + lean-in toward glass + drag sway + squash/stretch + ambient offsets)
            Point pivot = new Point(92.0, 125.0);
            double bobY = Math.Sin(_idleTime * 2.6) * 2.2 + _bounceOffsetY + AmbientOffsetY;
            double swayDeg = Math.Sin(_idleTime * 1.3) * 1.4 + _dragSwayAngle + AmbientTiltOffsetDeg;
            double safeAmbientScaleX = Math.Abs(AmbientHorizontalScale) < 0.06
                ? (AmbientHorizontalScale < 0.0 ? -0.06 : 0.06)
                : AmbientHorizontalScale;
            double safeAmbientScaleY = Math.Max(0.4, Math.Min(1.65, AmbientVerticalScale));
            double scaleX = (_leanScale / Math.Sqrt(_squashStretch)) * safeAmbientScaleX;
            double scaleY = (_leanScale * _squashStretch) * safeAmbientScaleY;

            // 3. Soft cast shadow onto the notepad sheet behind Clippy
            if (ShowPaperBackdrop)
            {
                double shadowShift = 10.0 + (_leanScale - 1.0) * 28.0 + AmbientOffsetX * 0.6;
                TransformGroup shadowTransform = new TransformGroup();
                shadowTransform.Children.Add(new ScaleTransform(safeAmbientScaleX, safeAmbientScaleY, pivot.X, pivot.Y));
                shadowTransform.Children.Add(new RotateTransform(swayDeg, pivot.X, pivot.Y));
                shadowTransform.Children.Add(new TranslateTransform(shadowShift, 8.0 + bobY * 0.5));

                dc.PushTransform(shadowTransform);
                dc.DrawGeometry(null, _shadowWirePen, wireGeometry);
                dc.Pop();
            }

            // Optional silent ambient backdrop layer (e.g. gas cloud behind Clippy's wire)
            AmbientBackdropDrawer?.Invoke(dc);

            // 4. Main transformed Clippy character rig
            TransformGroup bodyTransform = new TransformGroup();
            bodyTransform.Children.Add(new ScaleTransform(scaleX, scaleY, pivot.X, pivot.Y));
            bodyTransform.Children.Add(new RotateTransform(swayDeg, pivot.X, pivot.Y));
            bodyTransform.Children.Add(new TranslateTransform(AmbientOffsetX, bobY));

            dc.PushTransform(bodyTransform);

            if (CustomBodyMorphDrawer != null)
            {
                CustomBodyMorphDrawer(dc);
                dc.Pop();
                return;
            }

            // Draw 4-layer 3D shaded metallic steel wire
            dc.DrawGeometry(null, _wireOuterPen, wireGeometry);
            dc.DrawGeometry(null, _wireMidPen, wireGeometry);

            dc.PushTransform(new TranslateTransform(-0.7, -0.7));
            dc.DrawGeometry(null, _wireInnerTonePen, wireGeometry);
            dc.Pop();

            dc.PushTransform(new TranslateTransform(-1.3, -1.2));
            dc.DrawGeometry(null, _wireHighlightPen, wireGeometry);
            dc.Pop();

            // Draw big 3D googly eyes + metallic eyelids + eyebrows
            Vector leftPupil = OverrideLeftPupil ?? _leftPupilPos;
            Vector rightPupil = OverrideRightPupil ?? _rightPupilPos;
            DrawEye(dc, BaseLeftEyeCenter, leftPupil, eyeRadiusX: 14.2, eyeRadiusY: 13.8, tiltDeg: -7.0, isRightEye: false);
            DrawEye(dc, BaseRightEyeCenter, rightPupil, eyeRadiusX: 14.0, eyeRadiusY: 13.6, tiltDeg: -5.0, isRightEye: true);

            if (IsSparkingMalfunction)
            {
                DrawElectricMalfunctionSparks(dc);
            }

            double leftBrowLift = OverrideLeftBrowLift ?? _leftBrowLift;
            double leftBrowTilt = OverrideLeftBrowTilt ?? _leftBrowTilt;
            double rightBrowLift = OverrideRightBrowLift ?? _rightBrowLift;
            double rightBrowTilt = OverrideRightBrowTilt ?? _rightBrowTilt;

            DrawEyebrow(dc, new Point(BaseLeftEyeCenter.X - 2.0, BaseLeftEyeCenter.Y - 21.0 + leftBrowLift), leftBrowTilt, isLeft: true);
            DrawEyebrow(dc, new Point(BaseRightEyeCenter.X + 1.0, BaseRightEyeCenter.Y - 20.5 + rightBrowLift), rightBrowTilt, isLeft: false);

            CustomPropDrawer?.Invoke(dc, tapTipPoint);
            AmbientForegroundDrawer?.Invoke(dc, tapTipPoint);

            if (IsSleeping)
            {
                DrawSleepDrool(dc);
            }

            // Transform tap tip point to outer canvas space for screen-plane glass knock ripples
            Point screenPlaneTap = bodyTransform.Transform(tapTipPoint);

            dc.Pop();

            // Optional silent ambient world-space foreground layer (e.g. buzzing fly, music notes, drifting fumes)
            AmbientWorldForegroundDrawer?.Invoke(dc);

            // 5. Crisp monitor-glass knock impact ripples right on the "front glass" plane!
            if (_rippleProgress >= 0.0)
            {
                DrawGlassKnockEffect(dc, screenPlaneTap, _rippleProgress);
            }

            // 6. Floating cartoon "Z z z" symbols while Clippy naps on the job!
            if (IsSleeping)
            {
                DrawFloatingSleepZzz(dc);
            }
        }

        private void DrawCurledYellowNotepad(DrawingContext dc)
        {
            double flutter = Math.Sin(_idleTime * 1.9) * 1.4;

            StreamGeometry sheet = new StreamGeometry();
            using (StreamGeometryContext ctx = sheet.Open())
            {
                // Perspective-curled legal pad sheet matching the Office 97 screenshot
                Point topLeft = new Point(78.0, 96.0 + flutter * 0.4);
                Point topRight = new Point(172.0, 95.0 - flutter * 0.5);
                Point bottomRight = new Point(136.0, 196.0 + flutter);
                Point bottomLeft = new Point(38.0, 174.0 + flutter * 0.6);

                ctx.BeginFigure(topLeft, isFilled: true, isClosed: true);
                ctx.BezierTo(new Point(110.0, 94.0), new Point(142.0, 94.0), topRight, isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(164.0, 128.0), new Point(156.0, 166.0), bottomRight, isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(104.0, 190.0), new Point(70.0, 182.0), bottomLeft, isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(58.0, 150.0), new Point(68.0, 122.0), topLeft, isStroked: true, isSmoothJoin: true);
            }
            sheet.Freeze();

            dc.DrawGeometry(_paperBrush, _paperBorderPen, sheet);

            // Clip subtle horizontal ruled lines inside the wavy yellow paper sheet
            dc.PushClip(sheet);
            for (int i = 1; i <= 9; i++)
            {
                double t = i / 10.0;
                double yLeft = 98.0 + t * 80.0 + flutter * 0.5;
                double yRight = 97.0 + t * 96.0 + flutter * 0.4;
                StreamGeometry rule = new StreamGeometry();
                using (StreamGeometryContext rctx = rule.Open())
                {
                    rctx.BeginFigure(new Point(34.0, yLeft), isFilled: false, isClosed: false);
                    rctx.QuadraticBezierTo(new Point(106.0, (yLeft + yRight) * 0.5 + 3.0), new Point(176.0, yRight), isStroked: true, isSmoothJoin: true);
                }
                rule.Freeze();
                dc.DrawGeometry(null, _paperRulePen, rule);
            }
            dc.Pop();
        }

        private StreamGeometry BuildClippyWireGeometry(out Point outerTipPoint)
        {
            // Authentic Office 97 Clippy wire loop topology:
            // Starts at inner middle-left free end -> down around inner U-turn -> up through Right Eye ->
            // over narrow top head arch -> down through Left Eye -> down around lowest outer U-turn ->
            // up along far-right outer leg -> free outer tip (which unbends forward to tap the screen!).
            double ext = _armTapExtension;
            double strike = _tapContactStrike;

            Point innerFreeEnd = new Point(85.0, 112.0);
            Point innerBottomLeft = new Point(88.0, 147.0);
            Point innerBottomMid = new Point(96.5, 159.0);
            Point innerBottomRight = new Point(104.5, 146.0);

            Point rightEyePass = new Point(104.0, 79.0);
            Point topArchPeak = new Point(86.5, 36.0);
            Point leftEyePass = new Point(69.0, 72.0);

            Point outerBottomLeft = new Point(76.0, 168.0);
            Point outerBottomMid = new Point(97.5, 188.0);
            Point outerBottomRight = new Point(118.5, 164.0);

            // Resting outer-right wire vs extended tapping wire arm
            Point restMidRight = new Point(119.0, 132.0);
            Point restOuterTip = new Point(118.5, 102.0);

            Point tapElbow = new Point(136.0, 132.0 - strike * 3.0);
            Point tapFingerTip = new Point(148.0 - strike * 6.0, 102.0 + strike * 5.0);

            Point midRight;
            if (OverrideArmTipPoint.HasValue)
            {
                outerTipPoint = OverrideArmTipPoint.Value;
                midRight = new Point(
                    Math.Max(outerBottomRight.X, outerTipPoint.X) + 14.0,
                    (outerBottomRight.Y + outerTipPoint.Y) * 0.52);
            }
            else
            {
                midRight = Lerp(restMidRight, tapElbow, ext);
                outerTipPoint = Lerp(restOuterTip, tapFingerTip, ext);
            }

            StreamGeometry geom = new StreamGeometry();
            using (StreamGeometryContext ctx = geom.Open())
            {
                ctx.BeginFigure(innerFreeEnd, isFilled: false, isClosed: false);

                // Down inner-left leg into inner U-turn
                ctx.LineTo(innerBottomLeft, isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(
                    new Point(88.5, 155.5),
                    new Point(92.0, 159.0),
                    innerBottomMid,
                    isStroked: true,
                    isSmoothJoin: true);
                ctx.BezierTo(
                    new Point(101.0, 159.0),
                    new Point(104.5, 154.5),
                    innerBottomRight,
                    isStroked: true,
                    isSmoothJoin: true);

                // Up through Right Eye into top head arch
                ctx.LineTo(rightEyePass, isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(
                    new Point(103.0, 48.0),
                    new Point(96.0, 36.0),
                    topArchPeak,
                    isStroked: true,
                    isSmoothJoin: true);
                ctx.BezierTo(
                    new Point(77.0, 36.0),
                    new Point(68.5, 48.0),
                    leftEyePass,
                    isStroked: true,
                    isSmoothJoin: true);

                // Down long outer-left leg into lowest outer U-turn
                ctx.BezierTo(
                    new Point(70.5, 108.0),
                    new Point(73.5, 142.0),
                    outerBottomLeft,
                    isStroked: true,
                    isSmoothJoin: true);
                ctx.BezierTo(
                    new Point(78.0, 181.0),
                    new Point(87.5, 188.0),
                    outerBottomMid,
                    isStroked: true,
                    isSmoothJoin: true);
                ctx.BezierTo(
                    new Point(108.0, 188.0),
                    new Point(117.5, 179.0),
                    outerBottomRight,
                    isStroked: true,
                    isSmoothJoin: true);

                // Up outer-right leg to free wire tip / tapping finger
                ctx.QuadraticBezierTo(midRight, outerTipPoint, isStroked: true, isSmoothJoin: true);
            }

            geom.Freeze();
            return geom;
        }

        private void DrawEye(DrawingContext dc, Point center, Vector pupilOffset, double eyeRadiusX, double eyeRadiusY, double tiltDeg, bool isRightEye = false)
        {
            dc.PushTransform(new RotateTransform(tiltDeg, center.X, center.Y));

            bool isTerminatorRed = isRightEye && TerminatorRedEye;
            double squint = Math.Max(0.0, Math.Min(1.0, AmbientSquintAmount));
            double baseBlink = Math.Max(_blinkAmount, squint);
            double effectiveBlink = isRightEye
                ? Math.Max(baseBlink, Math.Max(0.0, Math.Min(1.0, RightEyeForceCloseAmount)))
                : baseBlink;

            // Eyeball sclera (or dark cybernetic socket when Terminator red eye is active!)
            EllipseGeometry eyeClip = new EllipseGeometry(center, eyeRadiusX, eyeRadiusY);
            eyeClip.Freeze();
            if (isTerminatorRed)
            {
                RadialGradientBrush cyberSocket = new RadialGradientBrush(
                    Color.FromRgb(120, 12, 16),
                    Color.FromRgb(16, 6, 8));
                cyberSocket.Freeze();
                dc.DrawGeometry(cyberSocket, _eyeOutlinePen, eyeClip);
            }
            else
            {
                dc.DrawGeometry(_scleraBrush, _eyeOutlinePen, eyeClip);
            }

            // Clip pupil & eyelid strictly inside eyeball silhouette
            dc.PushClip(eyeClip);

            Point pupilCenter = new Point(center.X + pupilOffset.X, center.Y + pupilOffset.Y + 1.0);
            if (isTerminatorRed)
            {
                // Glowing T-800 red cybernetic iris + blazing laser core!
                RadialGradientBrush redIris = new RadialGradientBrush(
                    Color.FromRgb(255, 220, 210),
                    Color.FromArgb(0, 255, 16, 16));
                redIris.GradientStops.Add(new GradientStop(Color.FromRgb(255, 28, 28), 0.35));
                redIris.GradientStops.Add(new GradientStop(Color.FromArgb(200, 220, 10, 14), 0.72));
                redIris.Freeze();
                dc.DrawEllipse(redIris, null, pupilCenter, 11.0, 11.0);
                dc.DrawEllipse(Brushes.White, null, pupilCenter, 2.8, 2.8);
            }
            else
            {
                dc.DrawEllipse(_pupilBrush, null, pupilCenter, 5.6, 5.8);
                dc.DrawEllipse(_glintBrush, null, new Point(pupilCenter.X - 2.0, pupilCenter.Y - 2.1), 1.9, 1.9);
                dc.DrawEllipse(_glintBrush, null, new Point(pupilCenter.X + 1.8, pupilCenter.Y + 2.0), 0.8, 0.8);
            }

            // Signature metallic 3D upper eyelid cap (covers top ~30% at rest, sweeps down to 100% on blink)
            double restingCap = 0.30;
            double closedFraction = restingCap + (1.0 - restingCap) * effectiveBlink;
            double lidEdgeY = (center.Y - eyeRadiusY) + (2.0 * eyeRadiusY * closedFraction);

            StreamGeometry lidGeom = new StreamGeometry();
            using (StreamGeometryContext ctx = lidGeom.Open())
            {
                ctx.BeginFigure(new Point(center.X - eyeRadiusX - 3.0, center.Y - eyeRadiusY - 3.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(center.X + eyeRadiusX + 3.0, center.Y - eyeRadiusY - 3.0), isStroked: false, isSmoothJoin: false);
                ctx.LineTo(new Point(center.X + eyeRadiusX + 3.0, lidEdgeY), isStroked: false, isSmoothJoin: false);
                // Slight natural upward arch along the open eyelid rim
                double arch = (1.0 - effectiveBlink) * -3.5;
                ctx.QuadraticBezierTo(
                    new Point(center.X, lidEdgeY + arch),
                    new Point(center.X - eyeRadiusX - 3.0, lidEdgeY),
                    isStroked: true,
                    isSmoothJoin: true);
            }
            lidGeom.Freeze();
            dc.DrawGeometry(_eyelidBrush, _eyelidRimPen, lidGeom);

            dc.Pop(); // eyeClip

            // Re-stroke crisp outer rim on top
            dc.DrawGeometry(null, _eyeOutlinePen, eyeClip);

            // Outer glowing crimson aura radiating from the Terminator eye when open!
            if (isTerminatorRed && effectiveBlink < 0.75)
            {
                double glowStrength = 1.0 - effectiveBlink;
                RadialGradientBrush redAura = new RadialGradientBrush(
                    Color.FromArgb((byte)(175 * glowStrength), 255, 24, 24),
                    Color.FromArgb(0, 255, 0, 0));
                redAura.Freeze();
                dc.DrawEllipse(redAura, null, pupilCenter, 26.0, 26.0);
            }

            dc.Pop(); // tilt
        }

        private void DrawElectricMalfunctionSparks(DrawingContext dc)
        {
            // Crackling high-voltage electric-blue lightning arcs & sparks shooting off Clippy's steel wire!
            int seed = (int)(_idleTime * 28.0);
            Random sparkRng = new Random(seed * 7919 + 1984);

            Pen blueGlowPen = CreateFrozenPen(Color.FromArgb(145, 36, 178, 255), 6.2);
            Pen electricCorePen = CreateFrozenPen(Color.FromArgb(245, 224, 248, 255), 2.1);
            SolidColorBrush sparkDot = new SolidColorBrush(Color.FromArgb(235, 168, 232, 255));
            sparkDot.Freeze();

            Point[] origins =
            {
                new Point(86.0, 40.0),
                new Point(116.0, 96.0),
                new Point(74.0, 128.0),
                new Point(108.0, 152.0),
                new Point(94.0, 74.0)
            };

            for (int b = 0; b < 5; b++)
            {
                Point start = origins[(b + seed) % origins.Length];
                double angle = sparkRng.NextDouble() * Math.PI * 2.0;
                double dist = 26.0 + sparkRng.NextDouble() * 34.0;

                StreamGeometry bolt = new StreamGeometry();
                using (StreamGeometryContext ctx = bolt.Open())
                {
                    ctx.BeginFigure(start, isFilled: false, isClosed: false);
                    Point cur = start;
                    for (int seg = 1; seg <= 3; seg++)
                    {
                        double frac = seg / 3.0;
                        double jitter = (sparkRng.NextDouble() - 0.5) * 16.0;
                        double perpAngle = angle + Math.PI * 0.5;
                        cur = new Point(
                            start.X + Math.Cos(angle) * dist * frac + Math.Cos(perpAngle) * jitter,
                            start.Y + Math.Sin(angle) * dist * frac + Math.Sin(perpAngle) * jitter);
                        ctx.LineTo(cur, isStroked: true, isSmoothJoin: false);
                    }
                }
                bolt.Freeze();

                dc.DrawGeometry(null, blueGlowPen, bolt);
                dc.DrawGeometry(null, electricCorePen, bolt);
                dc.DrawEllipse(sparkDot, null, start, 4.0, 4.0);
            }
        }

        private void DrawEyebrow(DrawingContext dc, Point center, double tiltDeg, bool isLeft)
        {
            dc.PushTransform(new RotateTransform(tiltDeg, center.X, center.Y));

            double dir = isLeft ? 1.0 : -1.0;
            StreamGeometry brow = new StreamGeometry();
            using (StreamGeometryContext ctx = brow.Open())
            {
                Point p0 = new Point(center.X - 10.5 * dir, center.Y + 2.5);
                Point ctrl = new Point(center.X, center.Y - 4.5);
                Point p1 = new Point(center.X + 9.5 * dir, center.Y + 1.0);
                ctx.BeginFigure(p0, isFilled: false, isClosed: false);
                ctx.QuadraticBezierTo(ctrl, p1, isStroked: true, isSmoothJoin: true);
            }
            brow.Freeze();
            dc.DrawGeometry(null, _eyebrowPen, brow);

            dc.Pop();
        }

        private static void DrawGlassKnockEffect(DrawingContext dc, Point impact, double progress)
        {
            double alpha = Math.Max(0.0, 1.0 - progress);
            byte a1 = (byte)(210 * alpha);
            byte a2 = (byte)(150 * alpha);

            Pen ringPen1 = CreateFrozenPen(Color.FromArgb(a1, 255, 255, 255), 2.2);
            Pen ringPen2 = CreateFrozenPen(Color.FromArgb(a2, 70, 130, 220), 1.5);

            double r1 = 5.0 + progress * 24.0;
            double r2 = 2.0 + progress * 14.0;

            dc.DrawEllipse(null, ringPen1, impact, r1, r1);
            dc.DrawEllipse(null, ringPen2, impact, r2, r2);

            // Crisp comic glass-tap starburst ticks
            double innerR = 7.0 + progress * 10.0;
            double outerR = 13.0 + progress * 18.0;
            for (int i = 0; i < 6; i++)
            {
                double angle = (i * Math.PI / 3.0) + 0.35;
                Point s = new Point(impact.X + Math.Cos(angle) * innerR, impact.Y + Math.Sin(angle) * innerR);
                Point e = new Point(impact.X + Math.Cos(angle) * outerR, impact.Y + Math.Sin(angle) * outerR);
                dc.DrawLine(ringPen1, s, e);
            }
        }

        private void DrawSleepDrool(DrawingContext dc)
        {
            // Glossy translucent cartoon drool dribbling from Clippy's lower wire curve onto his notepad!
            double cycle = (_idleTime * 0.48) % 1.0;
            Point origin = new Point(92.0, 107.0);

            SolidColorBrush droolFill = new SolidColorBrush(Color.FromArgb(205, 164, 224, 255));
            droolFill.Freeze();
            Pen droolRim = CreateFrozenPen(Color.FromArgb(215, 76, 152, 208), 1.15);
            SolidColorBrush glintBrush = new SolidColorBrush(Color.FromArgb(230, 255, 255, 255));
            glintBrush.Freeze();

            // Subtle breathing sleep-bubble expanding & contracting softly near his face
            double breath = 0.5 + 0.5 * Math.Sin(_idleTime * 2.1);
            double bubbleR = 3.2 + breath * 4.4;
            Point bubbleCenter = new Point(84.0 - bubbleR * 0.35, 102.0 + bubbleR * 0.15);
            dc.DrawEllipse(
                new SolidColorBrush(Color.FromArgb(115, 208, 240, 255)),
                CreateFrozenPen(Color.FromArgb(185, 118, 188, 232), 1.0),
                bubbleCenter,
                bubbleR,
                bubbleR * 0.94);
            dc.DrawEllipse(glintBrush, null, new Point(bubbleCenter.X - bubbleR * 0.32, bubbleCenter.Y - bubbleR * 0.32), bubbleR * 0.28, bubbleR * 0.22);

            if (cycle < 0.66)
            {
                // Phase 1: Sticky drool strand stretches down & swells into a heavy teardrop bulb
                double grow = cycle / 0.66;
                double ease = grow * grow * (3.0 - 2.0 * grow);
                double tipY = origin.Y + 5.0 + ease * 25.0;
                double tipX = origin.X + Math.Sin(_idleTime * 2.4) * 1.4 * ease;
                double bulbRx = 2.0 + ease * 2.7;
                double bulbRy = 2.4 + ease * 3.6;

                // Tapered glistening saliva string connecting wire to hanging drop
                Pen strandPen = CreateFrozenPen(Color.FromArgb(185, 148, 214, 250), Math.Max(1.2, 2.8 - ease * 1.1));
                dc.DrawLine(strandPen, origin, new Point(tipX, tipY - bulbRy * 0.5));
                dc.DrawEllipse(droolFill, droolRim, new Point(tipX, tipY), bulbRx, bulbRy);
                dc.DrawEllipse(glintBrush, null, new Point(tipX - bulbRx * 0.35, tipY - bulbRy * 0.32), bulbRx * 0.30, bulbRy * 0.26);
            }
            else
            {
                // Phase 2: Heavy drop detaches and falls onto the notepad with a tiny wet puddle splash!
                double fall = (cycle - 0.66) / 0.34;
                if (fall < 0.55)
                {
                    double ft = fall / 0.55;
                    double dropY = (origin.Y + 30.0) + ft * ft * 24.0;
                    dc.DrawEllipse(droolFill, droolRim, new Point(origin.X + 1.0, dropY), 3.2, 4.8);
                    dc.DrawEllipse(glintBrush, null, new Point(origin.X - 0.2, dropY - 1.4), 1.0, 1.4);
                }
                else
                {
                    // Wet splash ripple ring on the curled yellow notepad sheet
                    double st = (fall - 0.55) / 0.45;
                    byte splashAlpha = (byte)((1.0 - st) * 185);
                    Pen ripplePen = CreateFrozenPen(Color.FromArgb(splashAlpha, 96, 174, 224), 1.3);
                    dc.DrawEllipse(
                        new SolidColorBrush(Color.FromArgb((byte)((1.0 - st) * 90), 156, 220, 255)),
                        ripplePen,
                        new Point(origin.X + 1.0, 159.0),
                        4.0 + st * 9.5,
                        1.8 + st * 3.6);
                }

                // Tiny new drool bead immediately starting to form back at the wire!
                double bud = Math.Min(1.0, fall * 1.4);
                dc.DrawEllipse(droolFill, droolRim, new Point(origin.X, origin.Y + 2.5), 1.8 * bud, 2.2 * bud);
            }

            // Persistent subtle glistening puddle spot underneath on the yellow notepad
            double puddlePulse = 0.85 + 0.15 * Math.Sin(_idleTime * 3.0);
            SolidColorBrush puddleFill = new SolidColorBrush(Color.FromArgb(95, 132, 206, 248));
            puddleFill.Freeze();
            dc.DrawEllipse(puddleFill, null, new Point(origin.X + 1.5, 159.0), 9.5 * puddlePulse, 3.2 * puddlePulse);
        }

        private void DrawFloatingSleepZzz(DrawingContext dc)
        {
            // Five staggered, gently tilted comic 'Z' glyphs drifting upward in a dreamy trail above Clippy's head
            for (int i = 0; i < 5; i++)
            {
                double phase = (_idleTime * 0.48 + i * 0.20) % 1.0;
                double fade = Math.Sin(Math.PI * phase);
                byte alpha = (byte)(245 * fade);

                double size = 4.2 + phase * 6.8;
                double centerX = 104.0 + phase * 34.0 + Math.Sin((phase * 2.2 + i * 0.7) * Math.PI) * 6.5;
                double centerY = 48.0 - phase * 46.0;
                double tiltDeg = -10.0 + Math.Sin((phase * 2.0 + i) * Math.PI) * 12.0;

                Pen whiteHaloPen = CreateFrozenPen(Color.FromArgb(alpha, 255, 255, 255), 4.6);
                Pen navyZPen = CreateFrozenPen(Color.FromArgb(alpha, 26, 62, 154), 2.5);

                StreamGeometry zGeom = new StreamGeometry();
                using (StreamGeometryContext ctx = zGeom.Open())
                {
                    ctx.BeginFigure(new Point(centerX - size, centerY - size), isFilled: false, isClosed: false);
                    ctx.LineTo(new Point(centerX + size, centerY - size), isStroked: true, isSmoothJoin: true);
                    ctx.LineTo(new Point(centerX - size, centerY + size), isStroked: true, isSmoothJoin: true);
                    ctx.LineTo(new Point(centerX + size, centerY + size), isStroked: true, isSmoothJoin: true);
                }
                zGeom.Freeze();

                dc.PushTransform(new RotateTransform(tiltDeg, centerX, centerY));
                dc.DrawGeometry(null, whiteHaloPen, zGeom);
                dc.DrawGeometry(null, navyZPen, zGeom);
                dc.Pop();
            }
        }

        internal double IdleTime => _idleTime;

        internal void DrawMorphEyes(
            DrawingContext dc,
            Point leftEyeCenter,
            Point rightEyeCenter,
            double eyeRx,
            double eyeRy,
            double leftTiltDeg,
            double rightTiltDeg,
            double browOffsetY,
            double browTiltDeg)
        {
            DrawEye(dc, leftEyeCenter, _leftPupilPos, eyeRx, eyeRy, leftTiltDeg);
            DrawEye(dc, rightEyeCenter, _rightPupilPos, eyeRx, eyeRy, rightTiltDeg);
            DrawEyebrow(dc, new Point(leftEyeCenter.X - 2.0, leftEyeCenter.Y + browOffsetY), -browTiltDeg, isLeft: true);
            DrawEyebrow(dc, new Point(rightEyeCenter.X + 1.0, rightEyeCenter.Y + browOffsetY), browTiltDeg, isLeft: false);
        }

        private static Point Lerp(Point a, Point b, double t)
        {
            return new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Shared wet-paint drip particle used by both Spray Graffiti and Paintball Splats.
    /// </summary>
    internal sealed class WetPaintDrip
    {
        public Point Origin { get; }
        public double CurrentLength { get; set; }
        public double MaxLength { get; }
        public double Speed { get; }
        public Pen DripPen { get; }
        public SolidColorBrush BeadBrush { get; }

        public WetPaintDrip(Point origin, Color color, double maxLength, double speed, double thicknessScale, double opacity)
        {
            Origin = origin;
            MaxLength = maxLength;
            Speed = speed;

            byte a = (byte)Math.Round(230 * Math.Max(0.45, Math.Min(1.0, opacity)));
            DripPen = OverlayDrawUtil.CreatePen(Color.FromArgb(a, color.R, color.G, color.B), 4.2 * Math.Max(0.7, Math.Min(1.4, thicknessScale)));
            BeadBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(a, color.R, color.G, color.B));
        }
    }

    /// <summary>
    /// Click-through aerosol graffiti overlay effect with frozen stroke caching,
    /// randomized nozzle thickness/opacity, splatter droplets, wet drips, and squeegee wipe support.
    /// </summary>
    internal sealed class GraffitiPaintEffect : IOverlayEffect
    {
        private readonly struct SplatterDot
        {
            public Point Position { get; }
            public double Radius { get; }
            public SplatterDot(Point position, double radius) { Position = position; Radius = radius; }
        }

        private sealed class ActiveSprayStroke
        {
            public List<Point> Points { get; } = new List<Point>(64);
            public List<SplatterDot> Splatters { get; } = new List<SplatterDot>(96);
            public Color Color { get; }
            public double ThicknessScale { get; }
            public double Opacity { get; }
            private readonly Pen _shadowOutlinePen;
            private readonly Pen _outerMistPen;
            private readonly Pen _midBodyPen;
            private readonly Pen _innerCorePen;
            private readonly SolidColorBrush _dotBrush;
            private readonly SolidColorBrush _splatBrush;
            public DrawingGroup? FrozenVisual { get; private set; }

            public ActiveSprayStroke(Color color, double thicknessScale, double opacity)
            {
                Color = color;
                ThicknessScale = Math.Max(0.55, Math.Min(1.75, thicknessScale));
                Opacity = Math.Max(0.45, Math.Min(1.0, opacity));

                byte shadowA = (byte)Math.Round(160 * Opacity);
                byte mistA = (byte)Math.Round(72 * Opacity);
                byte bodyA = (byte)Math.Round(225 * Opacity);
                byte coreA = (byte)Math.Round(210 * Opacity);
                byte splatA = (byte)Math.Round(190 * Opacity);

                _shadowOutlinePen = OverlayDrawUtil.CreatePen(Color.FromArgb(shadowA, 15, 16, 22), 25.0 * ThicknessScale);
                _outerMistPen = OverlayDrawUtil.CreatePen(Color.FromArgb(mistA, color.R, color.G, color.B), 30.0 * ThicknessScale);
                _midBodyPen = OverlayDrawUtil.CreatePen(Color.FromArgb(bodyA, color.R, color.G, color.B), 17.5 * ThicknessScale);
                Color brightCore = Color.FromArgb(
                    coreA,
                    (byte)Math.Min(255, color.R + 75),
                    (byte)Math.Min(255, color.G + 75),
                    (byte)Math.Min(255, color.B + 75));
                _innerCorePen = OverlayDrawUtil.CreatePen(brightCore, 6.0 * ThicknessScale);
                _dotBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(bodyA, color.R, color.G, color.B));
                _splatBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(splatA, color.R, color.G, color.B));
            }

            public void RenderTo(DrawingContext dc)
            {
                if (Points.Count == 0)
                {
                    return;
                }

                if (Points.Count == 1)
                {
                    double r = 9.0 * ThicknessScale;
                    dc.DrawEllipse(_dotBrush, null, Points[0], r, r);
                }
                else
                {
                    StreamGeometry geom = new StreamGeometry();
                    using (StreamGeometryContext ctx = geom.Open())
                    {
                        ctx.BeginFigure(Points[0], isFilled: false, isClosed: false);
                        for (int i = 1; i < Points.Count; i++)
                        {
                            ctx.LineTo(Points[i], isStroked: true, isSmoothJoin: true);
                        }
                    }
                    geom.Freeze();

                    dc.PushTransform(new TranslateTransform(3.0, 4.0));
                    dc.DrawGeometry(null, _shadowOutlinePen, geom);
                    dc.Pop();

                    dc.DrawGeometry(null, _outerMistPen, geom);
                    dc.DrawGeometry(null, _midBodyPen, geom);
                    dc.DrawGeometry(null, _innerCorePen, geom);
                }

                for (int d = 0; d < Splatters.Count; d++)
                {
                    SplatterDot dot = Splatters[d];
                    dc.DrawEllipse(_splatBrush, null, dot.Position, dot.Radius, dot.Radius);
                }
            }

            public void FreezeCompletedVisual()
            {
                DrawingGroup group = new DrawingGroup();
                using (DrawingContext dc = group.Open())
                {
                    RenderTo(dc);
                }
                group.Freeze();
                FrozenVisual = group;
            }
        }

        private readonly List<ActiveSprayStroke> _strokes = new List<ActiveSprayStroke>();
        private readonly List<WetPaintDrip> _drips = new List<WetPaintDrip>();
        private readonly Random _rng = new Random();
        private ActiveSprayStroke? _currentStroke;
        private double _squeegeeWipeFraction;

        public string EffectId => "GraffitiPaint";
        public bool IsActive => _strokes.Count > 0;
        public bool CountsAsPaint => true;
        public bool WantsCursorTracking => false;
        public int ZOrder => 20;

        public void BeginStroke(Color color, Point startPoint, double thicknessScale, double opacity)
        {
            _currentStroke = new ActiveSprayStroke(color, thicknessScale, opacity);
            _currentStroke.Points.Add(startPoint);
            _strokes.Add(_currentStroke);
        }

        public void AddSample(Point pt)
        {
            if (_currentStroke == null)
            {
                return;
            }

            List<Point> pts = _currentStroke.Points;
            if (pts.Count > 0 && (pt - pts[pts.Count - 1]).Length < 5.0)
            {
                return;
            }

            pts.Add(pt);

            double spreadMul = _currentStroke.ThicknessScale;
            int splatCount = _rng.Next(2, 4);
            for (int i = 0; i < splatCount; i++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2.0;
                double dist = (8.0 + _rng.NextDouble() * 17.0) * spreadMul;
                double radius = (1.0 + _rng.NextDouble() * 2.3) * Math.Min(1.35, spreadMul);
                _currentStroke.Splatters.Add(new SplatterDot(new Point(pt.X + Math.Cos(angle) * dist, pt.Y + Math.Sin(angle) * dist), radius));
            }

            if (_rng.NextDouble() < 0.085)
            {
                _drips.Add(new WetPaintDrip(pt, _currentStroke.Color, (18.0 + _rng.NextDouble() * 38.0) * spreadMul, 10.0 + _rng.NextDouble() * 14.0, spreadMul, _currentStroke.Opacity));
            }
        }

        public void EndStroke()
        {
            if (_currentStroke != null)
            {
                if (_currentStroke.Points.Count > 0)
                {
                    Point last = _currentStroke.Points[_currentStroke.Points.Count - 1];
                    _drips.Add(new WetPaintDrip(last, _currentStroke.Color, (24.0 + _rng.NextDouble() * 32.0) * _currentStroke.ThicknessScale, 14.0, _currentStroke.ThicknessScale, _currentStroke.Opacity));
                }
                _currentStroke.FreezeCompletedVisual();
            }

            _currentStroke = null;
        }

        public void SetSqueegeeWipeFraction(double fraction) => _squeegeeWipeFraction = fraction;

        public bool Step(double dt, double width, double height)
        {
            bool changed = false;
            for (int i = 0; i < _drips.Count; i++)
            {
                WetPaintDrip d = _drips[i];
                if (d.CurrentLength < d.MaxLength)
                {
                    d.CurrentLength = Math.Min(d.MaxLength, d.CurrentLength + d.Speed * dt);
                    changed = true;
                }
            }
            return changed;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            bool clippedWipe = _squeegeeWipeFraction > 0.001;
            double wipeLineY = height * _squeegeeWipeFraction;

            if (clippedWipe)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, wipeLineY, width, Math.Max(0.0, height - wipeLineY))));
            }

            for (int s = 0; s < _strokes.Count; s++)
            {
                ActiveSprayStroke stroke = _strokes[s];
                if (stroke.FrozenVisual != null)
                {
                    dc.DrawDrawing(stroke.FrozenVisual);
                }
                else
                {
                    stroke.RenderTo(dc);
                }
            }

            for (int i = 0; i < _drips.Count; i++)
            {
                WetPaintDrip drip = _drips[i];
                if (drip.CurrentLength < 1.5)
                {
                    continue;
                }

                Point tip = new Point(drip.Origin.X, drip.Origin.Y + drip.CurrentLength);
                dc.DrawLine(drip.DripPen, drip.Origin, tip);
                dc.DrawEllipse(drip.BeadBrush, null, tip, 3.2, 3.8);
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

        public void Clear()
        {
            _strokes.Clear();
            _drips.Clear();
            _currentStroke = null;
            _squeegeeWipeFraction = 0.0;
        }
    }

    internal sealed class GraffitiSprayAnnoyance : IAnnoyanceModule
    {
        private GraffitiPaintEffect? _effect;
        private List<GraffitiPlannedStroke>? _plannedStrokes;
        private int _graffitiTagIndex;
        private int _currentStrokeIndex = -1;
        private double _currentStrokeDist;
        private double _currentStrokeSpeedPxPerSec = 900.0;
        private double _sprayHissCooldown;
        private int _rattleShakeCount;
        private double _elapsed;
        private double _preSprayHomeLeft;
        private double _preSprayHomeTop;
        private Color _canColor = Color.FromRgb(255, 42, 133);
        private bool _isSprayingMist;

        public string Id => "GraffitiSpray";
        public string MenuTitle => "Spray-Paint Graffiti on Screen";
        public string ToggleTitle => "Spray-Paint Screen Graffiti";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => false;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank)
            {
                return false;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();

            _preSprayHomeLeft = ctx.WindowLeft;
            _preSprayHomeTop = ctx.WindowTop;

            ctx.PrepareOverlayOnCurrentMonitor();
            ctx.Overlay.Canvas.ClearAllPaint();

            if (_graffitiTagIndex == 0)
            {
                _graffitiTagIndex = ctx.Rng.Next(GraffitiStrokeFont.ClassicTags.Length);
            }
            string tag = GraffitiStrokeFont.ClassicTags[_graffitiTagIndex % GraffitiStrokeFont.ClassicTags.Length];
            _graffitiTagIndex++;

            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _plannedStrokes = GraffitiStrokeFont.BuildScreenTagLayout(tag, new Rect(0, 0, overlayW, overlayH), _graffitiTagIndex * 2);

            _effect = new GraffitiPaintEffect();
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _currentStrokeIndex = -1;
            _currentStrokeDist = 0.0;
            _rattleShakeCount = 0;
            _sprayHissCooldown = 0.0;
            _elapsed = 0.0;
            _isSprayingMist = false;
            if (_plannedStrokes.Count > 0)
            {
                _canColor = _plannedStrokes[0].PaintColor;
            }

            ctx.Clippy.SetTapPose(1.06, 1.0, 0.0);
            ctx.Clippy.CustomPropDrawer = (dc, handPt) => DrawSprayCanProp(dc, handPt, ctx.Clippy.IdleTime);
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.SetClickThrough(true);
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_plannedStrokes == null || _plannedStrokes.Count == 0 || _effect == null)
            {
                Stop(ctx);
                ctx.DismissAndReturnIdle();
                return false;
            }

            if (_elapsed < 0.62)
            {
                if (_rattleShakeCount == 0 && _elapsed >= 0.02)
                {
                    _rattleShakeCount = 1;
                    ctx.Sounds.PlaySprayCanRattle();
                }
                else if (_rattleShakeCount == 1 && _elapsed >= 0.31)
                {
                    _rattleShakeCount = 2;
                    ctx.Sounds.PlaySprayCanRattle();
                }

                ctx.Clippy.SetBouncePose(Math.Sin(_elapsed * 48.0) * 9.0, 1.0);
                return true;
            }

            ctx.Clippy.SetBouncePose(0.0, 1.0);

            if (_currentStrokeIndex < 0)
            {
                _currentStrokeIndex = 0;
                _currentStrokeDist = 0.0;
                BeginRandomizedStroke(_plannedStrokes[0], ctx);
            }

            if (_currentStrokeIndex >= _plannedStrokes.Count)
            {
                ctx.ResetClippyProps();
                ctx.SetClickThrough(false);
                ctx.WindowLeft = _preSprayHomeLeft;
                ctx.WindowTop = _preSprayHomeTop;
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Step back and admire THAT! Honestly, Banksy wishes he had curves like mine. (Clicks & typing work right through the paint!)",
                    "Nice art, Clippy",
                    autoWipePaintSeconds: 9.5);
                return false;
            }

            GraffitiPlannedStroke activeStroke = _plannedStrokes[_currentStrokeIndex];
            double currentProgress = activeStroke.TotalLength > 0.0
                ? Math.Min(1.0, _currentStrokeDist / activeStroke.TotalLength)
                : 1.0;
            double dynamicSpeed = _currentStrokeSpeedPxPerSec * (0.78 + 0.44 * Math.Sin(currentProgress * Math.PI));
            _currentStrokeDist += dynamicSpeed * dt;

            double t = Math.Min(1.0, _currentStrokeDist / activeStroke.TotalLength);
            Point canvasPt = activeStroke.SampleAt(t);
            _effect.AddSample(canvasPt);
            ctx.Overlay.Canvas.InvalidateVisual();

            double targetWinLeft = (ctx.Overlay.Left + canvasPt.X) - 160.0;
            double targetWinTop = (ctx.Overlay.Top + canvasPt.Y) - 348.0;
            Vector moveDelta = new Vector(targetWinLeft - ctx.WindowLeft, targetWinTop - ctx.WindowTop);
            ctx.MoveWindowAtomically(targetWinLeft, targetWinTop);
            ctx.Clippy.ApplyDragImpulse(moveDelta * 0.25);

            _isSprayingMist = true;
            _sprayHissCooldown -= dt;
            if (_sprayHissCooldown <= 0.0)
            {
                _sprayHissCooldown = 0.26;
                ctx.Sounds.PlaySprayHiss();
            }

            if (t >= 1.0)
            {
                _effect.EndStroke();
                ctx.Overlay.Canvas.InvalidateVisual();
                _currentStrokeIndex++;
                _currentStrokeDist = 0.0;

                if (_currentStrokeIndex < _plannedStrokes.Count)
                {
                    BeginRandomizedStroke(_plannedStrokes[_currentStrokeIndex], ctx);
                }
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _isSprayingMist = false;
            ctx.SetClickThrough(false);
            if (_currentStrokeIndex >= 0 && _currentStrokeIndex < (_plannedStrokes?.Count ?? 0))
            {
                ctx.WindowLeft = _preSprayHomeLeft;
                ctx.WindowTop = _preSprayHomeTop;
            }
            _plannedStrokes = null;
            _effect = null;
        }

        private void BeginRandomizedStroke(GraffitiPlannedStroke stroke, AnnoyanceContext ctx)
        {
            double thicknessScale = 0.70 + ctx.Rng.NextDouble() * 0.75;
            double opacity = 0.60 + ctx.Rng.NextDouble() * 0.38;
            _currentStrokeSpeedPxPerSec = 560.0 + ctx.Rng.NextDouble() * 660.0;
            _canColor = stroke.PaintColor;
            _effect?.BeginStroke(stroke.PaintColor, stroke.SampleAt(0.0), thicknessScale, opacity);
            ctx.Overlay.Canvas.InvalidateVisual();
        }

        private void DrawSprayCanProp(DrawingContext dc, Point handPt, double idleTime)
        {
            dc.PushTransform(new RotateTransform(-16.0, handPt.X, handPt.Y));

            Pen canOutline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(40, 44, 58), 1.5);
            LinearGradientBrush bodyGrad = new LinearGradientBrush(
                Color.FromRgb(235, 238, 245),
                Color.FromRgb(168, 174, 188),
                new Point(0.0, 0.5),
                new Point(1.0, 0.5));
            bodyGrad.Freeze();

            Rect bodyRect = new Rect(handPt.X - 10.0, handPt.Y - 14.0, 20.0, 34.0);
            dc.DrawRoundedRectangle(bodyGrad, canOutline, bodyRect, 3.0, 3.0);

            SolidColorBrush labelBrush = OverlayDrawUtil.CreateBrush(_canColor);
            dc.DrawRectangle(labelBrush, null, new Rect(handPt.X - 9.0, handPt.Y - 4.0, 18.0, 14.0));

            StreamGeometry dome = new StreamGeometry();
            using (StreamGeometryContext ctx = dome.Open())
            {
                ctx.BeginFigure(new Point(handPt.X - 9.5, handPt.Y - 14.0), isFilled: true, isClosed: true);
                ctx.QuadraticBezierTo(new Point(handPt.X, handPt.Y - 22.0), new Point(handPt.X + 9.5, handPt.Y - 14.0), isStroked: true, isSmoothJoin: true);
            }
            dome.Freeze();
            dc.DrawGeometry(bodyGrad, canOutline, dome);

            Rect nozzleRect = new Rect(handPt.X - 3.5, handPt.Y - 25.0, 7.0, 6.0);
            dc.DrawRoundedRectangle(Brushes.White, canOutline, nozzleRect, 1.0, 1.0);
            dc.DrawEllipse(Brushes.Black, null, new Point(handPt.X + 2.0, handPt.Y - 22.0), 1.2, 1.2);

            if (_isSprayingMist)
            {
                double flicker = 0.8 + 0.2 * Math.Sin(idleTime * 48.0);
                SolidColorBrush mistBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(155 * flicker), _canColor.R, _canColor.G, _canColor.B));
                StreamGeometry cone = new StreamGeometry();
                using (StreamGeometryContext ctx = cone.Open())
                {
                    ctx.BeginFigure(new Point(handPt.X + 3.0, handPt.Y - 22.0), isFilled: true, isClosed: true);
                    ctx.LineTo(new Point(handPt.X + 34.0, handPt.Y - 34.0), isStroked: false, isSmoothJoin: false);
                    ctx.LineTo(new Point(handPt.X + 34.0, handPt.Y - 10.0), isStroked: false, isSmoothJoin: false);
                }
                cone.Freeze();
                dc.DrawGeometry(mistBrush, null, cone);
            }

            dc.Pop();
        }
    }
}

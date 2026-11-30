using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PaperClip.Annoyances
{
    internal sealed class JigsawPuzzleOverlayEffect : IOverlayEffect
    {
        private int _gridCols = 5;
        private int _gridRows = 3;

        private const double CutDuration = 0.65;
        private const double ScatterDuration = 1.15;
        private const double JumbledHoldDuration = 1.85;
        private const double ReassembleDuration = 1.35;
        private const double TotalDuration = CutDuration + ScatterDuration + JumbledHoldDuration + ReassembleDuration;

        private sealed class JigsawPiece
        {
            public StreamGeometry Geometry = null!;
            public Point Center;
            public Vector ScatterOffset;
            public double ScatterAngleDeg;
            public double ReassembleDelay;
            public bool SnapPlayed;
        }

        private readonly List<JigsawPiece> _pieces = new List<JigsawPiece>(24);
        private readonly Action _onSnapSound;
        private readonly SolidColorBrush _tableBgBrush;
        private readonly SolidColorBrush _shadowBrush;
        private readonly Pen _cutLinePen;
        private readonly Pen _bevelLightPen;

        private BitmapSource? _snapshot;
        private double _elapsed;
        private double _builtW;
        private double _builtH;
        private bool _isActive;

        public JigsawPuzzleOverlayEffect(Action onSnapSound)
        {
            _onSnapSound = onSnapSound;
            _tableBgBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(228, 28, 36, 46));
            _shadowBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(135, 0, 0, 0));
            _cutLinePen = OverlayDrawUtil.CreatePen(Color.FromArgb(220, 22, 24, 30), 2.0);
            _bevelLightPen = OverlayDrawUtil.CreatePen(Color.FromArgb(115, 255, 255, 255), 1.1);
        }

        public string EffectId => "JigsawPuzzle";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 86;

        public void BeginWithDesktopSnapshot(BitmapSource snapshot, double width, double height, Random rng)
        {
            Clear();
            _snapshot = snapshot;
            _builtW = width > 0 ? width : 1920.0;
            _builtH = height > 0 ? height : 1080.0;

            // Random jigsaw piece count: 4x3 big pieces, 5x3 classic, or 6x4 chaotic!
            (int cols, int rows)[] grids = { (4, 3), (5, 3), (5, 3), (6, 4) };
            var chosen = grids[rng.Next(grids.Length)];
            _gridCols = chosen.cols;
            _gridRows = chosen.rows;

            BuildInterlockingPieces(_builtW, _builtH, rng);

            _elapsed = 0.0;
            _isActive = true;
        }

        private void BuildInterlockingPieces(double width, double height, Random rng)
        {
            _pieces.Clear();

            double cw = width / _gridCols;
            double ch = height / _gridRows;

            // Random scatter pattern: 0 = outward burst, 1 = gravity pile at bottom, 2 = swirling vortex!
            int scatterMode = rng.Next(3);

            int[,] horizTabs = new int[_gridCols, _gridRows + 1];
            int[,] vertTabs = new int[_gridCols + 1, _gridRows];

            for (int r = 1; r < _gridRows; r++)
            {
                for (int c = 0; c < _gridCols; c++)
                {
                    horizTabs[c, r] = rng.Next(2) == 0 ? 1 : -1;
                }
            }

            for (int r = 0; r < _gridRows; r++)
            {
                for (int c = 1; c < _gridCols; c++)
                {
                    vertTabs[c, r] = rng.Next(2) == 0 ? 1 : -1;
                }
            }

            for (int r = 0; r < _gridRows; r++)
            {
                for (int c = 0; c < _gridCols; c++)
                {
                    double x0 = c * cw;
                    double y0 = r * ch;
                    double x1 = (c + 1) * cw;
                    double y1 = (r + 1) * ch;

                    StreamGeometry geom = BuildPieceGeometry(x0, y0, x1, y1, horizTabs[c, r], vertTabs[c + 1, r], horizTabs[c, r + 1], vertTabs[c, r]);

                    Point center = new Point((x0 + x1) * 0.5, (y0 + y1) * 0.5);
                    Point screenCenter = new Point(width * 0.5, height * 0.5);
                    Vector radial = center - screenCenter;
                    if (radial.Length < 10.0)
                    {
                        radial = new Vector((rng.NextDouble() - 0.5) * 100.0, (rng.NextDouble() - 0.5) * 100.0);
                    }
                    radial.Normalize();

                    Vector offset;
                    if (scatterMode == 1)
                    {
                        // Gravity pile: pieces tumble down toward the bottom of the monitor!
                        double targetY = height - ch * 0.65 - rng.NextDouble() * ch * 0.65;
                        offset = new Vector((rng.NextDouble() - 0.5) * 240.0, Math.Max(30.0, targetY - center.Y));
                    }
                    else if (scatterMode == 2)
                    {
                        // Swirling tangential vortex!
                        Vector tangent = new Vector(-radial.Y, radial.X);
                        offset = tangent * (90.0 + rng.NextDouble() * 110.0) + radial * 45.0;
                    }
                    else
                    {
                        double pushDist = 55.0 + rng.NextDouble() * 115.0;
                        offset = new Vector(
                            radial.X * pushDist + (rng.NextDouble() - 0.5) * 150.0,
                            radial.Y * pushDist + (rng.NextDouble() - 0.5) * 110.0);
                    }

                    double clampedDx = Math.Max(-x0 * 0.70, Math.Min((width - x1) * 0.70, offset.X));
                    double clampedDy = Math.Max(-y0 * 0.70, Math.Min((height - y1) * 0.78, offset.Y));

                    _pieces.Add(new JigsawPiece
                    {
                        Geometry = geom,
                        Center = center,
                        ScatterOffset = new Vector(clampedDx, clampedDy),
                        ScatterAngleDeg = (rng.NextDouble() - 0.5) * (scatterMode == 2 ? 95.0 : 62.0),
                        ReassembleDelay = rng.NextDouble() * 0.42,
                        SnapPlayed = false
                    });
                }
            }
        }

        private static StreamGeometry BuildPieceGeometry(
            double x0, double y0, double x1, double y1,
            int topTab, int rightTab, int bottomTab, int leftTab)
        {
            double w = x1 - x0;
            double h = y1 - y0;
            double tabSize = Math.Min(w, h) * 0.17;

            StreamGeometry geom = new StreamGeometry();
            using (StreamGeometryContext ctx = geom.Open())
            {
                ctx.BeginFigure(new Point(x0, y0), isFilled: true, isClosed: true);

                // Top edge: left -> right (outward normal is -Y; positive topTab bulges upward/downward consistently)
                AppendJigsawEdge(ctx, new Point(x0, y0), new Point(x1, y0), topTab * tabSize);
                // Right edge: top -> bottom
                AppendJigsawEdge(ctx, new Point(x1, y0), new Point(x1, y1), rightTab * tabSize);
                // Bottom edge: right -> left (invert sign so shared edge matches!)
                AppendJigsawEdge(ctx, new Point(x1, y1), new Point(x0, y1), -bottomTab * tabSize);
                // Left edge: bottom -> top (invert sign so shared edge matches!)
                AppendJigsawEdge(ctx, new Point(x0, y1), new Point(x0, y0), -leftTab * tabSize);
            }
            geom.Freeze();
            return geom;
        }

        private static void AppendJigsawEdge(StreamGeometryContext ctx, Point start, Point end, double tabHeight)
        {
            if (Math.Abs(tabHeight) < 0.5)
            {
                ctx.LineTo(end, isStroked: true, isSmoothJoin: false);
                return;
            }

            Vector dir = end - start;
            double len = dir.Length;
            Vector u = dir / len;
            Vector n = new Vector(-u.Y, u.X); // perpendicular normal

            Point P(double along, double across) => start + u * (len * along) + n * (tabHeight * across);

            // Classic curved interlocking jigsaw tab/blank knob!
            ctx.BezierTo(P(0.18, 0.0), P(0.36, -0.18), P(0.38, 0.20), isStroked: true, isSmoothJoin: true);
            ctx.BezierTo(P(0.40, 0.62), P(0.30, 1.02), P(0.50, 1.02), isStroked: true, isSmoothJoin: true);
            ctx.BezierTo(P(0.70, 1.02), P(0.60, 0.62), P(0.62, 0.20), isStroked: true, isSmoothJoin: true);
            ctx.BezierTo(P(0.64, -0.18), P(0.82, 0.0), end, isStroked: true, isSmoothJoin: true);
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            // Fire crisp snap sounds as pieces click back home during reassembly!
            double reassembleStart = CutDuration + ScatterDuration + JumbledHoldDuration;
            if (_elapsed >= reassembleStart)
            {
                double reT = _elapsed - reassembleStart;
                int snapsThisFrame = 0;
                for (int i = 0; i < _pieces.Count; i++)
                {
                    JigsawPiece piece = _pieces[i];
                    if (!piece.SnapPlayed && reT >= piece.ReassembleDelay + 0.82)
                    {
                        piece.SnapPlayed = true;
                        if (snapsThisFrame < 2)
                        {
                            _onSnapSound();
                            snapsThisFrame++;
                        }
                    }
                }
            }

            if (_elapsed >= TotalDuration)
            {
                _isActive = false;
            }

            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive || _snapshot == null || _pieces.Count == 0)
            {
                return;
            }

            double t = _elapsed;
            double reassembleStart = CutDuration + ScatterDuration + JumbledHoldDuration;

            // Tabletop felt backdrop fades in as the jigsaw pieces lift and scatter
            double scatterBgAlpha = 0.0;
            if (t >= CutDuration && t < CutDuration + ScatterDuration)
            {
                scatterBgAlpha = OverlayDrawUtil.SmoothStep((t - CutDuration) / ScatterDuration);
            }
            else if (t >= CutDuration + ScatterDuration && t < reassembleStart)
            {
                scatterBgAlpha = 1.0;
            }
            else if (t >= reassembleStart)
            {
                scatterBgAlpha = 1.0 - OverlayDrawUtil.SmoothStep((t - reassembleStart) / ReassembleDuration);
            }

            if (scatterBgAlpha > 0.01)
            {
                dc.PushOpacity(scatterBgAlpha);
                dc.DrawRectangle(_tableBgBrush, null, new Rect(0.0, 0.0, width, height));
                dc.Pop();
            }

            double cutAlpha = t < CutDuration ? OverlayDrawUtil.SmoothStep(t / CutDuration) : 1.0;

            for (int i = 0; i < _pieces.Count; i++)
            {
                JigsawPiece piece = _pieces[i];
                double factor;
                if (t < CutDuration)
                {
                    factor = 0.0;
                }
                else if (t < CutDuration + ScatterDuration)
                {
                    factor = OverlayDrawUtil.SmoothStep((t - CutDuration) / ScatterDuration);
                }
                else if (t < reassembleStart)
                {
                    // Gentle playful drift while scattered
                    double drift = Math.Sin((t - CutDuration - ScatterDuration) * 2.2 + i * 0.9) * 0.04;
                    factor = 1.0 + drift;
                }
                else
                {
                    double localRe = Math.Max(0.0, (t - reassembleStart - piece.ReassembleDelay) / Math.Max(0.25, ReassembleDuration - piece.ReassembleDelay));
                    factor = 1.0 - OverlayDrawUtil.SmoothStep(localRe);
                }

                double dx = piece.ScatterOffset.X * factor;
                double dy = piece.ScatterOffset.Y * factor;
                double angle = piece.ScatterAngleDeg * factor;

                dc.PushTransform(new TranslateTransform(dx, dy));
                dc.PushTransform(new RotateTransform(angle, piece.Center.X, piece.Center.Y));

                // Soft lifted drop shadow when scattered
                if (factor > 0.03)
                {
                    dc.PushTransform(new TranslateTransform(6.0 * factor, 9.0 * factor));
                    dc.DrawGeometry(_shadowBrush, null, piece.Geometry);
                    dc.Pop();
                }

                // Clip the live desktop screenshot cleanly inside the exact interlocking jigsaw piece!
                dc.PushClip(piece.Geometry);
                dc.DrawImage(_snapshot, new Rect(0.0, 0.0, _builtW, _builtH));
                dc.Pop();

                // Crisp jigsaw cut line & subtle cardboard edge sheen
                if (cutAlpha > 0.02)
                {
                    dc.PushOpacity(cutAlpha);
                    dc.DrawGeometry(null, _cutLinePen, piece.Geometry);
                    dc.DrawGeometry(null, _bevelLightPen, piece.Geometry);
                    dc.Pop();
                }

                dc.Pop();
                dc.Pop();
            }
        }

        public void Clear()
        {
            _pieces.Clear();
            _snapshot = null;
            _elapsed = 0.0;
            _isActive = false;
        }
    }

    internal sealed class JigsawPuzzleScatterAnnoyance : IAnnoyanceModule
    {
        private JigsawPuzzleOverlayEffect? _effect;

        public string Id => "JigsawPuzzleScatter";
        public string MenuTitle => "Screen Jigsaw Puzzle Scatter";
        public string ToggleTitle => "Screen Jigsaw Puzzle Scatter";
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

            BitmapSource? snapshot = SlidingPuzzleOverlayEffect.CaptureOverlayMonitorSnapshot(ctx);
            if (snapshot == null)
            {
                return false;
            }

            double ow = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double oh = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            _effect = new JigsawPuzzleOverlayEffect(() => ctx.Sounds.PlayJigsawSnap());
            _effect.BeginWithDesktopSnapshot(snapshot, ow, oh, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            ctx.Sounds.PlayJigsawSnap();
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
                    "Nothing cures a slow afternoon like turning your desktop into a 15-piece jigsaw puzzle! Good thing I remembered where the corner pieces go!",
                    "Put my screen back!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("JigsawPuzzle");
            _effect = null;
        }
    }
}

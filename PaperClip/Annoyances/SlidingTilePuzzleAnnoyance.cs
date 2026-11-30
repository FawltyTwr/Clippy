using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Point = System.Windows.Point;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Brushes = System.Windows.Media.Brushes;

namespace PaperClip.Annoyances
{
    internal sealed class SlidingPuzzleOverlayEffect : IOverlayEffect
    {
        private int _gridCols = 4;
        private int _gridRows = 4;
        private int _tileCount = 16;

        private readonly struct SlideMove
        {
            public readonly int FromCell;
            public readonly int ToCell;
            public SlideMove(int fromCell, int toCell)
            {
                FromCell = fromCell;
                ToCell = toCell;
            }
        }

        private CroppedBitmap?[] _tileBitmaps = Array.Empty<CroppedBitmap?>();
        private int[] _board = Array.Empty<int>(); // board[cellIndex] = tileId (-1 for empty slot)
        private readonly List<SlideMove> _moveQueue = new List<SlideMove>(64);
        private readonly Action _onSlideSound;

        private readonly SolidColorBrush _trayBgBrush;
        private readonly Pen _tileBorderPen;
        private readonly Pen _tileHighlightPen;

        private int _emptyCell;
        private int _moveIndex;
        private int _shuffleMoveCount;
        private double _moveElapsed;
        private double _moveDuration = 0.14;
        private double _pauseRemaining;
        private bool _isActive;
        private bool _isFinished;

        public SlidingPuzzleOverlayEffect(Action onSlideSound)
        {
            _onSlideSound = onSlideSound;
            _trayBgBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(245, 22, 26, 34));
            _tileBorderPen = OverlayDrawUtil.CreatePen(Color.FromArgb(215, 16, 18, 24), 2.2);
            _tileHighlightPen = OverlayDrawUtil.CreatePen(Color.FromArgb(110, 255, 255, 255), 1.3);
        }

        public string EffectId => "SlidingTilePuzzle";
        public bool IsActive => _isActive;
        public bool IsFinished => _isFinished;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 85;

        public bool BeginWithDesktopSnapshot(BitmapSource snapshot, Random rng)
        {
            Clear();

            // Random puzzle density: 3x3 chunky, 4x4 classic 15-puzzle, or 5x4 chaotic!
            (int cols, int rows)[] grids = { (3, 3), (4, 4), (4, 4), (5, 4) };
            var chosenGrid = grids[rng.Next(grids.Length)];
            _gridCols = chosenGrid.cols;
            _gridRows = chosenGrid.rows;
            _tileCount = _gridCols * _gridRows;
            _tileBitmaps = new CroppedBitmap?[_tileCount];
            _board = new int[_tileCount];

            // Random starting empty corner (TL, TR, BL, or BR)
            int[] corners = { 0, _gridCols - 1, (_gridRows - 1) * _gridCols, _tileCount - 1 };
            _emptyCell = corners[rng.Next(corners.Length)];

            int pxW = snapshot.PixelWidth;
            int pxH = snapshot.PixelHeight;
            int cellW = pxW / _gridCols;
            int cellH = pxH / _gridRows;
            if (cellW < 8 || cellH < 8)
            {
                return false;
            }

            for (int row = 0; row < _gridRows; row++)
            {
                for (int col = 0; col < _gridCols; col++)
                {
                    int idx = row * _gridCols + col;
                    _board[idx] = idx;
                    if (idx == _emptyCell)
                    {
                        _board[idx] = -1;
                        _tileBitmaps[idx] = null;
                        continue;
                    }

                    int x = col * cellW;
                    int y = row * cellH;
                    int w = (col == _gridCols - 1) ? (pxW - x) : cellW;
                    int h = (row == _gridRows - 1) ? (pxH - y) : cellH;
                    CroppedBitmap crop = new CroppedBitmap(snapshot, new Int32Rect(x, y, w, h));
                    crop.Freeze();
                    _tileBitmaps[idx] = crop;
                }
            }

            BuildScrambleAndSolveMoves(rng, scrambleSteps: rng.Next(15, 25));

            _moveIndex = 0;
            _moveElapsed = 0.0;
            _moveDuration = 0.135;
            _pauseRemaining = 0.0;
            _isFinished = false;
            _isActive = true;
            return true;
        }

        private void BuildScrambleAndSolveMoves(Random rng, int scrambleSteps)
        {
            _moveQueue.Clear();
            List<SlideMove> forward = new List<SlideMove>(scrambleSteps);
            int simEmpty = _emptyCell;
            int prevEmpty = -1;

            int[] neighbors = new int[4];
            for (int step = 0; step < scrambleSteps; step++)
            {
                int er = simEmpty / _gridCols;
                int ec = simEmpty % _gridCols;
                int count = 0;
                if (er > 0) neighbors[count++] = (er - 1) * _gridCols + ec;
                if (er < _gridRows - 1) neighbors[count++] = (er + 1) * _gridCols + ec;
                if (ec > 0) neighbors[count++] = er * _gridCols + (ec - 1);
                if (ec < _gridCols - 1) neighbors[count++] = er * _gridCols + (ec + 1);

                int chosen = neighbors[rng.Next(count)];
                if (chosen == prevEmpty && count > 1)
                {
                    for (int n = 0; n < count; n++)
                    {
                        if (neighbors[n] != prevEmpty)
                        {
                            chosen = neighbors[n];
                            break;
                        }
                    }
                }

                forward.Add(new SlideMove(chosen, simEmpty));
                prevEmpty = simEmpty;
                simEmpty = chosen;
            }

            _shuffleMoveCount = forward.Count;
            _moveQueue.AddRange(forward);

            for (int i = forward.Count - 1; i >= 0; i--)
            {
                _moveQueue.Add(new SlideMove(forward[i].ToCell, forward[i].FromCell));
            }
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;

            if (_pauseRemaining > 0.0)
            {
                _pauseRemaining -= dt;
                return true;
            }

            if (_moveIndex >= _moveQueue.Count)
            {
                _isActive = false;
                _isFinished = true;
                return true;
            }

            _moveElapsed += dt;
            if (_moveElapsed >= _moveDuration)
            {
                // Commit the completed tile slide
                SlideMove m = _moveQueue[_moveIndex];
                _board[m.ToCell] = _board[m.FromCell];
                _board[m.FromCell] = -1;
                _emptyCell = m.FromCell;

                _moveIndex++;
                _moveElapsed = 0.0;

                if (_moveIndex == _shuffleMoveCount)
                {
                    // Brief comedic pause showing off the scrambled desktop before solving back!
                    _pauseRemaining = 1.35;
                    _moveDuration = 0.085;
                }
                else if (_moveIndex < _moveQueue.Count)
                {
                    _onSlideSound();
                }
                else
                {
                    _isActive = false;
                    _isFinished = true;
                }
            }

            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            // Dark recessed puzzle tray behind the sliding tiles
            dc.DrawRectangle(_trayBgBrush, null, new Rect(0.0, 0.0, width, height));

            double cellW = width / _gridCols;
            double cellH = height / _gridRows;
            const double gap = 3.0;

            bool hasActiveSlide = _pauseRemaining <= 0.0 && _moveIndex < _moveQueue.Count;
            SlideMove activeMove = hasActiveSlide ? _moveQueue[_moveIndex] : default;
            double slideT = hasActiveSlide ? OverlayDrawUtil.SmoothStep(_moveElapsed / _moveDuration) : 0.0;

            for (int cell = 0; cell < _tileCount; cell++)
            {
                int tileId = _board[cell];
                if (tileId < 0) continue;

                CroppedBitmap? bmp = _tileBitmaps[tileId];
                if (bmp == null) continue;

                double col = cell % _gridCols;
                double row = cell / _gridCols;

                if (hasActiveSlide && cell == activeMove.FromCell)
                {
                    double toCol = activeMove.ToCell % _gridCols;
                    double toRow = activeMove.ToCell / _gridCols;
                    col += (toCol - col) * slideT;
                    row += (toRow - row) * slideT;
                }

                Rect tileRect = new Rect(
                    col * cellW + gap,
                    row * cellH + gap,
                    Math.Max(2.0, cellW - gap * 2.0),
                    Math.Max(2.0, cellH - gap * 2.0));

                dc.DrawImage(bmp, tileRect);
                dc.DrawRectangle(null, _tileBorderPen, tileRect);
                dc.DrawLine(_tileHighlightPen, tileRect.TopLeft, tileRect.TopRight);
                dc.DrawLine(_tileHighlightPen, tileRect.TopLeft, tileRect.BottomLeft);
            }
        }

        public void Clear()
        {
            Array.Clear(_tileBitmaps, 0, _tileBitmaps.Length);
            _moveQueue.Clear();
            _moveIndex = 0;
            _moveElapsed = 0.0;
            _pauseRemaining = 0.0;
            _isActive = false;
            _isFinished = false;
        }

        internal static BitmapSource? CaptureOverlayMonitorSnapshot(AnnoyanceContext ctx)
        {
            try
            {
                DpiScale dpi = ctx.GetDpi();
                double sx = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
                double sy = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;

                double ow = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                double oh = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

                int physX = (int)Math.Round(ctx.Overlay.Left * sx);
                int physY = (int)Math.Round(ctx.Overlay.Top * sy);
                int physW = Math.Max(64, (int)Math.Round(ow * sx));
                int physH = Math.Max(64, (int)Math.Round(oh * sy));

                using Bitmap bmp = new Bitmap(physW, physH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(physX, physY, 0, 0, new System.Drawing.Size(physW, physH), CopyPixelOperation.SourceCopy);
                }

                BitmapData data = bmp.LockBits(
                    new Rectangle(0, 0, physW, physH),
                    ImageLockMode.ReadOnly,
                    System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                try
                {
                    BitmapSource source = BitmapSource.Create(
                        physW,
                        physH,
                        96.0,
                        96.0,
                        PixelFormats.Bgra32,
                        null,
                        data.Scan0,
                        data.Stride * physH,
                        data.Stride);
                    source.Freeze();
                    return source;
                }
                finally
                {
                    bmp.UnlockBits(data);
                }
            }
            catch
            {
                return null;
            }
        }
    }

    internal sealed class SlidingTilePuzzleAnnoyance : IAnnoyanceModule
    {
        private SlidingPuzzleOverlayEffect? _effect;

        public string Id => "SlidingTilePuzzle";
        public string MenuTitle => "Screen Sliding Tile Puzzle";
        public string ToggleTitle => "Screen Sliding Tile Puzzle";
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

            _effect = new SlidingPuzzleOverlayEffect(() => ctx.Sounds.PlayPuzzleSlide());
            if (!_effect.BeginWithDesktopSnapshot(snapshot, ctx.Rng))
            {
                _effect = null;
                return false;
            }

            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            ctx.Sounds.PlayPuzzleSlide();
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
                    "Got a bit bored watching you work, so I turned your desktop into a 15-puzzle! Don't worry — I slid all your windows back into the right squares... mostly!",
                    "Leave my screen alone!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("SlidingTilePuzzle");
            _effect = null;
        }
    }
}

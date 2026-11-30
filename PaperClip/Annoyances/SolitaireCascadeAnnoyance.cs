using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class SolitaireCascadeEffect : IOverlayEffect
    {
        private readonly struct StampedCard
        {
            public double X { get; }
            public double Y { get; }
            public int FaceIndex { get; }
            public StampedCard(double x, double y, int faceIndex) { X = x; Y = y; FaceIndex = faceIndex; }
        }

        private sealed class FlyingCard
        {
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public int FaceIndex;
            public double TrailSampleTimer;
        }

        private const double CardWidth = 72.0;
        private const double CardHeight = 98.0;
        private const int MaxStampedTrailCards = 220;
        private const double TotalDuration = 8.8;

        private static readonly DrawingGroup[] CachedCardFaces = BuildCachedCardFaces();
        private readonly List<StampedCard> _trail = new List<StampedCard>(MaxStampedTrailCards + 8);
        private readonly Random _rng = new Random();
        private readonly Action _onBounceSound;
        private FlyingCard? _activeCard;
        private double _elapsed;
        private int _cardsLaunched;
        private double _bounceCooldown;

        public SolitaireCascadeEffect(Action onBounceSound)
        {
            _onBounceSound = onBounceSound;
            SpawnNextCard(SystemParameters.WorkArea.Width);
        }

        public string EffectId => "SolitaireCascade";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 60;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            if (_bounceCooldown > 0.0)
            {
                _bounceCooldown -= dt;
            }

            if (_elapsed >= TotalDuration)
            {
                Clear();
                return true;
            }

            if (_activeCard == null)
            {
                if (_elapsed < TotalDuration - 1.1)
                {
                    SpawnNextCard(width);
                }
                return true;
            }

            const double gravity = 1480.0;
            _activeCard.Vy += gravity * dt;
            _activeCard.X += _activeCard.Vx * dt;
            _activeCard.Y += _activeCard.Vy * dt;

            double floorY = height - CardHeight - 4.0;
            if (_activeCard.Y >= floorY && _activeCard.Vy > 0.0)
            {
                _activeCard.Y = floorY;
                _activeCard.Vy = -Math.Abs(_activeCard.Vy) * 0.83;
                if (Math.Abs(_activeCard.Vy) < 190.0)
                {
                    _activeCard.Vy = -320.0;
                }

                if (_bounceCooldown <= 0.0)
                {
                    _bounceCooldown = 0.09;
                    _onBounceSound();
                }
            }

            _activeCard.TrailSampleTimer += dt;
            if (_activeCard.TrailSampleTimer >= 0.028)
            {
                _activeCard.TrailSampleTimer = 0.0;
                if (_trail.Count >= MaxStampedTrailCards)
                {
                    _trail.RemoveAt(0);
                }
                _trail.Add(new StampedCard(_activeCard.X, _activeCard.Y, _activeCard.FaceIndex));
            }

            if (_activeCard.X < -CardWidth - 20.0 || _activeCard.X > width + 20.0)
            {
                if (_elapsed < TotalDuration - 1.0)
                {
                    SpawnNextCard(width);
                }
                else
                {
                    _activeCard = null;
                }
            }

            return true;
        }

        private void SpawnNextCard(double width)
        {
            int slot = _cardsLaunched % 4;
            double startX = width * (0.24 + slot * 0.16);
            double dir = (_cardsLaunched % 2 == 0) ? -1.0 : 1.0;
            _activeCard = new FlyingCard
            {
                X = startX,
                Y = 34.0,
                Vx = dir * (240.0 + _rng.NextDouble() * 155.0),
                Vy = -80.0 + _rng.NextDouble() * 140.0,
                FaceIndex = _cardsLaunched % CachedCardFaces.Length,
                TrailSampleTimer = 0.0
            };
            _cardsLaunched++;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double fadeOpacity = 1.0;
            double fadeStart = TotalDuration - 0.85;
            if (_elapsed > fadeStart)
            {
                fadeOpacity = Math.Max(0.0, (TotalDuration - _elapsed) / 0.85);
            }

            if (fadeOpacity < 0.999)
            {
                dc.PushOpacity(fadeOpacity);
            }

            for (int i = 0; i < _trail.Count; i++)
            {
                StampedCard c = _trail[i];
                dc.PushTransform(new TranslateTransform(c.X, c.Y));
                dc.DrawDrawing(CachedCardFaces[c.FaceIndex]);
                dc.Pop();
            }

            if (_activeCard != null)
            {
                dc.PushTransform(new TranslateTransform(_activeCard.X, _activeCard.Y));
                dc.DrawDrawing(CachedCardFaces[_activeCard.FaceIndex]);
                dc.Pop();
            }

            if (fadeOpacity < 0.999)
            {
                dc.Pop();
            }
        }

        public void Clear()
        {
            _elapsed = TotalDuration + 1.0;
            _activeCard = null;
            _trail.Clear();
        }

        private static DrawingGroup[] BuildCachedCardFaces()
        {
            (string Rank, string Suit, bool IsRed)[] specs =
            {
                ("K", "♠", false), ("Q", "♥", true), ("J", "♣", false), ("A", "♦", true),
                ("K", "♥", true), ("Q", "♠", false), ("J", "♦", true), ("A", "♣", false)
            };

            Pen cardBorderPen = OverlayDrawUtil.CreatePen(Color.FromRgb(18, 18, 18), 1.4);
            SolidColorBrush redSuitBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(208, 22, 22));
            SolidColorBrush blackSuitBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(16, 16, 20));
            SolidColorBrush courtGoldBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 248, 214));
            Pen courtFramePen = OverlayDrawUtil.CreatePen(Color.FromRgb(48, 86, 168), 1.1);
            Typeface rankTypeface = new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            Typeface suitTypeface = new Typeface(new FontFamily("Segoe UI Symbol"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

            DrawingGroup[] result = new DrawingGroup[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                Brush ink = spec.IsRed ? redSuitBrush : blackSuitBrush;
                DrawingGroup group = new DrawingGroup();
                using (DrawingContext dc = group.Open())
                {
                    dc.DrawRoundedRectangle(Brushes.White, cardBorderPen, new Rect(0, 0, CardWidth, CardHeight), 4.0, 4.0);
                    dc.DrawRectangle(courtGoldBrush, courtFramePen, new Rect(14.0, 18.0, CardWidth - 28.0, CardHeight - 36.0));

                    FormattedText topRank = new FormattedText(spec.Rank, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, rankTypeface, 13.5, ink, 1.0);
                    dc.DrawText(topRank, new Point(5.0, 3.0));
                    FormattedText topSuit = new FormattedText(spec.Suit, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, suitTypeface, 12.0, ink, 1.0);
                    dc.DrawText(topSuit, new Point(4.5, 16.5));
                    FormattedText centerSuit = new FormattedText(spec.Suit, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, suitTypeface, 30.0, ink, 1.0);
                    dc.DrawText(centerSuit, new Point((CardWidth - centerSuit.Width) * 0.5, (CardHeight - centerSuit.Height) * 0.5 - 2.0));

                    dc.PushTransform(new RotateTransform(180.0, CardWidth * 0.5, CardHeight * 0.5));
                    dc.DrawText(topRank, new Point(5.0, 3.0));
                    dc.DrawText(topSuit, new Point(4.5, 16.5));
                    dc.Pop();
                }
                group.Freeze();
                result[i] = group;
            }
            return result;
        }
    }

    internal sealed class SolitaireCascadeAnnoyance : IAnnoyanceModule
    {
        public string Id => "SolitaireCascade";
        public string MenuTitle => "Windows Solitaire Victory Cascade";
        public string ToggleTitle => "Windows Solitaire Victory Cascade";
        public AnnoyanceCategory Category => AnnoyanceCategory.Retro90s;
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
            ctx.PrepareOverlayOnCurrentMonitor();
            ctx.Overlay.Canvas.AddOrReplaceEffect(new SolitaireCascadeEffect(() => ctx.Sounds.PlaySolitaireBounce()));
            ctx.Sounds.PlayEntranceBoing();

            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.ShowFollowUpQuip(
                "CONGRATULATIONS!! You've officially completed Work for today!! Cue the Windows 95 Solitaire victory cards!",
                "I'm NOT done yet!");
            return false;
        }

        public bool Step(double dt, AnnoyanceContext ctx) => false;
        public void Stop(AnnoyanceContext ctx) => ctx.Overlay.Canvas.RemoveEffect("SolitaireCascade");
    }
}

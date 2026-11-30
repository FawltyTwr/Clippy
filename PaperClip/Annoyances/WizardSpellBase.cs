using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Shared base class for all Wizard Clippy spells: equips Clippy with a randomized starry pointy
    /// wizard hat, flowing Gandalf-style white beard, and sparking magic wand in his corner,
    /// handles the dramatic spell-cast windup &amp; wand wave, then runs the concrete spell effect.
    /// </summary>
    internal abstract class WizardSpellAnnoyanceBase : IAnnoyanceModule
    {
        private static readonly (Color HatLight, Color HatDark, Color BandGold)[] WizardPalettes =
        {
            (Color.FromRgb(42, 72, 178), Color.FromRgb(18, 28, 86), Color.FromRgb(255, 212, 64)),    // Classic Midnight Starry Blue
            (Color.FromRgb(138, 48, 198), Color.FromRgb(64, 18, 108), Color.FromRgb(255, 222, 82)),  // Royal Arcane Purple
            (Color.FromRgb(32, 146, 92), Color.FromRgb(14, 68, 42), Color.FromRgb(248, 206, 72)),    // Emerald Sorcerer Green
            (Color.FromRgb(188, 36, 56), Color.FromRgb(92, 14, 24), Color.FromRgb(255, 216, 78))     // Crimson Battlemage Red
        };

        private Color _hatLight = WizardPalettes[0].HatLight;
        private Color _hatDark = WizardPalettes[0].HatDark;
        private Color _starGold = WizardPalettes[0].BandGold;
        private double _elapsed;
        private bool _spellFired;
        protected bool ShowUmbrella { get; set; }
        protected Color UmbrellaColor { get; set; } = Color.FromRgb(236, 62, 86);

        public abstract string Id { get; }
        public abstract string MenuTitle { get; }
        public virtual string ToggleTitle => MenuTitle;
        public AnnoyanceCategory Category => AnnoyanceCategory.WizardSpells;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        protected abstract string Incantation { get; }
        protected abstract string FollowUpQuip { get; }
        protected virtual string FollowUpButton => "Undo that spell!";
        protected virtual bool OverlayAboveClippy => true;
        protected virtual double CastDelaySeconds => 0.72;

        protected abstract void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt);
        protected abstract bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx);
        protected abstract void OnStopSpell(AnnoyanceContext ctx);

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank)
            {
                return false;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor(overlayAboveClippy: OverlayAboveClippy);

            var pal = WizardPalettes[ctx.Rng.Next(WizardPalettes.Length)];
            _hatLight = pal.HatLight;
            _hatDark = pal.HatDark;
            _starGold = pal.BandGold;

            _elapsed = 0.0;
            _spellFired = false;
            ShowUmbrella = false;

            ctx.Clippy.SetTapPose(1.06, 0.85, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawWizardCostumeAndWand;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;

            // Announce the ridiculous Latin-ish incantation briefly in a buttonless bubble!
            ctx.EnsureBubbleOnScreen();
            ctx.Bubble.ShowQuip(Incantation, showButton: false);
            ctx.Sounds.PlayWizardWandCast();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;

            if (!_spellFired)
            {
                // Dramatic wizard wand wind-up & flourish!
                double p = Math.Min(1.0, _elapsed / CastDelaySeconds);
                double wave = Math.Sin(p * Math.PI * 2.0);
                ctx.Clippy.OverrideArmTipPoint = new Point(136.0 + wave * 18.0, 96.0 - Math.Sin(p * Math.PI) * 32.0);
                ctx.Clippy.AmbientTiltOffsetDeg = wave * 9.0;

                if (_elapsed >= CastDelaySeconds)
                {
                    _spellFired = true;
                    ctx.Bubble.HideBubble();
                    ctx.Clippy.OverrideArmTipPoint = new Point(146.0, 76.0);
                    ctx.Clippy.AmbientTiltOffsetDeg = 0.0;

                    Point wandScreenPx = ctx.Clippy.PointToScreen(new Point(168.0, 56.0));
                    Point wandOverlayPt = ctx.Overlay.Canvas.PointFromScreen(wandScreenPx);
                    OnCastSpell(ctx, wandOverlayPt);
                }
                return true;
            }

            double spellElapsed = _elapsed - CastDelaySeconds;
            bool keepGoing = StepActiveSpell(spellElapsed, dt, ctx);
            if (!keepGoing)
            {
                ctx.Clippy.ClearAmbientOverrides();
                ctx.Clippy.SetBouncePose(0.0, 1.0);
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(FollowUpQuip, FollowUpButton);
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ShowUmbrella = false;
            OnStopSpell(ctx);
            ctx.Clippy.ClearAmbientOverrides();
        }

        private void DrawWizardCostumeAndWand(DrawingContext dc, Point armTip)
        {
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(22, 24, 34), 1.45);

            // 1. Long flowing Gandalf/Merlin white beard tucked neatly below Clippy's googly eyes!
            LinearGradientBrush beardBrush = new LinearGradientBrush(
                Color.FromRgb(252, 252, 255),
                Color.FromRgb(210, 214, 226),
                new Point(0.5, 0.0),
                new Point(0.5, 1.0));
            beardBrush.Freeze();
            Pen beardRim = ClippyCanvas.CreateFrozenPen(Color.FromRgb(142, 148, 166), 1.2);

            double beardSway = Math.Sin(_elapsed * 3.5) * 2.5;
            StreamGeometry beard = new StreamGeometry();
            using (StreamGeometryContext ctx = beard.Open())
            {
                ctx.BeginFigure(new Point(66.0, 96.0), isFilled: true, isClosed: true);
                ctx.QuadraticBezierTo(new Point(86.0, 92.0), new Point(108.0, 98.0), isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(114.0, 124.0), new Point(104.0 + beardSway, 152.0), new Point(88.0 + beardSway * 1.4, 166.0), isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(70.0 + beardSway, 150.0), new Point(62.0, 122.0), new Point(66.0, 96.0), isStroked: true, isSmoothJoin: true);
            }
            beard.Freeze();
            dc.DrawGeometry(beardBrush, beardRim, beard);

            // Whiskery moustache curves
            Pen stachePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(186, 192, 208), 1.4);
            dc.DrawLine(stachePen, new Point(86.0, 102.0), new Point(74.0, 108.0));
            dc.DrawLine(stachePen, new Point(88.0, 102.0), new Point(100.0, 108.0));

            // 2. Classic tall crooked starry pointy wizard hat perched on Clippy's top arch!
            LinearGradientBrush hatBrush = new LinearGradientBrush(_hatLight, _hatDark, new Point(0.2, 0.0), new Point(0.8, 1.0));
            hatBrush.Freeze();
            SolidColorBrush goldBrush = OverlayDrawUtil.CreateBrush(_starGold);

            // Wide curved wizard brim
            dc.PushTransform(new RotateTransform(-8.0, 88.0, 44.0));
            dc.DrawEllipse(hatBrush, outline, new Point(88.0, 44.0), 42.0, 10.5);

            // Tall crooked cone spire
            StreamGeometry cone = new StreamGeometry();
            using (StreamGeometryContext ctx = cone.Open())
            {
                ctx.BeginFigure(new Point(61.0, 43.0), isFilled: true, isClosed: true);
                ctx.BezierTo(new Point(68.0, 12.0), new Point(84.0, -8.0), new Point(106.0, -14.0), isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(98.0, 8.0), new Point(106.0, 26.0), new Point(114.0, 43.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(88.0, 48.0), new Point(61.0, 43.0), isStroked: true, isSmoothJoin: true);
            }
            cone.Freeze();
            dc.DrawGeometry(hatBrush, outline, cone);

            // Gold ribbon band + tiny golden stars & crescent moon!
            dc.DrawRoundedRectangle(goldBrush, null, new Rect(64.0, 35.0, 47.0, 5.5), 2.0, 2.0);
            DrawTinyStar(dc, new Point(82.0, 18.0), 4.6, goldBrush);
            DrawTinyStar(dc, new Point(98.0, 24.0), 3.4, goldBrush);
            DrawTinyStar(dc, new Point(92.0, 4.0), 3.2, goldBrush);
            dc.Pop();

            // 3. Gnarled magic wand with glowing sparkling star tip (or tiny umbrella during Tempestus!)
            if (ShowUmbrella)
            {
                Pen handlePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(112, 72, 34), 2.4);
                dc.DrawLine(handlePen, new Point(armTip.X, armTip.Y + 4.0), new Point(96.0, 6.0));
                StreamGeometry canopy = new StreamGeometry();
                using (StreamGeometryContext ctx = canopy.Open())
                {
                    ctx.BeginFigure(new Point(46.0, 18.0), isFilled: true, isClosed: true);
                    ctx.QuadraticBezierTo(new Point(96.0, -26.0), new Point(146.0, 18.0), isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(120.0, 10.0), new Point(96.0, 18.0), isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(72.0, 10.0), new Point(46.0, 18.0), isStroked: true, isSmoothJoin: true);
                }
                canopy.Freeze();
                dc.DrawGeometry(OverlayDrawUtil.CreateBrush(UmbrellaColor), outline, canopy);
            }
            else
            {
                Point wandEnd = new Point(armTip.X + 26.0, armTip.Y - 22.0);
                Pen wandWood = ClippyCanvas.CreateFrozenPen(Color.FromRgb(108, 64, 28), 3.6);
                dc.DrawLine(wandWood, new Point(armTip.X - 6.0, armTip.Y + 5.0), wandEnd);

                // Blazing golden magic glow + sparkling star at the wand tip!
                double glowPulse = 0.75 + 0.25 * Math.Sin(_elapsed * 18.0);
                RadialGradientBrush tipAura = new RadialGradientBrush(
                    Color.FromArgb((byte)(235 * glowPulse), 255, 250, 180),
                    Color.FromArgb(0, _hatLight.R, _hatLight.G, _hatLight.B));
                tipAura.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(175 * glowPulse), _starGold.R, _starGold.G, _starGold.B), 0.50));
                tipAura.Freeze();
                dc.DrawEllipse(tipAura, null, wandEnd, 14.0 * glowPulse, 14.0 * glowPulse);
                DrawTinyStar(dc, wandEnd, 5.8 * glowPulse, Brushes.White);
            }
        }

        internal static void DrawTinyStar(DrawingContext dc, Point center, double r, Brush fill)
        {
            double inner = r * 0.42;
            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext ctx = g.Open())
            {
                for (int i = 0; i < 10; i++)
                {
                    double rad = (i % 2 == 0) ? r : inner;
                    double a = -Math.PI * 0.5 + i * (Math.PI / 5.0);
                    Point pt = new Point(center.X + Math.Cos(a) * rad, center.Y + Math.Sin(a) * rad);
                    if (i == 0) ctx.BeginFigure(pt, isFilled: true, isClosed: true);
                    else ctx.LineTo(pt, isStroked: false, isSmoothJoin: false);
                }
            }
            g.Freeze();
            dc.DrawGeometry(fill, null, g);
        }
    }
}

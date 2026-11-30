using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class FireworksOverlayEffect : IOverlayEffect
    {
        private sealed class GroundLauncher
        {
            public double X;
            public double BaseY;
            public bool IsRocket;
            public Color PrimaryColor;
            public Color SecondaryColor;
            public bool IsLit;
            public bool HasLaunched;
            public double FuseTotalDuration;
            public double FuseRemaining;
            public double FuseSparkAccum;
            public int BonusRocketVolleys;
            public double NextVolleyDelay;
            public double FountainBurnRemaining;
            public double FountainEmitAccum;
        }

        private sealed class ActiveRocket
        {
            public double X, Y, PrevX, PrevY, Vx, Vy, TargetBurstY, TrailEmitAccum;
            public Color PrimaryColor, SecondaryColor;
        }

        private sealed class Spark
        {
            public double X, Y, PrevX, PrevY, Vx, Vy, Gravity, Drag, Life, MaxLife, Size;
            public Color Color;
            public bool Twinkle;
        }

        private sealed class BurstFlash
        {
            public double X, Y, Life, MaxLife, MaxRadius;
            public Color Color;
        }

        private static readonly (Color Primary, Color Secondary)[] Palettes =
        {
            (Color.FromRgb(255, 215, 40), Color.FromRgb(255, 95, 30)),
            (Color.FromRgb(255, 46, 136), Color.FromRgb(255, 196, 235)),
            (Color.FromRgb(0, 232, 255), Color.FromRgb(185, 250, 255)),
            (Color.FromRgb(68, 255, 112), Color.FromRgb(235, 255, 120)),
            (Color.FromRgb(180, 88, 255), Color.FromRgb(255, 130, 255)),
            (Color.FromRgb(255, 56, 56), Color.FromRgb(255, 224, 96))
        };

        private readonly List<GroundLauncher> _launchers = new List<GroundLauncher>(12);
        private readonly List<ActiveRocket> _rockets = new List<ActiveRocket>(12);
        private readonly List<Spark> _sparks = new List<Spark>(512);
        private readonly List<BurstFlash> _flashes = new List<BurstFlash>(12);
        private readonly Random _rng = new Random();
        private readonly SoundEffects _sounds;
        private bool _active = true;
        private double _soundCooldown;

        public IReadOnlyList<Point> FusePoints { get; }

        public FireworksOverlayEffect(double width, double height, SoundEffects sounds)
        {
            _sounds = sounds;
            double groundY = height - 6.0;
            bool[] rocketPattern = { false, true, true, false, true, true, false, true, true, false, true, true };
            List<Point> fusePoints = new List<Point>(rocketPattern.Length);

            for (int i = 0; i < rocketPattern.Length; i++)
            {
                double frac = 0.07 + (0.86 * i / (rocketPattern.Length - 1));
                double x = width * frac;
                var palette = Palettes[(i + _rng.Next(Palettes.Length)) % Palettes.Length];
                double fuseDuration = 1.05 + _rng.NextDouble() * 1.35;

                _launchers.Add(new GroundLauncher
                {
                    X = x,
                    BaseY = groundY,
                    IsRocket = rocketPattern[i],
                    PrimaryColor = palette.Primary,
                    SecondaryColor = palette.Secondary,
                    FuseTotalDuration = fuseDuration,
                    FuseRemaining = fuseDuration,
                    BonusRocketVolleys = rocketPattern[i] ? (i % 2 == 0 ? 2 : 1) : 0
                });

                fusePoints.Add(new Point(x + 9.0, groundY - (rocketPattern[i] ? 24.0 : 22.0)));
            }

            FusePoints = fusePoints;
        }

        public string EffectId => "FireworksShow";
        public bool IsActive => _active;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 70;

        public void IgniteAt(int index)
        {
            if (index < 0 || index >= _launchers.Count)
            {
                return;
            }

            GroundLauncher l = _launchers[index];
            if (l.IsLit)
            {
                return;
            }

            l.IsLit = true;
            l.FuseRemaining = l.FuseTotalDuration;
            l.FuseSparkAccum = 0.0;

            if (_soundCooldown <= 0.0)
            {
                _soundCooldown = 0.14;
                _sounds.PlayFuseSizzle();
            }

            for (int k = 0; k < 10; k++)
            {
                double ang = -Math.PI * (0.15 + _rng.NextDouble() * 0.70);
                double spd = 65.0 + _rng.NextDouble() * 110.0;
                _sparks.Add(new Spark
                {
                    X = l.X + 9.0, Y = l.BaseY - 22.0,
                    PrevX = l.X + 9.0, PrevY = l.BaseY - 22.0,
                    Vx = Math.Cos(ang) * spd, Vy = Math.Sin(ang) * spd,
                    Gravity = 420.0, Drag = 0.96, Life = 0.0, MaxLife = 0.35 + _rng.NextDouble() * 0.22,
                    Size = 2.4, Color = Color.FromRgb(255, 232, 110)
                });
            }
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_active)
            {
                return false;
            }

            if (_soundCooldown > 0.0)
            {
                _soundCooldown -= dt;
            }

            bool anyLauncherActive = false;

            for (int i = 0; i < _launchers.Count; i++)
            {
                GroundLauncher l = _launchers[i];
                if (!l.IsLit)
                {
                    anyLauncherActive = true;
                    continue;
                }

                if (!l.HasLaunched)
                {
                    anyLauncherActive = true;
                    l.FuseRemaining -= dt;
                    l.FuseSparkAccum += dt;

                    double fuseFrac = l.FuseTotalDuration > 0.0 ? Math.Max(0.0, Math.Min(1.0, l.FuseRemaining / l.FuseTotalDuration)) : 0.0;
                    Point tip = GetFuseTipPoint(l, fuseFrac);

                    while (l.FuseSparkAccum >= 0.025)
                    {
                        l.FuseSparkAccum -= 0.025;
                        if (_sparks.Count < 700)
                        {
                            double ang = -Math.PI * (0.1 + _rng.NextDouble() * 0.8);
                            double spd = 35.0 + _rng.NextDouble() * 85.0;
                            _sparks.Add(new Spark
                            {
                                X = tip.X, Y = tip.Y, PrevX = tip.X, PrevY = tip.Y,
                                Vx = Math.Cos(ang) * spd, Vy = Math.Sin(ang) * spd,
                                Gravity = 360.0, Drag = 0.94, Life = 0.0, MaxLife = 0.18 + _rng.NextDouble() * 0.16,
                                Size = 1.9, Color = _rng.NextDouble() < 0.5 ? Color.FromRgb(255, 245, 165) : Color.FromRgb(255, 156, 48),
                                Twinkle = true
                            });
                        }
                    }

                    if (l.FuseRemaining <= 0.0)
                    {
                        l.HasLaunched = true;
                        if (l.IsRocket)
                        {
                            LaunchRocketFrom(l, height);
                            if (l.BonusRocketVolleys > 0)
                            {
                                l.NextVolleyDelay = 1.45 + _rng.NextDouble() * 1.65;
                            }
                        }
                        else
                        {
                            l.FountainBurnRemaining = 6.8 + _rng.NextDouble() * 1.8;
                            l.FountainEmitAccum = 0.0;
                            if (_soundCooldown <= 0.0)
                            {
                                _soundCooldown = 0.14;
                                _sounds.PlayFireworkFountainCrackle();
                            }
                        }
                    }
                    continue;
                }

                if (l.IsRocket && l.BonusRocketVolleys > 0)
                {
                    anyLauncherActive = true;
                    l.NextVolleyDelay -= dt;
                    if (l.NextVolleyDelay <= 0.0)
                    {
                        l.BonusRocketVolleys--;
                        var p = Palettes[_rng.Next(Palettes.Length)];
                        l.PrimaryColor = p.Primary;
                        l.SecondaryColor = p.Secondary;
                        LaunchRocketFrom(l, height);
                        if (l.BonusRocketVolleys > 0)
                        {
                            l.NextVolleyDelay = 1.55 + _rng.NextDouble() * 1.75;
                        }
                    }
                    continue;
                }

                if (!l.IsRocket && l.FountainBurnRemaining > 0.0)
                {
                    anyLauncherActive = true;
                    l.FountainBurnRemaining -= dt;
                    l.FountainEmitAccum += dt;
                    while (l.FountainEmitAccum >= 0.016)
                    {
                        l.FountainEmitAccum -= 0.016;
                        if (_sparks.Count < 700)
                        {
                            Color col = _rng.NextDouble() < 0.65 ? l.PrimaryColor : (_rng.NextDouble() < 0.5 ? l.SecondaryColor : Color.FromRgb(255, 248, 200));
                            _sparks.Add(new Spark
                            {
                                X = l.X + (_rng.NextDouble() - 0.5) * 6.0, Y = l.BaseY - 26.0,
                                PrevX = l.X, PrevY = l.BaseY - 22.0,
                                Vx = (_rng.NextDouble() - 0.5) * 210.0, Vy = -(420.0 + _rng.NextDouble() * 290.0),
                                Gravity = 690.0, Drag = 0.992, Life = 0.0, MaxLife = 0.65 + _rng.NextDouble() * 0.48,
                                Size = 2.4 + _rng.NextDouble() * 1.8, Color = col, Twinkle = _rng.NextDouble() < 0.35
                            });
                        }
                    }
                }
            }

            for (int i = _rockets.Count - 1; i >= 0; i--)
            {
                ActiveRocket r = _rockets[i];
                r.PrevX = r.X; r.PrevY = r.Y;
                r.Vy += 310.0 * dt;
                r.X += r.Vx * dt; r.Y += r.Vy * dt;

                r.TrailEmitAccum += dt;
                if (r.TrailEmitAccum >= 0.018 && _sparks.Count < 700)
                {
                    r.TrailEmitAccum = 0.0;
                    _sparks.Add(new Spark
                    {
                        X = r.X, Y = r.Y + 6.0, PrevX = r.PrevX, PrevY = r.PrevY + 6.0,
                        Vx = (_rng.NextDouble() - 0.5) * 55.0, Vy = 65.0 + _rng.NextDouble() * 75.0,
                        Gravity = 340.0, Drag = 0.96, Life = 0.0, MaxLife = 0.32 + _rng.NextDouble() * 0.16,
                        Size = 2.2, Color = Color.FromRgb(255, 226, 130)
                    });
                }

                if (r.Y <= r.TargetBurstY || r.Vy >= -60.0)
                {
                    DetonateRocket(r);
                    _rockets.RemoveAt(i);
                }
            }

            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                Spark s = _sparks[i];
                s.Life += dt;
                if (s.Life >= s.MaxLife)
                {
                    _sparks.RemoveAt(i);
                    continue;
                }

                s.PrevX = s.X; s.PrevY = s.Y;
                double dragPow = Math.Pow(s.Drag, dt * 60.0);
                s.Vx *= dragPow;
                s.Vy = s.Vy * dragPow + s.Gravity * dt;
                s.X += s.Vx * dt; s.Y += s.Vy * dt;
            }

            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                _flashes[i].Life += dt;
                if (_flashes[i].Life >= _flashes[i].MaxLife)
                {
                    _flashes.RemoveAt(i);
                }
            }

            if (!anyLauncherActive && _rockets.Count == 0 && _sparks.Count == 0 && _flashes.Count == 0)
            {
                _active = false;
                _launchers.Clear();
            }

            return true;
        }

        private void LaunchRocketFrom(GroundLauncher l, double h)
        {
            _rockets.Add(new ActiveRocket
            {
                X = l.X, Y = l.BaseY - 26.0, PrevX = l.X, PrevY = l.BaseY - 26.0,
                Vx = (_rng.NextDouble() - 0.5) * 115.0, Vy = -(790.0 + _rng.NextDouble() * 230.0),
                TargetBurstY = h * (0.12 + _rng.NextDouble() * 0.28),
                PrimaryColor = l.PrimaryColor, SecondaryColor = l.SecondaryColor
            });

            if (_soundCooldown <= 0.0)
            {
                _soundCooldown = 0.14;
                _sounds.PlayFireworkWhoosh();
            }
        }

        private void DetonateRocket(ActiveRocket r)
        {
            _flashes.Add(new BurstFlash { X = r.X, Y = r.Y, Life = 0.0, MaxLife = 0.34, MaxRadius = 96.0 + _rng.NextDouble() * 44.0, Color = r.PrimaryColor });

            const int outerCount = 34;
            for (int k = 0; k < outerCount; k++)
            {
                double angle = (Math.PI * 2.0 * k / outerCount) + (_rng.NextDouble() - 0.5) * 0.14;
                double speed = 175.0 + _rng.NextDouble() * 145.0;
                _sparks.Add(new Spark
                {
                    X = r.X, Y = r.Y, PrevX = r.X, PrevY = r.Y,
                    Vx = Math.Cos(angle) * speed, Vy = Math.Sin(angle) * speed,
                    Gravity = 235.0, Drag = 0.96, Life = 0.0, MaxLife = 0.95 + _rng.NextDouble() * 0.52,
                    Size = 3.0 + _rng.NextDouble() * 1.4, Color = k % 3 == 0 ? r.SecondaryColor : r.PrimaryColor, Twinkle = true
                });
            }

            const int innerCount = 14;
            for (int k = 0; k < innerCount; k++)
            {
                double angle = (Math.PI * 2.0 * k / innerCount) + 0.12;
                double speed = 80.0 + _rng.NextDouble() * 65.0;
                _sparks.Add(new Spark
                {
                    X = r.X, Y = r.Y, PrevX = r.X, PrevY = r.Y,
                    Vx = Math.Cos(angle) * speed, Vy = Math.Sin(angle) * speed,
                    Gravity = 190.0, Drag = 0.955, Life = 0.0, MaxLife = 0.72 + _rng.NextDouble() * 0.30,
                    Size = 2.6, Color = Color.FromRgb(255, 250, 215), Twinkle = true
                });
            }

            if (_soundCooldown <= 0.0)
            {
                _soundCooldown = 0.12;
                _sounds.PlayFireworkBoom();
            }
        }

        private static Point GetFuseTipPoint(GroundLauncher l, double fuseFrac)
        {
            double rootX = l.IsRocket ? l.X + 4.0 : l.X + 5.0;
            double rootY = l.IsRocket ? l.BaseY - 12.0 : l.BaseY - 22.0;
            return new Point(rootX + 12.0 * fuseFrac, rootY - 6.0 * Math.Sin(fuseFrac * Math.PI * 0.7) + 4.0 * fuseFrac);
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            Pen outlinePen = OverlayDrawUtil.CreatePen(Color.FromRgb(28, 30, 38), 1.3);
            Pen stickPen = OverlayDrawUtil.CreatePen(Color.FromRgb(184, 134, 72), 2.4);

            for (int i = 0; i < _launchers.Count; i++)
            {
                GroundLauncher l = _launchers[i];
                if (l.IsRocket && l.HasLaunched)
                {
                    continue;
                }

                SolidColorBrush bodyBrush = OverlayDrawUtil.CreateBrush(l.PrimaryColor);
                SolidColorBrush stripeBrush = OverlayDrawUtil.CreateBrush(l.SecondaryColor);

                if (l.IsRocket)
                {
                    dc.DrawLine(stickPen, new Point(l.X + 4.0, l.BaseY), new Point(l.X + 4.0, l.BaseY - 22.0));
                    dc.DrawRectangle(bodyBrush, outlinePen, new Rect(l.X - 6.0, l.BaseY - 34.0, 12.0, 22.0));
                    dc.DrawRectangle(stripeBrush, null, new Rect(l.X - 5.0, l.BaseY - 26.0, 10.0, 5.0));

                    StreamGeometry nose = new StreamGeometry();
                    using (StreamGeometryContext ctx = nose.Open())
                    {
                        ctx.BeginFigure(new Point(l.X - 7.5, l.BaseY - 34.0), isFilled: true, isClosed: true);
                        ctx.LineTo(new Point(l.X, l.BaseY - 46.0), isStroked: true, isSmoothJoin: true);
                        ctx.LineTo(new Point(l.X + 7.5, l.BaseY - 34.0), isStroked: true, isSmoothJoin: true);
                    }
                    nose.Freeze();
                    dc.DrawGeometry(stripeBrush, outlinePen, nose);
                }
                else
                {
                    StreamGeometry cone = new StreamGeometry();
                    using (StreamGeometryContext ctx = cone.Open())
                    {
                        ctx.BeginFigure(new Point(l.X - 13.0, l.BaseY), isFilled: true, isClosed: true);
                        ctx.LineTo(new Point(l.X - 4.0, l.BaseY - 28.0), isStroked: true, isSmoothJoin: true);
                        ctx.LineTo(new Point(l.X + 4.0, l.BaseY - 28.0), isStroked: true, isSmoothJoin: true);
                        ctx.LineTo(new Point(l.X + 13.0, l.BaseY), isStroked: true, isSmoothJoin: true);
                    }
                    cone.Freeze();
                    dc.DrawGeometry(bodyBrush, outlinePen, cone);

                    if (l.HasLaunched && l.FountainBurnRemaining > 0.0)
                    {
                        dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(220, 255, 245, 165)), null, new Point(l.X, l.BaseY - 28.0), 8.5, 6.5);
                    }
                }

                if (!l.HasLaunched)
                {
                    double fuseFrac = l.FuseTotalDuration > 0.0 ? Math.Max(0.05, Math.Min(1.0, l.FuseRemaining / l.FuseTotalDuration)) : 1.0;
                    double rootX = l.IsRocket ? l.X + 4.0 : l.X + 5.0;
                    double rootY = l.IsRocket ? l.BaseY - 12.0 : l.BaseY - 22.0;
                    Point tip = GetFuseTipPoint(l, fuseFrac);

                    dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromRgb(120, 108, 92), 2.1), new Point(rootX, rootY), tip);
                    if (l.IsLit)
                    {
                        dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(190, 255, 160, 32)), null, tip, 6.5, 6.5);
                        dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 252, 224)), null, tip, 3.0, 3.0);
                    }
                }
            }

            for (int i = 0; i < _rockets.Count; i++)
            {
                ActiveRocket r = _rockets[i];
                dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromArgb(225, 255, 215, 96), 4.0), new Point(r.PrevX, r.PrevY + 14.0), new Point(r.X, r.Y));
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 252, 230)), null, new Point(r.X, r.Y), 4.5, 6.5);
            }

            for (int i = 0; i < _flashes.Count; i++)
            {
                BurstFlash f = _flashes[i];
                double p = f.Life / f.MaxLife;
                byte a = (byte)(140 * (1.0 - p));
                if (a > 4)
                {
                    double rad = 14.0 + f.MaxRadius * Math.Sqrt(p);
                    dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(a, f.Color.R, f.Color.G, f.Color.B)), null, new Point(f.X, f.Y), rad, rad);
                }
            }

            for (int i = 0; i < _sparks.Count; i++)
            {
                Spark s = _sparks[i];
                double lifeFrac = 1.0 - (s.Life / s.MaxLife);
                if (lifeFrac <= 0.02)
                {
                    continue;
                }

                double twinkleMul = s.Twinkle && (((int)(s.Life * 32.0) + i) % 3 == 0) ? 0.55 : 1.0;
                byte alpha = (byte)Math.Min(255, 255 * lifeFrac * twinkleMul);
                dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromArgb(alpha, s.Color.R, s.Color.G, s.Color.B), Math.Max(1.4, s.Size * lifeFrac)), new Point(s.PrevX, s.PrevY), new Point(s.X, s.Y));
                double r = Math.Max(1.0, s.Size * 0.58 * lifeFrac);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)Math.Min(255, alpha * 0.9), 255, 252, 232)), null, new Point(s.X, s.Y), r, r);
            }
        }

        public void Clear()
        {
            _active = false;
            _launchers.Clear();
            _rockets.Clear();
            _sparks.Clear();
            _flashes.Clear();
        }
    }

    internal sealed class FireworksAnnoyance : IAnnoyanceModule
    {
        private FireworksOverlayEffect? _effect;
        private int _nextIndex;
        private double _moveStartLeft;
        private double _moveStartTop;
        private double _legElapsed;
        private double _elapsed;
        private double _preHomeLeft;
        private double _preHomeTop;

        public string Id => "FireworksDisplay";
        public string MenuTitle => "Fireworks Display (Rockets & Fountains)";
        public string ToggleTitle => "Fireworks Display (Rockets & Fountains)";
        public AnnoyanceCategory Category => AnnoyanceCategory.Retro90s;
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

            _preHomeLeft = ctx.WindowLeft;
            _preHomeTop = ctx.WindowTop;

            ctx.PrepareOverlayOnCurrentMonitor();
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new FireworksOverlayEffect(w, h, ctx.Sounds);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _nextIndex = 0;
            _moveStartLeft = ctx.WindowLeft;
            _moveStartTop = ctx.WindowTop;
            _legElapsed = 0.0;
            _elapsed = 0.0;

            ctx.Clippy.SetTapPose(1.06, 1.0, 0.0);
            ctx.Clippy.CustomPropDrawer = (dc, handPt) => DrawMatchstickProp(dc, handPt, ctx.Clippy.IdleTime);
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.SetClickThrough(true);
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_effect == null)
            {
                Stop(ctx);
                ctx.DismissAndReturnIdle();
                return false;
            }

            if (_nextIndex < _effect.FusePoints.Count)
            {
                const double legDuration = 0.19;
                _legElapsed += dt;
                double p = Math.Min(1.0, _legElapsed / legDuration);
                double smooth = OverlayDrawUtil.SmoothStep(p);

                Point fusePt = _effect.FusePoints[_nextIndex];
                double targetLeft = (ctx.Overlay.Left + fusePt.X) - 210.0;
                double targetTop = (ctx.Overlay.Top + fusePt.Y) - 386.0;

                double newLeft = _moveStartLeft + (targetLeft - _moveStartLeft) * smooth;
                double newTop = _moveStartTop + (targetTop - _moveStartTop) * smooth - Math.Sin(Math.PI * p) * 20.0;
                Vector moveDelta = new Vector(newLeft - ctx.WindowLeft, newTop - ctx.WindowTop);
                ctx.MoveWindowAtomically(newLeft, newTop);
                ctx.Clippy.ApplyDragImpulse(moveDelta * 0.35);

                if (p >= 1.0)
                {
                    _effect.IgniteAt(_nextIndex);
                    ctx.Overlay.Canvas.InvalidateVisual();
                    _nextIndex++;
                    _moveStartLeft = ctx.WindowLeft;
                    _moveStartTop = ctx.WindowTop;
                    _legElapsed = 0.0;

                    if (_nextIndex >= _effect.FusePoints.Count)
                    {
                        ctx.ResetClippyProps();
                        ctx.SetClickThrough(false);
                        ctx.WindowLeft = _preHomeLeft;
                        ctx.WindowTop = _preHomeTop;
                        ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                    }
                }
                return true;
            }

            if (_elapsed >= 12.5 || !_effect.IsActive)
            {
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Ta-da!! Nothing boosts workplace morale like an indoor pyrotechnics display! (Don't worry — the virtual fire marshal signed off!)",
                    "Ooh, pretty!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.SetClickThrough(false);
            if (_effect != null && _nextIndex < _effect.FusePoints.Count)
            {
                ctx.WindowLeft = _preHomeLeft;
                ctx.WindowTop = _preHomeTop;
            }
            _effect = null;
        }

        private static void DrawMatchstickProp(DrawingContext dc, Point handPt, double idleTime)
        {
            Point tip = new Point(handPt.X + 28.0, handPt.Y - 12.0);
            Pen stickPen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(198, 152, 88), 3.4);
            Pen stickEdge = ClippyCanvas.CreateFrozenPen(Color.FromRgb(94, 62, 28), 1.0);
            dc.DrawLine(stickEdge, handPt, tip);
            dc.DrawLine(stickPen, handPt, tip);

            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(204, 34, 24)), null, tip, 4.2, 3.4);

            double flicker = 0.85 + 0.25 * Math.Sin(idleTime * 42.0);
            double swayX = Math.Sin(idleTime * 31.0) * 2.2;
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(120, 255, 165, 25)), null, new Point(tip.X + swayX, tip.Y - 10.0), 11.5 * flicker, 14.5 * flicker);

            StreamGeometry outerFlame = new StreamGeometry();
            using (StreamGeometryContext ctx = outerFlame.Open())
            {
                ctx.BeginFigure(new Point(tip.X - 5.5, tip.Y - 2.0), isFilled: true, isClosed: true);
                ctx.QuadraticBezierTo(new Point(tip.X - 7.0, tip.Y - 12.0), new Point(tip.X + swayX, tip.Y - 22.0 * flicker), isStroked: false, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(tip.X + 7.0, tip.Y - 12.0), new Point(tip.X + 5.5, tip.Y - 2.0), isStroked: false, isSmoothJoin: true);
            }
            outerFlame.Freeze();
            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 118, 18)), null, outerFlame);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 248, 165)), null, new Point(tip.X + swayX * 0.4, tip.Y - 8.5), 3.2, 6.2 * flicker);
        }
    }
}

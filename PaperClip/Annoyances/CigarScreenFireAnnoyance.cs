using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Realistic burning-paper overlay simulation: a razor-thin jagged fire line of fizzing red, orange,
    /// and yellow pixels spreads randomly outward from the cigar tip, sending gentle wisps of smoke upward
    /// and shedding fluttering charred ash flakes downward to leave dead black burned screen behind.
    /// </summary>
    internal sealed class ScreenFireOverlayEffect : IOverlayEffect
    {
        private const int GridW = 512;
        private const int GridH = 288;
        private const int PixelCount = GridW * GridH;

        private const float UnburnableTime = 1e6f;
        private const float ScorchEnd = 0.08f;
        private const float FireLineEnd = 0.25f;
        private const float CharCrustEnd = 0.56f;

        private sealed class CharAshFlake
        {
            public Point Pos;
            public Vector Vel;
            public double Width;
            public double Height;
            public double AngleDeg;
            public double SpinSpeed;
            public double SwayPhase;
            public double SwayFreq;
            public double SwayAmp;
            public double Age;
            public double Lifetime;
            public byte Shade;
            public bool HasEmberEdge;
        }

        private sealed class SmokeWisp
        {
            public Point Pos;
            public Vector Vel;
            public double Radius;
            public double Age;
            public double Lifetime;
            public double SwayPhase;
            public double SwayAmp;
        }

        private readonly float[] _igniteTime = new float[PixelCount];
        private readonly byte[] _pixelState = new byte[PixelCount]; // 0 = unburned, 1 = active/fizzing, 2 = dead black
        private readonly int[] _pixels = new int[PixelCount];
        private readonly List<CharAshFlake> _ashFlakes = new List<CharAshFlake>(120);
        private readonly List<SmokeWisp> _smoke = new List<SmokeWisp>(48);
        private readonly Random _rng = new Random();

        private readonly RadialGradientBrush _smokeBrush;
        private readonly SolidColorBrush _emberFlakeBrush;

        private WriteableBitmap? _bitmap;
        private double _elapsed;
        private double _maxBurnEndTime;
        private double _squeegeeWipeFraction;
        private uint _frameCounter;
        private bool _isActive;
        private bool _bitmapDirty;

        public ScreenFireOverlayEffect()
        {
            _smokeBrush = new RadialGradientBrush(
                Color.FromArgb(92, 138, 138, 144),
                Color.FromArgb(0, 96, 96, 102));
            _smokeBrush.GradientStops.Add(new GradientStop(Color.FromArgb(46, 118, 118, 124), 0.55));
            _smokeBrush.Freeze();

            _emberFlakeBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(210, 226, 76, 18));
        }

        public string EffectId => "ScreenFire";
        public bool IsActive => _isActive;
        public bool IsActivelyBurning => _isActive && _elapsed < _maxBurnEndTime;
        public bool CountsAsPaint => _isActive;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 24;

        public void Ignite(Point originPt, double width, double height)
        {
            Clear();

            double w = width > 0 ? width : 1920.0;
            double h = height > 0 ? height : 1080.0;

            double ox = Math.Max(0.03, Math.Min(0.97, originPt.X / w)) * (GridW - 1);
            double oy = Math.Max(0.03, Math.Min(0.97, originPt.Y / h)) * (GridH - 1);

            int seed = _rng.Next(1, 1_000_000);
            float[,] coarse1 = BuildNoiseGrid(12, 8, seed + 11);
            float[,] coarse2 = BuildNoiseGrid(26, 16, seed + 37);
            float[,] fine1 = BuildNoiseGrid(56, 34, seed + 73);
            float[,] fine2 = BuildNoiseGrid(112, 66, seed + 131);

            double maxScreenSpan = Math.Sqrt(GridW * GridW + GridH * GridH);
            // Burn spreads organically across ~68–82% of the screen over ~6.4 seconds
            double targetBurnReach = maxScreenSpan * (0.68 + _rng.NextDouble() * 0.14);
            double burnSpeed = targetBurnReach / 6.2;

            float maxEnd = 0.0f;

            for (int y = 0; y < GridH; y++)
            {
                double ny = (double)y / (GridH - 1);
                int rowOffset = y * GridW;

                for (int x = 0; x < GridW; x++)
                {
                    double nx = (double)x / (GridW - 1);
                    int idx = rowOffset + x;

                    double dx = x - ox;
                    double dy = y - oy;
                    // Paper fire climbs slightly faster upward than downward
                    double verticalBias = dy < 0.0 ? 0.86 : 1.12;
                    double dist = Math.Sqrt(dx * dx + (dy * verticalBias) * (dy * verticalBias));

                    // Multi-octave organic paper-fiber noise warps the burn frontier into jagged wandering tongues
                    float n1 = SampleBilinear(coarse1, nx, ny);
                    float n2 = SampleBilinear(coarse2, nx, ny);
                    float n3 = SampleBilinear(fine1, nx, ny);
                    float n4 = SampleBilinear(fine2, nx, ny);
                    double fbm = n1 * 0.46 + n2 * 0.28 + n3 * 0.16 + n4 * 0.10; // ~0..1

                    // Organic effective distance (warped strongly by paper grain!)
                    double warpedDist = dist - (fbm - 0.5) * maxScreenSpan * 0.36;

                    // Natural jagged burn-out boundary so it stops like burnt paper rather than a neat box
                    double localMaxReach = targetBurnReach * (0.76 + fbm * 0.48);
                    if (dist > localMaxReach)
                    {
                        _igniteTime[idx] = UnburnableTime;
                        continue;
                    }

                    float tIgnite = (float)Math.Max(0.0, warpedDist / burnSpeed);
                    // Micro-fiber jitter at pixel scale makes the fire line jagged and fizzing
                    uint hHash = FastHash((uint)(idx ^ (seed * 2654435761u)));
                    tIgnite += (hHash & 0xFF) * (0.045f / 255.0f);

                    _igniteTime[idx] = tIgnite;
                    float end = tIgnite + CharCrustEnd;
                    if (end > maxEnd)
                    {
                        maxEnd = end;
                    }
                }
            }

            _bitmap = new WriteableBitmap(GridW, GridH, 96.0, 96.0, PixelFormats.Pbgra32, null);
            _maxBurnEndTime = Math.Min(7.6, maxEnd);
            _elapsed = 0.0;
            _squeegeeWipeFraction = 0.0;
            _frameCounter = 0;
            _isActive = true;
            _bitmapDirty = true;
        }

        public void SetSqueegeeWipeFraction(double fraction) => _squeegeeWipeFraction = fraction;

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive)
            {
                return false;
            }

            _elapsed += dt;
            _frameCounter++;

            double w = width > 0 ? width : 1920.0;
            double h = height > 0 ? height : 1080.0;
            double scaleX = w / GridW;
            double scaleY = h / GridH;
            double wipeLineY = h * _squeegeeWipeFraction;

            float elapsedF = (float)_elapsed;
            uint frameSalt = _frameCounter * 747796405u + 2891336453u;
            bool anyActivePixel = false;
            int spawnedFlakesThisFrame = 0;
            int spawnedSmokeThisFrame = 0;

            for (int i = 0; i < PixelCount; i++)
            {
                if (_pixelState[i] == 2)
                {
                    continue; // Already settled to dead black screen
                }

                float igniteT = _igniteTime[i];
                if (elapsedF < igniteT)
                {
                    continue; // Still unburned transparent desktop
                }

                float age = elapsedF - igniteT;
                uint rnd = FastHash((uint)i ^ frameSalt);

                if (age < ScorchEnd)
                {
                    // Razor-thin toasted brown singe right ahead of the ember line
                    float p = age / ScorchEnd;
                    byte a = (byte)(p * 195.0f);
                    byte r = (byte)(86.0f - p * 30.0f);
                    byte g = (byte)(40.0f - p * 18.0f);
                    byte b = (byte)(14.0f - p * 6.0f);
                    _pixels[i] = PackPbgra(a, r, g, b);
                    _pixelState[i] = 1;
                    anyActivePixel = true;
                }
                else if (age < FireLineEnd)
                {
                    // RAZOR-THIN FIZZING RED / ORANGE / YELLOW PIXEL PAPER-BURN LINE!
                    float p = (age - ScorchEnd) / (FireLineEnd - ScorchEnd); // 0..1 across fire line
                    float fizz = (rnd & 0xFF) / 255.0f;
                    float spark = ((rnd >> 8) & 0xFF) / 255.0f;

                    byte r, g, b;
                    if (spark > 0.90f && p > 0.15f && p < 0.78f)
                    {
                        // Hot white-yellow fizzing pixel spark!
                        r = 255;
                        g = 246;
                        b = (byte)(170 + (rnd & 0x3F));
                    }
                    else if (p < 0.35f)
                    {
                        // Leading bright yellow-orange edge
                        r = 255;
                        g = (byte)(165 + fizz * 85.0f);
                        b = (byte)(20 + fizz * 75.0f);
                    }
                    else if (p < 0.72f)
                    {
                        // Fizzing vivid orange-red core
                        r = (byte)(235 + fizz * 20.0f);
                        g = (byte)(65 + fizz * 115.0f);
                        b = (byte)(6 + fizz * 24.0f);
                    }
                    else
                    {
                        // Trailing glowing crimson-red ember edge
                        r = (byte)(160 + fizz * 90.0f);
                        g = (byte)(18 + fizz * 46.0f);
                        b = (byte)(4 + fizz * 10.0f);
                    }

                    byte alpha = (byte)(232 + (rnd & 0x17));
                    _pixels[i] = PackPbgra(alpha, r, g, b);
                    _pixelState[i] = 1;
                    anyActivePixel = true;

                    // Occasionally lift a delicate translucent wisp of smoke from the burning edge
                    if (spawnedSmokeThisFrame < 2 && _smoke.Count < 42 && (rnd & 0x3FFF) == 17)
                    {
                        int gx = i % GridW;
                        int gy = i / GridW;
                        double sy = gy * scaleY;
                        if (sy >= wipeLineY)
                        {
                            spawnedSmokeThisFrame++;
                            _smoke.Add(new SmokeWisp
                            {
                                Pos = new Point(gx * scaleX, sy),
                                Vel = new Vector((_rng.NextDouble() - 0.5) * 14.0, -(28.0 + _rng.NextDouble() * 34.0)),
                                Radius = 8.0 + _rng.NextDouble() * 11.0,
                                Age = 0.0,
                                Lifetime = 1.6 + _rng.NextDouble() * 1.4,
                                SwayPhase = _rng.NextDouble() * Math.PI * 2.0,
                                SwayAmp = 12.0 + _rng.NextDouble() * 18.0
                            });
                        }
                    }
                }
                else if (age < CharCrustEnd)
                {
                    // Thin papery gray-charred crust cooling & flaking away to expose dead black screen!
                    float p = (age - FireLineEnd) / (CharCrustEnd - FireLineEnd);
                    float ember = Math.Max(0.0f, 1.0f - p * 2.4f);
                    uint grain = FastHash((uint)i ^ 0x51A7u) & 0x1F;

                    byte baseChar = (byte)(36.0f * (1.0f - p) + 7.0f + grain * 0.45f);
                    byte r = (byte)Math.Min(255, baseChar + (int)(ember * 105.0f));
                    byte g = (byte)Math.Min(255, baseChar + (int)(ember * 18.0f));
                    byte b = baseChar;
                    _pixels[i] = PackPbgra(244, r, g, b);
                    _pixelState[i] = 1;
                    anyActivePixel = true;

                    // Detach charred paper ash flakes that flutter downward, exposing the dead black screen behind!
                    if (spawnedFlakesThisFrame < 3 && _ashFlakes.Count < 110 && p > 0.20f && p < 0.65f && (rnd & 0x1FFF) == 42)
                    {
                        int gx = i % GridW;
                        int gy = i / GridW;
                        double sy = gy * scaleY;
                        if (sy >= wipeLineY)
                        {
                            spawnedFlakesThisFrame++;
                            _ashFlakes.Add(new CharAshFlake
                            {
                                Pos = new Point(gx * scaleX, sy),
                                Vel = new Vector((_rng.NextDouble() - 0.5) * 26.0, 42.0 + _rng.NextDouble() * 68.0),
                                Width = 5.0 + _rng.NextDouble() * 11.0,
                                Height = 3.0 + _rng.NextDouble() * 7.0,
                                AngleDeg = _rng.NextDouble() * 360.0,
                                SpinSpeed = (_rng.NextDouble() - 0.5) * 145.0,
                                SwayPhase = _rng.NextDouble() * Math.PI * 2.0,
                                SwayFreq = 2.2 + _rng.NextDouble() * 2.4,
                                SwayAmp = 22.0 + _rng.NextDouble() * 38.0,
                                Age = 0.0,
                                Lifetime = 2.2 + _rng.NextDouble() * 2.4,
                                Shade = (byte)(24 + _rng.Next(36)),
                                HasEmberEdge = _rng.NextDouble() < 0.25
                            });
                        }
                    }
                }
                else
                {
                    // Settled: pitch-black dead burned screen with very faint matte ash grain
                    uint grain = FastHash((uint)i ^ 0x9E37u) & 0x07;
                    byte c = (byte)(5 + grain);
                    _pixels[i] = PackPbgra(246, c, c, (byte)(c + 1));
                    _pixelState[i] = 2;
                    anyActivePixel = true;
                }
            }

            if (anyActivePixel)
            {
                _bitmapDirty = true;
            }

            // Advance falling charred ash flakes fluttering downward
            bool particlesMoved = false;
            for (int i = _ashFlakes.Count - 1; i >= 0; i--)
            {
                CharAshFlake f = _ashFlakes[i];
                f.Age += dt;
                if (f.Age >= f.Lifetime || f.Pos.Y > h + 30.0)
                {
                    _ashFlakes.RemoveAt(i);
                    particlesMoved = true;
                    continue;
                }

                double flutterX = Math.Sin(f.Age * f.SwayFreq + f.SwayPhase) * f.SwayAmp;
                f.Pos = new Point(f.Pos.X + (f.Vel.X + flutterX) * dt, f.Pos.Y + f.Vel.Y * dt);
                f.AngleDeg += f.SpinSpeed * dt;
                particlesMoved = true;
            }

            // Advance gentle rising smoke wisps
            for (int i = _smoke.Count - 1; i >= 0; i--)
            {
                SmokeWisp s = _smoke[i];
                s.Age += dt;
                if (s.Age >= s.Lifetime)
                {
                    _smoke.RemoveAt(i);
                    particlesMoved = true;
                    continue;
                }

                double sway = Math.Sin(s.Age * 2.8 + s.SwayPhase) * s.SwayAmp;
                s.Pos = new Point(s.Pos.X + (s.Vel.X + sway) * dt, s.Pos.Y + s.Vel.Y * dt);
                s.Radius += dt * 14.0;
                particlesMoved = true;
            }

            return anyActivePixel || particlesMoved;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive || _bitmap == null)
            {
                return;
            }

            if (_bitmapDirty)
            {
                _bitmap.WritePixels(new Int32Rect(0, 0, GridW, GridH), _pixels, GridW * 4, 0);
                _bitmapDirty = false;
            }

            bool clippedWipe = _squeegeeWipeFraction > 0.001;
            double wipeLineY = height * _squeegeeWipeFraction;

            if (clippedWipe)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, wipeLineY, width, Math.Max(0.0, height - wipeLineY))));
            }

            // 1. Pixel-accurate burning paper / charred black screen bitmap
            dc.DrawImage(_bitmap, new Rect(0.0, 0.0, width, height));

            // 2. Delicate rising wisps of translucent gray smoke
            for (int i = 0; i < _smoke.Count; i++)
            {
                SmokeWisp s = _smoke[i];
                double p = s.Age / s.Lifetime;
                double alpha = Math.Sin(p * Math.PI) * 0.72;
                if (alpha <= 0.02) continue;

                dc.PushOpacity(alpha);
                dc.DrawEllipse(_smokeBrush, null, s.Pos, s.Radius, s.Radius * 0.82);
                dc.Pop();
            }

            // 3. Fluttering charred paper ash flakes floating lazily downward
            for (int i = 0; i < _ashFlakes.Count; i++)
            {
                CharAshFlake f = _ashFlakes[i];
                double fade = f.Age > f.Lifetime * 0.72
                    ? Math.Max(0.0, 1.0 - (f.Age - f.Lifetime * 0.72) / (f.Lifetime * 0.28))
                    : 1.0;
                if (fade <= 0.02) continue;

                dc.PushOpacity(fade * 0.92);
                dc.PushTransform(new RotateTransform(f.AngleDeg, f.Pos.X, f.Pos.Y));

                SolidColorBrush flakeBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(f.Shade, (byte)(f.Shade - 2), (byte)(f.Shade - 3)));
                double hw = f.Width * 0.5;
                double hh = f.Height * 0.5;

                // Irregular curled paper-ash shard polygon
                StreamGeometry shard = new StreamGeometry();
                using (StreamGeometryContext ctx = shard.Open())
                {
                    ctx.BeginFigure(new Point(f.Pos.X - hw, f.Pos.Y - hh * 0.4), isFilled: true, isClosed: true);
                    ctx.LineTo(new Point(f.Pos.X + hw * 0.35, f.Pos.Y - hh), isStroked: false, isSmoothJoin: false);
                    ctx.LineTo(new Point(f.Pos.X + hw, f.Pos.Y + hh * 0.25), isStroked: false, isSmoothJoin: false);
                    ctx.LineTo(new Point(f.Pos.X - hw * 0.2, f.Pos.Y + hh), isStroked: false, isSmoothJoin: false);
                }
                shard.Freeze();
                dc.DrawGeometry(flakeBrush, null, shard);

                // Occasional tiny fading glowing orange ember corner on freshly detached ash
                if (f.HasEmberEdge && f.Age < 0.65)
                {
                    dc.DrawEllipse(_emberFlakeBrush, null, new Point(f.Pos.X + hw * 0.55, f.Pos.Y - hh * 0.2), 1.6, 1.4);
                }

                dc.Pop();
                dc.Pop();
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
            Array.Clear(_igniteTime, 0, _igniteTime.Length);
            Array.Clear(_pixelState, 0, _pixelState.Length);
            Array.Clear(_pixels, 0, _pixels.Length);
            _ashFlakes.Clear();
            _smoke.Clear();
            _bitmap = null;
            _elapsed = 0.0;
            _maxBurnEndTime = 0.0;
            _squeegeeWipeFraction = 0.0;
            _bitmapDirty = false;
            _isActive = false;
        }

        private static int PackPbgra(byte a, byte r, byte g, byte b)
        {
            int pr = (r * a) / 255;
            int pg = (g * a) / 255;
            int pb = (b * a) / 255;
            return pb | (pg << 8) | (pr << 16) | (a << 24);
        }

        private static uint FastHash(uint x)
        {
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            x *= 0x846CA68Bu;
            x ^= x >> 16;
            return x;
        }

        private static float[,] BuildNoiseGrid(int cols, int rows, int seed)
        {
            Random r = new Random(seed);
            float[,] grid = new float[cols + 1, rows + 1];
            for (int y = 0; y <= rows; y++)
            {
                for (int x = 0; x <= cols; x++)
                {
                    grid[x, y] = (float)r.NextDouble();
                }
            }
            return grid;
        }

        private static float SampleBilinear(float[,] grid, double nx, double ny)
        {
            int cols = grid.GetLength(0) - 1;
            int rows = grid.GetLength(1) - 1;
            double gx = nx * cols;
            double gy = ny * rows;
            int x0 = (int)gx;
            int y0 = (int)gy;
            if (x0 >= cols) x0 = cols - 1;
            if (y0 >= rows) y0 = rows - 1;
            double tx = gx - x0;
            double ty = gy - y0;
            // Smoothstep interpolation removes blocky grid artifacts
            double sx = tx * tx * (3.0 - 2.0 * tx);
            double sy = ty * ty * (3.0 - 2.0 * ty);

            double top = grid[x0, y0] + (grid[x0 + 1, y0] - grid[x0, y0]) * sx;
            double bot = grid[x0, y0 + 1] + (grid[x0 + 1, y0 + 1] - grid[x0, y0 + 1]) * sx;
            return (float)(top + (bot - top) * sy);
        }
    }

    internal sealed class CigarScreenFireAnnoyance : IAnnoyanceModule
    {
        private ScreenFireOverlayEffect? _effect;
        private double _elapsed;
        private bool _lighterSparked;
        private bool _screenIgnited;
        private double _crackleCooldown;
        private bool _showingCigar;
        private bool _showingLighterFlame;
        private double _cigarPuffGlow;

        public string Id => "CigarScreenFire";
        public string MenuTitle => "Cigar & Screen Fire";
        public string ToggleTitle => "Cigar & Screen Fire";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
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

            _effect = null;
            _elapsed = 0.0;
            _lighterSparked = false;
            _screenIgnited = false;
            _crackleCooldown = 0.0;
            _showingCigar = true;
            _showingLighterFlame = false;
            _cigarPuffGlow = 0.0;

            ctx.Clippy.SetTapPose(1.06, 0.78, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawCigarAndLighterProp;
            ctx.Clippy.Expression = ClippyExpression.Skeptical;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;

            if (!_screenIgnited)
            {
                if (!_lighterSparked)
                {
                    if (_elapsed >= 0.28)
                    {
                        _lighterSparked = true;
                        _showingLighterFlame = true;
                        ctx.Sounds.PlayLighterFlick();
                    }
                    return true;
                }

                // Smug cigar lighting & big proud puff glow before disaster strikes
                double litElapsed = _elapsed - 0.28;
                _cigarPuffGlow = 0.45 + 0.55 * Math.Abs(Math.Sin(litElapsed * 5.0));

                if (litElapsed >= 0.95)
                {
                    _showingLighterFlame = false;
                    // Lean forward slightly too close to the monitor glass!
                    double lean = Math.Min(1.0, (litElapsed - 0.95) / 0.45);
                    ctx.Clippy.SetTapPose(1.06 + lean * 0.12, 0.78 + lean * 0.20, lean * 0.4);
                }

                if (_elapsed >= 1.72)
                {
                    // OOPS! Cigar tip touches the screen and starts burning it like dry paper!!
                    _screenIgnited = true;
                    _showingCigar = false;
                    _showingLighterFlame = false;

                    Point cigarTipScreenPx = ctx.Clippy.PointToScreen(new Point(110.0, 102.0));
                    Point igniteOverlayPt = ctx.Overlay.Canvas.PointFromScreen(cigarTipScreenPx);
                    double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                    double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

                    _effect = new ScreenFireOverlayEffect();
                    _effect.Ignite(igniteOverlayPt, overlayW, overlayH);
                    ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

                    ctx.Sounds.PlayFireCrackle();
                    _crackleCooldown = 1.55;

                    ctx.Clippy.CustomPropDrawer = null;
                    ctx.Clippy.SetTapPose(1.0, 0.0, 0.0);
                    ctx.Clippy.Expression = ClippyExpression.Surprised;
                    ctx.Clippy.ApplyDragImpulse(new Vector(16.0, -18.0));
                }

                return true;
            }

            if (_effect == null)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }

            if (_effect.IsActivelyBurning)
            {
                // Panicked Clippy bouncing nervously as the paper-fire eats across the screen!
                double panicT = _elapsed - 1.72;
                ctx.Clippy.SetBouncePose(-Math.Abs(Math.Sin(panicT * 8.5)) * 6.5, 1.0 + Math.Sin(panicT * 17.0) * 0.035);

                _crackleCooldown -= dt;
                if (_crackleCooldown <= 0.0)
                {
                    ctx.Sounds.PlayFireCrackle();
                    _crackleCooldown = 1.60;
                }

                return true;
            }

            // Fire finished spreading, leaving charred dead black screen behind!
            ctx.Clippy.SetBouncePose(0.0, 1.0);
            ctx.ResetClippyProps();
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            ctx.ShowFollowUpQuip(
                "OH NO!! I only lit up a celebratory virtual cigar — I had NO IDEA your screen burned like dry paper!! Don't worry, clicks still go right through the dead black bits... I'll restore it in a second!",
                "Put it out, Clippy!",
                autoWipePaintSeconds: 10.5);
            return false;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _showingCigar = false;
            _showingLighterFlame = false;
            _effect = null;
        }

        private void DrawCigarAndLighterProp(DrawingContext dc, Point handPt)
        {
            if (!_showingCigar)
            {
                return;
            }

            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(28, 18, 12), 1.4);

            // 1. Fat hand-rolled brown Cuban cigar held proudly near Clippy's face/arm
            dc.PushTransform(new TranslateTransform(handPt.X - 8.0, handPt.Y - 4.0));
            dc.PushTransform(new RotateTransform(-14.0));

            LinearGradientBrush wrapperBrush = new LinearGradientBrush(
                Color.FromRgb(142, 86, 42),
                Color.FromRgb(82, 44, 18),
                new Point(0.0, 0.0),
                new Point(0.0, 1.0));
            wrapperBrush.Freeze();

            SolidColorBrush bandRed = OverlayDrawUtil.CreateBrush(Color.FromRgb(192, 26, 26));
            SolidColorBrush bandGold = OverlayDrawUtil.CreateBrush(Color.FromRgb(236, 194, 62));
            SolidColorBrush ashBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(166, 162, 158));

            // Cigar body pointing left/outward toward the glass
            dc.DrawRoundedRectangle(wrapperBrush, outlinePen, new Rect(-34.0, -5.0, 44.0, 10.0), 4.5, 4.5);

            // Subtle leaf-wrapper rib lines
            Pen ribPen = ClippyCanvas.CreateFrozenPen(Color.FromArgb(95, 52, 26, 10), 1.0);
            dc.DrawLine(ribPen, new Point(-22.0, -4.2), new Point(-18.0, 4.2));
            dc.DrawLine(ribPen, new Point(-12.0, -4.2), new Point(-8.0, 4.2));

            // Fancy red-and-gold Cuban cigar band
            dc.DrawRectangle(bandRed, null, new Rect(-6.0, -4.8, 9.0, 9.6));
            dc.DrawRectangle(bandGold, null, new Rect(-6.0, -4.8, 1.8, 9.6));
            dc.DrawRectangle(bandGold, null, new Rect(1.2, -4.8, 1.8, 9.6));
            dc.DrawEllipse(bandGold, null, new Point(-1.5, 0.0), 2.2, 2.2);

            // Ash tip & glowing fiery ember when lit!
            dc.DrawRoundedRectangle(ashBrush, outlinePen, new Rect(-37.0, -4.4, 7.0, 8.8), 2.5, 2.5);
            if (_lighterSparked)
            {
                double glow = Math.Max(0.3, _cigarPuffGlow);
                RadialGradientBrush emberGlow = new RadialGradientBrush(
                    Color.FromArgb((byte)(235 * glow), 255, 224, 96),
                    Color.FromArgb(0, 255, 64, 12));
                emberGlow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(215 * glow), 255, 86, 16), 0.55));
                emberGlow.Freeze();
                dc.DrawEllipse(emberGlow, null, new Point(-35.5, 0.0), 9.5 + glow * 4.5, 8.5 + glow * 4.0);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 118, 22)), null, new Point(-35.5, 0.0), 3.2, 3.8);

                // Curling tiny cigar smoke wisp drifting up from the lit tip
                double smokeT = _elapsed * 5.0;
                Pen wispPen = ClippyCanvas.CreateFrozenPen(Color.FromArgb(145, 175, 178, 184), 2.2);
                StreamGeometry wisp = new StreamGeometry();
                using (StreamGeometryContext ctx = wisp.Open())
                {
                    ctx.BeginFigure(new Point(-35.0, -6.0), isFilled: false, isClosed: false);
                    ctx.BezierTo(
                        new Point(-38.0 + Math.Sin(smokeT) * 5.0, -16.0),
                        new Point(-31.0 - Math.Cos(smokeT) * 6.0, -25.0),
                        new Point(-36.0 + Math.Sin(smokeT * 0.8) * 7.0, -36.0),
                        isStroked: true,
                        isSmoothJoin: true);
                }
                wisp.Freeze();
                dc.DrawGeometry(null, wispPen, wisp);
            }

            // 2. Flip-top silver lighter lighting the tip during Act 1
            if (_showingLighterFlame)
            {
                LinearGradientBrush chromeBrush = new LinearGradientBrush(
                    Color.FromRgb(230, 236, 245),
                    Color.FromRgb(138, 146, 160),
                    new Point(0.0, 0.0),
                    new Point(1.0, 0.0));
                chromeBrush.Freeze();

                // Lighter body underneath the cigar tip
                dc.DrawRoundedRectangle(chromeBrush, outlinePen, new Rect(-44.0, 12.0, 14.0, 20.0), 2.0, 2.0);
                // Flipped-open lid
                dc.PushTransform(new RotateTransform(-55.0, -44.0, 12.0));
                dc.DrawRoundedRectangle(chromeBrush, outlinePen, new Rect(-44.0, 5.0, 13.0, 7.0), 1.5, 1.5);
                dc.Pop();

                // Flickering lighter flame kissing the cigar tip!
                double flk = Math.Sin(_elapsed * 38.0) * 1.8;
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(225, 255, 136, 20)), null, new Point(-36.5 + flk * 0.4, 4.5), 4.6, 8.2 + flk * 0.4);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(245, 255, 244, 152)), null, new Point(-36.5 + flk * 0.2, 6.2), 2.4, 4.8);
            }

            dc.Pop();
            dc.Pop();
        }
    }
}

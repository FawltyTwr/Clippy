using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using PaperClip.Annoyances;

namespace PaperClip
{
    /// <summary>
    /// Lightweight click-through visual host that renders active <see cref="IOverlayEffect"/> layers
    /// in Z-order across Clippy's current monitor.
    /// </summary>
    public sealed class GraffitiCanvas : FrameworkElement
    {
        private readonly List<IOverlayEffect> _effects = new List<IOverlayEffect>(12);

        public bool HasAnyPaint
        {
            get
            {
                for (int i = 0; i < _effects.Count; i++)
                {
                    if (_effects[i].CountsAsPaint && _effects[i].IsActive)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool WantsCursorTracking
        {
            get
            {
                for (int i = 0; i < _effects.Count; i++)
                {
                    if (_effects[i].WantsCursorTracking && _effects[i].IsActive)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool HasAnyOverlayActivity
        {
            get
            {
                for (int i = 0; i < _effects.Count; i++)
                {
                    if (_effects[i].IsActive)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool WantsAboveClippy
        {
            get
            {
                for (int i = 0; i < _effects.Count; i++)
                {
                    if (_effects[i].IsActive && _effects[i].RenderAboveClippy)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public void AddOrReplaceEffect(IOverlayEffect effect)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_effects[i].EffectId, effect.EffectId, StringComparison.Ordinal))
                {
                    _effects[i].Clear();
                    _effects.RemoveAt(i);
                }
            }

            _effects.Add(effect);
            _effects.Sort((a, b) => a.ZOrder.CompareTo(b.ZOrder));
            InvalidateVisual();
        }

        public T? GetEffect<T>() where T : class, IOverlayEffect
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i] is T typed)
                {
                    return typed;
                }
            }
            return null;
        }

        public void RemoveEffect(string effectId)
        {
            bool removed = false;
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_effects[i].EffectId, effectId, StringComparison.Ordinal))
                {
                    _effects[i].Clear();
                    _effects.RemoveAt(i);
                    removed = true;
                }
            }

            if (removed)
            {
                InvalidateVisual();
            }
        }

        public void StepOverlayAnimations(double dt)
        {
            double w = ActualWidth > 0 ? ActualWidth : SystemParameters.WorkArea.Width;
            double h = ActualHeight > 0 ? ActualHeight : SystemParameters.WorkArea.Height;
            bool changed = false;

            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                IOverlayEffect effect = _effects[i];
                if (effect.Step(dt, w, h))
                {
                    changed = true;
                }

                if (!effect.IsActive)
                {
                    _effects.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                InvalidateVisual();
            }
        }

        public void UpdateRealCursorOverlayPoint(Point realCursorOverlayPos)
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i].WantsCursorTracking)
                {
                    _effects[i].UpdateCursorPoint(realCursorOverlayPos);
                }
            }
        }

        public void SetSqueegeeWipeProgress(double wipeFraction)
        {
            double clamped = Math.Max(0.0, Math.Min(1.0, wipeFraction));
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i].CountsAsPaint)
                {
                    _effects[i].SetSqueegeeWipeFraction(clamped);
                }
            }
            InvalidateVisual();
        }

        public void ClearPaintEffectsOnly()
        {
            bool removed = false;
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                if (_effects[i].CountsAsPaint)
                {
                    _effects[i].Clear();
                    _effects.RemoveAt(i);
                    removed = true;
                }
            }

            if (removed)
            {
                InvalidateVisual();
            }
        }

        public void ClearAllPaint()
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                _effects[i].Clear();
            }
            _effects.Clear();
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double w = ActualWidth > 0 ? ActualWidth : SystemParameters.VirtualScreenWidth;
            double h = ActualHeight > 0 ? ActualHeight : SystemParameters.VirtualScreenHeight;

            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i].IsActive)
                {
                    _effects[i].Render(dc, w, h);
                }
            }
        }
    }

    public sealed partial class GraffitiOverlayWindow : Window
    {
        public GraffitiCanvas Canvas => PaintSurface;

        public GraffitiOverlayWindow()
        {
            InitializeComponent();

            Rect workArea = SystemParameters.WorkArea;
            Left = workArea.Left;
            Top = workArea.Top;
            Width = workArea.Width;
            Height = workArea.Height;

            Loaded += (_, _) =>
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                NativeMethods.ApplyOverlayNoActivateStyle(hwnd, clickThrough: true);
            };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.ApplyOverlayNoActivateStyle(hwnd, clickThrough: true);
            NativeMethods.AttachNoActivateHook(HwndSource.FromHwnd(hwnd));
        }

        /// <summary>
        /// Moves and resizes this click-through glass overlay to cover the exact monitor work area
        /// currently hosting <paramref name="anchorWindow"/> (DPI-safe across multi-monitor setups).
        /// </summary>
        public void MoveToMonitorContaining(Window anchorWindow)
        {
            IntPtr anchorHwnd = new WindowInteropHelper(anchorWindow).Handle;
            System.Drawing.Rectangle workPx = anchorHwnd != IntPtr.Zero
                ? System.Windows.Forms.Screen.FromHandle(anchorHwnd).WorkingArea
                : System.Windows.Forms.Screen.PrimaryScreen?.WorkingArea ?? new System.Drawing.Rectangle(0, 0, 1920, 1080);

            IntPtr overlayHwnd = new WindowInteropHelper(this).Handle;
            if (overlayHwnd != IntPtr.Zero)
            {
                // Call twice so PerMonitorV2 DPI scaling updates on the first cross-monitor move and sizes accurately on the second.
                NativeMethods.MoveWindowToPhysicalBounds(overlayHwnd, workPx.Left, workPx.Top, workPx.Width, workPx.Height);
                NativeMethods.MoveWindowToPhysicalBounds(overlayHwnd, workPx.Left, workPx.Top, workPx.Width, workPx.Height);
                UpdateLayout();
            }
        }
    }
}

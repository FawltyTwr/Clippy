using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;

namespace PaperClip
{
    internal static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll", SetLastError = false)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [DllImport("user32.dll", SetLastError = false)]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = false)]
        internal static extern uint GetClipboardSequenceNumber();

        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TRANSPARENT = 0x00000020L;
        private const long WS_EX_TOOLWINDOW = 0x00000080L;
        private const long WS_EX_LAYERED = 0x00080000L;
        private const long WS_EX_NOACTIVATE = 0x08000000L;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;

        internal const int WM_POWERBROADCAST = 0x0218;
        private const int PBT_POWERSETTINGCHANGE = 0x8013;
        private const uint DEVICE_NOTIFY_WINDOW_HANDLE = 0x00000000;
        private static readonly Guid GuidConsoleDisplayState = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct POWERBROADCAST_SETTING
        {
            public Guid PowerSetting;
            public uint DataLength;
            public byte Data;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, ref Guid powerSettingGuid, uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnregisterPowerSettingNotification(IntPtr handle);

        internal static IntPtr RegisterDisplayStateNotification(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            Guid guid = GuidConsoleDisplayState;
            return RegisterPowerSettingNotification(hwnd, ref guid, DEVICE_NOTIFY_WINDOW_HANDLE);
        }

        internal static bool TryParseDisplayPowerMessage(int msg, IntPtr wParam, IntPtr lParam, out bool isDisplayOff)
        {
            isDisplayOff = false;
            if (msg == WM_POWERBROADCAST && wParam.ToInt32() == PBT_POWERSETTINGCHANGE && lParam != IntPtr.Zero)
            {
                POWERBROADCAST_SETTING setting = Marshal.PtrToStructure<POWERBROADCAST_SETTING>(lParam);
                if (setting.PowerSetting == GuidConsoleDisplayState && setting.DataLength >= 1)
                {
                    // 0 = Display Off, 1 = Display On, 2 = Display Dimmed
                    isDisplayOff = setting.Data == 0;
                    return true;
                }
            }

            return false;
        }

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        private static IntPtr GetWindowLongPtrSafe(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size == 8
                ? GetWindowLongPtr64(hWnd, nIndex)
                : new IntPtr(GetWindowLong32(hWnd, nIndex));
        }

        private static void SetWindowLongPtrSafe(IntPtr hWnd, int nIndex, IntPtr newValue)
        {
            if (IntPtr.Size == 8)
            {
                SetWindowLongPtr64(hWnd, nIndex, newValue);
            }
            else
            {
                SetWindowLong32(hWnd, nIndex, newValue.ToInt32());
            }
        }

        private static readonly IntPtr HwndTopmost = new IntPtr(-1);

        internal static void MoveWindowToPhysicalBounds(IntPtr hwnd, int x, int y, int width, int height)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            SetWindowPos(
                hwnd,
                HwndTopmost,
                x,
                y,
                width,
                height,
                SWP_NOACTIVATE);
        }

        internal static void EnsureTopmostOrder(IntPtr overlayHwnd, IntPtr clippyHwnd, bool overlayAboveClippy = false)
        {
            const uint flags = SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE;
            if (overlayAboveClippy)
            {
                if (overlayHwnd != IntPtr.Zero)
                {
                    SetWindowPos(overlayHwnd, HwndTopmost, 0, 0, 0, 0, flags);
                    if (clippyHwnd != IntPtr.Zero)
                    {
                        // Anchor Clippy directly behind the overlay window in the topmost band
                        SetWindowPos(clippyHwnd, overlayHwnd, 0, 0, 0, 0, flags);
                    }
                }
                else if (clippyHwnd != IntPtr.Zero)
                {
                    SetWindowPos(clippyHwnd, HwndTopmost, 0, 0, 0, 0, flags);
                }
                return;
            }

            if (clippyHwnd != IntPtr.Zero)
            {
                SetWindowPos(clippyHwnd, HwndTopmost, 0, 0, 0, 0, flags);
                if (overlayHwnd != IntPtr.Zero)
                {
                    // Anchor the overlay directly behind Clippy so Clippy + bubble stay cleanly in front
                    SetWindowPos(overlayHwnd, clippyHwnd, 0, 0, 0, 0, flags);
                }
            }
            else if (overlayHwnd != IntPtr.Zero)
            {
                SetWindowPos(overlayHwnd, HwndTopmost, 0, 0, 0, 0, flags);
            }
        }

        internal static void MoveWindowPosition(IntPtr hwnd, int xPx, int yPx)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            SetWindowPos(
                hwnd,
                IntPtr.Zero,
                xPx,
                yPx,
                0,
                0,
                SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        }

        internal static bool AllowMainWindowActivation { get; set; }

        internal static void ApplyOverlayNoActivateStyle(IntPtr hwnd, bool clickThrough, bool allowActivate = false)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            long exStyle = GetWindowLongPtrSafe(hwnd, GWL_EXSTYLE).ToInt64();
            exStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW;

            if (allowActivate)
            {
                exStyle &= ~WS_EX_NOACTIVATE;
            }
            else
            {
                exStyle |= WS_EX_NOACTIVATE;
            }

            if (clickThrough)
            {
                exStyle |= WS_EX_TRANSPARENT;
            }
            else
            {
                exStyle &= ~WS_EX_TRANSPARENT;
            }

            SetWindowLongPtrSafe(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));
            SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
        }

        internal static void AttachNoActivateHook(HwndSource? source)
        {
            source?.AddHook(NoActivateWndProc);
        }

        private static IntPtr NoActivateWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_MOUSEACTIVATE && !AllowMainWindowActivation)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }

            return IntPtr.Zero;
        }

        internal static bool TryGetForegroundWindowRect(IntPtr ownHwnd, out RECT rect)
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd != IntPtr.Zero && hwnd != ownHwnd && GetWindowRect(hwnd, out rect))
            {
                int width = rect.Right - rect.Left;
                int height = rect.Bottom - rect.Top;
                if (width >= 240 && height >= 120)
                {
                    return true;
                }
            }

            rect = default;
            return false;
        }

        internal static bool TryGetActiveWindowTitle(out string title)
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd != IntPtr.Zero)
            {
                StringBuilder sb = new StringBuilder(256);
                int length = GetWindowText(hwnd, sb, sb.Capacity);
                if (length > 0)
                {
                    title = sb.ToString();
                    return true;
                }
            }

            title = string.Empty;
            return false;
        }

        internal static bool TryGetCursorPosition(out int x, out int y)
        {
            if (GetCursorPos(out POINT pt))
            {
                x = pt.X;
                y = pt.Y;
                return true;
            }

            x = 0;
            y = 0;
            return false;
        }

        internal static bool TryGetLastInputTick(out uint tick)
        {
            LASTINPUTINFO info = new LASTINPUTINFO
            {
                cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>()
            };

            if (GetLastInputInfo(ref info))
            {
                tick = info.dwTime;
                return true;
            }

            tick = 0;
            return false;
        }
    }
}

using System.Runtime.InteropServices;

namespace Arbor.WebView2;

/// <summary>The few user32 calls a single window and its message loop need.</summary>
internal static class Win32
{
    public const uint WM_NULL = 0x0000, WM_DESTROY = 0x0002, WM_MOVE = 0x0003, WM_SIZE = 0x0005,
        WM_SETFOCUS = 0x0007, WM_CLOSE = 0x0010, WM_DPICHANGED = 0x02E0, WM_APP = 0x8000;

    public const uint WS_OVERLAPPEDWINDOW = 0x00CF0000;
    public const nint SIZE_MINIMIZED = 1;
    public const int SW_SHOW = 5;
    public const uint SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010;
    public const uint SPI_GETWORKAREA = 0x0030;
    public const int COLOR_WINDOW = 5;
    public const nint IDC_ARROW = 32512;
    public const nint DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4;

    [StructLayout(LayoutKind.Sequential)]
    public struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public nint lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public nint hInstance;
        public nint hIcon;
        public nint hCursor;
        public nint hbrBackground;
        public nint lpszMenuName;
        public nint lpszClassName;
        public nint hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG
    {
        public nint hwnd;
        public uint message;
        public nint wParam;
        public nint lParam;
        public uint time;
        public int ptX;
        public int ptY;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int left, top, right, bottom;
    }

    [DllImport("kernel32", CharSet = CharSet.Unicode)]
    public static extern nint GetModuleHandleW(string? name);

    [DllImport("user32", SetLastError = true)]
    public static extern ushort RegisterClassExW(in WNDCLASSEXW windowClass);

    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern nint CreateWindowExW(uint exStyle, string className, string windowName, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

    [DllImport("user32")]
    public static extern nint DefWindowProcW(nint hwnd, uint message, nint wParam, nint lParam);

    [DllImport("user32")]
    public static extern int DestroyWindow(nint hwnd);

    [DllImport("user32")]
    public static extern int ShowWindow(nint hwnd, int command);

    [DllImport("user32")]
    public static extern int SetForegroundWindow(nint hwnd);

    [DllImport("user32")]
    public static extern int GetMessageW(out MSG message, nint hwnd, uint first, uint last);

    [DllImport("user32")]
    public static extern int TranslateMessage(in MSG message);

    [DllImport("user32")]
    public static extern nint DispatchMessageW(in MSG message);

    [DllImport("user32")]
    public static extern int PostMessageW(nint hwnd, uint message, nint wParam, nint lParam);

    [DllImport("user32")]
    public static extern void PostQuitMessage(int exitCode);

    [DllImport("user32")]
    public static extern int GetClientRect(nint hwnd, out RECT rect);

    [DllImport("user32")]
    public static extern int SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);

    [DllImport("user32")]
    public static extern nint LoadCursorW(nint instance, nint name);

    [DllImport("user32")]
    public static extern int SetProcessDpiAwarenessContext(nint context);

    [DllImport("user32")]
    public static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("user32")]
    public static extern int AdjustWindowRectExForDpi(ref RECT rect, uint style, int menu, uint exStyle, uint dpi);

    [DllImport("user32")]
    public static extern int SystemParametersInfoW(uint action, uint param, out RECT value, uint winIni);
}

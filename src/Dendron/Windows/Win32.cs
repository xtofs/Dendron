using System.Runtime.InteropServices;

namespace Dendron.WebView2;

/// <summary>The few user32 calls a single window and its message loop need.</summary>
internal static partial class Win32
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
    public const int SW_HIDE = 0, SW_SHOWMAXIMIZED = 3, SW_SHOWMINIMIZED = 2;
    public const uint WPF_RESTORETOMAXIMIZED = 0x0002, MONITOR_DEFAULTTONULL = 0;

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

    [StructLayout(LayoutKind.Sequential)]
    public struct WINDOWPLACEMENT
    {
        public uint length;
        public uint flags;
        public uint showCmd;
        public int minX, minY, maxX, maxY;
        public RECT normal;
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint GetModuleHandleW(string? name);

    [LibraryImport("user32", SetLastError = true)]
    public static partial ushort RegisterClassExW(in WNDCLASSEXW windowClass);

    [LibraryImport("user32", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint CreateWindowExW(uint exStyle, string className, string windowName, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

    [LibraryImport("user32")]
    public static partial nint DefWindowProcW(nint hwnd, uint message, nint wParam, nint lParam);

    [LibraryImport("user32")]
    public static partial int DestroyWindow(nint hwnd);

    [LibraryImport("user32")]
    public static partial int ShowWindow(nint hwnd, int command);

    [LibraryImport("user32")]
    public static partial int SetForegroundWindow(nint hwnd);

    [LibraryImport("user32")]
    public static partial int GetMessageW(out MSG message, nint hwnd, uint first, uint last);

    [LibraryImport("user32")]
    public static partial int TranslateMessage(in MSG message);

    [LibraryImport("user32")]
    public static partial nint DispatchMessageW(in MSG message);

    [LibraryImport("user32")]
    public static partial int PostMessageW(nint hwnd, uint message, nint wParam, nint lParam);

    [LibraryImport("user32")]
    public static partial void PostQuitMessage(int exitCode);

    [LibraryImport("user32")]
    public static partial int GetClientRect(nint hwnd, out RECT rect);

    [LibraryImport("user32")]
    public static partial int SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32")]
    public static partial nint LoadCursorW(nint instance, nint name);

    [LibraryImport("user32")]
    public static partial int SetProcessDpiAwarenessContext(nint context);

    [LibraryImport("user32")]
    public static partial uint GetDpiForWindow(nint hwnd);

    [LibraryImport("user32")]
    public static partial int AdjustWindowRectExForDpi(ref RECT rect, uint style, int menu, uint exStyle, uint dpi);

    [LibraryImport("user32")]
    public static partial int SystemParametersInfoW(uint action, uint param, out RECT value, uint winIni);

    [LibraryImport("user32")]
    public static partial int GetWindowPlacement(nint hwnd, ref WINDOWPLACEMENT placement);

    [LibraryImport("user32")]
    public static partial int SetWindowPlacement(nint hwnd, in WINDOWPLACEMENT placement);

    [LibraryImport("user32")]
    public static partial nint MonitorFromRect(in RECT rect, uint flags);
}

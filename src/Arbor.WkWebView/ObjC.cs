using System.Runtime.InteropServices;

namespace Arbor.WkWebView;

/// <summary>
/// The little of the Objective-C runtime this host needs. objc_msgSend is not variadic on
/// arm64, so every argument shape needs its own declaration.
/// </summary>
internal static class ObjC
{
    private const string Lib = "/usr/lib/libobjc.A.dylib";
    private const string System = "/usr/lib/libSystem.dylib";

    static ObjC()
    {
        NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit");
        NativeLibrary.Load("/System/Library/Frameworks/WebKit.framework/WebKit");
    }

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct Super(nint Receiver, nint SuperClass);

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct Point(double X, double Y);

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct Rect(double X, double Y, double Width, double Height);

    [DllImport(Lib)] public static extern nint objc_getClass(string name);
    [DllImport(Lib)] public static extern nint sel_registerName(string name);
    [DllImport(Lib)] public static extern nint objc_allocateClassPair(nint superclass, string name, nint extraBytes);
    [DllImport(Lib)] public static extern void objc_registerClassPair(nint cls);
    [DllImport(Lib)] public static extern byte class_addMethod(nint cls, nint selector, nint implementation, string types);
    [DllImport(Lib)] public static extern nint objc_autoreleasePoolPush();
    [DllImport(Lib)] public static extern void objc_autoreleasePoolPop(nint pool);

    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint selector);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint selector, nint a);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint selector, nint a, nint b);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint selector, nint a, nint b, nint c);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint selector, nint a, nint b, byte c);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint selector, Rect a, nint b);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint selector, Rect a, nint b, nint c, byte d);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern unsafe nint Send(nint self, nint selector, char* characters, nint length);

    [DllImport(Lib, EntryPoint = "objc_msgSendSuper")]
    public static extern void SendSuper(in Super super, nint selector, nint a, nint b);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern nint SendEvent(nint self, nint selector, nint type, Point location, nint flags,
        double timestamp, nint window, nint context, short subtype, nint data1, nint data2);

    [DllImport(System)] public static extern unsafe void dispatch_async_f(nint queue, nint context, delegate* unmanaged<nint, void> work);

    /// <summary>The queue serviced by the main thread's run loop.</summary>
    public static readonly nint MainQueue = NativeLibrary.GetExport(NativeLibrary.Load(System), "_dispatch_main_q");

    public static nint Class(string name) => objc_getClass(name);
    public static nint Sel(string name) => sel_registerName(name);
    public static nint New(string className) => Send(Send(Class(className), Sel("alloc")), Sel("init"));

    /// <summary>An autoreleased NSString. Call on the main thread.</summary>
    public static unsafe nint String(string value)
    {
        fixed (char* characters = value)
        {
            var allocated = Send(Class("NSString"), Sel("alloc"));
            var created = Send(allocated, Sel("initWithCharacters:length:"), characters, value.Length);
            return Send(created, Sel("autorelease"));
        }
    }

    public static string? Text(nint nsString) => Marshal.PtrToStringUTF8(Send(nsString, Sel("UTF8String")));
}

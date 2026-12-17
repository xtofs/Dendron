// Probe for a native WebKitGTK host (docs/linux-investigation.md). Not part of the solution.
// Run it in a container: see Dockerfile and the commands in the findings.
using System.Runtime.InteropServices;

// Minimal WebKitGTK 4.1 host probe: window, page, script injection, page->C#, C#->page, close.
const string Gtk = "libgtk-3.so.0", Wk = "libwebkit2gtk-4.1.so.0", Gobj = "libgobject-2.0.so.0", Glib = "libglib-2.0.so.0", Jsc = "libjavascriptcoregtk-4.1.so.0";

nint window = 0, view = 0;
var loop = true;

NativeMethods.gtk_init(0, 0);
var content = NativeMethods.webkit_user_content_manager_new();
Holder.View = NativeMethods.webkit_web_view_new_with_user_content_manager(content);

// Page -> C#
unsafe { NativeMethods.g_signal_connect_data(content, "script-message-received::dendron", (nint)(delegate* unmanaged<nint, nint, nint, void>)&Received, 0, 0, 0); }
NativeMethods.webkit_user_content_manager_register_script_message_handler(content, "dendron", 0);

var script = NativeMethods.webkit_user_script_new("window.dendronHost = { post: t => window.webkit.messageHandlers.dendron.postMessage(t) }; window.addEventListener('DOMContentLoaded', () => dendronHost.post('hello ' + innerWidth + 'x' + innerHeight));", 0, 0, 0, 0);
NativeMethods.webkit_user_content_manager_add_script(content, script);

Holder.Window = NativeMethods.gtk_window_new(0);
NativeMethods.gtk_window_set_title(Holder.Window, "probe");
NativeMethods.gtk_window_set_default_size(Holder.Window, 600, 300);
NativeMethods.gtk_container_add(Holder.Window, Holder.View);
unsafe { NativeMethods.g_signal_connect_data(Holder.Window, "destroy", (nint)(delegate* unmanaged<nint, nint, void>)&Destroyed, 0, 0, 0); }
NativeMethods.webkit_web_view_load_html(Holder.View, "<body>x</body>", 0);
NativeMethods.gtk_widget_show_all(Holder.Window);

// A thread other than the GTK one asks for evaluation through g_idle_add.
_ = Task.Run(async () =>
{
    await Task.Delay(1500);
    Console.WriteLine("-> evaluating from another thread");
    unsafe { NativeMethods.g_idle_add((nint)(delegate* unmanaged<nint, int>)&Evaluate, 0); }
    await Task.Delay(1000);
    unsafe { NativeMethods.g_idle_add((nint)(delegate* unmanaged<nint, int>)&CloseIt, 0); }
});

NativeMethods.gtk_main();
Console.WriteLine("main loop ended, Run would return");
return 0;

[UnmanagedCallersOnly] static void Received(nint manager, nint jsValue, nint data)
{
    var text = Marshal.PtrToStringUTF8(NativeMethods.jsc_value_to_string(NativeMethods.webkit_javascript_result_get_js_value(jsValue)));
    Console.WriteLine($"<- page says: {text}");
}
[UnmanagedCallersOnly] static void Destroyed(nint w, nint data) => NativeMethods.gtk_main_quit();
[UnmanagedCallersOnly] static int Evaluate(nint data)
{
    NativeMethods.webkit_web_view_evaluate_javascript(Holder.View, "dendronHost.post('evaluated ' + document.body.textContent)", -1, 0, 0, 0, 0, 0);
    return 0;
}
[UnmanagedCallersOnly] static int CloseIt(nint data) { NativeMethods.gtk_window_close(Holder.Window); return 0; }

static class Holder { public static nint Window, View; }
static class NativeMethods
{
    [DllImport("libgtk-3.so.0")] public static extern void gtk_init(nint argc, nint argv);
    [DllImport("libgtk-3.so.0")] public static extern nint gtk_window_new(int type);
    [DllImport("libgtk-3.so.0")] public static extern void gtk_window_set_title(nint w, string title);
    [DllImport("libgtk-3.so.0")] public static extern void gtk_window_set_default_size(nint w, int width, int height);
    [DllImport("libgtk-3.so.0")] public static extern void gtk_container_add(nint c, nint w);
    [DllImport("libgtk-3.so.0")] public static extern void gtk_widget_show_all(nint w);
    [DllImport("libgtk-3.so.0")] public static extern void gtk_window_close(nint w);
    [DllImport("libgtk-3.so.0")] public static extern void gtk_main();
    [DllImport("libgtk-3.so.0")] public static extern void gtk_main_quit();
    [DllImport("libgobject-2.0.so.0")] public static extern nuint g_signal_connect_data(nint instance, string signal, nint handler, nint data, nint destroy, int flags);
    [DllImport("libglib-2.0.so.0")] public static extern uint g_idle_add(nint function, nint data);
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern nint webkit_user_content_manager_new();
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern nint webkit_web_view_new_with_user_content_manager(nint m);
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern int webkit_user_content_manager_register_script_message_handler(nint m, string name, nint world);
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern nint webkit_user_script_new(string source, int frames, int time, nint allow, nint block);
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern void webkit_user_content_manager_add_script(nint m, nint s);
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern void webkit_web_view_load_html(nint v, string html, nint baseUri);
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern void webkit_web_view_evaluate_javascript(nint v, string script, nint length, nint world, nint source, nint cancellable, nint callback, nint data);
    [DllImport("libwebkit2gtk-4.1.so.0")] public static extern nint webkit_javascript_result_get_js_value(nint r);
    [DllImport("libjavascriptcoregtk-4.1.so.0")] public static extern nint jsc_value_to_string(nint v);
}

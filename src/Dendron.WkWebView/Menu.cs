using static Dendron.WkWebView.ObjC;

namespace Dendron.WkWebView;

/// <summary>
/// macOS delivers Cmd+C, Cmd+V and friends through menu items, so without an Edit menu
/// they do nothing in a text field.
/// </summary>
internal static class Menu
{
    public static nint Create(string title)
    {
        var bar = New("NSMenu");
        // performClose: rather than terminate:, so that Run() returns.
        Add(bar, title, ($"Quit {title}", "performClose:", "q"));
        Add(bar, "Edit",
            ("Undo", "undo:", "z"), ("Redo", "redo:", "Z"), ("Cut", "cut:", "x"),
            ("Copy", "copy:", "c"), ("Paste", "paste:", "v"), ("Select All", "selectAll:", "a"));
        return bar;
    }

    private static void Add(nint bar, string title, params (string Title, string Action, string Key)[] items)
    {
        var menu = Send(Send(Class("NSMenu"), Sel("alloc")), Sel("initWithTitle:"), ObjC.String(title));
        foreach (var item in items)
        {
            var created = Send(Send(Class("NSMenuItem"), Sel("alloc")), Sel("initWithTitle:action:keyEquivalent:"),
                ObjC.String(item.Title), Sel(item.Action), ObjC.String(item.Key));
            Send(menu, Sel("addItem:"), created);
        }

        var holder = New("NSMenuItem");
        Send(holder, Sel("setSubmenu:"), menu);
        Send(bar, Sel("addItem:"), holder);
    }
}

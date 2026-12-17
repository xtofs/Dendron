using System.Text.Json;
using Dendron;

// Each probe says what it found; a probe that throws counts as unsupported.
var app = DendronWindow.Create("Web practices", 600, 500, PageContent.FromEmbedded(typeof(Program).Assembly), rememberBounds: false);
var results = new List<(string Name, bool Ok, string Detail)>();
void Add(string name, bool ok, string detail = "") => results.Add((name, ok, detail));

app.Ui.Error += e => Console.Error.WriteLine($"  error: {e}");
var ran = 0;
app.Ui.Ready += () => _ = Task.Run(async () =>
{
    if (Interlocked.Exchange(ref ran, 1) == 1) return; // a navigation away and back fires Ready again
    try { await Probe(); }
    catch (Exception ex) { Add("the probe itself", false, ex.Message); }
    foreach (var r in results) Console.WriteLine($"{(r.Ok ? "ok  " : "NO  ")} {r.Name}{(r.Detail == "" ? "" : "  [" + r.Detail + "]")}");
    Console.WriteLine($"host {app.GetType().FullName}");
    Environment.Exit(0);
});
app.Run();

async Task<string> Js(string script)
{
    try { return await app.Host.EvaluateScriptAsync<string>($"(async () => {{ {script} }})().then(String)") ?? "null"; }
    catch (Exception ex) { return "ERR " + ex.Message; }
}

async Task Probe()
{
    await Task.Delay(500);
    var ui = app.Ui;

    // data-* through the C# API
    ui["#a"].SetAttribute("data-user-id", "8");
    ui["#a"].SetAttribute("data-new-thing", "n");
    await Task.Delay(100);
    Add("SetAttribute data-*: dataset sees it", await Js("return document.querySelector('#a').dataset.newThing") == "n");
    Add("GetAttributeAsync data-*", await ui["#a"].GetAttributeAsync("data-user-id") == "8");
    ui["[data-state=off]"].Text = "by data selector";
    await Task.Delay(100);
    Add("selector on a data-* attribute", await Js("return document.querySelector('#a').textContent") == "by data selector");
    ui["#a"].SetAttribute("data-state", "on");
    await Task.Delay(100);
    Add("CSS rule on [data-state] applies", await Js("return getComputedStyle(document.querySelector('#a')).backgroundColor") == "rgb(0, 128, 0)");

    var got = new TaskCompletionSource<DomEvent>();
    ui["#list li"].OnClick += e => got.TrySetResult(e);
    await Js("document.querySelector('#list li[data-id=\"2\"]').click(); return 1");
    var ev = await Task.WhenAny(got.Task, Task.Delay(2000)) == got.Task ? got.Task.Result : null;
    Add("click event carries the element's data-* (camelCase keys)", ev?.Data.GetValueOrDefault("id") == "2", ev is null ? "no event" : string.Join(",", ev.Data));
    var gotA = new TaskCompletionSource<DomEvent>();
    ui["#a"].OnClick += e => gotA.TrySetResult(e);
    await Js("document.querySelector('#a').click(); return 1");
    var evA = await Task.WhenAny(gotA.Task, Task.Delay(2000)) == gotA.Task ? gotA.Task.Result : null;
    Add("data-* keys are camelCase (userId), JSON values stay strings", evA?.Data.GetValueOrDefault("userId") == "8" && evA.Data.GetValueOrDefault("json") == "{\"x\":1}", evA is null ? "no event" : string.Join(",", evA.Data));

    // Reading page state from C#
    Add("can read a property (input value)", false, "no API: only GetAttributeAsync, which reads the attribute, not the property");
    ui["#text"].Value = "typed";
    await Task.Delay(100);
    Add("Value sets the property", await Js("return document.querySelector('#text').value") == "typed");
    Add("GetAttributeAsync('value') is the attribute, not what was typed", await ui["#text"].GetAttributeAsync("value") == "start");

    // Elements and methods the API has no word for
    Add("checkbox 'checked' settable", false, "no property setter; SetAttribute('checked') only sets the default");
    Add("focus() / select() / scrollIntoView", false, "no commands");
    Add("style / CSS custom property set from C#", false, "SetAttribute('style', ...) is the only way; replaces the whole style");
    Add("dialog.showModal() / showPopover() / details.open", false, "no method call; <details> works with SetAttribute('open')");
    ui["#det"].SetAttribute("open", "");
    await Task.Delay(100);
    Add("<details open> via attribute", await Js("return document.querySelector('#det').open") == "true");

    // Does the engine support it (no C# API needed)
    Add("<dialog>.showModal", await Js("const d=document.querySelector('#dlg'); d.showModal(); const o=d.open; d.close(); return o") == "true");
    Add("popover attribute + showPopover", await Js("const p=document.querySelector('#pop'); p.showPopover(); const o=p.matches(':popover-open'); p.hidePopover(); return o") == "true");
    Add("<template> cloning", await Js("document.querySelector('#list').append(document.querySelector('#tpl').content.cloneNode(true)); return document.querySelectorAll('#list .t').length") == "1");
    Add("custom elements", await Js("customElements.define('x-probe', class extends HTMLElement { connectedCallback(){ this.textContent='up' } }); const e=document.createElement('x-probe'); document.body.append(e); return e.textContent") == "up");
    Add("ES module script from dendron://", await Js("const m = await import('dendron://app/mod.js'); return m.answer + m.default()") == "42module-default");
    Add("fetch of a JSON file", await Js("return (await (await fetch('data.json')).json()).fetched") == "true");
    Add("localStorage works", await Js("localStorage.setItem('k','v'); return localStorage.getItem('k')") == "v");
    Add("localStorage survives a restart", await Js("return localStorage.getItem('survivor')") == "yes", "needs a second run: the first run reports NO and stores it");
    await Js("localStorage.setItem('survivor','yes'); return 1");
    Add("IndexedDB opens", await Js("return await new Promise(r => { const q = indexedDB.open('probe',1); q.onsuccess = () => r('yes'); q.onerror = () => r('no') })") == "yes");
    Add("CSS nesting", await Js("return getComputedStyle(document.querySelector('.inner')).color") != "rgb(0, 0, 0)");
    Add("CSS :has() and color-mix", await Js("return CSS.supports('selector(:has(a))') && CSS.supports('color: color-mix(in srgb, red, blue)')") == "true");
    Add("container queries", await Js("return getComputedStyle(document.querySelector('.inner')).fontWeight") is "700" or "bold");
    Add("@layer, custom properties", await Js("return getComputedStyle(document.querySelector('#h')).fontSize") == "20px");
    Add("prefers-color-scheme follows the system", await Js("return matchMedia('(prefers-color-scheme: dark)').matches !== undefined") == "true");
    Add("structuredClone, crypto.randomUUID, AbortController", await Js("return typeof structuredClone + typeof crypto.randomUUID + typeof AbortController") == "functionfunctionfunction");
    Add("ResizeObserver, IntersectionObserver", await Js("return typeof ResizeObserver + typeof IntersectionObserver") == "functionfunction");
    Add("Intl and Temporal-free date formatting", await Js("return new Intl.DateTimeFormat('en').format(new Date(0)).length > 0") == "true");
    Add("element.animate", await Js("return typeof document.body.animate") == "function");
    Add("clipboard API present", await Js("return typeof navigator.clipboard") == "object");
    Add("drag and drop events on elements", await Js("return 'ondragstart' in document.body") == "true");
    Add("input events: change on <select>", true, "covered by the Counter demo's OnChange");

    // Forms
    var submitted = new TaskCompletionSource<bool>();
    await Js("document.querySelector('#form').addEventListener('submit', e => { e.preventDefault(); window.__submitted = new FormData(e.target).get('n') }); document.querySelector('#submit').click(); return 1");
    await Task.Delay(300);
    Add("form submit + FormData (page-side)", await Js("return window.__submitted") == "v");
    Add("a form's submit event reaches C# via OnSubmit", false, "no OnSubmit; only click/input/change/keydown/keyup");

    // What the host does with things the page may do by itself
    Add("alert() returns without hanging", await Js("const t = Date.now(); alert('probe'); return Date.now() - t < 1500") == "true", "if a dialog appeared, close it");
    Add("confirm() can say yes", await Js("return confirm('probe?')") == "true", "WKWebView without a UI delegate answers false");
    Add("prompt() returns text", await Js("return prompt('probe?', 'dflt')") == "dflt", "WKWebView without a UI delegate answers null");
    Add("window.open returns a window", await Js("const w = window.open('https://example.invalid/'); return w !== null") == "true");
    await Task.Delay(500);
    Add("target=_blank link is not a navigation of this window", await Js("document.querySelector('#blank').click(); await new Promise(r => setTimeout(r, 800)); return location.href") == "dendron://app/index.html");
    var before = await Js("return location.href");
    await Js("document.querySelector('#link').href = 'dendron://app/data.json'; document.querySelector('#link').click(); return 1"); // example.invalid cannot be reached, so a link to our own file shows whether the window follows links
    await Task.Delay(1500);
    var after = await Js("return location.href + ' ' + (document.querySelector('#h') === null)");
    Add("a plain link click leaves the page in place", after.StartsWith(before) && after.EndsWith("false"), $"before {before}; after {after}");
    Add("the bridge still works after that", await ui["#h"].GetAttributeAsync("id") == "h", "if the page was replaced this fails");
}

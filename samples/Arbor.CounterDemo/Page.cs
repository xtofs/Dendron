namespace Arbor.CounterDemo;

internal static class Page
{
  public const string Html = """
        <!DOCTYPE html>
        <html>
        <head>
          <meta charset="utf-8">
          <style>
            body { font: 15px system-ui, sans-serif; margin: 24px; background: #fff; color: #222; }
            body.dark { background: #1e1f22; color: #eee; }
            #count { font-size: 56px; margin: 8px 0; }
            button, input[type=text] { font: inherit; padding: 6px 12px; }
            section { margin-top: 20px; }
          </style>
        </head>
        <body>
          <div id="status">Connecting…</div>
          <div id="count">0</div>
          <button id="decrement">-1</button>
          <button id="increment">+1</button>
          <button id="reset">Reset</button>
          <button id="theme">Toggle theme</button>
          <section>
            <input id="name" type="text" placeholder="Your name">
            <div id="greeting"></div>
            <div>keydown: <code id="keydown"></code> keyup: <code id="keyup"></code></div>
          </section>
          <section>
            <label><input id="details" type="checkbox"> Show details</label>
            <div id="info" hidden></div>
          </section>
        </body>
        </html>
        """;
}

namespace Arbor.SvgChessDemo;

internal static class Page
{
    public const string Html = """
        <!DOCTYPE html>
        <html>
        <head>
          <meta charset="utf-8">
          <style>
            body { font: 15px system-ui, sans-serif; margin: 0; padding: 20px; display: flex; gap: 20px; background: #262421; color: #eee; }
            #board { width: min(calc(100vh - 40px), calc(100vw - 240px)); aspect-ratio: 1; flex: none; }
            aside { flex: 1; }
            button { font: inherit; padding: 6px 12px; }
            .square { cursor: pointer; }
            .square.light { fill: #f0d9b5; }
            .square.dark { fill: #b58863; }
            .square.selected { fill: #f6f669; }
            .piece { pointer-events: none; transition: transform 150ms; user-select: none; }
            .piece text { font-size: 80px; text-anchor: middle; }
            .piece.white text { fill: #fff; stroke: #222; stroke-width: 2px; }
            .piece.black text { fill: #111; }
            .piece.selected text { stroke: #2b6cd4; stroke-width: 3px; }
          </style>
        </head>
        <body>
          <div id="board"></div>
          <aside>
            <h3 id="status">Loading…</h3>
            <button id="new-game">New game</button>
            <ol id="moves"></ol>
          </aside>
        </body>
        </html>
        """;
}

using Dendron;

namespace Dendron.SvgChessDemo;

internal sealed class ChessApp
{
    private readonly IDom ui;
    private Game _game = new();
    private Piece? _selected;

    public ChessApp(Dom dom)
    {
        ui = dom;

        // Delegated by selector, so these survive every re-render of the board.
        ui[".square"].OnClick += e => SquareClicked(int.Parse(e.Data["square"]));
        ui["#new-game"].OnClick += _ => NewGame();
        dom.Ready += LoadSprites;
        dom.Ready += NewGame;
    }

    // The sprite sheet goes into the page once, so the pieces can refer to it as #white-king etc.
    // (an external pieces.svg#id reference would depend on how the page is loaded).
    private void LoadSprites()
    {
        using var stream = typeof(ChessApp).Assembly.GetManifestResourceStream("ui/pieces.svg")!;
        var sheet = new StreamReader(stream).ReadToEnd();
        ui["#sprites"].Html = Html.Raw(sheet[sheet.IndexOf("<svg", StringComparison.Ordinal)..]);
    }

    private void NewGame()
    {
        _game = new Game();
        _selected = null;
        UpdateBoard();
        UpdateStatus();
        UpdateSidebar();
    }

    private void SquareClicked(int square)
    {
        var clicked = _game.At(square);

        if (clicked is not null && clicked.White == _game.WhiteToMove)
            Select(clicked == _selected ? null : clicked);
        else if (_selected is not null)
            Move(_selected, square);
    }

    private void Select(Piece? piece)
    {
        if (_selected is { } previous)
        {
            ui[$"#{Game.Name(previous.Square)}"].RemoveClass("selected");
            ui[$"#piece{previous.Id}"].RemoveClass("selected");
        }

        _selected = piece;

        if (piece is not null)
        {
            ui[$"#{Game.Name(piece.Square)}"].AddClass("selected");
            ui[$"#piece{piece.Id}"].AddClass("selected");
        }
    }

    // A move touches only what changed: no re-render of the board.
    private void Move(Piece piece, int target)
    {
        Select(null);
        var captured = _game.Move(piece, target);

        ui[$"#piece{piece.Id}"].SetAttribute("transform", Render.Transform(target));
        if (captured is not null)
            ui[$"#piece{captured.Id}"].Hidden = true;

        UpdateStatus();
        UpdateSidebar();
    }

    private void UpdateBoard() => ui["#board"].Html = Render.Board(_game);

    private void UpdateStatus() =>
        ui["#status"].Text = _game.WhiteToMove ? "White to move" : "Black to move";

    private void UpdateSidebar() => ui["#moves"].Html = Render.Moves(_game);
}

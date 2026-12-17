using System.Globalization;
using Dendron;

namespace Dendron.DiagramDemo;

/// <summary>
/// The model is the truth; every change to it is followed by the commands that bring the
/// canvas and the property panel up to date. Handlers run one at a time, so there are no locks.
/// </summary>
internal sealed class Editor
{
    private sealed record Drag(Shape Shape, double PointerX, double PointerY, double ShapeX, double ShapeY);

    private readonly Dom ui;
    private Shape? _selected;
    private Shape? _connectFrom;
    private Drag? _drag;
    private int _added;

    public Editor(Dom dom)
    {
        ui = dom;

        ui["#add-rectangle"].OnClick += _ => Add(ShapeKind.Rectangle);
        ui["#add-ellipse"].OnClick += _ => Add(ShapeKind.Ellipse);
        ui["#connect"].OnClick += _ => Connecting(_connectFrom is null ? _selected : null);
        ui["#delete"].OnClick += _ => DeleteSelected();
        // In a text box these keys edit the text. Checked is set only when the target is an input.
        ui["body"].OnKeyDown += e => { if (e.Checked is null && e.Key is "Delete" or "Backspace") DeleteSelected(); };

        ui[".shape"].On("pointerdown", ShapePressed);
        ui["#background"].On("pointerdown", _ => { Connecting(null); Select(null); });
        ui["body"].On("pointerup", _ => EndDrag());

        ui["#label"].OnInput += e => Edit(s =>
        {
            s.Label = e.Value ?? "";
            ui[$"#text{s.Id}"].Text = s.Label;
        });
        ui["#x"].OnInput += e => EditNumber(e, (s, v) => s.X = v);
        ui["#y"].OnInput += e => EditNumber(e, (s, v) => s.Y = v);
        ui["#width"].OnInput += e => EditNumber(e, (s, v) => s.Width = Math.Max(10, v));
        ui["#height"].OnInput += e => EditNumber(e, (s, v) => s.Height = Math.Max(10, v));
        ui["#colour"].OnInput += e => Edit(s =>
        {
            s.Colour = e.Value ?? s.Colour;
            ui[$"#body{s.Id}"].SetAttribute("fill", s.Colour);
        });

        dom.Ready += RenderAll;
    }

    private Diagram Diagram { get; } = new();

    private void Add(ShapeKind kind)
    {
        var step = _added++ % 8;
        var shape = Diagram.Add(kind, 40 + step * 40, 40 + step * 40);
        _selected = shape;
        _connectFrom = null;
        RenderAll();
    }

    /// <summary>Changes the diagram wholesale. Nothing that referred to the old one survives.</summary>
    public void Replace(Action<Diagram> change)
    {
        EndDrag();
        Connecting(null);
        _selected = null;
        change(Diagram);
        RenderAll();
    }

    private void RenderAll()
    {
        using var batch = ui.Batch();
        ui["#links"].Html = Render.Links(Diagram);
        ui["#shapes"].Html = Render.Shapes(Diagram, _selected);
        ShowSelection();
    }

    private void ShapePressed(DomEvent e)
    {
        var shape = Diagram[int.Parse(e.Data["shape"])];

        if (_connectFrom is { } from)
        {
            if (Diagram.Connect(from, shape)) ui["#links"].Html = Render.Links(Diagram);
            Connecting(null);
            Select(shape);
            return;
        }

        Select(shape);
        EndDrag(); // in case a pointerup was missed
        _drag = new Drag(shape, e.ClientX ?? 0, e.ClientY ?? 0, shape.X, shape.Y);
        ui["body"].On("pointermove", PointerMoved); // only listened to while dragging
    }

    private void PointerMoved(DomEvent e)
    {
        if (_drag is not { } drag) return;

        using var batch = ui.Batch(); // shape, links and panel change in the same frame
        drag.Shape.X = drag.ShapeX + (e.ClientX ?? 0) - drag.PointerX;
        drag.Shape.Y = drag.ShapeY + (e.ClientY ?? 0) - drag.PointerY;
        Place(drag.Shape);
        ui["#x"].Value = Render.Number(drag.Shape.X);
        ui["#y"].Value = Render.Number(drag.Shape.Y);
    }

    private void EndDrag()
    {
        if (_drag is null) return;
        _drag = null;
        ui["body"].Off("pointermove", PointerMoved);
    }

    // The shape's position and the links that end on it.
    private void Place(Shape shape)
    {
        ui[$"#shape{shape.Id}"].SetAttribute("transform", Render.Transform(shape));
        PlaceLinks(shape);
    }

    private void PlaceLinks(Shape shape)
    {
        foreach (var link in Diagram.Links.Where(l => l.From == shape || l.To == shape))
            ui[$"#link{link.Id}"].SetAttribute("d", Render.Path(link));
    }

    private void Select(Shape? shape)
    {
        if (shape == _selected) return;

        using var batch = ui.Batch();
        if (_selected is { } previous) ui[$"#shape{previous.Id}"].RemoveClass("selected");
        _selected = shape;
        if (shape is not null) ui[$"#shape{shape.Id}"].AddClass("selected");
        ShowSelection();
    }

    // Everything outside the canvas that depends on which shape is selected.
    private void ShowSelection()
    {
        ui["#delete"].Enabled = _selected is not null;
        ui["#connect"].Enabled = _selected is not null;
        ui["#properties"].Hidden = _selected is null;
        ui["#nothing"].Hidden = _selected is not null;

        if (_selected is not { } s) return;
        ui["#label"].Value = s.Label;
        ui["#x"].Value = Render.Number(s.X);
        ui["#y"].Value = Render.Number(s.Y);
        ui["#width"].Value = Render.Number(s.Width);
        ui["#height"].Value = Render.Number(s.Height);
        ui["#colour"].Value = s.Colour;
    }

    private void Connecting(Shape? from)
    {
        _connectFrom = from;
        if (from is null) ui["#connect"].RemoveClass("active");
        else ui["#connect"].AddClass("active");
        ui["#hint"].Text = from is null ? "" : "Click the shape to connect to.";
    }

    private void DeleteSelected()
    {
        if (_selected is not { } shape) return;

        EndDrag();
        Connecting(null);
        Diagram.Remove(shape);
        _selected = null;
        RenderAll();
    }

    private void Edit(Action<Shape> change)
    {
        if (_selected is { } shape) change(shape);
    }

    // The field being typed in is never written back to, which would move the caret.
    private void EditNumber(DomEvent e, Action<Shape, double> set)
    {
        if (!double.TryParse(e.Value, CultureInfo.InvariantCulture, out var value)) return;

        Edit(s =>
        {
            using var batch = ui.Batch();
            set(s, value);
            Resize(s);
            Place(s);
        });
    }

    private void Resize(Shape s)
    {
        var body = ui[$"#body{s.Id}"];
        if (s.Kind == ShapeKind.Rectangle)
        {
            body.SetAttribute("width", Render.Number(s.Width));
            body.SetAttribute("height", Render.Number(s.Height));
        }
        else
        {
            body.SetAttribute("cx", Render.Number(s.Width / 2));
            body.SetAttribute("cy", Render.Number(s.Height / 2));
            body.SetAttribute("rx", Render.Number(s.Width / 2));
            body.SetAttribute("ry", Render.Number(s.Height / 2));
        }

        ui[$"#text{s.Id}"].SetAttribute("x", Render.Number(s.Width / 2));
        ui[$"#text{s.Id}"].SetAttribute("y", Render.Number(s.Height / 2));
    }
}

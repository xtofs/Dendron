namespace Dendron.DiagramDemo;

internal enum ShapeKind { Rectangle, Ellipse }

internal sealed class Shape
{
    public required int Id { get; init; }
    public required ShapeKind Kind { get; init; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 120;
    public double Height { get; set; } = 70;
    public string Label { get; set; } = "";
    public string Colour { get; set; } = "#bee3f8";
}

internal sealed record Link(int Id, Shape From, Shape To);

internal sealed class Diagram
{
    private int _lastId;

    public List<Shape> Shapes { get; } = [];
    public List<Link> Links { get; } = [];

    public Shape Add(ShapeKind kind, double x, double y)
    {
        var shape = new Shape { Id = ++_lastId, Kind = kind, X = x, Y = y, Label = $"{kind} {_lastId}" };
        Shapes.Add(shape);
        return shape;
    }

    /// <summary>Returns false if the two are the same shape or already connected.</summary>
    public bool Connect(Shape from, Shape to)
    {
        if (from == to || Links.Any(l => (l.From == from && l.To == to) || (l.From == to && l.To == from)))
            return false;

        Links.Add(new Link(++_lastId, from, to));
        return true;
    }

    public void Remove(Shape shape)
    {
        Shapes.Remove(shape);
        Links.RemoveAll(l => l.From == shape || l.To == shape);
    }

    public Shape this[int id] => Shapes.First(s => s.Id == id);
}

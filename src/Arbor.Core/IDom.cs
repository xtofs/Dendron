namespace Arbor;

public interface IDom
{
    DomElement this[string selector] { get; }

    DomElement Query(string selector);
}

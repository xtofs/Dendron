namespace Dendron;

public interface IDom
{
    DomElement this[string selector] { get; }

    DomElement Query(string selector);

    /// <summary>
    /// Holds the commands sent until the result is disposed, then sends them together, so that
    /// no frame shows only some of them.
    /// </summary>
    /// <remarks>
    /// Covers the current async flow only. Nested batches join the outermost. A read sends what
    /// is held first. Leaving by an exception still sends. Do not <c>await</c> anything slow inside.
    /// </remarks>
    IDisposable Batch();
}

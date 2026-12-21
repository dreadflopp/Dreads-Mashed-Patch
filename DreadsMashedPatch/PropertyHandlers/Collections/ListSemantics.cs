// Keep the public namespace for existing consumers.
namespace DreadsMashedPatch.PropertyHandlers.Abstracts;

public enum ListSemantics
{
    Unordered,
    SortedKeyed,
    AlignedOrdered,
    /// <summary>
    /// Entries are identified by their zero-based position and compared as atomic
    /// values. No sort key, value identity, or sequence alignment is applied.
    /// </summary>
    ExactOrdered
}

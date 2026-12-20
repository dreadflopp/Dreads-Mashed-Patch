namespace DreadsMashedPatch.Contexts;

/// <summary>
/// Earlier non-original edits for one value or active row. Save the value and owner
/// together, never the mutable context wrapper. Only overlapping edits need storage.
/// </summary>
internal struct ReversionHistory<T, TOwner>
{
    private Stack<(T Value, TOwner Owner)>? _previous;

    public void Remember(T value, TOwner owner) => (_previous ??= new()).Push((value, owner));

    // Call only for a change back to the comparison original. On a complete reset
    // use the incoming representation and owner (the original may be in another cell).
    public (T Value, TOwner Owner)? Revert(
        TOwner currentOwner, T incoming, TOwner source, Func<TOwner, bool> canRemove,
        List<TOwner>? removedOwners = null)
    {
        if (!canRemove(currentOwner)) return null;
        removedOwners?.Add(currentOwner);
        while (_previous != null && _previous.TryPop(out var previous))
        {
            if (!canRemove(previous.Owner)) return previous;
            removedOwners?.Add(previous.Owner);
        }

        return (incoming, source);
    }
}

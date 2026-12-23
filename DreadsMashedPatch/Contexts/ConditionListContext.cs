using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.Contexts;

internal sealed class ConditionListContext : ListPropertyContext<IConditionGetter>
{
    // Include singletons as evidence that an intervening condition was independent.
    // IDs distinguish repeated checks even when their entire CTDA payload is identical.
    internal sealed record Group(string Source, int[] Ids);
    internal List<Group> Groups { get; } = [];
    internal bool HasOr { get; private set; }

    internal static bool HasOrFlag(IConditionGetter row) => (row.Flags & Condition.Flag.OR) != 0;

    internal override void ObserveColumn(string source, IReadOnlyList<IConditionGetter> rows, int[]? rowIds)
    {
        for (int start = 0, i = 0; i < rows.Count; i++)
        {
            if (HasOrFlag(rows[i]))
            {
                HasOr = true;
                if (i + 1 < rows.Count) continue;
            }

            var ids = rowIds == null
                ? Enumerable.Range(start, i - start + 1).ToArray()
                : rowIds[start..(i + 1)];
            Groups.Add(new Group(source, ids));
            start = i + 1;
        }
    }
}

using DreadsMashedPatch.Contexts;
using static DreadsMashedPatch.Contexts.ConditionListContext;
using Row = DreadsMashedPatch.Contexts.ListPropertyValueContext<Mutagen.Bethesda.Skyrim.IConditionGetter>;

namespace DreadsMashedPatch.PropertyHandlers.Collections;

internal static class ConditionGroupResolver
{
    // Work on a private copy of the order. A later ambiguous group discards
    // all tentative repairs without changing the selected values or their owners.
    internal static (object? Value, string? Warning, bool UsedWinner) Resolve(
        ConditionListContext context, object? merged, object? winner, string winnerName)
    {
        if (context.ForwardValueContexts == null) return (merged, null, false);
        var groups = context.Groups;
        var rows = context.ForwardValueContexts.Where(r => !r.IsRemoved).ToList();
        var repairs = new List<string>();
        var reordered = false;
        var hasAnd = false;
        var hasOr = false;
        for (var start = 0; start < rows.Count;)
        {
            var end = start;
            while (end + 1 < rows.Count && HasOrFlag(rows[end].Value)) end++;
            var ids = rows.GetRange(start, end - start + 1).Select(r => r.AlignmentRowId!.Value).ToArray();
            if (groups.Any(g => g.Ids.SequenceEqual(ids)))
            {
                // Only links between rows count. The last row's flag has no successor.
                hasOr |= end > start;
                hasAnd |= end + 1 < rows.Count;
                start = end + 1;
                continue;
            }

            // An unmatched singleton was part of an OR group in every source.
            // Treat it as ambiguous even if a different alternative still fits.
            var options = groups.Where(g => g.Ids[0] == ids[0] && g.Ids.Length > 1)
                .Where(g => CanRestore(g, groups, rows, start)).ToList();
            if (options.Count == 0 || options.Any(g => !g.Ids.SequenceEqual(options[0].Ids)))
            {
                var reason = ids.Length == 1 ? "An OR alternative became a requirement"
                    : "No unique authored OR group matches the merged rows";
                var involved = groups.Where(g => g.Ids.Any(ids.Contains)).SelectMany(g => g.Ids).ToHashSet();
                var sources = groups.Where(g => g.Ids.Any(involved.Contains)).Select(g => g.Source).Distinct();
                return (winner, $"Ambiguous OR grouping. {reason} at row {start + 1} "
                    + $"({string.Join(", ", sources)}). Kept the winning condition list from {winnerName}. "
                    + "Changes from other plugins may have been lost.", true);
            }

            var group = options[0];
            var displacedOwners = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int offset = 1; offset < group.Ids.Length; offset++)
            {
                var index = rows.FindIndex(start + offset, r => r.AlignmentRowId == group.Ids[offset]);
                if (index == start + offset) continue;
                var member = rows[index];
                displacedOwners.UnionWith(rows.GetRange(start + offset, index - start - offset).Select(r => r.OwnerMod));
                rows.RemoveAt(index);
                rows.Insert(start + offset, member);
                reordered = true;
            }
            if (displacedOwners.Count > 0)
                repairs.Add($"Restored an OR group from {group.Source} at row {start + 1}. "
                    + $"Conditions from {string.Join(", ", displacedOwners)} now follow the group");
            start += group.Ids.Length;
        }

        if (reordered)
            return (rows.Select(r => r.Value).ToList(), $"{string.Join(". ", repairs)}.", false);

        if (!hasAnd || !hasOr) return (merged, null, false);

        var contributors = context.ForwardValueContexts
            .SelectMany(row => new[] { row.OwnerMod, row.AlignmentOwnerMod })
            .Where(name => name != null).Distinct(StringComparer.OrdinalIgnoreCase);
        return (merged, $"Combined conditions using both AND and OR from {string.Join(", ", contributors)}.", false);
    }

    private static bool CanRestore(Group candidate, List<Group> groups, List<Row> rows, int start)
    {
        // Only skip independent AND rows. Never pull a member out of another OR chain.
        var index = start;
        for (int offset = 0; offset < candidate.Ids.Length; offset++, index++)
        {
            while (index < rows.Count && rows[index].AlignmentRowId != candidate.Ids[offset])
            {
                var gap = rows[index++];
                if (HasOrFlag(gap.Value) || !groups.Any(g => g.Source == gap.OwnerMod
                    && g.Ids.Length == 1 && g.Ids[0] == gap.AlignmentRowId)) return false;
            }
            if (index == rows.Count || HasOrFlag(rows[index].Value) != (offset + 1 < candidate.Ids.Length))
                return false;
        }
        return true;
    }
}

using DreadsMashedPatch.Settings;
using DreadsMashedPatch.RecordHandlers;
using DreadsMashedPatch.Contexts;
using DreadsMashedPatch.Contexts.Interfaces;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

namespace DreadsMashedPatch.AssetForwarding;

/// <summary>
/// One policy decision per explicitly declared group. Registered member handlers retain
/// comparison and writing, but their independent forwarding contexts are never processed.
/// No generic property/list/flag algorithm is changed for other properties.
/// </summary>
public static class AssetForwardingPolicy
{
    public static void ResolveMemberContexts(Type recordHandlerType,
        IReadOnlyDictionary<string, IPropertyHandler> handlers,
        IDictionary<string, IPropertyContext> contexts)
    {
        foreach (var group in AssetGroupCatalog.For(recordHandlerType))
        foreach (var member in group.Members)
        {
            if (!handlers.ContainsKey(member) || !contexts.TryGetValue(member, out var context))
                throw new InvalidOperationException($"{recordHandlerType.Name}: asset group {group.Name} has no member {member}.");
            context.IsResolved = true;
        }
    }

    public static PropertyForwardingCoordination Coordinate(Type recordHandlerType,
        IReadOnlyDictionary<string, IPropertyHandler> handlers,
        IReadOnlyList<IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>> contexts,
        IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
        IReadOnlySet<string> structuralTriggers)
    {
        var groups = AssetGroupCatalog.For(recordHandlerType);
        if (groups.Count == 0) return PropertyForwardingCoordination.None;
        var winner = contexts[0];
        var history = contexts.Reverse().ToArray();
        // Match the existing record-wide ownership reset. Never use an intermediate reset
        // context as the effective winner of a restricted asset group.
        var start = 0;
        for (var i = 1; i < history.Length; i++)
            if (structuralTriggers.Any(key => !handlers[key].AreValuesEqual(
                handlers[key].GetValue(history[i - 1].Record), handlers[key].GetValue(history[i].Record))))
                start = i;
        var eligible = history[start..];
        var values = new Dictionary<string, object?>();
        var audit = new List<string>();
        foreach (var group in groups)
        {
            var allow = PatcherSettings.AllowsForwarding(group.Family);
            IReadOnlyDictionary<string, object?> selected;
            if (!allow)
                selected = group.Members.ToDictionary(key => key, key => handlers[key].GetValue(winner.Record));
            else if (group.Members.Count == 1)
            {
                // A pre-existing complete value keeps its specialized selection, e.g.
                // model/source bounds or ordinary keyed script-entry merging.
                var key = group.Members[0];
                var handler = handlers[key];
                var context = handler.CreatePropertyContext();
                handler.InitializeContext(eligible[0], winner, context);
                foreach (var current in eligible.Skip(1))
                    if (!context.IsResolved) handler.UpdatePropertyContext(current, state, context);
                selected = new Dictionary<string, object?> { [key] = context.GetForwardValue() };
            }
            else
                selected = SelectSnapshot(group, handlers, eligible, winner, state);
            foreach (var member in selected)
            {
                if (!values.TryAdd(member.Key, member.Value))
                    throw new InvalidOperationException($"Overlapping coordination ownership for {recordHandlerType.Name}.{member.Key}.");
            }
            audit.Add($"{group.Name} ({group.Family}): {(allow ? "select as a group" : "use winning values")}");
        }
        return new PropertyForwardingCoordination(values, $"Group selection policy: {string.Join("; ", audit)}", "Assets");
    }

    private static IReadOnlyDictionary<string, object?> SelectSnapshot(AssetGroup group,
        IReadOnlyDictionary<string, IPropertyHandler> handlers,
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] history,
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winner,
        IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        var context = new SimplePropertyContext<Snapshot>();
        var selector = new SnapshotSelectionHandler(group, handlers, context);
        ((IPropertyHandler)selector).InitializeContext(history[0], winner, context);
        foreach (var current in history.Skip(1))
            selector.UpdatePropertyContext(current, state, context);

        var result = new Dictionary<string, object?>(context.ForwardValueContext!.Value!.Values);
        foreach (var key in group.Members)
        {
            if (handlers[key] is not ModelBoundsHandler handler) continue;
            var selected = (ModelBoundsValue)result[key]!;
            var bounds = new ModelBoundsHandler.BoundsSelection(handler, history[0], winner);
            foreach (var current in history.Skip(1))
                bounds.Update(current, state);
            result[key] = bounds.Apply(selected);
        }
        return result;
    }

    private sealed record Snapshot(IReadOnlyDictionary<string, object?> Values);

    // Selection-only adapter reuses ordinary addition/reversion permissions. It is never
    // registered as a writer: each member still has exactly one registered setter.
    private sealed class SnapshotSelectionHandler(AssetGroup group,
        IReadOnlyDictionary<string, IPropertyHandler> handlers, SimplePropertyContext<Snapshot> context)
        : AbstractPropertyHandler<Snapshot>
    {
        public override string PropertyName => group.Name;
        public override Snapshot GetValue(IMajorRecordGetter record) => new(
            group.Members.ToDictionary(key => key, key =>
            {
                var value = handlers[key].GetValue(record);
                // Keep the bounds from the last accepted filename change inside each
                // snapshot. Restoring a metadata edit must restore those same bounds.
                if (handlers[key] is ModelBoundsHandler models && value is ModelBoundsValue next
                    && context.ForwardValueContext?.Value?.Values[key] is ModelBoundsValue previous)
                    return models.WithMatchingBounds(next, previous);
                return value;
            }));
        public override void SetValue(IMajorRecord record, Snapshot? value) =>
            throw new InvalidOperationException("Asset snapshots are written through their registered member handlers.");
        public override bool AreValuesEqual(Snapshot? left, Snapshot? right) =>
            left == null || right == null ? left == null && right == null : group.Members.All(key =>
                handlers[key] is ModelBoundsHandler models
                    ? models.AreModelPayloadsEqual((ModelBoundsValue)left.Values[key]!, (ModelBoundsValue)right.Values[key]!)
                    : handlers[key].AreValuesEqual(left.Values[key], right.Values[key]));
        public override string FormatValue(object? value) => value is Snapshot snapshot
            ? string.Join(", ", group.Members.Select(key => $"{key}={handlers[key].FormatValue(snapshot.Values[key])}")) : "null";
    }
}

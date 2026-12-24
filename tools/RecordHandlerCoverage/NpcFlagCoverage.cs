using DreadsMashedPatch.PropertyHandlers.Interfaces;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace RecordHandlerCoverage;

// Probe the live registry so a group, a masked flag handler and a specialized policy
// are measured by the same rule, regardless of their registration keys.
internal static class NpcFlagCoverage
{
    internal sealed record Result(string Path, List<string> Owners, string? Error);

    public static IEnumerable<Result> Inspect(IReadOnlyDictionary<string, IPropertyHandler> handlers)
    {
        foreach (var flag in Enum.GetValues<NpcConfiguration.Flag>())
            yield return Probe($"Configuration.Flags.{flag}", handlers, npc => npc.Configuration.Flags = flag);

        foreach (var flag in Enum.GetValues<NpcConfiguration.TemplateFlag>())
            yield return Probe($"Configuration.TemplateFlags.{flag}", handlers, npc => npc.Configuration.TemplateFlags = flag);
    }

    private static Result Probe(string path, IReadOnlyDictionary<string, IPropertyHandler> handlers, Action<Npc> enable)
    {
        var original = new Npc(new FormKey(ModKey.FromNameAndExtension("Skyrim.esm"), 0x800), SkyrimRelease.SkyrimSE);
        var edited = original.DeepCopy();
        enable(edited);
        var owners = new List<string>();
        var errors = new List<string>();
        foreach (var (key, handler) in handlers)
        {
            var off = handler.GetValue(original);
            var on = handler.GetValue(edited);
            if (handler.AreValuesEqual(off, on)) continue;

            owners.Add(key);
            var target = original.DeepCopy();
            handler.SetValue(target, on);
            if (!SameFlags(target, edited)) errors.Add($"{key} failed to set the bit in isolation.");
            handler.SetValue(target, off);
            if (!SameFlags(target, original)) errors.Add($"{key} failed to clear the bit in isolation.");
        }

        if (owners.Count > 1) errors.Add("Multiple handlers own this bit.");
        return new Result(path, owners, errors.Count == 0 ? null : string.Join(" ", errors));
    }

    private static bool SameFlags(Npc left, Npc right) =>
        left.Configuration.Flags == right.Configuration.Flags &&
        left.Configuration.TemplateFlags == right.Configuration.TemplateFlags;
}

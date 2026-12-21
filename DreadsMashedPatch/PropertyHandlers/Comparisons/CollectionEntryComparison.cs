using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Comparisons;

internal static class CollectionEntryComparison
{
    public static bool ActivateParentsEqual(IActivateParentsGetter left, IActivateParentsGetter right) =>
        left.Flags == right.Flags && CollectionComparisonHelper.SequenceEqual(left.Parents, right.Parents,
            (a, b) => a.Reference.FormKey == b.Reference.FormKey && FloatComparison.AreEqual(a.Delay, b.Delay));

    public static bool StoryQuestsEqual(IStoryManagerQuestGetter left, IStoryManagerQuestGetter right) =>
        left.Quest.Equals(right.Quest) && left.FNAM == right.FNAM
        && FloatComparison.ResetHoursEqual(left.HoursUntilReset, right.HoursUntilReset);

    public static bool MovementTypesEqual(IRaceMovementTypeGetter left, IRaceMovementTypeGetter right)
    {
        if (!left.MovementType.Equals(right.MovementType)) return false;
        var a = left.Overrides;
        var b = right.Overrides;
        if (a is null || b is null) return a is null && b is null;
        // RACE SPED rotation speeds are ordinary floats, unlike MOVT angles.
        return FloatComparison.AreEqual(a.LeftWalk, b.LeftWalk)
            && FloatComparison.AreEqual(a.LeftRun, b.LeftRun)
            && FloatComparison.AreEqual(a.RightWalk, b.RightWalk)
            && FloatComparison.AreEqual(a.RightRun, b.RightRun)
            && FloatComparison.AreEqual(a.ForwardWalk, b.ForwardWalk)
            && FloatComparison.AreEqual(a.ForwardRun, b.ForwardRun)
            && FloatComparison.AreEqual(a.BackWalk, b.BackWalk)
            && FloatComparison.AreEqual(a.BackRun, b.BackRun)
            && FloatComparison.AreEqual(a.RotateWalk, b.RotateWalk)
            && FloatComparison.AreEqual(a.RotateRun, b.RotateRun)
            && FloatComparison.AreEqual(a.Unknown, b.Unknown);
    }

    private static readonly PackageAdapter.TranslationMask PackageMetadata = new(true) { Scripts = false };
    private static readonly PerkAdapter.TranslationMask PerkMetadata = new(true) { Scripts = false };

    public static bool PackageAdapterEqual(IPackageAdapterGetter left, IPackageAdapterGetter right) =>
        PackageAdapterMixIn.Equals(left, right, PackageMetadata)
        && CollectionComparisonHelper.SequenceEqual(left.Scripts, right.Scripts, AdapterScriptsEqual);

    public static bool PerkAdapterEqual(IPerkAdapterGetter left, IPerkAdapterGetter right) =>
        PerkAdapterMixIn.Equals(left, right, PerkMetadata)
        && CollectionComparisonHelper.SequenceEqual(left.Scripts, right.Scripts, AdapterScriptsEqual);

    // Whole PACK and PERK adapters retain generated order and non-float payloads.
    private static bool AdapterScriptsEqual(IScriptEntryGetter left, IScriptEntryGetter right) =>
        left.Name == right.Name && left.Flags == right.Flags
        && CollectionComparisonHelper.SequenceEqual(left.Properties, right.Properties, (a, b) =>
            a is IScriptFloatPropertyGetter or IScriptFloatListPropertyGetter
                ? AbstractScriptListPropertyHandler.AreScriptPropertiesEqual(a, b)
                : ScriptPropertyMixIn.Equals(a, b));

    private static readonly RegionObjects.TranslationMask ObjectsMetadata = new(true) { Objects = false };
    private static readonly RegionObject.TranslationMask ObjectNonFloats = new(true)
    {
        Density = false, MinHeight = false, MaxHeight = false,
        Sink = false, SinkVariance = false, SizeVariance = false
    };
    private static readonly RegionSounds.TranslationMask SoundsMetadata = new(true) { Sounds = false };

    public static bool RegionObjectsEqual(IRegionObjectsGetter left, IRegionObjectsGetter right) =>
        RegionObjectsMixIn.Equals(left, right, ObjectsMetadata)
        && CollectionComparisonHelper.SequenceEqual(left.Objects, right.Objects, (a, b) =>
            RegionObjectMixIn.Equals(a, b, ObjectNonFloats)
            && FloatComparison.AreEqual(a.Density, b.Density)
            && FloatComparison.AreEqual(a.MinHeight, b.MinHeight)
            && FloatComparison.AreEqual(a.MaxHeight, b.MaxHeight)
            && FloatComparison.AreEqual(a.Sink, b.Sink)
            && FloatComparison.AreEqual(a.SinkVariance, b.SinkVariance)
            && FloatComparison.AreEqual(a.SizeVariance, b.SizeVariance));

    public static bool RegionSoundsEqual(IRegionSoundsGetter left, IRegionSoundsGetter right) =>
        RegionSoundsMixIn.Equals(left, right, SoundsMetadata)
        && CollectionComparisonHelper.SequenceEqual(left.Sounds, right.Sounds, (a, b) =>
            a.Sound.Equals(b.Sound) && a.Flags == b.Flags && FloatComparison.AreEqual(a.Chance, b.Chance));
}

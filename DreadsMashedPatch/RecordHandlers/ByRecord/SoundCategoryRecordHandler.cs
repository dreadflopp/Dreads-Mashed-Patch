using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using System.Collections.Generic;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using DreadsMashedPatch.RecordHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;

namespace DreadsMashedPatch.RecordHandlers.ByRecord;
public class SoundCategoryRecordHandler : AbstractRecordHandler
{
    public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
    {
        { "EditorID", new EditorIDHandler() },
        { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
        { "Name", new TranslatedStringReflectionPropertyHandler<ISoundCategory, ISoundCategoryGetter>("Name") },
        { "Flags", new SimpleReflectionFlagPropertyHandler<SoundCategory.Flag, ISoundCategory, ISoundCategoryGetter>("Flags") },
        { "Parent", new SimpleReflectionFormLinkPropertyHandler<ISoundCategoryGetter, ISoundCategory, ISoundCategoryGetter>("Parent") },
        { "StaticVolumeMultiplier", new SimpleReflectionPropertyHandler<float?, ISoundCategory, ISoundCategoryGetter>("StaticVolumeMultiplier", equals: FloatComparison.SoundVolumesEqual) },
        { "DefaultMenuVolume", new SimpleReflectionPropertyHandler<float?, ISoundCategory, ISoundCategoryGetter>("DefaultMenuVolume", equals: FloatComparison.SoundVolumesEqual) }
    };

    public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
        IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        if (winningContext.Record is not ISoundCategoryGetter soundCategoryRecord)
        {
            throw new InvalidOperationException($"Expected ISoundCategoryGetter but got {winningContext.Record.GetType()}");
        }

        return soundCategoryRecord
            .ToLink<ISoundCategoryGetter>()
            .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, ISoundCategory, ISoundCategoryGetter>(state.LinkCache)
            .ToArray();
    }
}

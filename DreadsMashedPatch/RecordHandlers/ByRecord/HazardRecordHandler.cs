using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.RecordHandlers.Abstracts;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    public class HazardRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
            { "Name", new TranslatedStringReflectionPropertyHandler<IHazard, IHazardGetter>("Name") },
            { "ModelAndBounds", new ModelBoundsHandler() },
            { "ImageSpaceModifier", new SimpleReflectionFormLinkPropertyHandler<IImageSpaceAdapterGetter, IHazard, IHazardGetter>("ImageSpaceModifier") },
            { "Limit", new SimpleReflectionPropertyHandler<uint, IHazard, IHazardGetter>("Limit") },
            { "Radius", new SimpleReflectionPropertyHandler<float, IHazard, IHazardGetter>("Radius") },
            { "Lifetime", new SimpleReflectionPropertyHandler<float, IHazard, IHazardGetter>("Lifetime") },
            { "ImageSpaceRadius", new SimpleReflectionPropertyHandler<float, IHazard, IHazardGetter>("ImageSpaceRadius") },
            { "TargetInterval", new SimpleReflectionPropertyHandler<float, IHazard, IHazardGetter>("TargetInterval") },
            { "Flags", new SimpleReflectionFlagPropertyHandler<Mutagen.Bethesda.Skyrim.Hazard.Flag, IHazard, IHazardGetter>("Flags") },
            { "Spell", new SimpleReflectionFormLinkPropertyHandler<IEffectRecordGetter, IHazard, IHazardGetter>("Spell") },
            { "Light", new SimpleReflectionFormLinkPropertyHandler<ILightGetter, IHazard, IHazardGetter>("Light") },
            { "ImpactDataSet", new SimpleReflectionFormLinkPropertyHandler<IImpactDataSetGetter, IHazard, IHazardGetter>("ImpactDataSet") },
            { "Sound", new SimpleReflectionFormLinkPropertyHandler<ISoundDescriptorGetter, IHazard, IHazardGetter>("Sound") }
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IHazardGetter hazard)
            {
                throw new InvalidOperationException($"Expected IHazardGetter but got {winningContext.Record.GetType()}");
            }

            return hazard
                .ToLink<IHazardGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IHazard, IHazardGetter>(state.LinkCache)
                .ToArray();
        }
    }
}

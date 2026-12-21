using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Collections;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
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
using Noggog;

namespace DreadsMashedPatch.RecordHandlers.ByRecord;

// Inherited fields follow the PHZD/xEdit ReferenceRecord pattern.
public class PlacedBarrierRecordHandler : AbstractRecordHandler
{
    public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
    {
        { "EditorID", new EditorIDHandler() },
        { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag), typeof(APlacedTrap.MajorFlag)) },
        { "Projectile", new SimpleReflectionFormLinkPropertyHandler<IProjectileGetter, IPlacedBarrier, IPlacedBarrierGetter>("Projectile") },
        { "VirtualMachineAdapter", new SimpleReflectionVirtualMachineAdapterHandler<IPlacedBarrier, IPlacedBarrierGetter>() },
        { "EncounterZone", new SimpleReflectionFormLinkPropertyHandler<IEncounterZoneGetter, IPlacedBarrier, IPlacedBarrierGetter>("EncounterZone") },
        { "Ownership", new OwnershipPropertyHandler<IPlacedBarrier, IPlacedBarrierGetter, int?>() },
        { "HeadTrackingWeight", new SimpleReflectionPropertyHandler<float?, IPlacedBarrier, IPlacedBarrierGetter>("HeadTrackingWeight") },
        { "FavorCost", new SimpleReflectionPropertyHandler<float?, IPlacedBarrier, IPlacedBarrierGetter>("FavorCost") },
        { "Reflections", new GeneratedCopyReflectionListPropertyHandler<IWaterReflectionGetter, WaterReflection, IPlacedBarrier, IPlacedBarrierGetter>(
            "Reflections", ListSemantics.SortedKeyed, value => value.DeepCopy(), WaterReflectionMixIn.Equals,
            keySelector: entry => entry.Water.FormKey) },
        { "LinkedReferences", new GeneratedCopyReflectionListPropertyHandler<ILinkedReferencesGetter, LinkedReferences, IPlacedBarrier, IPlacedBarrierGetter>(
            "LinkedReferences", ListSemantics.SortedKeyed, value => value.DeepCopy(), LinkedReferencesMixIn.Equals,
            keySelector: entry => entry.KeywordOrReference.FormKey) },
        { "ActivateParents", new GeneratedCopyReflectionPropertyHandler<IActivateParentsGetter, ActivateParents, IPlacedBarrier, IPlacedBarrierGetter>(
            "ActivateParents", value => value.DeepCopy(), CollectionEntryComparison.ActivateParentsEqual) },
        { "EnableParent", new GeneratedCopyReflectionPropertyHandler<IEnableParentGetter, EnableParent, IPlacedBarrier, IPlacedBarrierGetter>(
            "EnableParent", value => value.DeepCopy(), EnableParentMixIn.Equals) },
        { "Emittance", new SimpleReflectionFormLinkPropertyHandler<IEmittanceGetter, IPlacedBarrier, IPlacedBarrierGetter>("Emittance") },
        { "MultiBoundReference", new SimpleReflectionFormLinkPropertyHandler<IPlacedObjectGetter, IPlacedBarrier, IPlacedBarrierGetter>("MultiBoundReference") },
        { "IgnoredBySandbox", new SimpleReflectionBinaryDataPropertyHandler<IPlacedBarrier, IPlacedBarrierGetter>("IgnoredBySandbox") },
        { "LocationRefTypes", new SimpleReflectionListPropertyHandler<IFormLinkGetter<ILocationReferenceTypeGetter>, IPlacedBarrier, IPlacedBarrierGetter>(
            "LocationRefTypes", ListSemantics.AlignedOrdered, canBeNull: true) },
        { "LocationReference", new SimpleReflectionFormLinkPropertyHandler<ILocationGetter, IPlacedBarrier, IPlacedBarrierGetter>("LocationReference") },
        { "DistantLodData", new GeneratedCopyReflectionPropertyHandler<IReadOnlyList<float>, ExtendedList<float>, IPlacedBarrier, IPlacedBarrierGetter>(
            "DistantLodData", value => new ExtendedList<float>(value), CollectionComparisonHelper.FloatsEqual) },
        { "Transform", new TransformPropertyHandler<IPlacedBarrier, IPlacedBarrierGetter>() }
    };

    public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
        IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        if (winningContext.Record is not IPlacedBarrierGetter placedBarrierRecord)
        {
            throw new InvalidOperationException($"Expected IPlacedBarrierGetter but got {winningContext.Record.GetType()}");
        }

        return placedBarrierRecord
            .ToLink<IPlacedBarrierGetter>()
            .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IPlacedBarrier, IPlacedBarrierGetter>(state.LinkCache)
            .ToArray();
    }
}

using System;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.RecordHandlers.Abstracts;

namespace DreadsMashedPatch.RecordHandlers
{
    // Limb mesh projections preserve keyed damage/eligibility rows; the parent mesh is independent.
    // PoseMatching has no verified path interpretation and keeps ordinary forwarding.
    public class BodyPartDataRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
            { "Model", new ModelHandler() },
            { "Parts", new BodyPartRowsHandler() },
            { "Parts.LimbMeshes", BodyPartRowsHandler.Meshes() }
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IBodyPartDataGetter bodyPartData)
            {
                throw new InvalidOperationException($"Expected IBodyPartDataGetter but got {winningContext.Record.GetType()}");
            }

            return bodyPartData
                .ToLink<IBodyPartDataGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IBodyPartData, IBodyPartDataGetter>(state.LinkCache)
                .ToArray();
        }
    }
}

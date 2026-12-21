using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.RecordHandlers.Abstracts;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    // Each footstep list is an ordered value with meaningful duplicates; Mutagen derives XCNT/DATA.
    public class FootstepSetRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
            { "WalkForwardFootsteps", new AtomicFormLinkListPropertyHandler<IFootstepGetter, IFootstepSet, IFootstepSetGetter>("WalkForwardFootsteps") },
            { "RunForwardFootsteps", new AtomicFormLinkListPropertyHandler<IFootstepGetter, IFootstepSet, IFootstepSetGetter>("RunForwardFootsteps") },
            { "WalkForwardAlternateFootsteps", new AtomicFormLinkListPropertyHandler<IFootstepGetter, IFootstepSet, IFootstepSetGetter>("WalkForwardAlternateFootsteps") },
            { "RunForwardAlternateFootsteps", new AtomicFormLinkListPropertyHandler<IFootstepGetter, IFootstepSet, IFootstepSetGetter>("RunForwardAlternateFootsteps") },
            { "WalkForwardAlternateFootsteps2", new AtomicFormLinkListPropertyHandler<IFootstepGetter, IFootstepSet, IFootstepSetGetter>("WalkForwardAlternateFootsteps2") }
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IFootstepSetGetter footstepSet)
            {
                throw new InvalidOperationException($"Expected IFootstepSetGetter but got {winningContext.Record.GetType()}");
            }

            return footstepSet
                .ToLink<IFootstepSetGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IFootstepSet, IFootstepSetGetter>(state.LinkCache)
                .ToArray();
        }
    }
}

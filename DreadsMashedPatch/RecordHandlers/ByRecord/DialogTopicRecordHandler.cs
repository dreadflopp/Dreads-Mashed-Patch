using DreadsMashedPatch.PropertyHandlers.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.ByRecord.DialogTopic;
using DreadsMashedPatch.RecordHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using System;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    // Unknown is child-group navigation metadata, not an independently forwarded DIAL field.
    public class DialogTopicRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag)) },
            { "Name", new TranslatedStringReflectionPropertyHandler<IDialogTopic, IDialogTopicGetter>("Name") },
            { "Priority", new SimpleReflectionPropertyHandler<float, IDialogTopic, IDialogTopicGetter>("Priority") },
            { "Branch", new SimpleReflectionFormLinkPropertyHandler<IDialogBranchGetter, IDialogTopic, IDialogTopicGetter>("Branch") },
            { "Quest", new SimpleReflectionFormLinkPropertyHandler<IQuestGetter, IDialogTopic, IDialogTopicGetter>("Quest") },
            { "TopicFlags", new TopicFlagsHandler() },
            { "Category", new SimpleReflectionPropertyHandler<DialogTopic.CategoryEnum, IDialogTopic, IDialogTopicGetter>("Category") },
            { "Subtype", new SimpleReflectionPropertyHandler<DialogTopic.SubtypeEnum, IDialogTopic, IDialogTopicGetter>("Subtype") },
            { "SubtypeName", new SimpleReflectionPropertyHandler<RecordType, IDialogTopic, IDialogTopicGetter>("SubtypeName") }
        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not IDialogTopicGetter dialogTopicRecord)
            {
                throw new InvalidOperationException($"Expected IDialogTopicGetter but got {winningContext.Record.GetType()}");
            }
            var contexts = dialogTopicRecord
                .ToLink<IDialogTopicGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, IDialogTopic, IDialogTopicGetter>(state.LinkCache)
                .ToArray();

            return contexts;
        }
    }
}

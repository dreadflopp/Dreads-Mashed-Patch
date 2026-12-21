using DreadsMashedPatch.PropertyHandlers.Comparisons;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using System;
using Noggog;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.RecordHandlers.Abstracts;

namespace DreadsMashedPatch.RecordHandlers.ByRecord
{
    // CSGDDataTypeState controls serializer layout and is not an independently forwarded field.
    public class CombatStyleRecordHandler : AbstractRecordHandler
    {
        public override Dictionary<string, IPropertyHandler> PropertyHandlers { get; } = new()
        {
            { "EditorID", new EditorIDHandler() },
            { "MajorRecordFlagsRaw", new MajorRecordFlagsRawHandler(typeof(SkyrimMajorRecord.SkyrimMajorRecordFlag), typeof(CombatStyle.MajorFlag)) },
            { "OffensiveMult", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("OffensiveMult") },
            { "DefensiveMult", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("DefensiveMult") },
            { "GroupOffensiveMult", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("GroupOffensiveMult") },
            { "EquipmentScoreMultMelee", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("EquipmentScoreMultMelee") },
            { "EquipmentScoreMultMagic", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("EquipmentScoreMultMagic") },
            { "EquipmentScoreMultRanged", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("EquipmentScoreMultRanged") },
            { "EquipmentScoreMultShout", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("EquipmentScoreMultShout") },
            { "EquipmentScoreMultUnarmed", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("EquipmentScoreMultUnarmed") },
            { "EquipmentScoreMultStaff", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("EquipmentScoreMultStaff") },
            { "AvoidThreatChance", new SimpleReflectionPropertyHandler<float, ICombatStyle, ICombatStyleGetter>("AvoidThreatChance") },
            { "CSMD", new SimpleReflectionPropertyHandler<ReadOnlyMemorySlice<byte>?, ICombatStyle, ICombatStyleGetter>("CSMD") },
            { "Melee", new GeneratedCopyReflectionPropertyHandler<ICombatStyleMeleeGetter, CombatStyleMelee, ICombatStyle, ICombatStyleGetter>(
                "Melee", value => value.DeepCopy(), AggregateComparison.CombatStyleMeleeEqual) },
            { "CloseRange", new GeneratedCopyReflectionPropertyHandler<ICombatStyleCloseRangeGetter, CombatStyleCloseRange, ICombatStyle, ICombatStyleGetter>(
                "CloseRange", value => value.DeepCopy(), AggregateComparison.CombatStyleCloseRangeEqual) },
            { "LongRangeStrafeMult", new SimpleReflectionPropertyHandler<float?, ICombatStyle, ICombatStyleGetter>("LongRangeStrafeMult") },
            { "Flight", new GeneratedCopyReflectionPropertyHandler<ICombatStyleFlightGetter, CombatStyleFlight, ICombatStyle, ICombatStyleGetter>(
                "Flight", value => value.DeepCopy(), AggregateComparison.CombatStyleFlightEqual) },
            { "Flags", new SimpleReflectionFlagPropertyHandler<Mutagen.Bethesda.Skyrim.CombatStyle.Flag, ICombatStyle, ICombatStyleGetter>("Flags") },

        };

        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (winningContext.Record is not ICombatStyleGetter combatStyle)
            {
                throw new InvalidOperationException($"Expected ICombatStyleGetter but got {winningContext.Record.GetType()}");
            }

            return combatStyle
                .ToLink<ICombatStyleGetter>()
                .ResolveAllContexts<ISkyrimMod, ISkyrimModGetter, ICombatStyle, ICombatStyleGetter>(state.LinkCache)
                .ToArray();
        }
    }
}

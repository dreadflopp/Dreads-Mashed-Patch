using DreadsMashedPatch.Contexts;
using DreadsMashedPatch.Diagnostics;
using DreadsMashedPatch.PropertyHandlers.Collections;
using DreadsMashedPatch.PropertyHandlers.Reflection;
using Mutagen.Bethesda.Skyrim;
using DreadsMashedPatch.PropertyHandlers.Comparisons;
using Mutagen.Bethesda.Plugins.Records;
using DreadsMashedPatch.PropertyHandlers.Formatting;

namespace DreadsMashedPatch.PropertyHandlers.Abstracts
{
    public abstract class AbstractConditionsHandler<TRecordGetter, TRecord> : AbstractListPropertyHandler<IConditionGetter>
        where TRecordGetter : class, IMajorRecordGetter
        where TRecord : class, IMajorRecord
    {
        private static readonly bool ConditionsCanBeNull =
            ReflectionPropertyResolver.Find(typeof(TRecordGetter), "Conditions") is { } property
            && ReflectionPropertyResolver.IsNullable(property);

        protected override ListPropertyContext<IConditionGetter> CreateListContext() => new ConditionListContext();

        public override string PropertyName => "Conditions";
        protected override bool CanBeNull => ConditionsCanBeNull;
        // Conditions need xEdit-like list alignment behavior so inserts can land at the
        // beginning/middle/end according to each mod's declared order, not only appended.
        public override ListSemantics Semantics => ListSemantics.AlignedOrdered;

        public override List<IConditionGetter>? GetValue(IMajorRecordGetter record)
        {
            if (record is TRecordGetter typedRecord)
            {
                var conditions = GetConditions(typedRecord);
                return conditions?.ToList();
            }

            return null;
        }

        public override void SetValue(IMajorRecord record, List<IConditionGetter>? value)
        {
            if (record is TRecord typedRecord)
            {
                if (value == null)
                {
                    SetConditionsNull(typedRecord);
                    return;
                }

                var conditions = new List<IConditionGetter>();

                for (var index = 0; index < value.Count; index++)
                {
                    var condition = value[index];
                    if (condition == null)
                    {
                        LogCollector.AddError(PropertyName, $"Skipped null condition at index {index} while applying the property");
                        continue;
                    }

                    try
                    {
                        conditions.Add(condition.DeepCopy());
                    }
                    catch (Exception ex)
                    {
                        LogCollector.AddError(
                            PropertyName,
                            $"Skipped malformed condition at index {index} while applying the property",
                            ex);
                    }
                }

                UpdateConditionsCollection(typedRecord, conditions);
            }
        }

        protected virtual void SetConditionsNull(TRecord record)
        {
            // Non-nullable Conditions collections represent absence as an empty list.
            UpdateConditionsCollection(record, []);
        }

        protected abstract void UpdateConditionsCollection(TRecord record, List<IConditionGetter> conditions);

        protected abstract IEnumerable<IConditionGetter>? GetConditions(TRecordGetter record);
        protected abstract IEnumerable<IConditionGetter>? GetConditions(TRecord record);

        protected override string FormatItem(IConditionGetter? item)
        {
            if (item == null) return "null";

            try
            {
                var comparisonValue = item switch
                {
                    IConditionFloatGetter floatCondition => DiagnosticValueFormatter.Format(floatCondition.ComparisonValue),
                    IConditionGlobalGetter globalCondition => DiagnosticValueFormatter.Format(globalCondition.ComparisonValue),
                    _ => "n/a"
                };
                return $"{item.GetType().Name}(Op:{item.CompareOperator}, Flags:{item.Flags}, "
                    + $"CompVal:{comparisonValue}, Data:{item.Data.GetType().Name}{{Func:{item.Data.Function}, "
                    + $"RunOn:{item.Data.RunOnType}, RunOnIdx:{item.Data.RunOnTypeIndex}, "
                    + $"Aliases:{item.Data.UseAliases}, PkgData:{item.Data.UsePackageData}, "
                    + $"Ref:{item.Data.Reference.FormKey}, "
                    + $"Param1:{DiagnosticValueFormatter.Format(ConditionComparison.GetConditionParameter(item.Data, first: true))}, "
                    + $"Param2:{DiagnosticValueFormatter.Format(ConditionComparison.GetConditionParameter(item.Data, first: false))}}})";
            }
            catch (Exception ex)
            {
                // Fallback to showing the condition type and hash code for uniqueness
                return $"{item.GetType().Name}({item.GetHashCode():X8}) - Error: {ex.Message}";
            }
        }

        protected override bool IsItemEqual(IConditionGetter? item1, IConditionGetter? item2) =>
            ConditionComparison.AreEqual(item1, item2);

        /// <summary>
        /// Mirrors Skyrim xEdit's condition alignment sort key: CTDA Function,
        /// Parameter #1, Parameter #2, followed by CIS1 and CIS2. Operator,
        /// comparison value, flags, run-on data, reference, and parameter #3 are
        /// deliberately excluded because they are values within the same row.
        /// </summary>
        protected override bool IsAlignmentEqual(
            IConditionGetter? item1,
            IConditionGetter? item2)
        {
            if (item1 == null && item2 == null) return true;
            if (item1 == null || item2 == null) return false;
            if (item1.Data.Function != item2.Data.Function) return false;

            var parameters1 = (IConditionParametersGetter)item1.Data;
            var parameters2 = (IConditionParametersGetter)item2.Data;
            return ConditionComparison.AreConditionParametersEqual(
                    ConditionComparison.GetConditionParameter(item1.Data, first: true),
                    ConditionComparison.GetConditionParameter(item2.Data, first: true))
                && ConditionComparison.AreConditionParametersEqual(
                    ConditionComparison.GetConditionParameter(item1.Data, first: false),
                    ConditionComparison.GetConditionParameter(item2.Data, first: false))
                && AreAlignmentStringsEqual(
                    parameters1.StringParameter1,
                    parameters2.StringParameter1)
                && AreAlignmentStringsEqual(
                    parameters1.StringParameter2,
                    parameters2.StringParameter2);
        }

        private static bool AreAlignmentStringsEqual(string? value1, string? value2)
            => string.Equals(
                value1 ?? string.Empty,
                value2 ?? string.Empty,
                StringComparison.Ordinal);
    }
}

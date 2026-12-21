using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.Diagnostics;
using DreadsMashedPatch.Settings;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Cache;
using Noggog;
using DreadsMashedPatch.Contexts;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using DreadsMashedPatch.PropertyHandlers.Formatting;
using DreadsMashedPatch.Contexts.Interfaces;
using System.Runtime.InteropServices;

namespace DreadsMashedPatch.PropertyHandlers.Abstracts
{
    public abstract class AbstractPropertyHandler<T> : IPropertyHandler<T>
    {
        public abstract string PropertyName { get; }

        public abstract void SetValue(IMajorRecord record, T? value);
        public abstract T? GetValue(IMajorRecordGetter record);

        public virtual bool AreValuesEqual(T? value1, T? value2)
        {
            if (value1 == null && value2 == null) return true;
            if (value1 == null || value2 == null) return false;

            if ((typeof(T) == typeof(float) || typeof(T) == typeof(float?))
                && value1 is float a && value2 is float b)
                return FloatComparison.AreEqual(a, b);

            if (value1 is string s1 && value2 is string s2)
            {
                return StringComparisonHelper.EqualsNormalized(s1, s2);
            }

            return Equals(value1, value2);
        }

        protected static TRecord? TryCastRecord<TRecord>(IMajorRecordGetter record, string propertyName) where TRecord : class
        {
            if (record is TRecord typedRecord)
            {
                return typedRecord;
            }
            LogCollector.AddError(propertyName, $"Error: Record does not implement {typeof(TRecord).Name} for {propertyName}");
            return null;
        }

        protected static TRecord? TryCastRecord<TRecord>(IMajorRecord record, string propertyName) where TRecord : class
        {
            if (record is TRecord typedRecord)
            {
                return typedRecord;
            }
            LogCollector.AddError(propertyName, $"Error: Record does not implement {typeof(TRecord).Name} for {propertyName}");
            return null;
        }

        void IPropertyHandler.SetValue(IMajorRecord record, object? value)
        {
            SetValue(record, (T?)value);
        }

        object? IPropertyHandler.GetValue(IMajorRecordGetter record)
        {
            return GetValue(record);
        }

        bool IPropertyHandler.AreValuesEqual(object? value1, object? value2)
        {
            return AreValuesEqual((T?)value1, (T?)value2);
        }

        IPropertyContext IPropertyHandler.CreatePropertyContext()
        {
            return new SimplePropertyContext<T>();
        }

        /// <summary>
        /// Format a value for display in logs. Override this method to provide custom formatting.
        /// </summary>
        /// <param name="value">The value to format</param>
        /// <returns>The formatted value</returns>
        public virtual string FormatValue(object? value)
        {
            return DiagnosticValueFormatter.Format(value);
        }

        public virtual void UpdatePropertyContext(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> context,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            IPropertyContext propertyContext)
        {
            if (context == null)
            {
                LogCollector.AddError(PropertyName, $"Error: Context is null for {PropertyName}");
                return;
            }

            if (propertyContext is not SimplePropertyContext<T> simplePropertyContext)
            {
                throw new InvalidOperationException($"Property context is not a simple property context for {PropertyName}");
            }

            var recordValue = GetValue(context.Record);
            if (simplePropertyContext.OriginalValueContext == null || simplePropertyContext.ForwardValueContext == null)
            {
                LogCollector.AddError(PropertyName, $"Error: Property context is not properly initialized for {PropertyName}");
                return;
            }

            var original = simplePropertyContext.OriginalValueContext;
            var selected = simplePropertyContext.ForwardValueContext;
            if (AreValuesEqual(recordValue, selected.Value))
            {
                LogCollector.Add(PropertyName, $"[{PropertyName}] {context.ModKey}: No change to value: {FormatValue(selected.Value)}");
                return;
            }

            if (!AreValuesEqual(recordValue, original.Value))
            {
                if (!AreValuesEqual(selected.Value, original.Value))
                    simplePropertyContext.History.Remember(selected.Value, selected.OwnerMod);

                LogCollector.Add(PropertyName, $"[{PropertyName}] {context.ModKey}: Addition: {FormatValue(selected.Value)} -> {FormatValue(recordValue)} Success");
                selected.Value = recordValue;
                selected.OwnerMod = context.ModKey.ToString();
                return;
            }

            // Only a return to the comparison baseline can unwind history. Each exposed
            // owner must independently authorize the same plugin before we go further.
            var mod = state.LoadOrder[context.ModKey].Mod;
            List<string>? removedOwners = LogCollector.IsDetailedMode || LogCollector.IsDeepDiveMode ? [] : null;
            var restored = simplePropertyContext.History.Revert(selected.OwnerMod, recordValue,
                context.ModKey.ToString(), owner => mod != null && PatcherSettings.HasMasterOrVirtualMaster(mod, owner), removedOwners);
            if (restored == null)
            {
                LogCollector.Add(PropertyName, $"[{PropertyName}] {context.ModKey}: Reversion: {FormatValue(selected.Value)} -> {FormatValue(recordValue)} Permission denied (retained {selected.OwnerMod})");
                return;
            }

            var previousValue = selected.Value;
            (selected.Value, selected.OwnerMod) = restored.Value;
            if (removedOwners != null)
                LogCollector.Add(PropertyName, $"[{PropertyName}] {context.ModKey}: Reversion: {FormatValue(previousValue)} -> {FormatValue(selected.Value)} Success (removed {string.Join(", ", removedOwners)}, selected {selected.OwnerMod})");
        }

        public void InitializeContext(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> originalContext,
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
            IPropertyContext propertyContext)
        {
            if (propertyContext is not SimplePropertyContext<T> simplePropertyContext)
            {
                throw new InvalidOperationException($"Property context is not a simple property context for {PropertyName}");
            }
            simplePropertyContext.History = default;
            simplePropertyContext.OriginalValueContext = new SimplePropertyValueContext<T>(GetValue(originalContext.Record), originalContext.ModKey.ToString());
            // Forward value starts as original; it is updated as we process mods from original toward winning (additions/reversions).
            simplePropertyContext.ForwardValueContext = new SimplePropertyValueContext<T>(GetValue(originalContext.Record), originalContext.ModKey.ToString());
            simplePropertyContext.IsResolved = false;
        }
    }
}

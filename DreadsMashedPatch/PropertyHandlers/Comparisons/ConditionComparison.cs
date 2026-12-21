using DreadsMashedPatch.Comparisons;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Comparisons;

internal static class ConditionComparison
{
    private static readonly ConditionGlobal.TranslationMask GlobalValueComparisonMask = new(false)
    {
        ComparisonValue = true
    };

    public static bool AreSequencesEqual(IReadOnlyList<IConditionGetter>? left, IReadOnlyList<IConditionGetter>? right) =>
        CollectionComparisonHelper.SequenceEqual(left, right, NestedRowsEqual);

    private static bool NestedRowsEqual(IConditionGetter left, IConditionGetter right)
    {
        if (!AreEqual(left, right)) return false;

        // Top-level alignment already keys on CIS2. Nested rows have no alignment
        // pass, and these functions expose the variable name only through CIS2.
        if (left.Data.Function is Condition.Function.GetQuestVariable or Condition.Function.GetScriptVariable
            or Condition.Function.GetVMQuestVariable or Condition.Function.GetVMScriptVariable)
            return string.Equals(((IConditionParametersGetter)left.Data).StringParameter2,
                ((IConditionParametersGetter)right.Data).StringParameter2, StringComparison.Ordinal);

        return true;
    }

    public static bool AreEqual(IConditionGetter? item1, IConditionGetter? item2)
    {
        if (item1 == null && item2 == null) return true;
        if (item1 == null || item2 == null) return false;

        if (item1.CompareOperator != item2.CompareOperator || item1.Flags != item2.Flags)
        {
            return false;
        }

        if (!AreConditionDataEqual(item1.Data, item2.Data))
        {
            return false;
        }

        // Compare only the active float/global value. The rest was compared above so
        // CTDA padding and generated unused parameter storage cannot affect identity.
        return (item1, item2) switch
        {
            (IConditionFloatGetter float1, IConditionFloatGetter float2) =>
                FloatComparison.AreEqual(float1.ComparisonValue, float2.ComparisonValue),
            (IConditionGlobalGetter global1, IConditionGlobalGetter global2) =>
                ConditionGlobalMixIn.Equals(global1, global2, GlobalValueComparisonMask),
            _ => false
        };
    }

    private static bool AreConditionDataEqual(IConditionDataGetter data1, IConditionDataGetter data2)
    {
        if (data1.Function != data2.Function
            || data1.RunOnType != data2.RunOnType
            || !data1.Reference.FormKey.Equals(data2.Reference.FormKey)
            || data1.RunOnTypeIndex != data2.RunOnTypeIndex
            || data1.UseAliases != data2.UseAliases
            || data1.UsePackageData != data2.UsePackageData)
        {
            return false;
        }

        // Mutagen 0.54.4 leaves both generic parameter getters unimplemented
        // for these variants. Preserve their complete typed payloads.
        if (data1 is IAGetVATSValueConditionDataGetter or IUnknownConditionDataGetter
            || data2 is IAGetVATSValueConditionDataGetter or IUnknownConditionDataGetter)
            return ConditionDataMixIn.Equals(data1, data2);

        return AreConditionParametersEqual(
                GetConditionParameter(data1, first: true),
                GetConditionParameter(data2, first: true))
            && AreConditionParametersEqual(
                GetConditionParameter(data1, first: false),
                GetConditionParameter(data2, first: false));
    }

    internal static object? GetConditionParameter(IConditionDataGetter data, bool first)
    {
        // Mutagen 0.54.4's GetEventData implementation leaves the generic getter
        // parameters on ConditionData unimplemented. Its concrete getter exposes the
        // same CTDA values, so use those without weakening parameter comparisons.
        if (data is IGetEventDataConditionDataGetter eventData)
        {
            return first
                ? (int)((uint)eventData.Function << 16) | (int)eventData.Member
                : eventData.Record;
        }

        var parameters = (IConditionParametersGetter)data;
        return first ? parameters.Parameter1 : parameters.Parameter2;
    }

    internal static bool AreConditionParametersEqual(object? parameter1, object? parameter2)
    {
        if (ReferenceEquals(parameter1, parameter2)) return true;
        if (parameter1 == null || parameter2 == null) return false;

        if (parameter1 is float a && parameter2 is float b)
            return FloatComparison.AreEqual(a, b);

        if (parameter1 is IFormLinkGetter formLink1 && parameter2 is IFormLinkGetter formLink2)
        {
            return formLink1.FormKey.Equals(formLink2.FormKey);
        }

        if (TryGetFormLinkOrIndexValue(parameter1, out var formLinkOrIndex1)
            && TryGetFormLinkOrIndexValue(parameter2, out var formLinkOrIndex2))
        {
            return formLinkOrIndex1.UsesLink == formLinkOrIndex2.UsesLink
                && (formLinkOrIndex1.UsesLink
                    ? formLinkOrIndex1.FormKey.Equals(formLinkOrIndex2.FormKey)
                    : formLinkOrIndex1.Index == formLinkOrIndex2.Index);
        }

        return parameter1.Equals(parameter2);
    }

    private static bool TryGetFormLinkOrIndexValue(
        object parameter,
        out (bool UsesLink, FormKey FormKey, uint? Index) value)
    {
        var type = parameter.GetType();
        var formLinkOrIndexInterface = type.GetInterfaces().FirstOrDefault(interfaceType =>
            interfaceType.IsGenericType
            && interfaceType.GetGenericTypeDefinition() == typeof(IFormLinkOrIndexGetter<>));
        if (formLinkOrIndexInterface == null)
        {
            value = default;
            return false;
        }

        var usesLink = (bool)formLinkOrIndexInterface
            .GetMethod(nameof(IFormLinkOrIndexGetter<IMajorRecordGetter>.UsesLink))!
            .Invoke(parameter, null)!;
        var index = (uint?)formLinkOrIndexInterface
            .GetProperty(nameof(IFormLinkOrIndexGetter<IMajorRecordGetter>.Index))!
            .GetValue(parameter);
        var link = formLinkOrIndexInterface
            .GetProperty(nameof(IFormLinkOrIndexGetter<IMajorRecordGetter>.Link))!
            .GetValue(parameter) as IFormLinkGetter;

        value = (usesLink, link?.FormKey ?? FormKey.Null, index);
        return true;
    }
}

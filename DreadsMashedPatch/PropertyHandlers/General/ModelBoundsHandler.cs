using DreadsMashedPatch.Contexts;
using DreadsMashedPatch.Contexts.Interfaces;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.Armor;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

namespace DreadsMashedPatch.PropertyHandlers.General;

/// <summary>
/// Keeps winning bounds when the selected model filenames match the winner. Selecting different
/// filenames takes the bounds supplied with that model; bounds are never merged independently.
/// </summary>
public sealed class ModelBoundsHandler : IPropertyHandler
{
    private readonly IPropertyHandler _modelHandler;
    private readonly ObjectBoundsHandler _boundsHandler = new();
    private readonly Func<object?, object?> _filenameIdentity;

    public ModelBoundsHandler()
        : this(new ModelHandler(), GetModelFilenameIdentity)
    {
    }

    private ModelBoundsHandler(IPropertyHandler modelHandler, Func<object?, object?> filenameIdentity)
    {
        _modelHandler = modelHandler;
        _filenameIdentity = filenameIdentity;
    }

    public static ModelBoundsHandler ForArmorWorldModel() =>
        new(new WorldModelHandler(), GetArmorWorldModelFilenameIdentity);

    public string PropertyName => $"{_modelHandler.PropertyName}AndBounds";

    public object GetValue(IMajorRecordGetter record) =>
        new ModelBoundsValue(_modelHandler.GetValue(record), _boundsHandler.GetValue(record));

    public void SetValue(IMajorRecord record, object? value)
    {
        if (value is not ModelBoundsValue combined)
        {
            throw new ArgumentException($"Expected {nameof(ModelBoundsValue)}", nameof(value));
        }

        _modelHandler.SetValue(record, combined.Model);
        _boundsHandler.SetValue(record, combined.Bounds);
    }

    public bool AreValuesEqual(object? value1, object? value2)
    {
        if (value1 is not ModelBoundsValue left || value2 is not ModelBoundsValue right)
        {
            return value1 == null && value2 == null;
        }

        return _modelHandler.AreValuesEqual(left.Model, right.Model)
            && _boundsHandler.AreValuesEqual(left.Bounds, right.Bounds);
    }

    // Group coordination reuses the same model identity/comparison without letting
    // bounds-only edits claim a multi-property geometry snapshot.
    internal ModelBoundsValue WithMatchingBounds(ModelBoundsValue model, ModelBoundsValue source) =>
        Equals(_filenameIdentity(model.Model), _filenameIdentity(source.Model))
            ? model with { Bounds = source.Bounds }
            : model;

    internal bool AreModelPayloadsEqual(ModelBoundsValue left, ModelBoundsValue right) =>
        _modelHandler.AreValuesEqual(left.Model, right.Model);

    public IPropertyContext CreatePropertyContext() => new ModelBoundsPropertyContext(this);

    public void InitializeContext(
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> originalContext,
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winningContext,
        IPropertyContext propertyContext)
    {
        var context = RequireContext(propertyContext);
        context.Selection.ForwardValueContext = null;
        context.Selector.InitializeContext(originalContext, winningContext, context.Selection);
        context.Winning = (ModelBoundsValue)GetValue(winningContext.Record);
        context.IsResolved = false;
    }

    public void UpdatePropertyContext(
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> recordContext,
        IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
        IPropertyContext propertyContext)
    {
        var context = RequireContext(propertyContext);
        context.Selector.UpdatePropertyContext(recordContext, state, context.Selection);
    }

    public string FormatValue(object? value)
    {
        if (value is not ModelBoundsValue combined) return value?.ToString() ?? "null";
        return $"Model=({_modelHandler.FormatValue(combined.Model)}), Bounds=({_boundsHandler.FormatValue(combined.Bounds)})";
    }

    private sealed class ModelBoundsPropertyContext : IPropertyContext
    {
        private readonly ModelBoundsHandler _handler;
        public SimplePropertyContext<ModelBoundsValue> Selection { get; } = new();
        public IPropertyHandler Selector { get; }
        public ModelBoundsValue? Winning { get; set; }
        public bool IsResolved { get; set; }

        public ModelBoundsPropertyContext(ModelBoundsHandler handler)
        {
            _handler = handler;
            Selector = new ModelSelectionHandler(handler, Selection);
        }

        public object GetForwardValue() =>
            _handler.WithMatchingBounds(Selection.ForwardValueContext!.Value!, Winning!);
    }

    // Select on model content alone, but retain the effective bounds in each saved value.
    private sealed class ModelSelectionHandler(ModelBoundsHandler handler, SimplePropertyContext<ModelBoundsValue> selection)
        : AbstractPropertyHandler<ModelBoundsValue>
    {
        public override string PropertyName => handler.PropertyName;
        public override ModelBoundsValue GetValue(IMajorRecordGetter record)
        {
            var next = (ModelBoundsValue)handler.GetValue(record);
            return selection.ForwardValueContext?.Value is { } previous
                ? handler.WithMatchingBounds(next, previous)
                : next;
        }

        public override bool AreValuesEqual(ModelBoundsValue? left, ModelBoundsValue? right) =>
            left == null || right == null ? left == right : handler.AreModelPayloadsEqual(left, right);

        public override void SetValue(IMajorRecord record, ModelBoundsValue? value) => handler.SetValue(record, value);
        public override string FormatValue(object? value) => handler.FormatValue(value);
    }

    private static object? GetModelFilenameIdentity(object? value) => value is IModelGetter model
        ? AssetPathHelper.NormalizeForComparison(model.File.GivenPath).ToUpperInvariant()
        : null;

    private static object GetArmorWorldModelFilenameIdentity(object? value)
    {
        if (value is not IGenderedItemGetter<IArmorModelGetter?> models)
        {
            return new ValueTuple<string?, string?>(null, null);
        }

        return (
            Normalize(models.Male?.Model?.File.GivenPath),
            Normalize(models.Female?.Model?.File.GivenPath));
    }

    private static string? Normalize(string? path) => path == null
        ? null
        : AssetPathHelper.NormalizeForComparison(path).ToUpperInvariant();

    private static ModelBoundsPropertyContext RequireContext(IPropertyContext context) =>
        context as ModelBoundsPropertyContext
        ?? throw new InvalidOperationException($"Expected {nameof(ModelBoundsPropertyContext)}");
}

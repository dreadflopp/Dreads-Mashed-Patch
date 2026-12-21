using DreadsMashedPatch.PropertyHandlers.Helpers;
using DreadsMashedPatch.Contexts;
using DreadsMashedPatch.Contexts.Interfaces;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Armor;
using DreadsMashedPatch.PropertyHandlers.Interfaces;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

namespace DreadsMashedPatch.PropertyHandlers.General;

/// <summary>
/// Bounds follow ordinary reversion rules while the same model paths are present throughout.
/// If any path changes, retain the bounds associated with the selected filenames.
/// </summary>
public sealed class ModelBoundsHandler : IPropertyHandler
{
    private readonly IPropertyHandler _modelHandler;
    private readonly ObjectBoundsHandler _boundsHandler = new() { ForwardForUnchangedModel = true };

    public ModelBoundsHandler() : this(new ModelHandler()) { }

    private ModelBoundsHandler(IPropertyHandler modelHandler) => _modelHandler = modelHandler;

    public static ModelBoundsHandler ForArmorWorldModel() => new(new WorldModelHandler());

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
        Filenames(model.Model) == Filenames(source.Model)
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
        context.Bounds = new BoundsSelection(this, originalContext, winningContext);
        context.IsResolved = false;
    }

    public void UpdatePropertyContext(
        IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> recordContext,
        IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
        IPropertyContext propertyContext)
    {
        var context = RequireContext(propertyContext);
        context.Selector.UpdatePropertyContext(recordContext, state, context.Selection);
        context.Bounds.Update(recordContext, state);
    }

    public string FormatValue(object? value)
    {
        if (value is not ModelBoundsValue combined) return value?.ToString() ?? "null";
        return $"Model=({_modelHandler.FormatValue(combined.Model)}), Bounds=({_boundsHandler.FormatValue(combined.Bounds)})";
    }

    private sealed class ModelBoundsPropertyContext : IPropertyContext
    {
        public SimplePropertyContext<ModelBoundsValue> Selection { get; } = new();
        public IPropertyHandler Selector { get; }
        public BoundsSelection Bounds { get; set; } = null!;
        public bool IsResolved { get; set; }

        public ModelBoundsPropertyContext(ModelBoundsHandler handler)
        {
            Selector = new ModelSelectionHandler(handler, Selection);
        }

        public object GetForwardValue() =>
            Bounds.Apply(Selection.ForwardValueContext!.Value!);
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
        public override string FormatValue(object? value) =>
            handler._modelHandler.FormatValue((value as ModelBoundsValue)?.Model);
    }

    // Check raw overrides, including rejected reversions. Once a path changes, even
    // returning to the original filename cannot revive an earlier bounds correction.
    internal sealed class BoundsSelection
    {
        private readonly ModelBoundsHandler _handler;
        private readonly ModelBoundsValue _winner;
        private readonly (string? MainOrMale, string? Female) _paths;
        private SimplePropertyContext<IObjectBoundsGetter>? _selection;

        public BoundsSelection(ModelBoundsHandler handler,
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> original,
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winner)
        {
            _handler = handler;
            _winner = (ModelBoundsValue)handler.GetValue(winner.Record);
            _paths = Filenames(_winner.Model);
            if (string.IsNullOrWhiteSpace(_paths.MainOrMale) && string.IsNullOrWhiteSpace(_paths.Female)) return;
            if (RecordFilenames(original.Record) != _paths) return;
            _selection = new();
            handler._boundsHandler.InitializeContext(original, winner, _selection);
        }

        public void Update(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> current,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (_selection == null) return;
            if (RecordFilenames(current.Record) != _paths)
            {
                _selection = null;
                return;
            }
            _handler._boundsHandler.UpdatePropertyContext(current, state, _selection);
        }

        public ModelBoundsValue Apply(ModelBoundsValue selected) => _selection == null
            ? _handler.WithMatchingBounds(selected, _winner)
            : selected with { Bounds = _selection.ForwardValueContext!.Value };
    }

    private static (string?, string?) RecordFilenames(IMajorRecordGetter record) =>
        Filenames(record is IArmorGetter armor ? armor.WorldModel : (record as IModeledGetter)?.Model);

    private static (string?, string?) Filenames(object? value) => value switch
    {
        IModelGetter model => (Normalize(model.File.GivenPath), null),
        IGenderedItemGetter<IArmorModelGetter?> models =>
            (Normalize(models.Male?.Model?.File.GivenPath), Normalize(models.Female?.Model?.File.GivenPath)),
        _ => default
    };

    private static string? Normalize(string? path) => path == null
        ? null
        : AssetPathHelper.NormalizeForComparison(path).ToUpperInvariant();

    private static ModelBoundsPropertyContext RequireContext(IPropertyContext context) =>
        context as ModelBoundsPropertyContext
        ?? throw new InvalidOperationException($"Expected {nameof(ModelBoundsPropertyContext)}");
}

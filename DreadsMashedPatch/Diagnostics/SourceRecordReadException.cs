using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Exceptions;

namespace DreadsMashedPatch.Diagnostics;

/// <summary>A fatal source read failure; the original exception remains available in the diagnostic log.</summary>
public sealed class SourceRecordReadException : Exception
{
    public ModKey? SourceMod { get; }
    public FormKey? Record { get; }
    public string? EditorID { get; }

    private SourceRecordReadException(Exception error, ModKey? sourceMod, FormKey? record, string? editorId)
        : base($"Patching stopped: a source record could not be read.{Environment.NewLine}" +
               $"Plugin: {sourceMod?.FileName.String ?? "unknown"}{Environment.NewLine}" +
               $"Record: {editorId ?? "unknown EditorID"} ({record?.ToString() ?? "unknown FormKey"}){Environment.NewLine}" +
               $"Repair, update or remove the plugin, then rerun.{Environment.NewLine}" +
               "No new patch was published.", error)
    {
        SourceMod = sourceMod;
        Record = record;
        EditorID = editorId;
    }

    // Use at an explicit source-reading boundary. Mutagen's exception identifies
    // the actual failing record, which may differ from the requested record.
    internal static SourceRecordReadException FromDiscovery(Exception error) =>
        Create(error, Causes(error).ToArray());

    // Ordinary setter/logic failures retain record-local recovery. Recognized
    // source parse failures must escape reflection, logging and record catches.
    public static SourceRecordReadException? Find(Exception error, ModKey? outputMod = null, bool sourceReadBoundary = false)
    {
        ArgumentNullException.ThrowIfNull(error);
        outputMod ??= PatchDiagnostics.CurrentOutputMod;
        var causes = Causes(error).ToArray();
        if (causes.OfType<SourceRecordReadException>().FirstOrDefault() is { } existing) return existing;
        // A writer can also attach RecordException metadata. Do not describe an
        // output failure as an input failure, or promote ordinary copy/setter bugs.
        if (outputMod != null && causes.OfType<RecordException>().Any(r => r.ModKey == outputMod)) return null;
        var source = (sourceReadBoundary && causes.Any(e => e is RecordException)) || causes.Any(e => e switch
        {
            SubrecordException => true,
            ModHeaderMalformedException h => h.ModPath?.ModKey == null || h.ModPath?.ModKey != outputMod,
            ModGroupsMalformedException g => g.ModPath?.ModKey == null || g.ModPath?.ModKey != outputMod,
            MalformedDataException => true,
            RecordException { ModKey: not null, InnerException: InvalidDataException } => true,
            EndOfStreamException => true,
            _ => false
        });
        return source ? Create(error, causes) : null;
    }

    private static SourceRecordReadException Create(Exception error, Exception[] causes)
    {
        if (causes.OfType<SourceRecordReadException>().FirstOrDefault() is { } existing) return existing;
        var record = causes.OfType<RecordException>().FirstOrDefault();
        var mod = record?.ModKey
            ?? causes.OfType<ModHeaderMalformedException>().Select(e => e.ModPath?.ModKey).FirstOrDefault(k => k != null)
            ?? causes.OfType<ModGroupsMalformedException>().Select(e => e.ModPath?.ModKey).FirstOrDefault(k => k != null);
        return new SourceRecordReadException(error, mod, record?.FormKey, record?.EditorID);
    }

    internal static void ThrowIfPresent(Exception? error)
    {
        if (error != null && Find(error) is { } failure) throw failure;
    }

    private static IEnumerable<Exception> Causes(Exception error)
    {
        var pending = new Stack<Exception>();
        var visited = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        pending.Push(error);
        while (pending.TryPop(out var current))
        {
            if (!visited.Add(current)) continue;
            yield return current;
            if (current.InnerException != null) pending.Push(current.InnerException);
            if (current is AggregateException aggregate)
                foreach (var inner in aggregate.InnerExceptions) pending.Push(inner);
            if (current is PatchRunFailedException failed)
                foreach (var entry in failed.Report.Errors)
                    if (entry.Exception != null) pending.Push(entry.Exception);
        }
    }
}

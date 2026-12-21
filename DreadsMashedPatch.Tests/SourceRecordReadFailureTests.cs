using DreadsMashedPatch.Diagnostics;
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using DreadsMashedPatch.App.Models;
using DreadsMashedPatch.App.Services;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Exceptions;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("LogCollector")]
public sealed class SourceRecordReadFailureTests : IDisposable
{
    private static readonly ModKey Source = ModKey.FromNameAndExtension("UnreadableSource.esp");
    private static readonly FormKey Broken = new(CoverageTestHistory.Original, 0x800);
    private static readonly FormKey Healthy = new(CoverageTestHistory.Original, 0x801);
    private static readonly FormKey Later = new(CoverageTestHistory.Original, 0x802);

    public SourceRecordReadFailureTests() => CoverageTestHistory.Configure();
    public void Dispose() => CoverageTestHistory.Reset();

    [Fact]
    public void MalformedWeatherStopsDiscoveryBeforeFilteringOrValidation()
    {
        var bytes = MalformedWeather();
        var original = bytes.ToArray();
        using var stream = new MemoryStream(bytes);
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, Source);
        using var state = CoverageTestHistory.State(new SkyrimMod(CoverageTestHistory.Original, SkyrimRelease.SkyrimSE), overlay);
        var previous = Console.Out;
        using var full = new StringWriter();
        using var ui = new StringWriter();
        using var writer = new UiTextWriter(full.Write, ui.Write);
        SourceRecordReadException failure;
        try
        {
            Console.SetOut(writer);
            failure = Assert.Throws<SourceRecordReadException>(() => Program.RunPatchWithReport(state));
        }
        finally { Console.SetOut(previous); writer.Flush(); }

        AssertSource(failure);
        Assert.DoesNotContain("Patching stopped:", ui.ToString());
        Assert.Equal(0, writer.WarningCount);
        Assert.Equal(0, writer.PipelineErrorCount);
        Assert.DoesNotContain("Filtering contexts", full.ToString());
        Assert.DoesNotContain("Checking output patch", full.ToString());
        Assert.DoesNotContain("Skipping malformed", full.ToString());
        Assert.Empty(state.PatchMod.EnumerateMajorRecords());
        Assert.Equal(original, stream.ToArray());
        Assert.IsType<SubrecordException>(failure.InnerException);
        Assert.Contains("WeatherBinaryOverlay", failure.ToString());
    }

    [Fact]
    public void UnrelatedWeatherHistoryFailureNamesTheActualSourceAndIsNotAnOptimizationWarning()
    {
        using var stream = new MemoryStream(MalformedWeather());
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(stream, SkyrimRelease.SkyrimSE, Source);
        var winner = new SkyrimMod(CoverageTestHistory.Winner, SkyrimRelease.SkyrimSE);
        var healthy = new Weather(Healthy, SkyrimRelease.SkyrimSE) { EditorID = "HealthyWeather" };
        winner.Weathers.Add(healthy);
        using var state = CoverageTestHistory.State(overlay, winner);
        using var policies = new RecordPolicySources(state);
        var context = new ModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>(winner.ModKey, healthy,
            (_, _) => throw new NotSupportedException(), (_, _, _, _) => throw new NotSupportedException());
        var filter = typeof(Program).GetMethod("ShouldBreakEarly", BindingFlags.Static | BindingFlags.NonPublic)!;

        var reflected = Assert.Throws<TargetInvocationException>(() => filter.Invoke(null, [context, state, policies]));

        AssertSource(Assert.IsType<SourceRecordReadException>(reflected.InnerException));
        Assert.Empty(LogCollector.GetAll());
    }

    [Fact]
    public void WeaponHistoryFailureAbortsBeforeLaterRecordsAndCannotBecomeARecoverableSkip()
    {
        var mods = CoverageTestHistory.Mods();
        foreach (var mod in mods)
            foreach (var key in new[] { Healthy, Broken, Later })
                mod.Weapons.Add(new Weapon(key, SkyrimRelease.SkyrimSE)
                { Name = mod == mods[1] ? "Forward this name" : "Original name" });
        using var state = CoverageTestHistory.State(mods);
        var contexts = state.LoadOrder.PriorityOrder
            .WinningContextOverrides<ISkyrimMod, ISkyrimModGetter, IWeapon, IWeaponGetter>(state.LinkCache).ToArray();
        var handler = new FailingWeaponHistory();
        using var diagnostics = new PatchDiagnostics();
        var previous = Console.Out;
        using var log = new StringWriter();
        SourceRecordReadException failure;
        try
        {
            Console.SetOut(log);
            failure = Assert.Throws<SourceRecordReadException>(() => handler.Process(state,
                new[] { contexts.Single(c => c.Record.FormKey == Healthy), contexts.Single(c => c.Record.FormKey == Broken),
                    contexts.Single(c => c.Record.FormKey == Later) }));
        }
        finally { Console.SetOut(previous); }

        Assert.Equal(Source, failure.SourceMod);
        Assert.Equal(Broken, failure.Record);
        Assert.Equal(2, handler.Reads);
        Assert.Equal(Healthy, Assert.Single(state.PatchMod.Weapons).FormKey);
        Assert.Empty(diagnostics.Report.SkippedRecords);
        Assert.DoesNotContain("Skipping record", log.ToString());
    }

    [Fact]
    public void LoggedReflectionFailureStillStopsPatching()
    {
        var parserError = new SubrecordException(new RecordType("DATA"), Broken, typeof(Weapon), Source,
            "UnreadableWeapon", new ArgumentException("Invalid source payload"));
        var wrapped = new TargetInvocationException(parserError);

        var failure = Assert.Throws<SourceRecordReadException>(() =>
            LogCollector.AddError("Test", "Could not read the property via reflection", wrapped));

        Assert.Equal(Source, failure.SourceMod);
        Assert.Equal(Broken, failure.Record);
        Assert.Same(wrapped, failure.InnerException);
    }

    [Fact]
    public void OutputWriterExceptionIsNotMisidentifiedAsASourceReadFailure()
    {
        var patch = ModKey.FromNameAndExtension("MashedPatch.esp");
        var outputError = new RecordException(Broken, typeof(Weapon), patch, "OutputWeapon", ParseFailure());
        Assert.Null(SourceRecordReadException.Find(outputError, patch));
        var importError = new ModHeaderMalformedException(Source, "Invalid header");
        Assert.Equal(Source, SourceRecordReadException.Find(importError, patch)!.SourceMod);
        var recordImportError = new RecordException(Broken, typeof(Weapon), Source, "UnreadableWeapon",
            new ArgumentException("Invalid source header"));
        Assert.Null(SourceRecordReadException.Find(recordImportError, patch));
        Assert.Equal(Source, SourceRecordReadException.Find(recordImportError, patch, sourceReadBoundary: true)!.SourceMod);
    }

    [Fact]
    public async Task DesktopFailurePreservesPreviousPrimaryAndSplitOutputsAndCleansStaging()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"SourceReadFailure-{Guid.NewGuid():N}");
        var data = Path.Combine(folder, "Data");
        var output = Path.Combine(folder, "Output");
        Directory.CreateDirectory(data);
        Directory.CreateDirectory(output);
        Directory.CreateDirectory(SettingsStore.SettingsDirectory);
        try
        {
            new SkyrimMod(CoverageTestHistory.Original, SkyrimRelease.SkyrimSE).WriteToBinary(Path.Combine(data, "Skyrim.esm"));
            var sourcePath = Path.Combine(data, Source.FileName.String);
            var bytes = MalformedWeather();
            File.WriteAllBytes(sourcePath, bytes);
            var order = Path.Combine(folder, "plugins.txt");
            File.WriteAllText(order, "*UnreadableSource.esp\n");
            var primary = Path.Combine(output, "MashedPatch.esp");
            var split = Path.Combine(output, "MashedPatch_2.esp");
            File.WriteAllText(primary, "previous primary");
            File.WriteAllText(split, "previous split");
            var full = new StringBuilder();
            var ui = new StringBuilder();

            var failure = await Assert.ThrowsAsync<SourceRecordReadException>(() => new PatcherRunner().RunAsync(
                new StandaloneSettings { GameFolderPath = folder, DataFolderPath = data, LoadOrderFilePath = order,
                    OutputFolderPath = output }, text => full.Append(text), text => ui.Append(text)));

            AssertSource(failure);
            Assert.Equal("previous primary", File.ReadAllText(primary));
            Assert.Equal("previous split", File.ReadAllText(split));
            Assert.Equal(2, Directory.GetFileSystemEntries(output).Length);
            Assert.Equal(bytes, File.ReadAllBytes(sourcePath));
            // MainWindow displays the propagated exception once after RunAsync fails.
            Assert.DoesNotContain("Patching stopped:", ui.ToString());
            Assert.DoesNotContain("Writing to output:", full.ToString());
            Assert.DoesNotContain("Replaced ", full.ToString());
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    private static void AssertSource(SourceRecordReadException failure)
    {
        Assert.Equal(Source, failure.SourceMod);
        Assert.Equal(Broken, failure.Record);
        Assert.Equal("BrokenCloudSpeeds", failure.EditorID);
        Assert.Contains("Repair, update or remove", failure.Message);
        Assert.Contains("No new patch was published", failure.Message);
    }

    private static SubrecordException ParseFailure() => new(new RecordType("RNAM"), Broken, typeof(Weather), Source,
        "BrokenCloudSpeeds", new ArgumentException("Invalid source payload"));

    // Match the actual WaterFix defect without corrupting record/group lengths.
    private static byte[] MalformedWeather()
    {
        var mod = new SkyrimMod(Source, SkyrimRelease.SkyrimSE);
        var weather = new Weather(Broken, SkyrimRelease.SkyrimSE) { EditorID = "BrokenCloudSpeeds" };
        weather.Clouds[0].XSpeed = 0;
        weather.Clouds[0].YSpeed = 0;
        weather.Clouds[0].Colors = new WeatherColor();
        mod.Weathers.Add(weather);
        using var stream = new MemoryStream();
        mod.WriteToBinary(stream);
        var bytes = stream.ToArray();
        var group = 24 + BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4));
        var record = group + 24;
        var rnam = bytes.AsSpan().IndexOf(Encoding.ASCII.GetBytes("RNAM"));
        Assert.Equal(32, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(rnam + 4)));
        var qnam = rnam + 38;
        Assert.Equal("QNAM", Encoding.ASCII.GetString(bytes, qnam, 4));
        byte[] malformed = [.. bytes.AsSpan(0, rnam + 4), 1, 0, bytes[rnam + 6], .. bytes.AsSpan(qnam + 38)];
        var removed = bytes.Length - malformed.Length;
        BinaryPrimitives.WriteInt32LittleEndian(malformed.AsSpan(group + 4),
            BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(group + 4)) - removed);
        BinaryPrimitives.WriteInt32LittleEndian(malformed.AsSpan(record + 4),
            BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(record + 4)) - removed);
        return malformed;
    }

    private sealed class FailingWeaponHistory : WeaponRecordHandler
    {
        public int Reads { get; private set; }
        public override IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter>[] GetRecordContexts(
            IModContext<ISkyrimMod, ISkyrimModGetter, IMajorRecord, IMajorRecordGetter> winner,
            Mutagen.Bethesda.Synthesis.IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            Reads++;
            if (winner.Record.FormKey == Broken)
                throw new RecordException(Broken, typeof(Weapon), Source, "UnreadableWeapon", new InvalidDataException("Bad source"));
            return base.GetRecordContexts(winner, state);
        }
    }
}

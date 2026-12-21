using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.Diagnostics;
using DreadsMashedPatch.PropertyHandlers.General;
using DreadsMashedPatch.PropertyHandlers.ByRecord.Worldspace;
using DreadsMashedPatch.RecordHandlers.ByRecord;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using Xunit;

namespace DreadsMashedPatch.Tests;

[Collection("CoverageFixes")]
public sealed class GeometryFloatTests
{
    [Fact]
    public void ProjectionVectorMatchesSseEditAndFormatsBoxedNullableAxes()
    {
        var projection = new MaterialObjectRecordHandler().PropertyHandlers["ProjectionVector"];
        var original = new P3Float(0.49827906489372253f, 0.8304651379585266f, 0.2490895539522171f);
        var winning = new P3Float(0.49827900528907776f, 0.8304650187492371f, 0.24909000098705292f);
        Assert.True(projection.AreValuesEqual(original, winning));
        Assert.False(projection.AreValuesEqual(original, Z(-1)));
        var nullable = new PlacedObjectRecordHandler().PropertyHandlers["BoundHalfExtents"];
        Assert.NotEqual(nullable.FormatValue(original), nullable.FormatValue(winning));
        try
        {
            LogCollector.SetRecordLoggingContext(deepDiveRecord: true, detailedRecord: true);
            Assert.Contains("key=498279", projection.FormatValue(original));
            Assert.Contains("key=249090", nullable.FormatValue(winning));
        }
        finally
        {
            LogCollector.SetRecordLoggingContext(deepDiveRecord: false, detailedRecord: false);
        }
    }

    private static P3Float Z(float z) => new(0, 0, z);

    [Fact]
    public void PlacementAndTransformDistinguishAdjacentKeysAndSnapFullTurns()
    {
        var original = new Placement { Rotation = Z(6.176385879516602f) };
        var changed = new Placement { Rotation = Z(6.176386833190918f) };
        foreach (var handler in new[] { new PlacedNpcRecordHandler().PropertyHandlers["Placement"],
                                        new PlacedObjectRecordHandler().PropertyHandlers["Placement"] })
        {
            Assert.False(handler.AreValuesEqual(original, changed));
            Assert.Contains("353.8808", handler.FormatValue(original));
            Assert.Contains("353.8809", handler.FormatValue(changed));
            Assert.True(handler.AreValuesEqual(new Placement(), new Placement { Rotation = Z(MathF.Tau - 2.2e-6f) }));
            Assert.False(handler.AreValuesEqual(new Placement(), new Placement { Rotation = Z(MathF.Tau - 4e-6f) }));
            Assert.True(handler.AreValuesEqual(new Placement(), new Placement { Rotation = Z(-2 * MathF.Tau) }));
            Assert.False(handler.AreValuesEqual(new Placement(), new Placement { Rotation = Z(1e-6f) }));
            Assert.False(handler.AreValuesEqual(new Placement(), new Placement { Position = Z(6e-7f) }));
            Assert.True(handler.AreValuesEqual(new Placement(), new Placement { Position = Z(4e-7f) }));
        }
        var transform = new PlacedHazardRecordHandler().PropertyHandlers["Transform"];
        Assert.False(transform.AreValuesEqual(new TransformValue(original, null), new TransformValue(changed, null)));
        Assert.False(transform.AreValuesEqual(new TransformValue(original, null), new TransformValue(original, 0)));
    }

    // SSEEdit 4.1.5f SPED SortKey from FloatAudit/probe.py --scaled.
    [Theory]
    [InlineData(-0.9324064f, 3065771)]
    [InlineData(5.3507795f, 3065771)]
    [InlineData(31.96875f, 316744)]
    [InlineData(650f, 1622557)]
    [InlineData(1e8f, 3118682)]
    public void WrapUsesSinglePrecisionPiBeforeDegreeConversion(float radians, int expected) =>
        Assert.Equal(expected, FloatComparison.RotationKey(radians));

    [Fact]
    public void OrdinaryVectorsCompareAxesIndependentlyAndKeepNulls()
    {
        foreach (var handler in new[] {
            new MaterialObjectRecordHandler().PropertyHandlers["ProjectionVector"],
            new LoadScreenRecordHandler().PropertyHandlers["InitialTranslationOffset"],
            new PlacedObjectRecordHandler().PropertyHandlers["BoundHalfExtents"],
            new WaterRecordHandler().PropertyHandlers["LinearVelocity"],
            new WaterRecordHandler().PropertyHandlers["AngularVelocity"] })
        {
            Assert.True(handler.AreValuesEqual(Z(0), Z(4e-7f)));
            Assert.False(handler.AreValuesEqual(Z(0), Z(6e-7f)));
            Assert.False(handler.AreValuesEqual(Z(0), Z(MathF.Tau)));
        }
        Assert.False(new WaterRecordHandler().PropertyHandlers["LinearVelocity"].AreValuesEqual(null, Z(0)));
        var map = new WorldspaceMapOffsetValue(1f, Z(0));
        Assert.True(new WorldMapOffsetHandler().AreValuesEqual(map, map with { CellOffset = Z(4e-7f) }));
        Assert.True(new RaceRecordHandler().PropertyHandlers["MountData"].AreValuesEqual(
            new MountData(), new MountData { MountCameraOffset = Z(4e-7f) }));
        static List<IRegionAreaGetter> Area(float x) =>
            [new RegionArea { RegionPointListData = new ExtendedList<P2Float> { new(x, 0) } }];
        var areas = new RegionRecordHandler().PropertyHandlers["RegionAreas"];
        Assert.True(areas.AreValuesEqual(Area(0), Area(4e-7f)));
        Assert.False(areas.AreValuesEqual(Area(0), Area(6e-7f)));
    }

    [Fact]
    public void ReferenceGroupsRespectTheirOwnUnitsAndOtherMembers()
    {
        var handlers = new PlacedObjectRecordHandler().PropertyHandlers;
        var teleport = handlers["TeleportDestination"];
        Assert.True(teleport.AreValuesEqual(new TeleportDestination(), new TeleportDestination { Rotation = Z(MathF.Tau) }));
        Assert.False(teleport.AreValuesEqual(new TeleportDestination(), new TeleportDestination { Flags = (TeleportDestination.Flag)1 }));
        var light = handlers["LightData"];
        Assert.False(light.AreValuesEqual(new LightData(), new LightData { FadeOffset = 6e-7f }));
        Assert.True(light.AreValuesEqual(new LightData(), new LightData { FadeOffset = 4e-7f }));
        var primitive = handlers["Primitive"];
        Assert.True(primitive.AreValuesEqual(new PlacedPrimitive(), new PlacedPrimitive { Bounds = Z(4e-5f) }));
        Assert.False(primitive.AreValuesEqual(new PlacedPrimitive(), new PlacedPrimitive { Bounds = Z(6e-5f) }));
        Assert.False(primitive.AreValuesEqual(new PlacedPrimitive(), new PlacedPrimitive { Color = System.Drawing.Color.Red }));
        foreach (string key in new[] { "RoomPortal", "OcclusionPlane" })
        {
            var handler = handlers[key];
            Assert.True(handler.AreValuesEqual(new Bounding(), new Bounding { Width = 4e-7f }));
            Assert.False(handler.AreValuesEqual(new Bounding { Width = 1e-6f }, new Bounding { Width = 1.4e-6f }));
            Assert.True(handler.AreValuesEqual(new Bounding { RotationQ1 = 1e-6f }, new Bounding { RotationQ1 = 1.4e-6f }));
            Assert.False(handler.AreValuesEqual(new Bounding(), new Bounding { RotationQ1 = MathF.Tau }));
        }
    }

    [Fact]
    public void VelocityAnglesAreOrdinaryAndUnknownBytesStillParticipate()
    {
        var water = new PlacedObjectRecordHandler().PropertyHandlers["WaterVelocity"];
        Assert.True(water.AreValuesEqual(new WaterVelocity(), new WaterVelocity { Angle = Z(4e-7f) }));
        Assert.False(water.AreValuesEqual(new WaterVelocity(), new WaterVelocity { Angle = Z(MathF.Tau) }));
        Assert.False(water.AreValuesEqual(new WaterVelocity(), new WaterVelocity { Unknown = 1 }));
        var cell = new CellRecordHandler().PropertyHandlers["WaterVelocity"];
        Assert.True(cell.AreValuesEqual(new CellWaterVelocity(), new CellWaterVelocity { Offset = Z(4e-7f) }));
        Assert.False(cell.AreValuesEqual(new CellWaterVelocity(), new CellWaterVelocity { Unknown2 = new byte[] { 1 } }));
    }

    [Fact]
    public void GoreRotationsWrapButTrackingAngleIsAnOrdinarySingle()
    {
        var rows = new BodyPartDataRecordHandler().PropertyHandlers["Parts"];
        static List<IBodyPartGetter> Row(float z = 0, float tracking = 0, byte health = 0) =>
            [new BodyPart { PartNode = "Head", GoreRotation = Z(z), TrackingMaxAngle = tracking, HealthPercent = health }];
        Assert.True(rows.AreValuesEqual(Row(), Row(MathF.Tau, 4e-7f)));
        Assert.False(rows.AreValuesEqual(Row(), Row(tracking: MathF.Tau)));
        Assert.False(rows.AreValuesEqual(Row(), Row(health: 1)));
    }

    [Fact]
    public void MeshScaleComparisonPreservesDuplicatePartNodeOccurrences()
    {
        var meshes = new BodyPartDataRecordHandler().PropertyHandlers["Parts.LimbMeshes"];
        static List<IBodyPartGetter> Rows(float scale) =>
            [new BodyPart { PartNode = "Head" },
             new BodyPart { PartNode = "Head", LimbReplacementModel = "head.nif", LimbReplacementScale = scale }];
        Assert.True(meshes.AreValuesEqual(Rows(1), Rows(1.0000004f)));
        Assert.False(meshes.AreValuesEqual(Rows(1), Rows(1.0000006f)));
    }

    [Fact]
    public void SimpleNavmeshComparesVertexAndGridBits()
    {
        var handler = new NavigationMeshRecordHandler().PropertyHandlers["Data"];
        static NavigationMeshData Data(float z = 0) => new() { Vertices = { Z(z) } };
        Assert.True(handler.AreValuesEqual(Data(), Data()));
        Assert.False(handler.AreValuesEqual(Data(), Data(-0f)));
        Assert.False(handler.AreValuesEqual(Data(), Data(1e-10f)));
        var changed = Data();
        changed.MaxDistanceY = -0f;
        Assert.False(handler.AreValuesEqual(Data(), changed));
        changed = Data();
        changed.NavmeshVersion++;
        Assert.False(handler.AreValuesEqual(Data(), changed));
    }
}

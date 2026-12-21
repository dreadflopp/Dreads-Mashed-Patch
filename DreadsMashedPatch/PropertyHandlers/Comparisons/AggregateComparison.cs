using DreadsMashedPatch.Comparisons;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.Comparisons;

// Ordinary wbFloat members use the shared key. Generated masks retain the other
// members, including versioning, links, lists and flags.
internal static class AggregateComparison
{
    public static bool MusicTypeDataEqual(IMusicTypeDataGetter left, IMusicTypeDataGetter right) =>
        left.Priority == right.Priority
        && FloatComparison.StoredIntegersEqual(left.DuckingDecibel, right.DuckingDecibel, 100);

    public static bool ActorValueSkillEqual(IActorValueSkillGetter left, IActorValueSkillGetter right) =>
        FloatComparison.AreEqual(left.UseMult, right.UseMult)
        && FloatComparison.AreEqual(left.OffsetMult, right.OffsetMult)
        && FloatComparison.AreEqual(left.ImproveMult, right.ImproveMult)
        && FloatComparison.AreEqual(left.ImproveOffset, right.ImproveOffset);

    public static bool CombatStyleMeleeEqual(ICombatStyleMeleeGetter left, ICombatStyleMeleeGetter right) =>
        left.Versioning == right.Versioning
        && FloatComparison.AreEqual(left.AttackStaggeredMult, right.AttackStaggeredMult)
        && FloatComparison.AreEqual(left.PowerAttackStaggeredMult, right.PowerAttackStaggeredMult)
        && FloatComparison.AreEqual(left.PowerAttackBlockingMult, right.PowerAttackBlockingMult)
        && FloatComparison.AreEqual(left.BashMult, right.BashMult)
        && FloatComparison.AreEqual(left.BashRecoilMult, right.BashRecoilMult)
        && FloatComparison.AreEqual(left.BashAttackMult, right.BashAttackMult)
        && FloatComparison.AreEqual(left.BashPowerAttackMult, right.BashPowerAttackMult)
        && FloatComparison.AreEqual(left.SpecialAttackMult, right.SpecialAttackMult);

    public static bool CombatStyleCloseRangeEqual(ICombatStyleCloseRangeGetter left, ICombatStyleCloseRangeGetter right) =>
        left.Versioning == right.Versioning
        && FloatComparison.AreEqual(left.CircleMult, right.CircleMult)
        && FloatComparison.AreEqual(left.FallbackMult, right.FallbackMult)
        && FloatComparison.AreEqual(left.FlankDistance, right.FlankDistance)
        && FloatComparison.AreEqual(left.StalkTime, right.StalkTime);

    public static bool CombatStyleFlightEqual(ICombatStyleFlightGetter left, ICombatStyleFlightGetter right) =>
        left.Versioning == right.Versioning
        && FloatComparison.AreEqual(left.HoverChance, right.HoverChance)
        && FloatComparison.AreEqual(left.DiveBombChance, right.DiveBombChance)
        && FloatComparison.AreEqual(left.GroundAttackChance, right.GroundAttackChance)
        && FloatComparison.AreEqual(left.HoverTime, right.HoverTime)
        && FloatComparison.AreEqual(left.GroundAttackTime, right.GroundAttackTime)
        && FloatComparison.AreEqual(left.PerchAttackChance, right.PerchAttackChance)
        && FloatComparison.AreEqual(left.PerchAttackTime, right.PerchAttackTime)
        && FloatComparison.AreEqual(left.FlyingAttackChance, right.FlyingAttackChance);

    private static readonly CrimeValues.TranslationMask CrimeValuesNonFloats = new(true)
    {
        StealMult = false
    };

    public static bool CrimeValuesEqual(ICrimeValuesGetter left, ICrimeValuesGetter right) =>
        FloatComparison.AreEqual(left.StealMult, right.StealMult)
        && CrimeValuesMixIn.Equals(left, right, CrimeValuesNonFloats);

    public static bool ImageSpaceHdrEqual(IImageSpaceHdrGetter left, IImageSpaceHdrGetter right) =>
        FloatComparison.AreEqual(left.EyeAdaptSpeed, right.EyeAdaptSpeed)
        && FloatComparison.AreEqual(left.BloomBlurRadius, right.BloomBlurRadius)
        && FloatComparison.AreEqual(left.BloomThreshold, right.BloomThreshold)
        && FloatComparison.AreEqual(left.BloomScale, right.BloomScale)
        && FloatComparison.AreEqual(left.ReceiveBloomThreshold, right.ReceiveBloomThreshold)
        && FloatComparison.AreEqual(left.White, right.White)
        && FloatComparison.AreEqual(left.SunlightScale, right.SunlightScale)
        && FloatComparison.AreEqual(left.SkyScale, right.SkyScale)
        && FloatComparison.AreEqual(left.EyeAdaptStrength, right.EyeAdaptStrength);

    public static bool ImageSpaceCinematicEqual(IImageSpaceCinematicGetter left, IImageSpaceCinematicGetter right) =>
        FloatComparison.AreEqual(left.Saturation, right.Saturation)
        && FloatComparison.AreEqual(left.Brightness, right.Brightness)
        && FloatComparison.AreEqual(left.Contrast, right.Contrast);

    private static readonly ImageSpaceTint.TranslationMask ImageSpaceTintNonFloats = new(true)
    {
        Amount = false
    };

    public static bool ImageSpaceTintEqual(IImageSpaceTintGetter left, IImageSpaceTintGetter right) =>
        FloatComparison.AreEqual(left.Amount, right.Amount)
        && ImageSpaceTintMixIn.Equals(left, right, ImageSpaceTintNonFloats);

    private static readonly ImageSpaceDepthOfField.TranslationMask ImageSpaceDepthOfFieldNonFloats = new(true)
    {
        Strength = false,
        Distance = false,
        Range = false
    };

    public static bool ImageSpaceDepthOfFieldEqual(IImageSpaceDepthOfFieldGetter left, IImageSpaceDepthOfFieldGetter right) =>
        FloatComparison.AreEqual(left.Strength, right.Strength)
        && FloatComparison.AreEqual(left.Distance, right.Distance)
        && FloatComparison.AreEqual(left.Range, right.Range)
        && ImageSpaceDepthOfFieldMixIn.Equals(left, right, ImageSpaceDepthOfFieldNonFloats);

    private static readonly MusicTrackLoopData.TranslationMask MusicTrackLoopDataNonFloats = new(true)
    {
        Begins = false,
        Ends = false
    };

    public static bool MusicTrackLoopDataEqual(IMusicTrackLoopDataGetter left, IMusicTrackLoopDataGetter right) =>
        FloatComparison.AreEqual(left.Begins, right.Begins)
        && FloatComparison.AreEqual(left.Ends, right.Ends)
        && MusicTrackLoopDataMixIn.Equals(left, right, MusicTrackLoopDataNonFloats);

    private static readonly Patrol.TranslationMask PatrolNonFloats = new(true)
    {
        IdleTime = false
    };

    public static bool PatrolEqual(IPatrolGetter left, IPatrolGetter right) =>
        FloatComparison.AreEqual(left.IdleTime, right.IdleTime)
        && PatrolMixIn.Equals(left, right, PatrolNonFloats);

    private static readonly PackageIdles.TranslationMask PackageIdlesNonFloats = new(true)
    {
        TimerSetting = false
    };

    public static bool PackageIdlesEqual(IPackageIdlesGetter left, IPackageIdlesGetter right) =>
        FloatComparison.AreEqual(left.TimerSetting, right.TimerSetting)
        && PackageIdlesMixIn.Equals(left, right, PackageIdlesNonFloats);

    private static readonly SoundOutputAttenuation.TranslationMask SoundOutputAttenuationNonFloats = new(true)
    {
        MinDistance = false,
        MaxDistance = false
    };

    public static bool SoundOutputAttenuationEqual(ISoundOutputAttenuationGetter left, ISoundOutputAttenuationGetter right) =>
        FloatComparison.AreEqual(left.MinDistance, right.MinDistance)
        && FloatComparison.AreEqual(left.MaxDistance, right.MaxDistance)
        && SoundOutputAttenuationMixIn.Equals(left, right, SoundOutputAttenuationNonFloats);

    private static readonly WorldspaceMap.TranslationMask WorldspaceMapNonFloats = new(true)
    {
        CameraMinHeight = false,
        CameraMaxHeight = false,
        CameraInitialPitch = false
    };

    public static bool WorldspaceMapEqual(IWorldspaceMapGetter left, IWorldspaceMapGetter right) =>
        FloatComparison.AreEqual(left.CameraMinHeight, right.CameraMinHeight)
        && FloatComparison.AreEqual(left.CameraMaxHeight, right.CameraMaxHeight)
        && FloatComparison.AreEqual(left.CameraInitialPitch, right.CameraInitialPitch)
        && WorldspaceMapMixIn.Equals(left, right, WorldspaceMapNonFloats);

    public static bool WorldspaceLandDefaultsEqual(IWorldspaceLandDefaultsGetter left, IWorldspaceLandDefaultsGetter right) =>
        FloatComparison.AreEqual(left.DefaultLandHeight, right.DefaultLandHeight)
        && FloatComparison.AreEqual(left.DefaultWaterHeight, right.DefaultWaterHeight);

    private static readonly Decal.TranslationMask DecalNonFloats = new(true)
    {
        MinWidth = false,
        MaxWidth = false,
        MinHeight = false,
        MaxHeight = false,
        Depth = false,
        Shininess = false,
        ParallaxScale = false
    };

    public static bool DecalEqual(IDecalGetter left, IDecalGetter right) =>
        FloatComparison.AreEqual(left.MinWidth, right.MinWidth)
        && FloatComparison.AreEqual(left.MaxWidth, right.MaxWidth)
        && FloatComparison.AreEqual(left.MinHeight, right.MinHeight)
        && FloatComparison.AreEqual(left.MaxHeight, right.MaxHeight)
        && FloatComparison.AreEqual(left.Depth, right.Depth)
        && FloatComparison.AreEqual(left.Shininess, right.Shininess)
        && FloatComparison.AreEqual(left.ParallaxScale, right.ParallaxScale)
        && DecalMixIn.Equals(left, right, DecalNonFloats);

    public static bool WeatherAmbientColorSetEqual(IWeatherAmbientColorSetGetter left, IWeatherAmbientColorSetGetter right) =>
        AmbientColorsComparison.AreEqual(left.Sunrise, right.Sunrise)
        && AmbientColorsComparison.AreEqual(left.Day, right.Day)
        && AmbientColorsComparison.AreEqual(left.Sunset, right.Sunset)
        && AmbientColorsComparison.AreEqual(left.Night, right.Night);

    public static bool FaceFxPhonemesEqual(IFaceFxPhonemesGetter left, IFaceFxPhonemesGetter right) =>
        left.ForceNames == right.ForceNames
        && PhonemeEqual(left.Aah_LipBigAah, right.Aah_LipBigAah)
        && PhonemeEqual(left.BigAah_LipDST, right.BigAah_LipDST)
        && PhonemeEqual(left.BMP_LipEee, right.BMP_LipEee)
        && PhonemeEqual(left.ChJSh_LipFV, right.ChJSh_LipFV)
        && PhonemeEqual(left.DST_LipK, right.DST_LipK)
        && PhonemeEqual(left.Eee_LipL, right.Eee_LipL)
        && PhonemeEqual(left.Eh_LipR, right.Eh_LipR)
        && PhonemeEqual(left.FV_LipTh, right.FV_LipTh)
        && PhonemeEqual(left.I, right.I)
        && PhonemeEqual(left.K, right.K)
        && PhonemeEqual(left.N, right.N)
        && PhonemeEqual(left.Oh, right.Oh)
        && PhonemeEqual(left.OohQ, right.OohQ)
        && PhonemeEqual(left.R, right.R)
        && PhonemeEqual(left.Th, right.Th)
        && PhonemeEqual(left.W, right.W);

    private static bool PhonemeEqual(IPhonemeGetter? left, IPhonemeGetter? right) =>
        left is null || right is null ? left is null && right is null
            : string.Equals(left.Name, right.Name)
                && FloatComparison.AreEqual(left.IY, right.IY)
                && FloatComparison.AreEqual(left.IH, right.IH)
                && FloatComparison.AreEqual(left.EH, right.EH)
                && FloatComparison.AreEqual(left.EY, right.EY)
                && FloatComparison.AreEqual(left.AE, right.AE)
                && FloatComparison.AreEqual(left.AA, right.AA)
                && FloatComparison.AreEqual(left.AW, right.AW)
                && FloatComparison.AreEqual(left.AY, right.AY)
                && FloatComparison.AreEqual(left.AH, right.AH)
                && FloatComparison.AreEqual(left.AO, right.AO)
                && FloatComparison.AreEqual(left.OY, right.OY)
                && FloatComparison.AreEqual(left.OW, right.OW)
                && FloatComparison.AreEqual(left.UH, right.UH)
                && FloatComparison.AreEqual(left.UW, right.UW)
                && FloatComparison.AreEqual(left.ER, right.ER)
                && FloatComparison.AreEqual(left.AX, right.AX)
                && FloatComparison.AreEqual(left.S, right.S)
                && FloatComparison.AreEqual(left.SH, right.SH)
                && FloatComparison.AreEqual(left.Z, right.Z)
                && FloatComparison.AreEqual(left.ZH, right.ZH)
                && FloatComparison.AreEqual(left.F, right.F)
                && FloatComparison.AreEqual(left.TH, right.TH)
                && FloatComparison.AreEqual(left.V, right.V)
                && FloatComparison.AreEqual(left.DH, right.DH)
                && FloatComparison.AreEqual(left.M, right.M)
                && FloatComparison.AreEqual(left.N, right.N)
                && FloatComparison.AreEqual(left.NG, right.NG)
                && FloatComparison.AreEqual(left.L, right.L)
                && FloatComparison.AreEqual(left.R, right.R)
                && FloatComparison.AreEqual(left.W, right.W)
                && FloatComparison.AreEqual(left.Y, right.Y)
                && FloatComparison.AreEqual(left.HH, right.HH)
                && FloatComparison.AreEqual(left.B, right.B)
                && FloatComparison.AreEqual(left.D, right.D)
                && FloatComparison.AreEqual(left.JH, right.JH)
                && FloatComparison.AreEqual(left.G, right.G)
                && FloatComparison.AreEqual(left.P, right.P)
                && FloatComparison.AreEqual(left.T, right.T)
                && FloatComparison.AreEqual(left.K, right.K)
                && FloatComparison.AreEqual(left.CH, right.CH)
                && FloatComparison.AreEqual(left.SIL, right.SIL)
                && FloatComparison.AreEqual(left.SHOTSIL, right.SHOTSIL)
                && FloatComparison.AreEqual(left.FLAP, right.FLAP);

    public static bool NpcFaceMorphEqual(INpcFaceMorphGetter? left, INpcFaceMorphGetter? right) =>
        left is null || right is null ? left is null && right is null
            : FloatComparison.AreEqual(left.NoseLongVsShort, right.NoseLongVsShort)
                && FloatComparison.AreEqual(left.NoseUpVsDown, right.NoseUpVsDown)
                && FloatComparison.AreEqual(left.JawUpVsDown, right.JawUpVsDown)
                && FloatComparison.AreEqual(left.JawNarrowVsWide, right.JawNarrowVsWide)
                && FloatComparison.AreEqual(left.JawForwardVsBack, right.JawForwardVsBack)
                && FloatComparison.AreEqual(left.CheeksUpVsDown, right.CheeksUpVsDown)
                && FloatComparison.AreEqual(left.CheeksForwardVsBack, right.CheeksForwardVsBack)
                && FloatComparison.AreEqual(left.EyesUpVsDown, right.EyesUpVsDown)
                && FloatComparison.AreEqual(left.EyesInVsOut, right.EyesInVsOut)
                && FloatComparison.AreEqual(left.BrowsUpVsDown, right.BrowsUpVsDown)
                && FloatComparison.AreEqual(left.BrowsInVsOut, right.BrowsInVsOut)
                && FloatComparison.AreEqual(left.BrowsForwardVsBack, right.BrowsForwardVsBack)
                && FloatComparison.AreEqual(left.LipsUpVsDown, right.LipsUpVsDown)
                && FloatComparison.AreEqual(left.LipsInVsOut, right.LipsInVsOut)
                && FloatComparison.AreEqual(left.ChinNarrowVsWide, right.ChinNarrowVsWide)
                && FloatComparison.AreEqual(left.ChinUpVsDown, right.ChinUpVsDown)
                && FloatComparison.AreEqual(left.ChinUnderbiteVsOverbite, right.ChinUnderbiteVsOverbite)
                && FloatComparison.AreEqual(left.EyesForwardVsBack, right.EyesForwardVsBack)
                && FloatComparison.AreEqual(left.Unknown, right.Unknown);
}

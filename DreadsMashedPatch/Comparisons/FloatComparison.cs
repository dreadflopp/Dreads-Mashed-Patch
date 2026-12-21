namespace DreadsMashedPatch.Comparisons;

/// <summary>Processed keys for 32-bit SSEEdit 4.1.5f. Keys are never written.</summary>
internal static class FloatComparison
{
    private enum Field { Ordinary, ResetHours, Color, BoundingSize, PrimitiveBound, LightPeriod, Rotation, AngularSpeed }
    private const float Resolution = 5e-7f;

    public static bool AreEqual(float left, float right) =>
        left.Equals(right) || GetKey(left).Equals(GetKey(right));

    public static bool AreEqual(float? left, float? right) =>
        left.HasValue == right.HasValue && (!left.HasValue || AreEqual(left.Value, right.GetValueOrDefault()));

    internal static double RotationKey(float radians) => Key(radians, Field.Rotation);

    // StoryManagerQuest getters divide RNAM by 24. Reconstruct the writer's
    // raw single before the zero check and xEdit's 1/24 display scale.
    public static bool ResetHoursEqual(float? left, float? right) =>
        left.HasValue == right.HasValue && (!left.HasValue ||
            ResetHoursKey(left.Value).Equals(ResetHoursKey(right.GetValueOrDefault())));

    internal static double ResetHoursKey(float hours) => Key(hours * 24f, Field.ResetHours);

    public static bool ColorChannelsEqual(float? left, float? right) =>
        left.HasValue == right.HasValue && (!left.HasValue ||
            Key(left.Value, Field.Color).Equals(Key(right.GetValueOrDefault(), Field.Color)));

    public static bool BoundingSizesEqual(float left, float right) =>
        Key(left, Field.BoundingSize).Equals(Key(right, Field.BoundingSize));

    // PlacedPrimitive exposes full sizes. Its writer stores half the value.
    public static bool PrimitiveBoundsEqual(float left, float right) =>
        Key(left / 2f, Field.PrimitiveBound).Equals(Key(right / 2f, Field.PrimitiveBound));

    public static bool LightPeriodsEqual(float left, float right) =>
        Key(left, Field.LightPeriod).Equals(Key(right, Field.LightPeriod));

    // MOVT SPED getters multiply radians by 57.2958f. Undo exactly the Mutagen writer's transform.
    public static bool MovementRotationsEqual(float left, float right) =>
        RotationKey(left / 57.2958f).Equals(RotationKey(right / 57.2958f));

    public static bool AngularSpeedsEqual(float left, float right) =>
        Key(left, Field.AngularSpeed).Equals(Key(right, Field.AngularSpeed));

    // Mirror FloatBinaryTranslation.ApplyTransformationsToUInt32 before its checked cast.
    public static Func<float, float, bool> StoredInteger(double multiplier, double divisor = 1) =>
        (left, right) => StoredCode(left, multiplier, divisor).Equals(StoredCode(right, multiplier, divisor));

    private static double StoredCode(float value, double multiplier, double divisor) =>
        Math.Round(value * multiplier / divisor, MidpointRounding.ToEven);

    public static bool SoundVolumesEqual(float? left, float? right) =>
        StoredIntegersEqual(left, right, ushort.MaxValue);

    public static bool StoredIntegersEqual(float? left, float? right, double multiplier) =>
        left.HasValue == right.HasValue && (!left.HasValue ||
            StoredCode(left.Value, multiplier, 1).Equals(StoredCode(right.GetValueOrDefault(), multiplier, 1)));

    internal static string DescribeOrdinary(float value) =>
        FormattableString.Invariant($"{value:R} (0x{BitConverter.SingleToUInt32Bits(value):X8}, key={GetKey(value):R})");

    internal static double GetKey(float value) => Key(value, Field.Ordinary);

    private static double Key(float value, Field field)
    {
        if (MathF.Abs(value) <= Resolution) return 0;
        if (!float.IsFinite(value) || MathF.Abs(value) == float.MaxValue) return value;

        double scaled = field switch
        {
            Field.ResetHours => value * 1_000_000d / 24d,
            Field.Color => value * 255d,
            Field.BoundingSize => value * 2_000_000d,
            Field.PrimitiveBound => value * 20_000d,
            Field.LightPeriod => value * 10_000d, // scale 0.01, six decimals
            Field.Rotation => NormalizeRadians(value) * (180d / Math.PI) * 10_000d,
            Field.AngularSpeed => value * (180d / Math.PI) * 1_000_000d,
            _ => value * 1_000_000d
        };
        // Delphi Round returns Int64. ToValue maps overflow to NaN.
        if (Math.Abs(scaled) >= (double)(1UL << 63)) return double.NaN;

        // The integer products above fit in binary64 for binary32 inputs.
        // On ties, reproduce the binary80 quotient. See docs/FLOAT_COMPARISONS.md.
        double magnitude = Math.Abs(scaled);
        double whole = Math.Truncate(magnitude);
        if (magnitude - whole == 0.5d)
        {
            // Exact RNAM ties have raw magnitude 3 * odd / 16. Reject spurious
            // binary64 halves from dividing large non-integral quotients by 24.
            if (field == Field.ResetHours && magnitude * 2 % 15_625 == 0)
                return Math.CopySign(RoundScaledMidpoint(magnitude, field), value);
            if (field == Field.LightPeriod)
                return Math.CopySign(RoundScaledMidpoint(magnitude, field), value);

            // The binary80 representation of 10^-6 is slightly larger than the exact
            // factor. A shift above half an extended ULP moves the quotient below the tie.
            const double midpointLimit = (1 << 19) / 350_592d;
            if (field is (Field.Ordinary or Field.BoundingSize) && Math.ScaleB(magnitude, -Math.ILogB(magnitude)) > midpointLimit)
                return Math.CopySign(whole, value);
        }
        return Math.Round(scaled, MidpointRounding.ToEven);
    }

    private static double NormalizeRadians(float radians)
    {
        // wbNormalizeRadians snaps near both endpoints after wrapping. Keep the
        // raw zero check before the wrap and the single-precision comparison near tau.
        // wbInterface.pas:5274,23767 builds TwoPi from a Single. Degree scaling uses Pi.
        const double turn = MathF.Tau;
        double angle = radians;
        double turns = Math.Abs(angle / turn);
        if (turns > 100)
        {
            if (turns >= (double)(1UL << 63)) return double.NaN;
            angle -= Math.CopySign(turn * Math.Truncate(turns - 100), angle);
            if (Math.Abs(angle / turn) > 101) return double.NaN;
        }
        angle %= turn;
        if (angle < 0) angle += turn;
        float single = (float)angle;
        if (single <= Resolution || MathF.Abs(single - MathF.Tau) <= MathF.Min(single, MathF.Tau) * Resolution)
            return 0;
        return angle;
    }

    private static double RoundScaledMidpoint(double magnitude, Field field)
    {
        // Multiply the exact tie input by the binary80 scale, then round
        // the product to 64 significant bits before division by binary80 1e-6.
        const ulong divisor = 9_671_406_556_917_033_398;
        ulong twice = (ulong)(2 * magnitude);
        bool timer = field == Field.ResetHours;
        // RNAM: (3 * odd / 16) * (factor / 2^68). LIGH: (odd / 32) * (factor / 2^70).
        UInt128 product = timer
            ? (UInt128)(twice / 15_625 * 3) * 12_297_829_382_473_034_411UL
            : (UInt128)(twice / 625) * 11_805_916_207_174_113_034UL;
        int shift = 64 - (int)UInt128.LeadingZeroCount(product);
        if (shift > 0)
        {
            UInt128 half = UInt128.One << (shift - 1);
            product = ((product + half - 1 + ((product >> shift) & 1)) >> shift) << shift;
        }

        // Twice the quotient shifts the product by 83 - (72 or 75) + 1.
        // Compare its displacement from the tie with one binary80 ULP.
        Int128 delta = (Int128)(product << (timer ? 12 : 9)) - (Int128)twice * divisor;
        int fractionBits = 63 - Math.ILogB(magnitude);
        if ((Int128.Abs(delta) << fractionBits) > divisor)
            return delta < 0 ? Math.Floor(magnitude) : Math.Ceiling(magnitude);
        return Math.Round(magnitude, MidpointRounding.ToEven);
    }
}

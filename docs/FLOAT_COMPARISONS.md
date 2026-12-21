# Floating-point comparisons and forwarding

The initial audit used DMP 7076492 on 2026-12-20. The implementation covers CELL lighting, LGTM, reviewed scalars, geometry, atomic groups and collections. It targets 32-bit SSEEdit 4.1.5f. Keep comparisons separate from copying, authorization, property ownership and serialization.

## Finding the next comparisons

Run [audit-floats.py](../scripts/audit-floats.py) once after source changes. It uses Python 3, Git, the local XEditSource f commit and .NET 10. It rebuilds handler coverage, walks Mutagen getters, resolves scalar constructor arguments with Roslyn (including target-typed new), and writes a local queue at `artifacts/float-audit/queue.tsv` outside version control. It does not modify production or tracked reports. Use cached queries for the rest of the session.

```bash
python3 scripts/audit-floats.py
python3 scripts/audit-floats.py --cached --group partial --limit 10
python3 scripts/audit-floats.py --cached --record WEAP
python3 scripts/audit-floats.py --cached --group site --limit 0
```

- Check `candidate` for reflection scalars with one ordinary wbFloat label match. T numbers are f TES5 source lines. `verify` lacks a unique match or flags drift from the reviewed bindings, `integer` and `special` need storage or transform policies. A matching name alone cannot establish compatible storage. Check the indicated definition and Mutagen reader before editing.
- Inspect `aggregate`, `geometry` and `collection` by owner. Resolve `alias` through the actual owner. Leave `excluded`, `raw` and `dormant` alone unless scope changes. A root can retain nested paths after direct registrations have been split off. Check the field inventory for all paths.
- Query `shared` and `site` separately. These source-level rows use record * and overlap field rows. They capture shared bindings, specialized comparisons and indirect callers that a record-only filter misses. `context` includes setters and diagnostics. Inspect any `unmapped` rows for coverage drift.
- `bound` checks reflection bindings against the [reviewed scalar policies](float-scalars.tsv) by getter and full path. Add rows only after verifying the storage and definition. It also recognizes selected handler registrations and source patterns for lighting, geometry, MOVT, aggregates and collections. Collection checks use owner names, path counts and selected source markers. They cannot establish runtime dispatch or verify every nested leaf. The partial QUST Aliases row tracks the deliberate inventory exception below. Custom scalar delegates appear under `custom`. The lighting checks use source patterns. Other specialized comparers remain review items even after edits. Counts are work leads, never proof of coverage or a count of edits. Refresh before comparing results and run the relevant regressions.

## Pre-migration findings in priority order

1. **Confirmed output loss, CELL.** An exact XCLL comparison promotes residual data to a new lighting owner. Two installed patch records have the zeroed vanilla block instead of True Light's block. A third has the same hazard but retains True Light.
2. **High, scalar suppression.** A common 0.0001 absolute threshold hides distinct keys. A measured SNCT example loses one serialized volume step. Most scalar registrations also have a misleading optional argument. Other thresholds reach 0.001. Owner changes and authorized reversions can be missed.
3. **High, spatial decisions.** Comparison in degrees using a circular tolerance disagrees both ways with normalization followed by rounding. The sample contains 46 whole placement disagreements. Parent-cell and placement decisions amplify this risk.
4. **High potential impact, aggregates and lists.** Exact equality, generated 1e-9 comparisons and different list matching costs can replace entire blocks, change duplicate matching or reset coordinated ownership. No load-order-wide output count established.
5. **Diagnostic risk.** Equal printed text can conceal a different decision. Formatting can also suggest a difference where processed keys match.

## Reference provenance and comparison path

The installed Applications/SSEEdit/SSEEdit.exe is PE32 i386. SSEEdit_log.txt starts a 4.1.5f (094C4648) session on the audit date. PE version strings alone report 4.1.5.0. The optional 64-bit executable is a distinct target. The shallow XEditSource checkout reports 4.1.5r in Core/wbInterface.pas:61 at 93cc0bc5a1251936c3c7859eee3150eda12a62d7. The local r tag resolves to **another commit**, 3ccc9e7d. References below use **xedit-4.1.5f** (f5c00f3fa3ee39511185515802647246c807f759), unless marked r. The log establishes the version. Binary reproducibility from the tag was not tested.

Source shorthand for line references below uses I for Core/wbInterface.pas, T for Core/wbDefinitionsTES5.pas, C for Core/wbDefinitionsCommon.pas, M for Core/wbImplementation.pas and X for xEdit/xeMainForm.pas.

- **Conflict.** X:2340–2614 accounts for priority, missing members and ignored elements. It collects extended DisplaySortKey[True] values and compares strings against earlier elements and the first nonignored value. M:18446 chooses raw bytes as text in wbCompareRawData mode, otherwise cached SortKey (M:18781). M:23360 delegates to the value definition unless dcfDontCompare. The r frontend uses the same extended keys at X:2620–2693.
- **Composites.** M:7090 concatenates child keys with separators. I:14419–14493 uses explicit struct key members plus extended members when requested, falling back to all members when no applicable key exists. X:7072–7180 uses short keys for sorted duplicates and alignment. Expanded child conflicts, container sort order and list identity can differ. COED T:4104–4111 even specifies item condition [2] as its short key and [0,1] as extras. This does not make condition the identity of the enclosing inventory row.
- **ITM.** X:2490–2614 assigns conflict states including identical-to-master. X:11526–11630 consumes record conflict states with additional eligibility checks during cleaning. Neither a whole-record byte check nor a universally applicable float predicate describes ITM. DMP should borrow the relevant value equality only.
- **Defaults.** I:71, 328–329, 3619–3627, 8376–8484, 16324–16334. Negative digits select defaults, half 3, single 6, double 12 decimal places. Explicit zero means integer precision. Low(Integer) alone bypasses decimal rounding. No such override or direct half/double definition found in the reviewed TES5/common fields. Terminated definitions also budget a terminator. Do not infer this policy for unknown byte arrays.

### Scalar processing in order

1. I:16571–16679 ToValue checks length, masks arithmetic exceptions and loads the stored representation into Extended. Short input, trapped errors and flagged arithmetic failures can yield NaN. For single, 7F7FFFFF and FF7FFFFF exit with signed extrema. FF7F7FFF aliases positive maximum only with dfFloatSometimesBroken, absent in the reviewed TES5 definitions. Infinity and NaN bypass normal scaling. Both double extrema appear to exit as positive maximum. The later maximum-double predicates test fkHalf. The f half extrema branches assign Result without exiting before Value is used, whereas r I:16340ff exits using HalfMaxValue/HalfMinValue. Treat these as source anomalies requiring executable fixtures if those formats ever enter scope.
2. I:5285–5299 narrows both operands to single. With r₀ equal to the single representation of 0.000000499999999999999999999, SameValue here means `abs(a-b) <= max(min(abs(a),abs(b))*r₀,r₀)`. In ToValue it compares half/single against **zero**. Thus magnitude up to and including 5e-7f collapses before transforms, including every single subnormal. This is not a relative tolerance between plugins. Double uses the Delphi RTL SameValue overload on Extended, whose exact platform resolution is outside the checkout.
3. Apply the optional normalizer, multiply by fdScale, then if enabled use I:5277 RoundToEx. Factor is IntPower(10, -digits) in Extended. Divide by factor, Round to integral, multiply back. The expected Delphi nearest mode uses ties to even **on that quotient**. f xeInit.pas:305–312 saves/restores the FPU control word. No guarantee about every runtime mode or intermediate precision follows from that code.
4. I:16706–16761 ToSortKey folds signed zero and remaining denormals, emits 40 spaces for NaN, 40 plus/minus signs for signed infinities and sign plus 39 nines for recognized extrema. Other values receive a kind-specific IsZero check (HalfEpsilon, Single.Epsilon or Double.Epsilon), absolute ffFixed formatting with precision argument 40 and fdDigits (19 when disabled), left padding to at least 39 characters and a sign. A ctToSortKey callback may modify the result. Thus even disabled rounding has a formatted key. RTL formatting limits, huge quotients and exceptional inputs warrant probes.
5. I:16681–16705,16770ff. Display and edit use ToStringInternal, differing in warnings and callbacks. Special text includes Default, Min, NaN and signed infinity. Native returns processed numeric data or a cleared Variant for NaN. I:16338–16495 parses special edit tokens, blanks and ignored edits separately. FromValue handles zeros, denormals, specials and extremum saturation, then rounds in edit units, divides by scale, normalizes and stores. Same-definition Assign can directly copy matching bytes (I:16264). DMP should keep its existing copy/write path.

### Definition exceptions that change the answer

| Family | 4.1.5f behavior and sources | Implication |
|---|---|---|
| ACHR/REFR DATA, placed variants, XTEL, BPTD gore | C:539–540,579–580,2937–3011, T:5322,6386,8628,12347,12481. Positions ordinary. wbFloatAngle I:8388,8442 uses wbNormalizeRadians I:5301, 180/π, four decimals | Reduce excessive turns using the source's >100-turn truncation and >101 guard, wrap into [0,2π], snap near both endpoints with SingleSameValue, then scale and round. Near 2π the threshold is about 3.14e-6 radians. Do not apply a second circular tolerance or automatically wrap rounded 360. Use bounded handling for huge inputs. |
| MOVT SPED and INAM | T:10025–10043. Walking/running ordinary, three SPED rotations use wbFloatAngle. INAM Directional and Rotation Speed multiply by 180/π without wrapping at six places, Movement Speed ordinary | r T:7484–7499 instead uses two places for SPED including scaled rotations without the angle helper, four for INAM. |
| LIGH and placed XSCL | T:10476–10491 Period ×0.01, other listed floats ordinary. T:3644–3668 after-load can supply missing FNAM=1, zero falloff=1 and zero FOV=90. T:4661 ordinary scale | r T:7952–7969 uses four digits for listed light fields, including period after scaling, clamps FOV to [0.001,160] and fade to [0,10]. r T:2637 clamps XSCL to [0,10]. Keep after-load repairs separate from arithmetic. Verify which ran before adopting effective defaults. |
| Primitive and geometry | T:12252–12265 XPRM bounds ×2 at four places. T:12279,12285 and C:1455–1477 XOCP/XPTL width and height ×2 at six places, ordinary position and quaternion components. XPTL ignored | REFR bound half extents are a separate field. XWCU angular velocity T:12359 is ordinary. CELL T:6496 presents repeated vector/unknown blocks. Preserve unknown bytes. |
| Float colors | T:8772–74 MATT, 11037–39 NPC_, 12259–61 XPRM, helpers C:1308–11,2881–2913 and T:8315,9998,10017,13409 | ×255, zero decimals for those channels. Mutagen may already expose a Color. Check quantization and alpha representation before adding any transform. |
| Other units | SMQN RNAM T:9615 ×1/24. WRLD bounds C:744–760 ×1/wbCellSizeFactor (I:259 defaults 4096) | No new routes. WRLD bounds excluded. Do not apply SMQN scaling to INFO. |
| Mode-dependent data | I:131 defaults wbSimpleRecords true, configurable in xeInit:174. T:5189–5202 CELL MHDT bytes or structured offset plus map. T:7976–99,8153–58,10389–10437 NAVM/NAVI/LAND have byte-oriented branches | Preserve intentional raw comparisons in simple mode. CELL MaxHeightDataHandler:53 distinguishes even signed zero. A structured view would differ. |
| Integer-backed getters | I:13241,18948 wbDiv keys retain integer sign and magnitude. T:6256 ARMO rating, 9556 MUSC ducking, 10073 SNDR attenuation, 10102–03 SNCT volumes, 10114 SOPM, 10190 REVB, 10282 INFO reset, 11077 NPC_ tint interpolation, 13330–54 WTHR bytes | Compare discrete stored codes where recoverable. INFO uses wbDiv(2730) while Mutagen exposes U16 ×24/65535. Percent wrappers including leveled chance are separate. Float getters can lose information for wide integers. |

### Ordinary single keys and executable reference

[FloatComparison](../DreadsMashedPatch/FloatComparison.cs) handles unscaled six-place singles. The installed PE32 binary (SHA-256 ccb7ca9e6d826868b186b0b9a0fc012affb3fdc9688250583353e6d84e6a2545) ran in script mode under Proton Hotfix in a disposable prefix and virtual display. [probe.py](../tools/FloatAudit/probe.py) generates FloatProbe.esm in a scratch directory with 1,065 GLOB records (1,062 distinct inputs). To reproduce, put its bytes under the name Skyrim.esm in an **empty temporary** Data directory, use a copy of SSEEdit.exe with isolated -D, -I and -P paths and -script pointing at [probe.pas](../tools/FloatAudit/probe.pas). Select only the synthetic master, then close after processing to flush SSEScript_log.txt. Never replace a game master. T:7500 FLTV uses the same ordinary wbFloat definition as XCLL. The script reads SortKey(element, True) directly. These probes establish scalar key behavior, without exercising conflict priorities, UI alignment, ITM, x64, r, or other scales and precisions.

- The three CELL patterns, positive minimum subnormal, negative zero and 350637BD all gave the zero key. 350637BE gave +0.000001. NaN produced spaces, infinities signed repeats and extrema signed nines. 1e12f remained finite while 1e13f and ±1e20f produced NaN. Preserve the special extrema first. Other overflowing scaled quotients map to the common NaN key. This behavior can collapse distinct malformed values.
- 3D600000 (0.0546875) produced +0.054687, whereas .NET 10 Math.Round at six places gives 0.054688. Of the 1,024 positive midpoints below 16, 247 differ from rounding the exact decimal quotient to even. [FloatComparisonTests](../DreadsMashedPatch.Tests/FloatComparisonTests.cs) stores every measured midpoint result in 128 bytes and also tests negatives and neighbors. To regenerate, for i from 0 to 1023 find the TestXXXXXXXX entry whose hex bits represent (2i+1)/128. Set bit i if the key in millionths exceeds the floor of that input times one million.
- For a stored binary32 input x, q = abs(x) × 10⁶ fits exactly in binary64 (24 significand bits plus the odd factor 15625). A nonmidpoint cannot cross a half-integer from binary80 rounding at this precision. At magnitude 16 and above distinct singles already differ by more than one millionth. Only exact half-integers need a correction.
- Binary80 stores 10⁻⁶ as 9671406556917033398 / 2⁸³. Multiplying its numerator by 10⁶ gives 2⁸³ + 350592. Thus division moves q down by q × 350592 / (2⁸³ + 350592). Compare that shift with half a binary80 ULP, 2^(floor(log₂ q) − 64). For the normalized significand of q the threshold is (2⁸³ + 350592) / (350592 × 2⁶⁴), which rounds to 2¹⁹ / 350592 in binary64. Above it the result falls below the tie. Otherwise use ties-to-even. Restore the sign afterwards. Never reuse this constant for other digits or scaled inputs.

For future policies capture their own short and extended keys, compare conflict states in synthetic overrides, test missing fields, simple/raw mode, masks and ITM, and record executable version and architecture. Never infer numeric parity from edit text alone.

## DMP inventory and decision map

[Field inventory](float-fields.tsv) joins 131 handler reports to Mutagen.Bethesda.Skyrim 0.54.4 getter graphs. At this revision 568 root-property rows span 93 signatures, including 39 aliases and 25 intentional exclusions. No Half or Double leaf surfaced. Each row gives the T record entry, property, registration class and **record handler** line(s), leaf paths and possible T definition lines. Find the handler filename by getter in [coverage](record-handler-coverage.json). For grouped roots several registrations can appear, including siblings that never compare the float. `[]` denotes a generic argument or array, `?` nullable value type and angle brackets a subtype. A zero in the last column means no local normalized label hit. The 190 rows with hits are navigation leads only. Shared definitions, repeated labels and unions need manual resolution. Use the exceptions above and group map below before treating a field as ordinary.

[Typed sites](float-sites.tsv) uses Roslyn operand types over 421 core files, grouped into 100 file/method rows. It includes inferred operands, comparisons, selected equality, bit conversion, math and collection calls. It includes false positives such as presence checks, formatting and setters. Generic T, delegates, record-synthesized equality, boxed object comparisons and implicit interface dispatch need the registration and call-chain review below. Reflection stops at links, major records, cycles and depth 10, expands selected condition, script, package, scene and perk interfaces, and cannot discover arbitrary object payloads, custom conversions or floats encoded in blobs. Coverage includes dormant handlers. Check [dispatch](record-code-interface-mapping.md) and settings before counting active exposure. No separate forwarding comparison found in the desktop app. These are source inventories, not a fully validated schema translation.

### Scalar decisions

[Reviewed reflection policies](float-scalars.tsv) records the decision per signature, getter variant and full path. The 220 record registrations plus shared Transform scale use 210 ordinary keys and 11 explicit exceptions. The default rows are unscaled singles in the Mutagen overlays and f definitions. This includes nested WEAP data, separate GLOB float and unknown variants, GMST float data, LGTM, NPC_ height and placed scale. Preserve variant dispatch, missing parents, null versus zero and existing ownership. Shared scale remains inside Transform where applicable. No flags or copy paths changed.

| Records | Decision and reason |
|---|---|
| ALCH AMMO APPA ARMO BOOK INGR KEYM LIGH MISC SLGM WEAP | WeightHandler inherits ordinary equality. Keep aspect access and WEAP BasicStats routing. CONT uses its existing direct registration. |
| NPC_ ENCH WRLD | FarAwayModelDistance, ChargeTime and DistantLodMultiplier inherit ordinary equality. Keep nested initialization, nullable charge and missing multiplier default 1. WRLD LOD water height and map scale use the same key inside their owners. Keep link checks and the offset vector grouped with map scale. |
| ARMO INFO SNCT WTHR | Compare recoverable integer codes using each BinaryWriteTranslation and FloatBinaryTranslation.ApplyTransformationsToUInt32 arithmetic before the checked cast. Rating ×100, Flags.ResetHours ×65535/24, both nullable volumes ×65535, TransDelta ÷4, WindDirection ×360 and WindDirectionRange ×180. Preserve nullable presence. Comparison does not validate writable ranges or recover lost wide integer bits. |
| MUSC REVB SNDR | T:9556,10190,10073. Compare DuckingDecibel and StaticAttenuation as U16 hundredths, DecayHfRatio as U8 hundredths. The respective MusicTypeData, ReverbParameters and SoundDescriptor BinaryWriteTranslation classes use multiplier 100. Keep music priority, the complete reverb preset including unknown data and volume variance. Pitch stays independent. See AggregateFloatTests.AudioHundredthsCompareStoredCodesAndKeepCoupledMembers. |
| LVLI LVLN LVSP REVB SOPM WTHR | Audit group `percent` covers Noggog Percent. Leveled ChanceNone uses ByteHundred. Reverb density/diffusion, SoundOutputData reverb send and the ten weather percentages use Byte in PercentBinaryTranslation.Write. Retain typed equality for these decoded discrete values. Cloud layer speed has its own conversion. |
| LIGH | Compare FlickerPeriod after ×0.01. FOV, FalloffExponent and FadeValue use ordinary arithmetic. T:3644–3668 actively edits the loaded record. Preserve DMP presence and explicit zeros because applying repairs only in equality could hide a write or change reversion ownership. |
| MOVT | SPED rotations divide by 57.2958f as in MovementTypeBinaryWriteTranslation:33–44 to undo MovementTypeBinaryOverlay:287,313,349. Wrap and compare degrees at four places. INAM stays one generated copy with explicit equality for all three fields. Directional and RotationSpeed use raw radians converted to degrees at six places without wrapping. MovementSpeed is ordinary. |

Removed four redundant overrides, the nullable LOD helper, duplicated reflection comparisons, eight LGTM delegate arguments and 34 ineffective scalar arguments to the old vector option. Vector registrations used the existing default. [ScalarFloatMigrationTests](../DreadsMashedPatch.Tests/ScalarFloatMigrationTests.cs) covers storage, scaled keys and SNCT authorized and unauthorized histories including reopened output. [NPC ownership tests](../DreadsMashedPatch.Tests/AppearanceAndTreeForwardingTests.cs) distinguish same-key heights from 0.9 → 0.90005.

Run the executable probe above with `probe.py --scaled` in a fresh directory for LIGH and MOVT. For 512 positive period ties (2i+1)/32, 192 keys differed from ordinary ties-to-even on the exact scaled quotient. The regression mask sets bit i for rounding up. At these ties, multiply the odd numerator by the binary80 0.01 significand 11805916207174113034, round to 64 significant bits and account for the 2⁻⁷⁵ factor. Divide by the binary80 millionth above. RoundScaledMidpoint compares twice the displacement from the tie with one extended ULP using integers.

MOVT samples include −π/2 mapping to 270 in SPED and −90.000003 in INAM, and 2π−2.2e−6 snapping to zero in SPED. Mutagen’s single-precision degree conversion can lose a bit before DMP sees it. Double angle reduction and conversion can differ from extended precision near boundaries or at very large magnitudes. These samples do not certify every possible angle.

### Geometry decisions

[GeometryFloatTests](../DreadsMashedPatch.Tests/GeometryFloatTests.cs) exercises the registered owners. [InteriorReferencePlacementTests](../DreadsMashedPatch.Tests/InteriorReferencePlacementTests.cs) replays exact and snapped copies through serialized plugin histories. The geometry audit checks known handler registrations and explicit delegates. It cannot prove the numeric behavior of their implementations.

For wbFloatAngle, wrap radians using twice **single** π (I:5274,23767), then convert to degrees with 180/π using the higher precision constant (I:328). The two constants differ. The x86 probe with `--scaled` returned 306.5771° for both BF6EB230 and 40AB3996. Using double π for the turn incorrectly gives 306.5770° for the negative input. All 539 sampled SPED angle keys agreed with RotationKey, including 650 and 1e8 radians. This checks raw radians before MOVT’s getter conversion. The same normalizer is used by DATA, XTEL and BPTD. Extreme reductions can lose precision.

| Records | Decision and reason |
|---|---|
| ACHR REFR | Placement uses ordinary position and normalized rotation per axis, including formatting. Keep separate scale, cell identity and spatial dependency guards. XTEL uses the same keys with door and flags. |
| PARW PBAR PBEA PCON PFLA PGRE PHZD PMIS | Reuse Placement and nullable scale through Transform. Preserve one selection and reversion decision. |
| REFR | XMBO uses ordinary components. PlacedPrimitiveBinaryOverlay.GetBoundsCustom already doubles XPRM extents. Undo that in the key before applying the raw zero rule and ×2 at four places. Compare serialized RGB bytes, type and ordinary unknown. NoAlphaFloat loses the original channel floats. XOCP and XPTL use raw BoundingBinaryOverlay sizes ×2 at six places and ordinary position and quaternion components. Keep XPTL participating despite cpIgnore. XLIG uses four ordinary keys plus the unknown field. |
| CELL REFR WATR | XWCU exposed offsets and angles and WATR NAM0/NAM1 velocities are ordinary vectors, including angular velocity. Preserve unknown bytes exactly even where xEdit shows additional vectors. CELL MHDT stays byte-oriented. |
| LSCR MATO RACE REGN WRLD | Ordinary XNAM translation, projection vector, mount offsets, polygon points and map offset. Keep nullable presence, polygon ordering and existing direction test, grouped map scale and excluded world bounds. |
| BPTD | Raw gore radians in BodyPartBinaryOverlay use the angle key. Gore positioning, tracking max angle and remaining singles are ordinary (T:8613–8634). Mask only these leaves in generated equality for both projections. Keep PartNode matching, duplicate occurrences and separate limb resources. An otherwise empty trailing mesh row with zero-key scale is absent. |
| NAVM | Simple-mode NVNM (T:7976–8013) stores vertices and grid tail as bytes. Compare exposed vertex and grid floats by bits, including signed zeros. Mask them out of generated equality and leave all other data and topology there. This cannot recover bits already lost by decoding. |

Removed the former vector epsilons, circular distance, separate decimal helpers and redundant placement override. Use the shared generated-copy equality delegate for placement and nested geometry. Existing serializers and flag handlers remain in place.

### Atomic and generated groups

[AggregateComparison](../DreadsMashedPatch/PropertyHandlers/General/AggregateComparison.cs) supplies typed delegates for generated-copy registrations. Mixed groups mask out the replaced floats or enumerate all fields explicitly. Keep copy masks independent. [AggregateFloatTests](../DreadsMashedPatch.Tests/AggregateFloatTests.cs) varies individual leaves on both sides of the zero cutoff, including every EFSH float. The audit checks delegate wiring, selected source patterns and registered handler names. It cannot certify arbitrary masks or getter behavior. Recheck the interfaces and BinaryOverlay/BinaryWriteTranslation pairs on Mutagen upgrades.

| Records | Decision and reason |
|---|---|
| ACHR REFR PACK | Patrol idle time (T:5246,12448) and package timer (T:11247) use ordinary keys. PackageIdlesBinaryOverlay:143 reads IDLT as a single. Retain generated comparisons for links, animations, topics and byte fields. |
| AVIF CSTY FACT | Compare skill multipliers and offsets, melee, close range, flight and crime steal multiplier as ordinary singles (T:8674,6750ff,7378). Retain combat layout versioning and the rest of the crime block. |
| EFSH | T:7131ff. All 70 singles are ordinary, including degree and rotation speed fields. Mask them out of generated DATA equality. Compare the projected values once, so FillTextureScaleU/V remain with fill coordinates, atlas indices with particles and tuning with DATA. Keep flags and the existing layout exclusions. |
| IMGS IMAD | T:8279–8431 and C:427–437. HDR, cinematic, tint amount and depth of field are ordinary. Keep color and versioning behavior. IMAD duration, center axes, times and key values share those keys. Keep RGB participation, curve order, pairs, flags and optional data. IMAD remains dormant. |
| IPCT TXST | T:4280–4297. Ordinary dimensions and parallax scale. Keep IPCT presence gating, separate depth and shininess, coupled passes and approved flag handler. TXST retains one decal owner and generated equality for nonfloat data. |
| LENS VOLI | T:13385–13422, C:2897–2905. Sprite dimensions, position, angular fade and opacity are ordinary. Keep RGB, flags, paths, IDs and ordered duplicates. Independent flare globals remain separate. Only VOLI ColorR/G/B scale by 255 and round to zero places. Other parameters, including contribution, are ordinary. Preserve presence and one preset. [Binary preset tests](../DreadsMashedPatch.Tests/AdditionalRecordSupportTests.cs) verify that same-key color changes alone produce no patch and selected sibling floats round-trip unchanged. |
| MUST SHOU SOPM | T:9661,9709,10141. Ordinary loop endpoints, word recovery time and attenuation distances. Keep counts, word and spell links, order and attenuation curve bytes. See collection decisions for cue points. |
| NPC_ | T:11025–11077. Weight and 19 NAM9 values use ordinary keys. TINV compares nullable unsigned codes via ×100 (TintLayerBinaryWriteTranslation:19). Preserve missing morphs, tint multiplicity, head parts, Female flag and raw copy mask. Decoded floats cannot recover every original large UInt32. |
| PROJ | T:7647–7699. Replace synthesized equality for trajectory, explosion and collision and exact muzzle duration. Cone spread is ordinary. Retain grouped links, masked flags, paths and hashes. |
| RACE | T:11823ff,11977ff. Gendered height and weight, starting and regeneration values and PHWT weights are ordinary. Retain male/female sides, BasicStat keys, phoneme presence, names and ForceNames. See collection decisions for attacks, tint presets and movement. |
| TREE | T:12821–12832. Compare the four exposed CNAM floats with ordinary keys. Mutagen exposes the other eight as a single 32-byte Unknown block. Preserve exact bytes and one animation owner. VMAD uses the shared script comparison. |
| WRLD WTHR | T:13190–13213,13372–13376. Ordinary land defaults, camera fields including pitch, and four ambient scales. Keep map coordinates, versioning, time slots and masked ambient colors. WATR had no further aggregate after the scalar and geometry work. |

Removed the redundant LENS data mask, exact numeric comparisons and unmasked generated comparison delegates for these groups. No record handlers or registration routes were removed.

### Collection decisions

Use ordinary keys unless specified below. Preserve existing identity, duplicate handling, ownership and raw copies. The shared ordered comparison in CollectionComparisonHelper replaces the scene-only helper. Typed masks exclude only the leaves compared separately and existing ignored fields. See [collection tests](../DreadsMashedPatch.Tests/CollectionFloatTests.cs), [alignment tests](../DreadsMashedPatch.Tests/ConditionHandlerTests.cs) and [inventory tests](../DreadsMashedPatch.Tests/NpcItemExtraDataTests.cs).

| Records | Compared leaves and preserved rules |
|---|---|
| CONT NPC_ COBJ LVLI LVLN LVSP | T:4104–11. OwnerTargetUtility compares COED condition consistently across contents, duplicate reservation, reconciliation and change cost. Removed local thresholds and three leveled entry comparers. Keep item or leveled keys, count, owner/rank union and write workaround. COBJ compares contents separately from identity. |
| COBJ CPTH FACT IDLE INFO LSCR MGEF MUST PACK PERK QUST SCEN SMBN SMEN SMQN SNDR | T:5919–28. Compare CTDA float values as contents. Use the same key for float parameters including GetWithinDistance in alignment and contents. Keep global links and OR groups. Removed the old float value mask. |
| QUST MESG SCEN | NestedConditionComparison shares typed float and global comparisons for quest alias conditions, stage logs, objective targets and message buttons. Removed duplicate quest loops. QUST alias inventory still matches by item and count alone. Adding COED would change which fields participate. SCEN phase conditions use the shared condition handler. Action timers and loop values use separate comparison masks to preserve copy behavior and ignored padding (T:9874–87). |
| ALCH ENCH INGR SCRL SPEL PERK | Compare EFIT magnitude with the same base effect, area, duration, presence and nested conditions. PERK retains variant-specific generated checks, sort keys, ordered tabs and RunOnTabIndex. Compare EPFD floats in ModifyValue, ModifyValues, AddRangeToValue and ModifyActorValue (T:8549–61). |
| ACHR ACTI APPA ARMO BOOK CONT DOOR EXPL FLOR FURN INFO INGR KEYM LIGH MGEF MISC NPC_ PARW PBAR PBEA PCON PFLA PGRE PHZD PMIS QUST REFR SCEN TACT TREE WEAP | T:4728–33. VMAD shares scalar and ordered float array keys. Keep script names, flags and unordered duplicate property semantics. QUST fragment aliases reuse property comparison except for their target and alias ID list rule. |
| PACK PERK | Whole VMAD adapters retain metadata, ordered scripts and ordered properties. Only float payloads bypass generated equality. |
| ACHR REFR PARW PBAR PBEA PCON PFLA PGRE PHZD PMIS | T:5286,6374,12392. Compare activation delay with the same flags and links. The eight placed projectile and hazard variants compare ordered XLOD singles (C:775). REFR retains opaque bytes. |
| MUST AVIF REGN | MUST preserves cue point order (T:9665). AVIF preserves nullable perk node coordinates and generated siblings (T:8685). REGN compares object density, min/max, sink and variance (T:12549–69) and sound chance (C:692). Keep integer weather chance and separate audio and icon projections. |
| NPC_ RACE | T:4998–5004. Eight attack floats including both angles retain event identity. RACE movement overrides use ordinary keys even for RotateWalk and RotateRun (T:12083–93). Ordered tint presets retain color and index with ordinary DefaultValue (T:11783). MOVT and NPC_ TINV have separate storage rules. |
| WTHR | T:13286–96. Nullable cloud speeds compare recovered bytes using WeatherBinaryWriteTranslation.ConvertFromSpeed rounding of f × 10f × 127f + 127f. JNAM alphas use ordinary keys. Keep enabled and color checks. |
| SMQN | T:9615. RNAM uses a 1/24 scale. Preserve nullable presence, quest links and FNAM. StoryManagerQuestBinaryOverlay divides by 24f. Reconstruct the writable single by multiplying by 24f as in StoryManagerQuestBinaryWriteTranslation and FloatBinaryTranslationExt.cs:26. Original bits lost on read cannot always be recovered. |

Run the executable probe with `probe.py --timers` in a fresh directory. For 512 positive RNAM ties with raw values 3(2i+1)/16 and getter values (2i+1)/128, 124 SSEEdit keys differed from ordinary ties-to-even. RoundScaledMidpoint uses the binary80 scale 12297829382473034411 × 2⁻⁶⁸ and the same extended precision division rule as light periods. CollectionFloatTests checks the measured bit mask and its negative mirror.

### Group map

Source paths below are relative to DreadsMashedPatch, with property handler names under PropertyHandlers. Unless an exception above applies, the target for a verified T/C wbFloat leaf is processed single at six places. Strict means a possible false change, loose means possible suppression. Both refer to equality decisions, independent of author intent.

| Owners and source | Current comparison and risk | Target and constraints |
|---|---|---|
| CELL LightingHandler.FirstDifference, T:6452–6480 | Eight FloatComparison calls and shared masked AmbientColorsComparison replace exact operators and generated scale equality. Versioning, rotations as integers, colors and inheritance are also compared | Keep one lighting decision. Embedded scale T:3924 has cpIgnore, unlike separate DALC T:3908. It still participates to preserve DMP grouping. |
| LGTM LightingTemplateRecordHandler:24–38, T:9518–9540 | Eight independent reflection scalars inherit FloatComparison.AreEqual, both generated ambient blocks use AmbientColorsComparison. Layout state excluded | Same numeric policies as CELL for corresponding members, independent owners. Distinguish embedded scale from DALC. |
| SimpleReflectionPropertyHandler | Shared scalar default after presence and explicit delegate checks | See scalar decisions. Preserve generic IEquatable dispatch for other value types. |
| P3FloatComparison and GeometryComparison | Shared per-axis keys, explicit rotation and raw exceptions | See [geometry decisions](#geometry-decisions). |

### Why changing a single helper is insufficient

- AbstractPropertyHandler uses the ordinary key for scalar floats, normalized strings and object equality otherwise. Its history checks compare incoming vs selected first, then original, remember displaced values and permit baseline returns to unwind only through HasMasterOrVirtualMaster for each owner. Approximate equality is nontransitive. For example 0, 0.000075 and 0.00015 produce two equal adjacent pairs and different endpoints at 0.0001. This changes whose permission is consulted.
- AbstractRecordHandler:220,321–375,421–481,625 uses equality for consecutive atomic resets, chronological context updates, winner suppression, diagnostics, matching contributors and writes. AssetForwardingPolicy:48,131–135 compares structural triggers and member snapshots. InteriorReferencePlacement additionally compares the cell and can force a spatial move. Keep all decisions on the same property policy. The Tamriel persistent CELL hybrid header test (CellRecordHandler:132) uses a separate masked generated equality. Preserve this explicit policy pending separate review. No general post-write whole-record float veto found in RecordOverrideTransaction.
- AbstractListPropertyHandler:43,579–600,667–734,836–855 uses content for changes, identity for matching and duplicate groups, and sort keys for alignment. Both predicates can default to IsItemEqual. Review CollectionComparisonHelper, SimpleReflectionListPropertyHandler and [collection manifest](collection-semantics-manifest.json) together. No explicit float-keyed production dictionary or hash set found. Explicit GetHashCode uses found in condition, inventory and response diagnostics are display fallbacks. Avoid relying on object hashes through generic collections.
- In DecompiledMutagen/Mutagen.Bethesda.Skyrim/Mutagen/Bethesda/Skyrim inspect *Common.Equals*, not just equality masks. AmbientColorsCommon:146, CellLightingCommon, WeaponDataCommon, EffectShaderCommon:720 and ConditionFloatCommon use FloatExt.EqualsWithin(...,1e-9f) for reviewed singles. ConditionFloatCommon hashes the original ComparisonValue. PlacementCommon:98,106 delegates P3Float.Equals. Noggog 4.3.0 probes found equality at 0 vs 1e-10 for P3, exclusion at the explicit 1e-6 scalar limit and equality for matching NaNs or matching infinities. Never assume a generated hash partitions tolerance classes correctly.
- Check *BinaryOverlay, *BinaryCreateTranslation and *BinaryWriteTranslation. CellLightingBinaryOverlay:77 reads offset 80 directly. CellLightingBinaryWriteTranslation:32 uses Core/Mutagen/Bethesda/Translations/Binary/FloatBinaryTranslation, whose Parse and Write special-case positive float.Epsilon (bits 1) to zero. This differs from full subnormal normalization. Integer transforms at lines 141–185 also affect fidelity. SoundCategoryBinaryOverlay uses UShort /65535. LightBinaryOverlay:324 returns raw period. Avoid additional DMP rounding. Mutagen conversions can still change bytes.
- For a selected deep-dive FormKey, LightingHandler.FirstDifference reports the first semantic XCLL difference in comparison order. Float differences include the member path, round-trip values, bits and integer keys. Default reflection singles and P3 axes also expose raw values and ordinary keys in this mode. Boxed nullable vectors use the same formatter. Custom transforms and nested collections still need their own formatters. Read the chronological addition and reversion log for ownership. A context matching the computed value can be one of several equivalent sources.

## Installed data evidence

Read-only sample on the audit date. [scan.py](../tools/FloatAudit/scan.py) read 995 files (five base masters plus starred profile entries, deduplicated). It walks SSE headers and nested groups, decompresses records, handles XXXX, resolves the high FormID byte through each file's MAST table and compares specified subrecords. MashedPatch.esp is excluded from counts and retained for the three output checks. This is profile order, without engine reordering, implicit Creation Club enumeration, DMP filters, deleted-record handling, virtual master configuration or complete replays. Only present payloads participate. Later generated plugins can be present. No claim of complete coverage or player-visible intent.

### XCLL

3,076 present Skyrim-origin override/original pairs, eight direct scalar offsets each where present. Five pairs differed at offset 80 with **every other byte identical**. In each, Skyrim has a positive subnormal and the override has zero. Before migration LightingHandler returned false for all three synthetic pairs while CellLightingMixIn returned true. The updated audit now reports both true for each pair.

| Skyrim FormID and editor ID | Original single bits | Zeroed vanilla block | Installed patch XCLL |
|---|---|---|---|
| 0165AA WhiterunHalloftheDead | 0000000E ≈ 1.961818e-44 | USSEP, AI Overhaul | Matches zeroed block |
| 016DF2 MarkarthUnderStoneKeep | 00000063 ≈ 1.387285e-43 | USSEP, Embers XD | Matches zeroed block |
| 030313 MarkarthWizardsQuarters01 | 00000763 ≈ 2.649855e-42 | Navigator-NavFixes | Matches True Light |

The names are from the report. IDs and block matches were verified from disk. For 0165AA the sequence includes Skyrim → USSEP → True Light → AI Overhaul → Window Shadows Ultimate (original bits). Exact comparison makes AI Overhaul an addition over True Light. For 016DF2 AI Overhaul carries original bits and **Embers XD** supplies the later zero. With processed keys those zeroed blocks equal the baseline, so a change from True Light to them requires authorization. No later sampled carrier declares True Light as a direct master. For 030313 Navigator precedes True Light. The scanner replays AbstractPropertyHandler:110–145 and Contexts/ReversionHistory.cs with Skyrim as baseline, direct masters only and byte equality on these inspected blocks. The exact replay selected AI Overhaul, Embers XD and True Light respectively and matched all three installed XCLL payloads byte for byte. Collapsing only near-zero offset 80 selected True Light in all three. This isolates the decision without reconstructing the historical runtime settings.

### Beyond lighting

For adjacent present subrecords across origins the scanner approximates normal finite keys using the ordinary midpoint correction and the angle model below. The probe is restricted to ordinary magnitudes and rotations within 600 radians. It omits missing comparisons, extreme/error cases and after-load repairs. Counts describe pairs or components. They do not predict how many patch records change.

| Sample | Compared | Disagreement |
|---|---:|---|
| REFR DATA | 82,296 pairs | 237 loose and 12 strict components. Requiring all six components to agree on one side leaves 42 loose and 2 strict placements |
| ACHR DATA | 1,852 pairs | 2 loose components, both loose placements |
| REFR XLIG, REFR XSCL, ACHR XSCL | 5,103 / 31,921 / 6 | None observed |
| SNCT VNAM/UNAM | 49 adjacent field pairs | One loose VNAM, exact integer difference |
| Skyrim-origin CSTY CSGD, NPC_ NAM6, LIGH FNAM, STAT DNAM, DIAL PNAM | 127 / 6,480 / 681 / 900 / 4,630 | None on sampled offsets |
| Skyrim-origin WEAP, ARMO, MISC DATA weight | 596 / 652 / 199 | None observed |
| LGTM DATA | 0 comparable Skyrim-origin overrides | No inference |

- **SNCT 0172A1:Skyrim.esm**, Skyrim → Audio Overhaul Skyrim.esp. U16 58981 → 58982, about 0.00001526 apart after decoding. The original StaticVolumeMultiplier handler returned equal. The current handler distinguishes these decoded values. T:10102 and I:18948 retain distinct keys. This is an actual representable change even if its audible effect is unknown.
- **ACHR 4FDEE8:Wyrmstooth.esp**, Missives - Wyrmstooth.esp. Rotation Z 6.176385879516602 → 6.176386833190918 radians. The former circular comparison returned true. SSEEdit and the current handler distinguish 353.8808° → 353.8809°. ACHR 124D4F similarly crosses 247.1277° → 247.1278°.
- **REFR 1094E8:Skyrim.esm** → USSEP is a whole placement loose example. **10E6FF:Skyrim.esm** → Obsidian Mountain Fogs and **0865F8:Skyrim.esm** → OCW_Obscure's_CollegeofWinterhold are the two strict placements. For a single strict axis see 0D2522 USSEP Z 6.2831830978393555 → 0, inside xEdit's 2π snap but beyond the former circular tolerance. The scanner prints DATA hex for the first two whole examples per direction. Compare against the x86 oracle before promising exact counts.

## Release comparison on 2026-12-20

Ran the 7076492 and migrated Release cores through Synthesis with default PatcherConfiguration, six logical processors and separate temporary output folders. The local My list profile included installed Skyrim.ccc entries and used the standalone MashedPatch.esp cutoff. Both runs saw 1,068 inputs and 116 enabled signatures. Both retained every proposed override. The baseline produced 2,354 records and the migration produced 2,352. A repeat with deep dives for the affected keys and a final migrated run reproduced the respective output bytes.

Reopen both files as SkyrimSE overlays and compare by FormKey. Check decompressed subrecords as well as resolved links. Removing Flow-TGDestroy.esp from the masters shifted subsequent indices. Of 240 differing record payloads or memberships, 223 differed only by that index shift. Ordered resolved link targets agreed for every common record. The remaining 17 are useful regression cases.

| Records | Observed selection |
|---|---|
| CELL 0165AA, 016DF2 | Selected True Light XCLL in both cases. LightFadeBegin and LightFadeEnd changed from zero to 31000 and 41000. See LightingFloatTests. |
| MATO nine snow materials including 02EE83 | Vanaheimr Landscapes projection vectors match vanilla keys. Simplicity of Snow retains (0, 0, −1). SSEEdit 4.1.5f returned matching SortKey values for all nine Skyrim, Update and Vanaheimr triples and distinct Simplicity values using 36 extracted DATA payloads in an isolated master. See GeometryFloatTests.ProjectionVectorMatchesSseEditAndFormatsBoxedNullableAxes. |
| NPC_ 108CF5, 014121 | Heavy Armory's appearance in 108CF5 is a baseline return after RFOS. The new override keeps RFOS. For 014121 the RFOS compatibility patch no longer replaces an equivalent appearance. Only NAM9 offset 32 changes from 0.29999995 to 0.3. |
| REFR 033AF4, 05423B, 0819AB | XTEL differences compare equal across the contexts. Removing the three otherwise empty overrides also removes the need for the Flow-TGDestroy master. |
| REFR 010FD4 in Dawnguard | Retain placement forwarding. The XPRM bounds collapse to equal four-place scaled keys, so the winner supplies the raw bounds. |

Single-run measurements were 54.0 s and 67.91 GB allocated before, 56.9 s and 67.88 GB after. Both peaked near 9 GiB resident. These totals include pipeline overhead and local system load. They do not establish a performance trend. This profile does not cover every setting, disabled route or malformed input.

For future changes, bind a policy per serialized leaf and preserve the original value for copying. Check membership, alignment, history, contributor matching and writes with the same keys. Keep flag handling, presence and layout rules independent. SCEN VMAD scripts and WRLD map cell offsets are aliases of SceneScriptsHandler and WorldMapOffsetHandler. IMAD stays disabled because of missing DNAM serialization, LAND remains excluded by runtime policy and DOBJ uses engine merging. Keep the explicit CELL water height, PACK data and procedure tree, and WRLD bounds exclusions in the registration manifest.

## Reproduction and limits

From repository root, refresh registration coverage per [existing guide](README.md) if sources have changed. The audit project is independent of the solution. Its two generated TSVs overwrite only the internal reports. Redirect the binary scanner's detailed output to a temporary file.

```bash
ref=$(mktemp)
git -C XEditSource show xedit-4.1.5f:Core/wbDefinitionsTES5.pas > "$ref"
dotnet run --project tools/FloatAudit -- "$ref"
python3 tools/FloatAudit/scan.py "$HOME/Games/Skyrim-BOBW-1170/Game Root/Data" \
  "$HOME/Games/Amethyst/Skyrim Special Edition/profiles/My list/plugins.txt" > /tmp/dmp-float-scan.txt
dotnet test DreadsMashedPatch.Tests --no-restore
```

The registration audit is unchanged. The Roslyn scan excludes only the expected missing generated WordBoundaryRegex implementation diagnostic. The Python scanner intentionally models the 7076492 baseline to reproduce the installed-data investigation. The C# probes exercise the current assembly.

**Scope limits.** Keep f x86 as the target unless deliberately upgrading. Retain simple-mode bytes and current member participation, including embedded ambient scale. Review xEdit conflict priority and after-load repairs separately before expanding scope.

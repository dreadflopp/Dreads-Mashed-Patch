using DreadsMashedPatch.Comparisons;
using DreadsMashedPatch.Diagnostics;
using System;
using DreadsMashedPatch.PropertyHandlers.Abstracts;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace DreadsMashedPatch.PropertyHandlers.ByRecord.EffectShader
{
    public class EffectShaderDataHandler : AbstractPropertyHandler<IEffectShaderGetter>
    {
        private static readonly Mutagen.Bethesda.Skyrim.EffectShader.TranslationMask DataComparisonMask = new(defaultOn: true)
        {
            MajorRecordFlagsRaw = false,
            FormKey = false,
            VersionControl = false,
            EditorID = false,
            FormVersion = false,
            Version2 = false,
            SkyrimMajorRecordFlags = false,
            FillTexture = false,
            ParticleShaderTexture = false,
            HolesTexture = false,
            MembranePaletteTexture = false,
            ParticlePaletteTexture = false,
            DATADataTypeState = false,
            FillAlphaFadeInTime = false,
            FillFullAlphaTime = false,
            FillFadeOutTime = false,
            FillPersistentAlphaRatio = false,
            FillAlphaPulseAmplitude = false,
            FillAlphaPulseFrequency = false,
            FillTextureAnimationSpeedU = false,
            FillTextureAnimationSpeedV = false,
            EdgeEffectFallOff = false,
            EdgeEffectAlphaFadeInTime = false,
            EdgeEffectFullAlphaTime = false,
            EdgeEffectAlphaFadeOutTime = false,
            EdgeEffectPersistentAlphaRatio = false,
            EdgeEffectAlphaPulseAmplitude = false,
            EdgeEffectAlphaPulseFrequency = false,
            FillFullAlphaRatio = false,
            EdgeEffectFullAlphaRatio = false,
            ParticleBirthRampUpTime = false,
            ParticleFullBirthTime = false,
            ParticleBirthRampDownTime = false,
            ParticleFullBirthRatio = false,
            ParticlePeristentCount = false,
            ParticleLifetime = false,
            ParticleLifetimePlusMinus = false,
            ParticleInitialSpeedAlongNormal = false,
            ParticleAccelerationAlongNormal = false,
            ParticleInitialVelocity1 = false,
            ParticleInitialVelocity2 = false,
            ParticleInitialVelocity3 = false,
            ParticleAcceleration1 = false,
            ParticleAcceleration2 = false,
            ParticleAcceleration3 = false,
            ParticleScaleKey1 = false,
            ParticleScaleKey2 = false,
            ParticleScaleKey1Time = false,
            ParticleScaleKey2Time = false,
            ColorKey1Alpha = false,
            ColorKey2Alpha = false,
            ColorKey3Alpha = false,
            ColorKey1Time = false,
            ColorKey2Time = false,
            ColorKey3Time = false,
            ParticleInitialSpeedAlongNormalPlusMinus = false,
            ParticleInitialRotationDegree = false,
            ParticleInitialRotationDegreePlusMinus = false,
            ParticleRotationSpeedDegreePerSec = false,
            ParticleRotationSpeedDegreePerSecPlusMinus = false,
            HolesStartTime = false,
            HolesEndTime = false,
            HolesStartValue = false,
            HolesEndValue = false,
            EdgeWidth = false,
            ExplosionWindSpeed = false,
            AddonModelsFadeInTime = false,
            AddonModelsFadeOutTime = false,
            AddonModelsScaleStart = false,
            AddonModelsScaleEnd = false,
            AddonModelsScaleInTime = false,
            AddonModelsScaleOutTime = false,
            FillColorKey1Scale = false,
            FillColorKey2Scale = false,
            FillColorKey3Scale = false,
            FillColorKey1Time = false,
            FillColorKey2Time = false,
            FillColorKey3Time = false,
            ColorScale = false,
            BirthPositionOffset = false,
            BirthPositionOffsetRangePlusMinus = false,
            FillTextureScaleU = false,
            FillTextureScaleV = false
        };

        public override string PropertyName => "EffectShaderData";

        public override IEffectShaderGetter? GetValue(IMajorRecordGetter record)
        {
            if (record is IEffectShaderGetter effectShaderRecord)
            {
                return effectShaderRecord;
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement IEffectShaderGetter for {PropertyName}");
            }
            return null;
        }

        public override void SetValue(IMajorRecord record, IEffectShaderGetter? value)
        {
            if (record is IEffectShader effectShaderRecord && value != null)
            {
                effectShaderRecord.Unknown = value.Unknown;
                effectShaderRecord.MembraneSourceBlendMode = value.MembraneSourceBlendMode;
                effectShaderRecord.MembraneBlendOperation = value.MembraneBlendOperation;
                effectShaderRecord.MembraneZTest = value.MembraneZTest;
                effectShaderRecord.FillColorKey1 = value.FillColorKey1;
                effectShaderRecord.FillAlphaFadeInTime = value.FillAlphaFadeInTime;
                effectShaderRecord.FillFullAlphaTime = value.FillFullAlphaTime;
                effectShaderRecord.FillFadeOutTime = value.FillFadeOutTime;
                effectShaderRecord.FillPersistentAlphaRatio = value.FillPersistentAlphaRatio;
                effectShaderRecord.FillAlphaPulseAmplitude = value.FillAlphaPulseAmplitude;
                effectShaderRecord.FillAlphaPulseFrequency = value.FillAlphaPulseFrequency;
                effectShaderRecord.FillTextureAnimationSpeedU = value.FillTextureAnimationSpeedU;
                effectShaderRecord.FillTextureAnimationSpeedV = value.FillTextureAnimationSpeedV;
                effectShaderRecord.EdgeEffectFallOff = value.EdgeEffectFallOff;
                effectShaderRecord.EdgeEffectColor = value.EdgeEffectColor;
                effectShaderRecord.EdgeEffectAlphaFadeInTime = value.EdgeEffectAlphaFadeInTime;
                effectShaderRecord.EdgeEffectFullAlphaTime = value.EdgeEffectFullAlphaTime;
                effectShaderRecord.EdgeEffectAlphaFadeOutTime = value.EdgeEffectAlphaFadeOutTime;
                effectShaderRecord.EdgeEffectPersistentAlphaRatio = value.EdgeEffectPersistentAlphaRatio;
                effectShaderRecord.EdgeEffectAlphaPulseAmplitude = value.EdgeEffectAlphaPulseAmplitude;
                effectShaderRecord.EdgeEffectAlphaPulseFrequency = value.EdgeEffectAlphaPulseFrequency;
                effectShaderRecord.FillFullAlphaRatio = value.FillFullAlphaRatio;
                effectShaderRecord.EdgeEffectFullAlphaRatio = value.EdgeEffectFullAlphaRatio;
                effectShaderRecord.MembraneDestBlendMode = value.MembraneDestBlendMode;
                effectShaderRecord.ParticleSourceBlendMode = value.ParticleSourceBlendMode;
                effectShaderRecord.ParticleBlendOperation = value.ParticleBlendOperation;
                effectShaderRecord.ParticleZTest = value.ParticleZTest;
                effectShaderRecord.ParticleDestBlendMode = value.ParticleDestBlendMode;
                effectShaderRecord.ParticleBirthRampUpTime = value.ParticleBirthRampUpTime;
                effectShaderRecord.ParticleFullBirthTime = value.ParticleFullBirthTime;
                effectShaderRecord.ParticleBirthRampDownTime = value.ParticleBirthRampDownTime;
                effectShaderRecord.ParticleFullBirthRatio = value.ParticleFullBirthRatio;
                effectShaderRecord.ParticlePeristentCount = value.ParticlePeristentCount;
                effectShaderRecord.ParticleLifetime = value.ParticleLifetime;
                effectShaderRecord.ParticleLifetimePlusMinus = value.ParticleLifetimePlusMinus;
                effectShaderRecord.ParticleInitialSpeedAlongNormal = value.ParticleInitialSpeedAlongNormal;
                effectShaderRecord.ParticleAccelerationAlongNormal = value.ParticleAccelerationAlongNormal;
                effectShaderRecord.ParticleInitialVelocity1 = value.ParticleInitialVelocity1;
                effectShaderRecord.ParticleInitialVelocity2 = value.ParticleInitialVelocity2;
                effectShaderRecord.ParticleInitialVelocity3 = value.ParticleInitialVelocity3;
                effectShaderRecord.ParticleAcceleration1 = value.ParticleAcceleration1;
                effectShaderRecord.ParticleAcceleration2 = value.ParticleAcceleration2;
                effectShaderRecord.ParticleAcceleration3 = value.ParticleAcceleration3;
                effectShaderRecord.ParticleScaleKey1 = value.ParticleScaleKey1;
                effectShaderRecord.ParticleScaleKey2 = value.ParticleScaleKey2;
                effectShaderRecord.ParticleScaleKey1Time = value.ParticleScaleKey1Time;
                effectShaderRecord.ParticleScaleKey2Time = value.ParticleScaleKey2Time;
                effectShaderRecord.ColorKey1 = value.ColorKey1;
                effectShaderRecord.ColorKey2 = value.ColorKey2;
                effectShaderRecord.ColorKey3 = value.ColorKey3;
                effectShaderRecord.ColorKey1Alpha = value.ColorKey1Alpha;
                effectShaderRecord.ColorKey2Alpha = value.ColorKey2Alpha;
                effectShaderRecord.ColorKey3Alpha = value.ColorKey3Alpha;
                effectShaderRecord.ColorKey1Time = value.ColorKey1Time;
                effectShaderRecord.ColorKey2Time = value.ColorKey2Time;
                effectShaderRecord.ColorKey3Time = value.ColorKey3Time;
                effectShaderRecord.ParticleInitialSpeedAlongNormalPlusMinus = value.ParticleInitialSpeedAlongNormalPlusMinus;
                effectShaderRecord.ParticleInitialRotationDegree = value.ParticleInitialRotationDegree;
                effectShaderRecord.ParticleInitialRotationDegreePlusMinus = value.ParticleInitialRotationDegreePlusMinus;
                effectShaderRecord.ParticleRotationSpeedDegreePerSec = value.ParticleRotationSpeedDegreePerSec;
                effectShaderRecord.ParticleRotationSpeedDegreePerSecPlusMinus = value.ParticleRotationSpeedDegreePerSecPlusMinus;

                if (value.AddonModels != null && !value.AddonModels.FormKey.IsNull)
                {
                    effectShaderRecord.AddonModels = new FormLink<IDebrisGetter>(value.AddonModels.FormKey);
                }
                else
                {
                    effectShaderRecord.AddonModels.Clear();
                }

                effectShaderRecord.HolesStartTime = value.HolesStartTime;
                effectShaderRecord.HolesEndTime = value.HolesEndTime;
                effectShaderRecord.HolesStartValue = value.HolesStartValue;
                effectShaderRecord.HolesEndValue = value.HolesEndValue;
                effectShaderRecord.EdgeWidth = value.EdgeWidth;
                effectShaderRecord.EdgeColor = value.EdgeColor;
                effectShaderRecord.ExplosionWindSpeed = value.ExplosionWindSpeed;
                effectShaderRecord.TextureCountU = value.TextureCountU;
                effectShaderRecord.TextureCountV = value.TextureCountV;
                effectShaderRecord.AddonModelsFadeInTime = value.AddonModelsFadeInTime;
                effectShaderRecord.AddonModelsFadeOutTime = value.AddonModelsFadeOutTime;
                effectShaderRecord.AddonModelsScaleStart = value.AddonModelsScaleStart;
                effectShaderRecord.AddonModelsScaleEnd = value.AddonModelsScaleEnd;
                effectShaderRecord.AddonModelsScaleInTime = value.AddonModelsScaleInTime;
                effectShaderRecord.AddonModelsScaleOutTime = value.AddonModelsScaleOutTime;

                if (value.AmbientSound != null && !value.AmbientSound.FormKey.IsNull)
                {
                    effectShaderRecord.AmbientSound = new FormLink<ISoundGetter>(value.AmbientSound.FormKey);
                }
                else
                {
                    effectShaderRecord.AmbientSound.Clear();
                }

                effectShaderRecord.FillColorKey2 = value.FillColorKey2;
                effectShaderRecord.FillColorKey3 = value.FillColorKey3;
                effectShaderRecord.FillColorKey1Scale = value.FillColorKey1Scale;
                effectShaderRecord.FillColorKey2Scale = value.FillColorKey2Scale;
                effectShaderRecord.FillColorKey3Scale = value.FillColorKey3Scale;
                effectShaderRecord.FillColorKey1Time = value.FillColorKey1Time;
                effectShaderRecord.FillColorKey2Time = value.FillColorKey2Time;
                effectShaderRecord.FillColorKey3Time = value.FillColorKey3Time;
                effectShaderRecord.ColorScale = value.ColorScale;
                effectShaderRecord.BirthPositionOffset = value.BirthPositionOffset;
                effectShaderRecord.BirthPositionOffsetRangePlusMinus = value.BirthPositionOffsetRangePlusMinus;
                effectShaderRecord.ParticleAnimatedStartFrame = value.ParticleAnimatedStartFrame;
                effectShaderRecord.ParticleAnimatedStartFrameVariation = value.ParticleAnimatedStartFrameVariation;
                effectShaderRecord.ParticleAnimatedEndFrame = value.ParticleAnimatedEndFrame;
                effectShaderRecord.ParticleAnimatedLoopStartFrame = value.ParticleAnimatedLoopStartFrame;
                effectShaderRecord.ParticleAnimatedLoopStartVariation = value.ParticleAnimatedLoopStartVariation;
                effectShaderRecord.ParticleAnimatedFrameCount = value.ParticleAnimatedFrameCount;
                effectShaderRecord.ParticleAnimatedFrameCountVariation = value.ParticleAnimatedFrameCountVariation;
                effectShaderRecord.Flags = value.Flags;
                effectShaderRecord.FillTextureScaleU = value.FillTextureScaleU;
                effectShaderRecord.FillTextureScaleV = value.FillTextureScaleV;
                effectShaderRecord.SceneGraphEmitDepthLimit = value.SceneGraphEmitDepthLimit;
            }
            else
            {
                LogCollector.AddError(PropertyName, $"Error: Record does not implement IEffectShader for {PropertyName}");
            }
        }

        // The generated equality handles semantic DATA atomically. The setter stays specialized
        // because generated DeepCopyIn also copies the separately handled texture subrecords.
        public override bool AreValuesEqual(IEffectShaderGetter? value1, IEffectShaderGetter? value2)
        {
            if (value1 == null && value2 == null) return true;
            if (value1 == null || value2 == null) return false;

            return EffectShaderMixIn.Equals(value1, value2, DataComparisonMask)
                && FloatComparison.AreEqual(value1.FillAlphaFadeInTime, value2.FillAlphaFadeInTime)
                && FloatComparison.AreEqual(value1.FillFullAlphaTime, value2.FillFullAlphaTime)
                && FloatComparison.AreEqual(value1.FillFadeOutTime, value2.FillFadeOutTime)
                && FloatComparison.AreEqual(value1.FillPersistentAlphaRatio, value2.FillPersistentAlphaRatio)
                && FloatComparison.AreEqual(value1.FillAlphaPulseAmplitude, value2.FillAlphaPulseAmplitude)
                && FloatComparison.AreEqual(value1.FillAlphaPulseFrequency, value2.FillAlphaPulseFrequency)
                && FloatComparison.AreEqual(value1.FillTextureAnimationSpeedU, value2.FillTextureAnimationSpeedU)
                && FloatComparison.AreEqual(value1.FillTextureAnimationSpeedV, value2.FillTextureAnimationSpeedV)
                && FloatComparison.AreEqual(value1.EdgeEffectFallOff, value2.EdgeEffectFallOff)
                && FloatComparison.AreEqual(value1.EdgeEffectAlphaFadeInTime, value2.EdgeEffectAlphaFadeInTime)
                && FloatComparison.AreEqual(value1.EdgeEffectFullAlphaTime, value2.EdgeEffectFullAlphaTime)
                && FloatComparison.AreEqual(value1.EdgeEffectAlphaFadeOutTime, value2.EdgeEffectAlphaFadeOutTime)
                && FloatComparison.AreEqual(value1.EdgeEffectPersistentAlphaRatio, value2.EdgeEffectPersistentAlphaRatio)
                && FloatComparison.AreEqual(value1.EdgeEffectAlphaPulseAmplitude, value2.EdgeEffectAlphaPulseAmplitude)
                && FloatComparison.AreEqual(value1.EdgeEffectAlphaPulseFrequency, value2.EdgeEffectAlphaPulseFrequency)
                && FloatComparison.AreEqual(value1.FillFullAlphaRatio, value2.FillFullAlphaRatio)
                && FloatComparison.AreEqual(value1.EdgeEffectFullAlphaRatio, value2.EdgeEffectFullAlphaRatio)
                && FloatComparison.AreEqual(value1.ParticleBirthRampUpTime, value2.ParticleBirthRampUpTime)
                && FloatComparison.AreEqual(value1.ParticleFullBirthTime, value2.ParticleFullBirthTime)
                && FloatComparison.AreEqual(value1.ParticleBirthRampDownTime, value2.ParticleBirthRampDownTime)
                && FloatComparison.AreEqual(value1.ParticleFullBirthRatio, value2.ParticleFullBirthRatio)
                && FloatComparison.AreEqual(value1.ParticlePeristentCount, value2.ParticlePeristentCount)
                && FloatComparison.AreEqual(value1.ParticleLifetime, value2.ParticleLifetime)
                && FloatComparison.AreEqual(value1.ParticleLifetimePlusMinus, value2.ParticleLifetimePlusMinus)
                && FloatComparison.AreEqual(value1.ParticleInitialSpeedAlongNormal, value2.ParticleInitialSpeedAlongNormal)
                && FloatComparison.AreEqual(value1.ParticleAccelerationAlongNormal, value2.ParticleAccelerationAlongNormal)
                && FloatComparison.AreEqual(value1.ParticleInitialVelocity1, value2.ParticleInitialVelocity1)
                && FloatComparison.AreEqual(value1.ParticleInitialVelocity2, value2.ParticleInitialVelocity2)
                && FloatComparison.AreEqual(value1.ParticleInitialVelocity3, value2.ParticleInitialVelocity3)
                && FloatComparison.AreEqual(value1.ParticleAcceleration1, value2.ParticleAcceleration1)
                && FloatComparison.AreEqual(value1.ParticleAcceleration2, value2.ParticleAcceleration2)
                && FloatComparison.AreEqual(value1.ParticleAcceleration3, value2.ParticleAcceleration3)
                && FloatComparison.AreEqual(value1.ParticleScaleKey1, value2.ParticleScaleKey1)
                && FloatComparison.AreEqual(value1.ParticleScaleKey2, value2.ParticleScaleKey2)
                && FloatComparison.AreEqual(value1.ParticleScaleKey1Time, value2.ParticleScaleKey1Time)
                && FloatComparison.AreEqual(value1.ParticleScaleKey2Time, value2.ParticleScaleKey2Time)
                && FloatComparison.AreEqual(value1.ColorKey1Alpha, value2.ColorKey1Alpha)
                && FloatComparison.AreEqual(value1.ColorKey2Alpha, value2.ColorKey2Alpha)
                && FloatComparison.AreEqual(value1.ColorKey3Alpha, value2.ColorKey3Alpha)
                && FloatComparison.AreEqual(value1.ColorKey1Time, value2.ColorKey1Time)
                && FloatComparison.AreEqual(value1.ColorKey2Time, value2.ColorKey2Time)
                && FloatComparison.AreEqual(value1.ColorKey3Time, value2.ColorKey3Time)
                && FloatComparison.AreEqual(value1.ParticleInitialSpeedAlongNormalPlusMinus, value2.ParticleInitialSpeedAlongNormalPlusMinus)
                && FloatComparison.AreEqual(value1.ParticleInitialRotationDegree, value2.ParticleInitialRotationDegree)
                && FloatComparison.AreEqual(value1.ParticleInitialRotationDegreePlusMinus, value2.ParticleInitialRotationDegreePlusMinus)
                && FloatComparison.AreEqual(value1.ParticleRotationSpeedDegreePerSec, value2.ParticleRotationSpeedDegreePerSec)
                && FloatComparison.AreEqual(value1.ParticleRotationSpeedDegreePerSecPlusMinus, value2.ParticleRotationSpeedDegreePerSecPlusMinus)
                && FloatComparison.AreEqual(value1.HolesStartTime, value2.HolesStartTime)
                && FloatComparison.AreEqual(value1.HolesEndTime, value2.HolesEndTime)
                && FloatComparison.AreEqual(value1.HolesStartValue, value2.HolesStartValue)
                && FloatComparison.AreEqual(value1.HolesEndValue, value2.HolesEndValue)
                && FloatComparison.AreEqual(value1.EdgeWidth, value2.EdgeWidth)
                && FloatComparison.AreEqual(value1.ExplosionWindSpeed, value2.ExplosionWindSpeed)
                && FloatComparison.AreEqual(value1.AddonModelsFadeInTime, value2.AddonModelsFadeInTime)
                && FloatComparison.AreEqual(value1.AddonModelsFadeOutTime, value2.AddonModelsFadeOutTime)
                && FloatComparison.AreEqual(value1.AddonModelsScaleStart, value2.AddonModelsScaleStart)
                && FloatComparison.AreEqual(value1.AddonModelsScaleEnd, value2.AddonModelsScaleEnd)
                && FloatComparison.AreEqual(value1.AddonModelsScaleInTime, value2.AddonModelsScaleInTime)
                && FloatComparison.AreEqual(value1.AddonModelsScaleOutTime, value2.AddonModelsScaleOutTime)
                && FloatComparison.AreEqual(value1.FillColorKey1Scale, value2.FillColorKey1Scale)
                && FloatComparison.AreEqual(value1.FillColorKey2Scale, value2.FillColorKey2Scale)
                && FloatComparison.AreEqual(value1.FillColorKey3Scale, value2.FillColorKey3Scale)
                && FloatComparison.AreEqual(value1.FillColorKey1Time, value2.FillColorKey1Time)
                && FloatComparison.AreEqual(value1.FillColorKey2Time, value2.FillColorKey2Time)
                && FloatComparison.AreEqual(value1.FillColorKey3Time, value2.FillColorKey3Time)
                && FloatComparison.AreEqual(value1.ColorScale, value2.ColorScale)
                && FloatComparison.AreEqual(value1.BirthPositionOffset, value2.BirthPositionOffset)
                && FloatComparison.AreEqual(value1.BirthPositionOffsetRangePlusMinus, value2.BirthPositionOffsetRangePlusMinus)
                && FloatComparison.AreEqual(value1.FillTextureScaleU, value2.FillTextureScaleU)
                && FloatComparison.AreEqual(value1.FillTextureScaleV, value2.FillTextureScaleV);
        }
    }
}

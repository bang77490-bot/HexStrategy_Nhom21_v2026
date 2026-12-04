using System;
using HexStrategy.App.Audio;
using HexStrategy.Core.Entities;
using NUnit.Framework;
using UnityEngine;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class AudioControllerTests
    {
        [Test]
        public void AudioMixState_ClampsVolumesSynchronizesMuteAndAppliesPauseDucking()
        {
            // Arrange
            var mix = new AudioMixState(bgmVolume: 1.5f, sfxVolume: -0.25f);

            // Act
            float initialClampedBgm = mix.BgmVolume;
            float initialClampedSfx = mix.SfxVolume;

            mix.SetBgmVolume(0.50f);
            mix.SetSfxVolume(0.80f);
            mix.SetPausedDucked(true);
            float duckedBgm = mix.EffectiveBgmVolume;

            mix.ToggleBgmMute();
            bool partialMuteState = mix.IsPartiallyMuted;
            bool allMutedDuringPartial = mix.IsAllMuted;
            float mutedBgmDuringPartial = mix.EffectiveBgmVolume;
            float activeSfxDuringPartial = mix.EffectiveSfxVolume;

            bool afterFirstToggleAll = mix.ToggleAllMute();
            float bgmWhenAllMuted = mix.EffectiveBgmVolume;
            float sfxWhenAllMuted = mix.EffectiveSfxVolume;

            bool afterSecondToggleAll = mix.ToggleAllMute();
            float restoredDuckedBgm = mix.EffectiveBgmVolume;
            float restoredSfx = mix.EffectiveSfxVolume;

            mix.SetBgmVolume(float.NaN);
            float nanClampedBgm = mix.BgmVolume;

            // Assert
            Assert.That(initialClampedBgm, Is.EqualTo(1.0f).Within(0.0001f));
            Assert.That(initialClampedSfx, Is.EqualTo(0.0f).Within(0.0001f));
            Assert.That(duckedBgm, Is.EqualTo(0.21f).Within(0.0001f)); // 0.50 * 0.42 = 0.21
            Assert.That(partialMuteState, Is.True);
            Assert.That(allMutedDuringPartial, Is.False);
            Assert.That(mutedBgmDuringPartial, Is.EqualTo(0.0f).Within(0.0001f));
            Assert.That(activeSfxDuringPartial, Is.EqualTo(0.80f).Within(0.0001f));
            Assert.That(afterFirstToggleAll, Is.True);
            Assert.That(bgmWhenAllMuted, Is.EqualTo(0.0f).Within(0.0001f));
            Assert.That(sfxWhenAllMuted, Is.EqualTo(0.0f).Within(0.0001f));
            Assert.That(afterSecondToggleAll, Is.False);
            Assert.That(restoredDuckedBgm, Is.EqualTo(0.21f).Within(0.0001f));
            Assert.That(restoredSfx, Is.EqualTo(0.80f).Within(0.0001f));
            Assert.That(nanClampedBgm, Is.EqualTo(0.0f).Within(0.0001f));
        }

        [Test]
        public void AudioCueResolver_RoutesCombatDamagePriorityCorrectly()
        {
            // Arrange & Act
            AudioSfxCue blockedHit = AudioCueResolver.ResolveDamageCue(damage: 0, isCounter: true, isFlanking: true, attackerWeapon: WeaponType.Bow);
            AudioSfxCue counterHit = AudioCueResolver.ResolveDamageCue(damage: 14, isCounter: true, isFlanking: true, attackerWeapon: WeaponType.Sword);
            AudioSfxCue flankHit = AudioCueResolver.ResolveDamageCue(damage: 28, isCounter: false, isFlanking: true, attackerWeapon: WeaponType.Bow);
            AudioSfxCue bowHit = AudioCueResolver.ResolveDamageCue(damage: 19, isCounter: false, isFlanking: false, attackerWeapon: WeaponType.Bow);
            AudioSfxCue swordHit = AudioCueResolver.ResolveDamageCue(damage: 22, isCounter: false, isFlanking: false, attackerWeapon: WeaponType.Sword);
            AudioSfxCue unknownWeaponHit = AudioCueResolver.ResolveDamageCue(damage: 15, isCounter: false, isFlanking: false, attackerWeapon: null);

            // Assert
            Assert.That(blockedHit, Is.EqualTo(AudioSfxCue.ShieldBlock));
            Assert.That(counterHit, Is.EqualTo(AudioSfxCue.AttackCounter));
            Assert.That(flankHit, Is.EqualTo(AudioSfxCue.AttackFlank));
            Assert.That(bowHit, Is.EqualTo(AudioSfxCue.AttackBow));
            Assert.That(swordHit, Is.EqualTo(AudioSfxCue.AttackMelee));
            Assert.That(unknownWeaponHit, Is.EqualTo(AudioSfxCue.AttackMelee));
        }

        [Test]
        public void AudioCueResolver_RoutesAllSkillTypesTurnPhasesAndBattleOutcomes()
        {
            // Arrange & Act
            AudioSfxCue heal = AudioCueResolver.ResolveSkillCue(SkillType.Heal);
            AudioSfxCue attackBuff = AudioCueResolver.ResolveSkillCue(SkillType.AttackBuff);
            AudioSfxCue whirlwind = AudioCueResolver.ResolveSkillCue(SkillType.Whirlwind);
            AudioSfxCue piercing = AudioCueResolver.ResolveSkillCue(SkillType.PiercingThrust);
            AudioSfxCue guard = AudioCueResolver.ResolveSkillCue(SkillType.Guard);
            AudioSfxCue retreatShot = AudioCueResolver.ResolveSkillCue(SkillType.RetreatShot);
            AudioSfxCue siegeQuake = AudioCueResolver.ResolveSkillCue(SkillType.SiegeQuake);
            AudioSfxCue stoneBarrage = AudioCueResolver.ResolveSkillCue(SkillType.StoneBarrage);
            AudioSfxCue fireArrowVolley = AudioCueResolver.ResolveSkillCue(SkillType.FireArrowVolley);

            AudioSfxCue playerTurn = AudioCueResolver.ResolveTurnCue(1, TurnPhase.PlayerPhase);
            AudioSfxCue enemyTurn = AudioCueResolver.ResolveTurnCue(1, TurnPhase.EnemyPhase);
            AudioSfxCue prepPhase = AudioCueResolver.ResolveTurnCue(1, TurnPhase.SquadPrep);

            AudioSfxCue victory = AudioCueResolver.ResolveBattleOutcomeCue(BattleOutcome.Victory);
            AudioSfxCue defeat = AudioCueResolver.ResolveBattleOutcomeCue(BattleOutcome.Defeat);
            AudioSfxCue ongoing = AudioCueResolver.ResolveBattleOutcomeCue(BattleOutcome.Ongoing);

            // Assert
            Assert.That(heal, Is.EqualTo(AudioSfxCue.SkillHeal));
            Assert.That(attackBuff, Is.EqualTo(AudioSfxCue.SkillAttackBuff));
            Assert.That(whirlwind, Is.EqualTo(AudioSfxCue.SkillWhirlwind));
            Assert.That(piercing, Is.EqualTo(AudioSfxCue.SkillPiercingThrust));
            Assert.That(guard, Is.EqualTo(AudioSfxCue.SkillGuard));
            Assert.That(retreatShot, Is.EqualTo(AudioSfxCue.SkillRetreatShot));
            Assert.That(siegeQuake, Is.EqualTo(AudioSfxCue.SkillSiegeQuake));
            Assert.That(stoneBarrage, Is.EqualTo(AudioSfxCue.SkillStoneBarrage));
            Assert.That(fireArrowVolley, Is.EqualTo(AudioSfxCue.SkillFireArrowVolley));

            Assert.That(playerTurn, Is.EqualTo(AudioSfxCue.TurnEnd));
            Assert.That(enemyTurn, Is.EqualTo(AudioSfxCue.TurnEnd));
            Assert.That(prepPhase, Is.EqualTo(AudioSfxCue.None));

            Assert.That(victory, Is.EqualTo(AudioSfxCue.Victory));
            Assert.That(defeat, Is.EqualTo(AudioSfxCue.Defeat));
            Assert.That(ongoing, Is.EqualTo(AudioSfxCue.None));
        }

        [Test]
        public void ProceduralAudioClipFactory_GeneratesFiniteNonSilentNonClippingBgmLoops()
        {
            // Arrange
            BgmTrackKind[] tracks = { BgmTrackKind.Menu, BgmTrackKind.Battle, BgmTrackKind.Boss };
            const int sampleRate = ProceduralAudioClipFactory.SampleRate;

            // Act & Assert
            for (int t = 0; t < tracks.Length; t++)
            {
                float[] samples = ProceduralAudioClipFactory.GenerateBgmSamples(tracks[t], sampleRate);
                Assert.That(samples, Is.Not.Null, $"Track {tracks[t]} should generate PCM samples.");
                Assert.That(samples.Length, Is.GreaterThanOrEqualTo(sampleRate * 5), $"Track {tracks[t]} should loop >= 5s.");

                float peak = 0f;
                for (int i = 0; i < samples.Length; i++)
                {
                    float s = samples[i];
                    Assert.That(float.IsNaN(s) || float.IsInfinity(s), Is.False, $"Track {tracks[t]} sample[{i}] must be finite.");
                    float abs = Math.Abs(s);
                    if (abs > peak)
                    {
                        peak = abs;
                    }
                }

                Assert.That(peak, Is.GreaterThan(0.05f), $"Track {tracks[t]} should be clearly audible.");
                Assert.That(peak, Is.LessThanOrEqualTo(0.98f), $"Track {tracks[t]} must not clip.");
                Assert.That(
                    Math.Abs(samples[0] - samples[samples.Length - 1]),
                    Is.LessThan(0.05f),
                    $"Track {tracks[t]} loop endpoints should blend smoothly without clicking.");
            }
        }

        [Test]
        public void ProceduralAudioClipFactory_GeneratesFiniteNonSilentNonClippingSfxForAllCues()
        {
            // Arrange
            Array allValues = Enum.GetValues(typeof(AudioSfxCue));
            const int sampleRate = ProceduralAudioClipFactory.SampleRate;
            int testedCues = 0;

            // Act & Assert
            foreach (AudioSfxCue cue in allValues)
            {
                if (cue == AudioSfxCue.None)
                {
                    continue;
                }

                testedCues++;
                float[] samples = ProceduralAudioClipFactory.GenerateSfxSamples(cue, sampleRate);
                Assert.That(samples, Is.Not.Null, $"Cue {cue} should generate PCM samples.");
                Assert.That(samples.Length, Is.GreaterThan(500), $"Cue {cue} should have valid duration.");

                float peak = 0f;
                for (int i = 0; i < samples.Length; i++)
                {
                    float s = samples[i];
                    Assert.That(float.IsNaN(s) || float.IsInfinity(s), Is.False, $"Cue {cue} sample[{i}] must be finite.");
                    float abs = Math.Abs(s);
                    if (abs > peak)
                    {
                        peak = abs;
                    }
                }

                Assert.That(peak, Is.GreaterThan(0.03f), $"Cue {cue} should be audible.");
                Assert.That(peak, Is.LessThanOrEqualTo(0.99f), $"Cue {cue} must not clip.");
            }

            Assert.That(testedCues, Is.EqualTo(23));
        }

        [Test]
        public void AudioController_PlaySkillReadyChime_PlaysNonNullClipSafely()
        {
            // Arrange
            var go = new GameObject("TestAudioController_SkillReady");
            try
            {
                AudioController controller = go.AddComponent<AudioController>();
                controller.SetSfxMuted(false);

                // Act & Assert
                Assert.DoesNotThrow(() => controller.PlaySkillReadyChime());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}

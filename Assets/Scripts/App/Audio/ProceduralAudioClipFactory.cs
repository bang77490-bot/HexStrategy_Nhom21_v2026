using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexStrategy.App.Audio
{
    /// <summary>
    /// Synthesizes warm, pleasant, non-harsh procedural BGM & SFX AudioClips via AudioClip.Create
    /// whenever external .wav/.mp3/.ogg assets are not assigned on AudioController's Inspector slots.
    /// Owns and cleanly disposes all generated AudioClip instances.
    /// </summary>
    public sealed class ProceduralAudioClipFactory : IDisposable
    {
        public const int SampleRate = 22050;

        private readonly Dictionary<BgmTrackKind, AudioClip> _bgmCache = new Dictionary<BgmTrackKind, AudioClip>();
        private readonly Dictionary<AudioSfxCue, AudioClip> _sfxCache = new Dictionary<AudioSfxCue, AudioClip>();
        private readonly List<AudioClip> _ownedClips = new List<AudioClip>();

        public AudioClip GetBgmClip(BgmTrackKind track)
        {
            if (track == BgmTrackKind.None)
            {
                return null;
            }

            if (_bgmCache.TryGetValue(track, out AudioClip cached) && cached != null)
            {
                return cached;
            }

            float[] samples = GenerateBgmSamples(track, SampleRate);
            AudioClip clip = CreateClip($"ProcBgm_{track}", samples, SampleRate);
            _bgmCache[track] = clip;
            return clip;
        }

        public AudioClip GetSfxClip(AudioSfxCue cue)
        {
            if (cue == AudioSfxCue.None)
            {
                return null;
            }

            if (_sfxCache.TryGetValue(cue, out AudioClip cached) && cached != null)
            {
                return cached;
            }

            float[] samples = GenerateSfxSamples(cue, SampleRate);
            AudioClip clip = CreateClip($"ProcSfx_{cue}", samples, SampleRate);
            _sfxCache[cue] = clip;
            return clip;
        }

        public void Dispose()
        {
            for (int i = 0; i < _ownedClips.Count; i++)
            {
                if (_ownedClips[i] != null)
                {
                    if (Application.isPlaying)
                    {
                        UnityEngine.Object.Destroy(_ownedClips[i]);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(_ownedClips[i]);
                    }
                }
            }

            _ownedClips.Clear();
            _bgmCache.Clear();
            _sfxCache.Clear();
        }

        /// <summary>
        /// Pure deterministic PCM synthesis for BGM loops (testable without Unity audio hardware).
        /// </summary>
        public static float[] GenerateBgmSamples(BgmTrackKind track, int sampleRate = SampleRate)
        {
            switch (track)
            {
                case BgmTrackKind.Menu:
                    return SynthesizeMenuBgm(sampleRate);
                case BgmTrackKind.Boss:
                    return SynthesizeBossBgm(sampleRate);
                case BgmTrackKind.Battle:
                default:
                    return SynthesizeBattleBgm(sampleRate);
            }
        }

        /// <summary>
        /// Pure deterministic PCM synthesis for tactical SFX cues (testable without Unity audio hardware).
        /// </summary>
        public static float[] GenerateSfxSamples(AudioSfxCue cue, int sampleRate = SampleRate)
        {
            switch (cue)
            {
                case AudioSfxCue.UiClick:
                    return SynthesizeUiClick(sampleRate);
                case AudioSfxCue.Move:
                    return SynthesizeHexMove(sampleRate);
                case AudioSfxCue.AttackMelee:
                    return SynthesizeMeleeAttack(sampleRate);
                case AudioSfxCue.AttackBow:
                    return SynthesizeBowShot(sampleRate);
                case AudioSfxCue.AttackFlank:
                    return SynthesizeFlankStrike(sampleRate);
                case AudioSfxCue.AttackCounter:
                    return SynthesizeCounterParry(sampleRate);
                case AudioSfxCue.ShieldBlock:
                    return SynthesizeShieldBlock(sampleRate);
                case AudioSfxCue.SkillHeal:
                    return SynthesizeHealChime(sampleRate);
                case AudioSfxCue.SkillAttackBuff:
                    return SynthesizeAttackBuff(sampleRate);
                case AudioSfxCue.SkillWhirlwind:
                    return SynthesizeWhirlwind(sampleRate);
                case AudioSfxCue.SkillPiercingThrust:
                    return SynthesizePiercingThrust(sampleRate);
                case AudioSfxCue.SkillGuard:
                    return SynthesizeGuardAura(sampleRate);
                case AudioSfxCue.SkillRetreatShot:
                    return SynthesizeRetreatShot(sampleRate);
                case AudioSfxCue.SkillSiegeQuake:
                    return SynthesizeSiegeQuake(sampleRate);
                case AudioSfxCue.SkillStoneBarrage:
                    return SynthesizeStoneBarrage(sampleRate);
                case AudioSfxCue.SkillFireArrowVolley:
                    return SynthesizeFireArrowVolley(sampleRate);
                case AudioSfxCue.TurnEnd:
                    return SynthesizeTurnHorn(sampleRate);
                case AudioSfxCue.UnitDefeated:
                    return SynthesizeUnitDefeated(sampleRate);
                case AudioSfxCue.BossPhaseShift:
                    return SynthesizeBossPhaseHorn(sampleRate);
                case AudioSfxCue.Victory:
                    return SynthesizeVictoryFanfare(sampleRate);
                case AudioSfxCue.Defeat:
                    return SynthesizeDefeatCadence(sampleRate);
                case AudioSfxCue.SkillReady:
                    return SynthesizeSkillReadyChime(sampleRate);
                case AudioSfxCue.Error:
                default:
                    return SynthesizeErrorCue(sampleRate);
            }
        }

        private AudioClip CreateClip(string name, float[] samples, int sampleRate)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, stream: false);
            clip.SetData(samples, 0);
            _ownedClips.Add(clip);
            return clip;
        }

        // =====================================================================
        // SEAMLESS LOOPING MEDIEVAL BGM SYNTHESIZERS (WARM, NON-HARSH)
        // =====================================================================
        private static float[] SynthesizeMenuBgm(int sr)
        {
            // Calm medieval D Dorian harp/lute arpeggio over warm fifth pad (12.8s seamless loop)
            const float duration = 12.8f;
            int total = (int)(duration * sr);
            var buf = new float[total];

            // 32 steps @ 0.40s each = 12.8s
            float[] melodyHz =
            {
                293.66f, 349.23f, 440.00f, 523.25f, 440.00f, 392.00f, 349.23f, 329.63f,
                261.63f, 329.63f, 392.00f, 440.00f, 392.00f, 349.23f, 329.63f, 293.66f,
                233.08f, 293.66f, 349.23f, 440.00f, 392.00f, 349.23f, 329.63f, 261.63f,
                220.00f, 293.66f, 329.63f, 392.00f, 349.23f, 329.63f, 293.66f, 220.00f
            };
            float[] bassHz = { 146.83f, 130.81f, 116.54f, 110.00f }; // D3, C3, Bb2, A2

            const float stepDur = 0.40f;
            const float barDur = 3.20f;
            const double twoPi = Math.PI * 2.0;

            for (int i = 0; i < total; i++)
            {
                float t = (float)i / sr;
                int bar = Math.Min(3, (int)(t / barDur));
                float barT = t - bar * barDur;
                int step = Math.Min(melodyHz.Length - 1, (int)(t / stepDur));
                float noteT = t - step * stepDur;

                // Soft warm pad (fundamental + fifth + gentle octave)
                float fBass = bassHz[bar];
                float padEnv = SmoothWindow(barT, barDur, 0.25f, 0.25f);
                float pad = (float)(
                    Math.Sin(twoPi * fBass * t) * 0.55 +
                    Math.Sin(twoPi * fBass * 1.5f * t) * 0.28 +
                    Math.Sin(twoPi * fBass * 0.5f * t) * 0.25) * 0.12f * padEnv;

                // Plucked medieval harp note with soft harmonic decay
                float fMel = melodyHz[step];
                float pluckEnv = (float)(Math.Min(1.0, noteT / 0.015) * Math.Exp(-noteT * 5.2));
                float harp = (float)(
                    Math.Sin(twoPi * fMel * t) * 0.70 +
                    TriangleWave(fMel * 2f * t) * 0.16 +
                    Math.Sin(twoPi * fMel * 3f * t) * 0.05) * 0.19f * pluckEnv;

                buf[i] = SoftClip(pad + harp, 0.36f);
            }

            ApplyLoopCrossfade(buf, (int)(0.04f * sr));
            return buf;
        }

        private static float[] SynthesizeBattleBgm(int sr)
        {
            // Steady medieval tactical march (D minor, 9.6s seamless loop @ 0.30s per 8th note)
            const float duration = 9.6f;
            int total = (int)(duration * sr);
            var buf = new float[total];

            float[] ostinatoHz =
            {
                293.66f, 349.23f, 440.00f, 349.23f, 392.00f, 440.00f, 523.25f, 440.00f,
                233.08f, 293.66f, 349.23f, 293.66f, 349.23f, 392.00f, 440.00f, 349.23f,
                261.63f, 329.63f, 392.00f, 329.63f, 392.00f, 440.00f, 523.25f, 392.00f,
                293.66f, 329.63f, 349.23f, 440.00f, 392.00f, 349.23f, 329.63f, 293.66f
            };
            float[] bassHz = { 146.83f, 116.54f, 130.81f, 146.83f }; // Dm - Bb - C - Dm

            const float stepDur = 0.30f;
            const float barDur = 2.40f;
            const double twoPi = Math.PI * 2.0;

            for (int i = 0; i < total; i++)
            {
                float t = (float)i / sr;
                int bar = Math.Min(3, (int)(t / barDur));
                float barT = t - bar * barDur;
                int step = Math.Min(ostinatoHz.Length - 1, (int)(t / stepDur));
                float noteT = t - step * stepDur;

                // Soft low war-drum pulse on beats 0, 2, 4, 6
                float drum = 0f;
                if (step % 2 == 0)
                {
                    float pitchDrop = 92f * (float)Math.Exp(-noteT * 18.0) + 46f;
                    float drumEnv = (float)Math.Exp(-noteT * 14.0);
                    drum = (float)Math.Sin(twoPi * pitchDrop * noteT) * 0.14f * drumEnv;
                }

                // Warm horn/string fifth sustain
                float fBass = bassHz[bar];
                float padEnv = SmoothWindow(barT, barDur, 0.18f, 0.18f);
                float horn = (float)(
                    TriangleWave(fBass * t) * 0.50 +
                    Math.Sin(twoPi * fBass * 1.5f * t) * 0.32 +
                    Math.Sin(twoPi * fBass * 0.5f * t) * 0.25) * 0.13f * padEnv;

                // Crisp plucked tactical melody
                float fMel = ostinatoHz[step];
                float pluckEnv = (float)(Math.Min(1.0, noteT / 0.010) * Math.Exp(-noteT * 7.5));
                float lead = (float)(
                    TriangleWave(fMel * t) * 0.65 +
                    Math.Sin(twoPi * fMel * 2f * t) * 0.18) * 0.15f * pluckEnv;

                buf[i] = SoftClip(drum + horn + lead, 0.38f);
            }

            ApplyLoopCrossfade(buf, (int)(0.04f * sr));
            return buf;
        }

        private static float[] SynthesizeBossBgm(int sr)
        {
            // Solemn iron-citadel siege theme (8.0s seamless loop, deeper brass & timpani)
            const float duration = 8.0f;
            int total = (int)(duration * sr);
            var buf = new float[total];

            float[] ostinatoHz =
            {
                293.66f, 293.66f, 349.23f, 329.63f, 293.66f, 440.00f, 392.00f, 349.23f,
                261.63f, 261.63f, 329.63f, 293.66f, 261.63f, 392.00f, 349.23f, 329.63f,
                233.08f, 233.08f, 293.66f, 349.23f, 392.00f, 349.23f, 329.63f, 293.66f,
                220.00f, 277.18f, 329.63f, 440.00f, 392.00f, 349.23f, 329.63f, 277.18f
            };
            float[] bassHz = { 146.83f, 130.81f, 116.54f, 110.00f };

            const float stepDur = 0.25f;
            const float barDur = 2.00f;
            const double twoPi = Math.PI * 2.0;

            for (int i = 0; i < total; i++)
            {
                float t = (float)i / sr;
                int bar = Math.Min(3, (int)(t / barDur));
                float barT = t - bar * barDur;
                int step = Math.Min(ostinatoHz.Length - 1, (int)(t / stepDur));
                float noteT = t - step * stepDur;

                // Timpani march on strong beats
                float timpani = 0f;
                if (step % 2 == 0 || step % 8 == 7)
                {
                    float freq = 82f * (float)Math.Exp(-noteT * 16.0) + 42f;
                    float env = (float)Math.Exp(-noteT * 12.0);
                    timpani = (float)Math.Sin(twoPi * freq * noteT) * (step % 4 == 0 ? 0.19f : 0.11f) * env;
                }

                // Deep brass fifths
                float fBass = bassHz[bar];
                float padEnv = SmoothWindow(barT, barDur, 0.14f, 0.14f);
                float brass = (float)(
                    TriangleWave(fBass * 0.5f * t) * 0.45 +
                    TriangleWave(fBass * t) * 0.42 +
                    Math.Sin(twoPi * fBass * 1.5f * t) * 0.26) * 0.16f * padEnv;

                // Tense minor melodic pulse
                float fMel = ostinatoHz[step];
                float envMel = (float)(Math.Min(1.0, noteT / 0.008) * Math.Exp(-noteT * 8.5));
                float lead = (float)(
                    TriangleWave(fMel * t) * 0.62 +
                    Math.Sin(twoPi * fMel * 2f * t) * 0.22) * 0.16f * envMel;

                buf[i] = SoftClip(timpani + brass + lead, 0.40f);
            }

            ApplyLoopCrossfade(buf, (int)(0.04f * sr));
            return buf;
        }

        // =====================================================================
        // DISTINCT, PLEASANT TACTICAL SFX SYNTHESIZERS
        // =====================================================================
        private static float[] SynthesizeUiClick(int sr)
        {
            return GenerateTimedSamples(0.085f, sr, (t, dur, rng) =>
            {
                float env = (float)(Math.Min(1.0, t / 0.004) * Math.Exp(-t * 42.0));
                float tone = (float)(
                    Math.Sin(2.0 * Math.PI * 660.0 * t) * 0.65 +
                    Math.Sin(2.0 * Math.PI * 990.0 * t) * 0.35);
                return SoftClip(tone * env * 0.45f, 0.45f);
            });
        }

        private static float[] SynthesizeHexMove(int sr)
        {
            // Two soft muffled stone/boot footsteps
            return GenerateTimedSamples(0.24f, sr, (t, dur, rng) =>
            {
                float step1 = BootTap(t, 0.0f, 135f, rng);
                float step2 = BootTap(t, 0.11f, 155f, rng);
                return SoftClip((step1 + step2) * 0.55f, 0.48f);
            });
        }

        private static float BootTap(float t, float offset, float baseHz, uint rng)
        {
            float lt = t - offset;
            if (lt < 0f || lt > 0.11f)
            {
                return 0f;
            }

            float env = (float)(Math.Min(1.0, lt / 0.006) * Math.Exp(-lt * 34.0));
            float thud = (float)Math.Sin(2.0 * Math.PI * (baseHz * (1f - lt * 2.5f)) * lt) * 0.72f;
            float grit = (PseudoNoise(rng) * 0.28f) * (float)Math.Exp(-lt * 55.0);
            return (thud + grit) * env;
        }

        private static float[] SynthesizeMeleeAttack(int sr)
        {
            return GenerateTimedSamples(0.26f, sr, (t, dur, rng) =>
            {
                float impactEnv = (float)(Math.Min(1.0, t / 0.005) * Math.Exp(-t * 17.0));
                float thud = (float)Math.Sin(2.0 * Math.PI * (150.0 * Math.Exp(-t * 9.0) + 60.0) * t) * 0.50f;
                float steel = (float)(
                    Math.Sin(2.0 * Math.PI * 820.0 * t) * 0.26 +
                    Math.Sin(2.0 * Math.PI * 1245.0 * t) * 0.18 +
                    Math.Sin(2.0 * Math.PI * 1680.0 * t) * 0.10) * (float)Math.Exp(-t * 14.0);
                float slashNoise = PseudoNoise(rng) * 0.28f * (float)Math.Exp(-t * 28.0);
                return SoftClip((thud + steel + slashNoise) * impactEnv * 0.70f, 0.55f);
            });
        }

        private static float[] SynthesizeBowShot(int sr)
        {
            return GenerateTimedSamples(0.28f, sr, (t, dur, rng) =>
            {
                // Bowstring twang (0..0.10s) + airy arrow whistle (0.04..0.28s)
                float twangEnv = (float)(Math.Min(1.0, t / 0.004) * Math.Exp(-t * 24.0));
                float twang = (float)Math.Sin(2.0 * Math.PI * (240.0 + 180.0 * Math.Exp(-t * 30.0)) * t) * 0.45f * twangEnv;

                float wt = Math.Max(0f, t - 0.03f);
                float whooshEnv = t >= 0.03f ? (float)(Math.Sin(Math.Min(1.0, wt / 0.23) * Math.PI) * Math.Exp(-wt * 5.0)) : 0f;
                float whistleFreq = 1150f - wt * 1800f;
                float whistle = ((float)Math.Sin(2.0 * Math.PI * Math.Max(420f, whistleFreq) * wt) * 0.22f + PseudoNoise(rng) * 0.16f) * whooshEnv;
                return SoftClip((twang + whistle) * 0.72f, 0.52f);
            });
        }

        private static float[] SynthesizeFlankStrike(int sr)
        {
            // Punchy critical double-hit with bright harmonic steel resonance
            return GenerateTimedSamples(0.34f, sr, (t, dur, rng) =>
            {
                float hit1 = (float)(Math.Min(1.0, t / 0.004) * Math.Exp(-t * 16.0));
                float t2 = Math.Max(0f, t - 0.07f);
                float hit2 = t >= 0.07f ? (float)(Math.Min(1.0, t2 / 0.004) * Math.Exp(-t2 * 13.0)) : 0f;

                float punch = (float)Math.Sin(2.0 * Math.PI * (180.0 * Math.Exp(-t * 8.0) + 55.0) * t) * 0.55f * hit1;
                float chime = (float)(
                    Math.Sin(2.0 * Math.PI * 880.0 * t2) * 0.30 +
                    Math.Sin(2.0 * Math.PI * 1318.5 * t2) * 0.24 +
                    Math.Sin(2.0 * Math.PI * 1760.0 * t2) * 0.14) * hit2;
                float noise = PseudoNoise(rng) * 0.22f * (float)Math.Exp(-t * 24.0);
                return SoftClip((punch + chime + noise) * 0.72f, 0.56f);
            });
        }

        private static float[] SynthesizeCounterParry(int sr)
        {
            // Sharp metallic parry clink + swift riposte
            return GenerateTimedSamples(0.28f, sr, (t, dur, rng) =>
            {
                float env1 = (float)(Math.Min(1.0, t / 0.003) * Math.Exp(-t * 20.0));
                float parry = (float)(
                    Math.Sin(2.0 * Math.PI * 1380.0 * t) * 0.34 +
                    Math.Sin(2.0 * Math.PI * 2070.0 * t) * 0.20) * env1;

                float t2 = Math.Max(0f, t - 0.075f);
                float env2 = t >= 0.075f ? (float)(Math.Min(1.0, t2 / 0.004) * Math.Exp(-t2 * 18.0)) : 0f;
                float slash = ((float)Math.Sin(2.0 * Math.PI * 190.0 * t2) * 0.40f + PseudoNoise(rng) * 0.25f) * env2;
                return SoftClip((parry + slash) * 0.72f, 0.54f);
            });
        }

        private static float[] SynthesizeShieldBlock(int sr)
        {
            // Satisfying metallic shield deflect clang + bright crystalline absorb ring
            return GenerateTimedSamples(0.32f, sr, (t, dur, rng) =>
            {
                float env = (float)(Math.Min(1.0, t / 0.004) * Math.Exp(-t * 11.5));
                float clang = (float)(
                    Math.Sin(2.0 * Math.PI * 523.25 * t) * 0.38 +
                    Math.Sin(2.0 * Math.PI * 783.99 * t) * 0.32 +
                    Math.Sin(2.0 * Math.PI * 1567.98 * t) * 0.20);
                float thump = (float)Math.Sin(2.0 * Math.PI * 165.0 * t) * 0.32f * (float)Math.Exp(-t * 25.0);
                return SoftClip((clang * env + thump) * 0.68f, 0.54f);
            });
        }

        private static float[] SynthesizeHealChime(int sr)
        {
            // Ascending warm harp arpeggio C5 -> E5 -> G5 -> C6
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            return SynthesizeArpeggio(notes, stepSec: 0.095f, tailSec: 0.24f, sr, gain: 0.52f);
        }

        private static float[] SynthesizeAttackBuff(int sr)
        {
            // Heroic rising sword-focus chord D4 -> A4 -> D5
            float[] notes = { 293.66f, 440.00f, 587.33f };
            return SynthesizeArpeggio(notes, stepSec: 0.075f, tailSec: 0.22f, sr, gain: 0.54f);
        }

        private static float[] SynthesizeWhirlwind(int sr)
        {
            // Rotational sweeping whoosh + heavy dual-slash impact
            return GenerateTimedSamples(0.42f, sr, (t, dur, rng) =>
            {
                float env = (float)Math.Sin(Math.PI * (t / dur));
                float sweepHz = 220f + 420f * (float)Math.Sin(Math.PI * (t / dur));
                float spin = TriangleWave(sweepHz * t) * 0.32f * env;
                float air = PseudoNoise(rng) * 0.30f * env * (0.5f + 0.5f * (float)Math.Sin(2.0 * Math.PI * 9.0 * t));
                float thump = (float)Math.Sin(2.0 * Math.PI * 115.0 * t) * 0.36f * (float)Math.Exp(-Math.Abs(t - 0.16f) * 20.0);
                return SoftClip((spin + air + thump) * 0.72f, 0.55f);
            });
        }

        private static float[] SynthesizePiercingThrust(int sr)
        {
            // Fast linear lance zip + sharp impact chime
            return GenerateTimedSamples(0.34f, sr, (t, dur, rng) =>
            {
                float env = (float)(Math.Min(1.0, t / 0.006) * Math.Exp(-t * 10.5));
                float zipHz = 1400f - t * 2400f;
                float zip = TriangleWave(Math.Max(260f, zipHz) * t) * 0.38f * env;
                float steel = (float)Math.Sin(2.0 * Math.PI * 987.77 * t) * 0.26f * (float)Math.Exp(-t * 14.0);
                float air = PseudoNoise(rng) * 0.22f * (float)Math.Exp(-t * 18.0);
                return SoftClip((zip + steel + air) * 0.70f, 0.54f);
            });
        }

        private static float[] SynthesizeGuardAura(int sr)
        {
            // Deep resonant shield wall gong + protective harmonic chord (G3 + D4 + G4)
            return GenerateTimedSamples(0.48f, sr, (t, dur, rng) =>
            {
                float env = (float)(Math.Min(1.0, t / 0.012) * Math.Exp(-t * 6.5));
                float chord = (float)(
                    Math.Sin(2.0 * Math.PI * 196.00 * t) * 0.42 +
                    Math.Sin(2.0 * Math.PI * 293.66 * t) * 0.32 +
                    Math.Sin(2.0 * Math.PI * 392.00 * t) * 0.26 +
                    Math.Sin(2.0 * Math.PI * 783.99 * t) * 0.14 * Math.Exp(-t * 10.0));
                return SoftClip(chord * env * 0.62f, 0.52f);
            });
        }

        private static float[] SynthesizeRetreatShot(int sr)
        {
            // Quick bow snap + agile backward hop breeze
            return GenerateTimedSamples(0.36f, sr, (t, dur, rng) =>
            {
                float shotEnv = (float)(Math.Min(1.0, t / 0.004) * Math.Exp(-t * 22.0));
                float shot = (float)Math.Sin(2.0 * Math.PI * (340.0 + 160.0 * Math.Exp(-t * 28.0)) * t) * 0.45f * shotEnv;

                float ht = Math.Max(0f, t - 0.11f);
                float hopEnv = t >= 0.11f ? (float)(Math.Sin(Math.Min(1.0, ht / 0.23) * Math.PI)) : 0f;
                float hopTone = (float)Math.Sin(2.0 * Math.PI * (420f + ht * 720f) * ht) * 0.26f * hopEnv;
                float breeze = PseudoNoise(rng) * 0.14f * hopEnv;
                return SoftClip((shot + hopTone + breeze) * 0.70f, 0.52f);
            });
        }

        private static float[] SynthesizeSiegeQuake(int sr)
        {
            // Heavy boss seismic shockwave rumble + low brass impact
            return GenerateTimedSamples(0.58f, sr, (t, dur, rng) =>
            {
                float env = (float)(Math.Min(1.0, t / 0.015) * Math.Exp(-t * 5.2));
                float sub = (float)Math.Sin(2.0 * Math.PI * (88.0 * Math.Exp(-t * 4.0) + 38.0) * t) * 0.65f;
                float rumble = PseudoNoise(rng) * 0.30f * (float)Math.Exp(-t * 6.5);
                float clang = TriangleWave(146.83f * t) * 0.25f * (float)Math.Exp(-t * 9.0);
                return SoftClip((sub + rumble + clang) * env * 0.78f, 0.58f);
            });
        }

        private static float[] SynthesizeStoneBarrage(int sr)
        {
            // Staggered heavy stone impacts
            return GenerateTimedSamples(0.56f, sr, (t, dur, rng) =>
            {
                float b1 = BoulderThud(t, 0.00f, 82f, rng);
                float b2 = BoulderThud(t, 0.14f, 74f, rng);
                float b3 = BoulderThud(t, 0.27f, 68f, rng);
                return SoftClip((b1 + b2 + b3) * 0.65f, 0.56f);
            });
        }

        private static float BoulderThud(float t, float offset, float baseHz, uint rng)
        {
            float lt = t - offset;
            if (lt < 0f || lt > 0.28f)
            {
                return 0f;
            }

            float env = (float)(Math.Min(1.0, lt / 0.008) * Math.Exp(-lt * 11.0));
            float low = (float)Math.Sin(2.0 * Math.PI * (baseHz * (float)Math.Exp(-lt * 6.0) + 36.0) * lt) * 0.72f;
            float crumble = PseudoNoise(rng) * 0.34f * (float)Math.Exp(-lt * 14.0);
            return (low + crumble) * env;
        }

        private static float[] SynthesizeFireArrowVolley(int sr)
        {
            // Rapid cascade of 4 whistling fire arrows
            return GenerateTimedSamples(0.56f, sr, (t, dur, rng) =>
            {
                float sum = 0f;
                float[] offsets = { 0.00f, 0.09f, 0.18f, 0.27f };
                for (int i = 0; i < offsets.Length; i++)
                {
                    float lt = t - offsets[i];
                    if (lt >= 0f && lt <= 0.24f)
                    {
                        float env = (float)(Math.Min(1.0, lt / 0.010) * Math.Exp(-lt * 13.0));
                        float freq = (1280f - i * 80f) - lt * 2200f;
                        float arrow = (float)Math.Sin(2.0 * Math.PI * Math.Max(360f, freq) * lt) * 0.30f;
                        float flame = PseudoNoise(rng) * 0.24f * (float)Math.Exp(-lt * 10.0);
                        sum += (arrow + flame) * env;
                    }
                }

                return SoftClip(sum * 0.62f, 0.54f);
            });
        }

        private static float[] SynthesizeTurnHorn(int sr)
        {
            // Crisp two-note medieval tactical chime (D4 -> A4)
            float[] notes = { 293.66f, 440.00f };
            return SynthesizeArpeggio(notes, stepSec: 0.09f, tailSec: 0.20f, sr, gain: 0.44f);
        }

        private static float[] SynthesizeUnitDefeated(int sr)
        {
            return GenerateTimedSamples(0.36f, sr, (t, dur, rng) =>
            {
                float env = (float)(Math.Min(1.0, t / 0.010) * Math.Exp(-t * 7.5));
                float freq = 195f * (float)Math.Exp(-t * 3.8) + 65f;
                float tone = TriangleWave(freq * t) * 0.55f + (float)Math.Sin(2.0 * Math.PI * freq * 0.5f * t) * 0.35f;
                return SoftClip(tone * env * 0.64f, 0.52f);
            });
        }

        private static float[] SynthesizeBossPhaseHorn(int sr)
        {
            // Deep iron-citadel war horn chord
            return GenerateTimedSamples(0.76f, sr, (t, dur, rng) =>
            {
                float env = SmoothWindow(t, dur, 0.08f, 0.34f);
                float horn = (float)(
                    TriangleWave(110.00f * t) * 0.44 +
                    TriangleWave(164.81f * t) * 0.34 +
                    Math.Sin(2.0 * Math.PI * 220.00 * t) * 0.26 +
                    Math.Sin(2.0 * Math.PI * 55.00 * t) * 0.32);
                return SoftClip(horn * env * 0.62f, 0.54f);
            });
        }

        private static float[] SynthesizeVictoryFanfare(int sr)
        {
            // Triumphant medieval fanfare D4 -> F#4 -> A4 -> D5
            float[] notes = { 293.66f, 369.99f, 440.00f, 587.33f };
            return SynthesizeArpeggio(notes, stepSec: 0.14f, tailSec: 0.48f, sr, gain: 0.56f);
        }

        private static float[] SynthesizeDefeatCadence(int sr)
        {
            // Somber descending minor cadence D4 -> C4 -> Bb3 -> A3
            float[] notes = { 293.66f, 261.63f, 233.08f, 220.00f };
            return SynthesizeArpeggio(notes, stepSec: 0.18f, tailSec: 0.42f, sr, gain: 0.48f);
        }

        private static float[] SynthesizeSkillReadyChime(int sr)
        {
            // Bright, crisp two-note bronze bell + crystalline harmonic shimmer (A4 -> E5 -> A5)
            float[] notes = { 440.00f, 659.25f, 880.00f };
            return SynthesizeArpeggio(notes, stepSec: 0.068f, tailSec: 0.22f, sr, gain: 0.50f);
        }

        private static float[] SynthesizeErrorCue(int sr)
        {
            // Soft non-harsh low wooden double-tap
            return GenerateTimedSamples(0.18f, sr, (t, dur, rng) =>
            {
                float tap1 = (t < 0.08f)
                    ? (float)(Math.Sin(2.0 * Math.PI * 210.0 * t) * Math.Exp(-t * 36.0))
                    : 0f;
                float t2 = t - 0.085f;
                float tap2 = (t2 >= 0f && t2 < 0.09f)
                    ? (float)(Math.Sin(2.0 * Math.PI * 175.0 * t2) * Math.Exp(-t2 * 34.0))
                    : 0f;
                return SoftClip((tap1 + tap2) * 0.46f, 0.42f);
            });
        }

        // =====================================================================
        // DSP MATH HELPERS (DETERMINISTIC, ZERO ALLOCATION IN INNER LOOPS)
        // =====================================================================
        private static float[] SynthesizeArpeggio(float[] notesHz, float stepSec, float tailSec, int sr, float gain)
        {
            float totalDur = notesHz.Length * stepSec + tailSec;
            int total = Math.Max(1, (int)(totalDur * sr));
            var buf = new float[total];
            const double twoPi = Math.PI * 2.0;

            for (int n = 0; n < notesHz.Length; n++)
            {
                int startSample = (int)(n * stepSec * sr);
                float noteDur = (n == notesHz.Length - 1) ? (stepSec + tailSec) : (stepSec * 2.4f);
                int noteLen = Math.Min(total - startSample, (int)(noteDur * sr));
                float freq = notesHz[n];
                float decay = (n == notesHz.Length - 1) ? 4.2f : 7.5f;

                for (int k = 0; k < noteLen; k++)
                {
                    float lt = (float)k / sr;
                    float env = (float)(Math.Min(1.0, lt / 0.012) * Math.Exp(-lt * decay));
                    float val = (float)(
                        Math.Sin(twoPi * freq * lt) * 0.68 +
                        TriangleWave(freq * 2f * lt) * 0.18 +
                        Math.Sin(twoPi * freq * 1.5f * lt) * 0.10) * env;
                    buf[startSample + k] += val * gain * 0.55f;
                }
            }

            for (int i = 0; i < total; i++)
            {
                buf[i] = SoftClip(buf[i], gain);
            }

            return buf;
        }

        private static float[] GenerateTimedSamples(float durationSec, int sr, Func<float, float, uint, float> generator)
        {
            int total = Math.Max(1, (int)(durationSec * sr));
            var buf = new float[total];
            uint rng = 0x9E3779B9u;

            for (int i = 0; i < total; i++)
            {
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                buf[i] = generator((float)i / sr, durationSec, rng);
            }

            return buf;
        }

        private static float TriangleWave(float phaseCycles)
        {
            float frac = phaseCycles - (float)Math.Floor(phaseCycles);
            return 4f * Math.Abs(frac - 0.5f) - 1f;
        }

        private static float PseudoNoise(uint rng)
        {
            return ((rng & 0xFFFFu) / 32767.5f) - 1.0f;
        }

        private static float SmoothWindow(float t, float duration, float fadeIn, float fadeOut)
        {
            float a = fadeIn > 0f ? Math.Min(1f, t / fadeIn) : 1f;
            float b = fadeOut > 0f ? Math.Min(1f, Math.Max(0f, (duration - t) / fadeOut)) : 1f;
            return a * b;
        }

        private static float SoftClip(float sample, float maxAmplitude)
        {
            float clamped = (float)Math.Tanh(sample);
            return clamped * maxAmplitude;
        }

        private static void ApplyLoopCrossfade(float[] samples, int fadeSamples)
        {
            int n = Math.Min(fadeSamples, samples.Length / 4);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                int tailIdx = samples.Length - n + i;
                float blended = samples[i] * t + samples[tailIdx] * (1f - t);
                samples[i] = blended;
                samples[tailIdx] = blended * (1f - t) + samples[tailIdx] * t;
            }
        }
    }
}

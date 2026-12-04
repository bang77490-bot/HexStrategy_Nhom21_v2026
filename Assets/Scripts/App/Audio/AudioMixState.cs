using System;
using HexStrategy.Core.Entities;

namespace HexStrategy.App.Audio
{
    public enum BgmTrackKind
    {
        None = 0,
        Menu = 1,
        Battle = 2,
        Boss = 3
    }

    public enum AudioSfxCue
    {
        None = 0,
        UiClick = 1,
        Move = 2,
        AttackMelee = 3,
        AttackBow = 4,
        AttackFlank = 5,
        AttackCounter = 6,
        ShieldBlock = 7,
        SkillHeal = 8,
        SkillAttackBuff = 9,
        SkillWhirlwind = 10,
        SkillPiercingThrust = 11,
        SkillGuard = 12,
        SkillRetreatShot = 13,
        SkillSiegeQuake = 14,
        SkillStoneBarrage = 15,
        SkillFireArrowVolley = 16,
        TurnEnd = 17,
        UnitDefeated = 18,
        BossPhaseShift = 19,
        Victory = 20,
        Defeat = 21,
        Error = 22,
        SkillReady = 23
    }

    /// <summary>
    /// Encapsulates BGM/SFX volume, mute flags, and pause ducking invariants for AudioController.
    /// Keeps state clamping and mute synchronization deterministic and cleanly testable.
    /// </summary>
    public sealed class AudioMixState
    {
        public const float DefaultBgmVolume = 0.55f;
        public const float DefaultSfxVolume = 0.80f;
        public const float PauseDuckFactor = 0.42f;

        private float _bgmVolume;
        private float _sfxVolume;
        private bool _isBgmMuted;
        private bool _isSfxMuted;
        private bool _isPausedDucked;

        public AudioMixState(
            float bgmVolume = DefaultBgmVolume,
            float sfxVolume = DefaultSfxVolume,
            bool isBgmMuted = false,
            bool isSfxMuted = false)
        {
            _bgmVolume = Clamp01(bgmVolume);
            _sfxVolume = Clamp01(sfxVolume);
            _isBgmMuted = isBgmMuted;
            _isSfxMuted = isSfxMuted;
            _isPausedDucked = false;
        }

        public float BgmVolume => _bgmVolume;
        public float SfxVolume => _sfxVolume;
        public bool IsBgmMuted => _isBgmMuted;
        public bool IsSfxMuted => _isSfxMuted;
        public bool IsPausedDucked => _isPausedDucked;
        public bool IsAllMuted => _isBgmMuted && _isSfxMuted;
        public bool IsPartiallyMuted => _isBgmMuted != _isSfxMuted;

        public float EffectiveBgmVolume => _isBgmMuted
            ? 0f
            : _bgmVolume * (_isPausedDucked ? PauseDuckFactor : 1.0f);

        public float EffectiveSfxVolume => _isSfxMuted ? 0f : _sfxVolume;

        public void SetBgmVolume(float volume)
        {
            _bgmVolume = Clamp01(volume);
        }

        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Clamp01(volume);
        }

        public void SetBgmMuted(bool muted)
        {
            _isBgmMuted = muted;
        }

        public void SetSfxMuted(bool muted)
        {
            _isSfxMuted = muted;
        }

        public void ToggleBgmMute()
        {
            _isBgmMuted = !_isBgmMuted;
        }

        public void ToggleSfxMute()
        {
            _isSfxMuted = !_isSfxMuted;
        }

        /// <summary>
        /// Toggles master mute synchronously for both BGM and SFX:
        /// if both are already muted, unmutes both; otherwise mutes both.
        /// </summary>
        public bool ToggleAllMute()
        {
            bool nextMuted = !IsAllMuted;
            _isBgmMuted = nextMuted;
            _isSfxMuted = nextMuted;
            return nextMuted;
        }

        public void SetPausedDucked(bool ducked)
        {
            _isPausedDucked = ducked;
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value <= 0f)
            {
                return 0f;
            }

            return value >= 1f ? 1f : value;
        }
    }

    /// <summary>
    /// Stateless mapper translating Core domain observer events into presentation AudioSfxCue values.
    /// Contains ZERO gameplay rules.
    /// </summary>
    public static class AudioCueResolver
    {
        public static AudioSfxCue ResolveDamageCue(
            int damage,
            bool isCounter,
            bool isFlanking,
            WeaponType? attackerWeapon)
        {
            if (damage <= 0)
            {
                return AudioSfxCue.ShieldBlock;
            }

            if (isCounter)
            {
                return AudioSfxCue.AttackCounter;
            }

            if (isFlanking)
            {
                return AudioSfxCue.AttackFlank;
            }

            if (attackerWeapon == WeaponType.Bow)
            {
                return AudioSfxCue.AttackBow;
            }

            return AudioSfxCue.AttackMelee;
        }

        public static AudioSfxCue ResolveSkillCue(SkillType skillType)
        {
            switch (skillType)
            {
                case SkillType.Heal:
                    return AudioSfxCue.SkillHeal;
                case SkillType.AttackBuff:
                    return AudioSfxCue.SkillAttackBuff;
                case SkillType.Whirlwind:
                    return AudioSfxCue.SkillWhirlwind;
                case SkillType.PiercingThrust:
                    return AudioSfxCue.SkillPiercingThrust;
                case SkillType.Guard:
                    return AudioSfxCue.SkillGuard;
                case SkillType.RetreatShot:
                    return AudioSfxCue.SkillRetreatShot;
                case SkillType.SiegeQuake:
                    return AudioSfxCue.SkillSiegeQuake;
                case SkillType.StoneBarrage:
                    return AudioSfxCue.SkillStoneBarrage;
                case SkillType.FireArrowVolley:
                    return AudioSfxCue.SkillFireArrowVolley;
                default:
                    return AudioSfxCue.UiClick;
            }
        }

        public static AudioSfxCue ResolveTurnCue(int round, TurnPhase phase)
        {
            switch (phase)
            {
                case TurnPhase.PlayerPhase:
                case TurnPhase.EnemyPhase:
                    return AudioSfxCue.TurnEnd;
                default:
                    return AudioSfxCue.None;
            }
        }

        public static AudioSfxCue ResolveBattleOutcomeCue(BattleOutcome outcome)
        {
            switch (outcome)
            {
                case BattleOutcome.Victory:
                    return AudioSfxCue.Victory;
                case BattleOutcome.Defeat:
                    return AudioSfxCue.Defeat;
                default:
                    return AudioSfxCue.None;
            }
        }
    }
}

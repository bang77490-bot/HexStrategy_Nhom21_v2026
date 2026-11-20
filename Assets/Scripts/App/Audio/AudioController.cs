using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;

namespace HexStrategy.App.Audio
{
    /// <summary>
    /// Thin Audio Adapter implementing IGameObserver (App layer only — zero domain rules).
    /// Supports optional Inspector AudioClips for every BGM/SFX slot and seamlessly falls back
    /// to warm synthesized procedural AudioClips when any slot is unassigned.
    /// Synchronizes volume, mute, and pause-ducking cleanly across Menu, SquadPrep, Battle, Pause, Replay, and Load.
    /// </summary>
    public sealed class AudioController : MonoBehaviour, IGameObserver
    {
        private const string BgmVolumePrefKey = "IronHex_BgmVolume";
        private const string SfxVolumePrefKey = "IronHex_SfxVolume";
        private const string BgmMutedPrefKey = "IronHex_BgmMuted";
        private const string SfxMutedPrefKey = "IronHex_SfxMuted";

        [Header("Audio Sources")]
        [SerializeField] private AudioSource _bgmSource;
        [SerializeField] private AudioSource _sfxSource;

        [Header("Procedural Fallback")]
        [Tooltip("Tự động sinh BGM & SFX tổng hợp dễ nghe cho mọi khe chưa gán file AudioClip ngoài.")]
        [SerializeField] private bool _useProceduralFallback = true;

        [Header("Optional BGM Clips (Để trống sẽ dùng nhạc tổng hợp)")]
        [Tooltip("Nhạc nền Menu chính & Chuẩn bị đội hình.")]
        [SerializeField] private AudioClip _bgmMenu;
        [Tooltip("Nhạc nền chiến đấu cho các màn thường.")]
        [SerializeField] private AudioClip _bgmBattle;
        [Tooltip("Nhạc nền trận Boss (Màn 7). Nếu trống sẽ ưu tiên Battle BGM hoặc nhạc Boss tổng hợp.")]
        [SerializeField] private AudioClip _bgmBoss;

        [Header("Optional UI & Turn SFX")]
        [SerializeField] private AudioClip _sfxUiClick;
        [SerializeField] private AudioClip _sfxMove;
        [SerializeField] private AudioClip _sfxTurnEnd;
        [SerializeField] private AudioClip _sfxError;

        [Header("Optional Combat SFX")]
        [SerializeField] private AudioClip _sfxAttackMelee;
        [SerializeField] private AudioClip _sfxAttackBow;
        [SerializeField] private AudioClip _sfxAttackFlank;
        [SerializeField] private AudioClip _sfxAttackCounter;
        [SerializeField] private AudioClip _sfxShieldBlock;
        [SerializeField] private AudioClip _sfxUnitDefeated;

        [Header("Optional Skill SFX (Skill 1 + Skill 2 + Chiến thuật)")]
        [SerializeField] private AudioClip _sfxSkillHeal;
        [SerializeField] private AudioClip _sfxSkillGuard;
        [SerializeField] private AudioClip _sfxSkillPush;
        [SerializeField] private AudioClip _sfxSkillAttackBuff;
        [SerializeField] private AudioClip _sfxSkillWhirlwind;
        [SerializeField] private AudioClip _sfxSkillPiercingThrust;
        [SerializeField] private AudioClip _sfxSkillRetreatShot;
        [SerializeField] private AudioClip _sfxSkillSiegeQuake;
        [SerializeField] private AudioClip _sfxSkillStoneBarrage;
        [SerializeField] private AudioClip _sfxSkillFireArrowVolley;

        [Header("Optional Outcome & Boss SFX")]
        [SerializeField] private AudioClip _sfxBossPhaseShift;
        [SerializeField] private AudioClip _sfxVictory;
        [SerializeField] private AudioClip _sfxDefeat;

        private readonly AudioMixState _mixState = new AudioMixState();
        private ProceduralAudioClipFactory _proceduralFactory;
        private Func<string, WeaponType?> _weaponLookup;
        private BgmTrackKind _activeBgmTrack = BgmTrackKind.None;
        private AudioSfxCue _lastPlayedCue = AudioSfxCue.None;
        private int _lastSfxFrame = -1;
        private int _sfxPlayCount;
        private bool _persistPreferences = true;

        public event Action<bool, bool> OnAudioStateChanged;

        public float BgmVolume => _mixState.BgmVolume;
        public float SfxVolume => _mixState.SfxVolume;
        public float EffectiveBgmVolume => _mixState.EffectiveBgmVolume;
        public float EffectiveSfxVolume => _mixState.EffectiveSfxVolume;
        public bool IsBgmMuted => _mixState.IsBgmMuted;
        public bool IsSfxMuted => _mixState.IsSfxMuted;
        public bool IsAllMuted => _mixState.IsAllMuted;
        public bool IsPausedDucked => _mixState.IsPausedDucked;
        public BgmTrackKind ActiveBgmTrack => _activeBgmTrack;
        public AudioSfxCue LastPlayedCue => _lastPlayedCue;
        public int SfxPlayCount => _sfxPlayCount;

        private void Awake()
        {
            EnsureAudioSources();
            if (_persistPreferences)
            {
                LoadAudioPreferences();
            }

            ApplyAudioSettings();
        }

        private void OnDestroy()
        {
            if (_proceduralFactory != null)
            {
                _proceduralFactory.Dispose();
                _proceduralFactory = null;
            }
        }

        public void SetPersistenceEnabled(bool enabled)
        {
            _persistPreferences = enabled;
        }

        public void BindWeaponLookup(Func<string, WeaponType?> weaponLookup)
        {
            _weaponLookup = weaponLookup;
        }

        public void SetBgmVolume(float volume)
        {
            _mixState.SetBgmVolume(volume);
            ApplyAudioSettings();
            SaveAudioPreferences();
            NotifyAudioStateChanged();
        }

        public void SetSfxVolume(float volume)
        {
            _mixState.SetSfxVolume(volume);
            ApplyAudioSettings();
            SaveAudioPreferences();
            NotifyAudioStateChanged();
        }

        public void SetBgmMuted(bool muted)
        {
            _mixState.SetBgmMuted(muted);
            ApplyAudioSettings();
            SaveAudioPreferences();
            NotifyAudioStateChanged();
        }

        public void SetSfxMuted(bool muted)
        {
            _mixState.SetSfxMuted(muted);
            ApplyAudioSettings();
            SaveAudioPreferences();
            NotifyAudioStateChanged();
        }

        public void ToggleBgmMute()
        {
            _mixState.ToggleBgmMute();
            ApplyAudioSettings();
            SaveAudioPreferences();
            NotifyAudioStateChanged();
        }

        public void ToggleSfxMute()
        {
            _mixState.ToggleSfxMute();
            ApplyAudioSettings();
            SaveAudioPreferences();
            NotifyAudioStateChanged();
        }

        public bool ToggleAllMute()
        {
            bool nextMuted = _mixState.ToggleAllMute();
            ApplyAudioSettings();
            SaveAudioPreferences();
            NotifyAudioStateChanged();
            return nextMuted;
        }

        public void SetPausedDucking(bool paused)
        {
            _mixState.SetPausedDucked(paused);
            ApplyAudioSettings();
        }

        public void PlayMenuBgm()
        {
            _mixState.SetPausedDucked(false);
            PlayBgmTrack(BgmTrackKind.Menu);
        }

        public void PlayBattleBgm(bool isBossLevel)
        {
            _mixState.SetPausedDucked(false);
            PlayBgmTrack(isBossLevel ? BgmTrackKind.Boss : BgmTrackKind.Battle);
        }

        public void StopBgm()
        {
            _activeBgmTrack = BgmTrackKind.None;
            if (_bgmSource != null && _bgmSource.isPlaying)
            {
                _bgmSource.Stop();
            }
        }

        public void PlayUiClick()
        {
            PlaySfxCue(AudioSfxCue.UiClick);
        }

        public void PlayErrorCue()
        {
            PlaySfxCue(AudioSfxCue.Error);
        }

        public void PlayTurnTransitionCue()
        {
            PlaySfxCue(AudioSfxCue.TurnEnd);
        }

        // --- IGameObserver Implementation ---
        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            PlaySfxCue(AudioSfxCue.Move);
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            WeaponType? attackerWeapon = _weaponLookup != null ? _weaponLookup(attackerId) : null;
            AudioSfxCue cue = AudioCueResolver.ResolveDamageCue(damage, isCounter, isFlanking, attackerWeapon);
            PlaySfxCue(cue);
        }

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
            AudioSfxCue cue = AudioCueResolver.ResolveSkillCue(skillType);
            PlaySfxCue(cue);
        }

        public void OnUnitDefeated(string unitId)
        {
            PlaySfxCue(AudioSfxCue.UnitDefeated);
        }

        public void OnBossPhaseChanged(string bossId)
        {
            PlayBgmTrack(BgmTrackKind.Boss);
            PlaySfxCue(AudioSfxCue.BossPhaseShift);
        }

        public void OnTurnChanged(int round, TurnPhase phase)
        {
            AudioSfxCue cue = AudioCueResolver.ResolveTurnCue(round, phase);
            if (cue != AudioSfxCue.None)
            {
                PlaySfxCue(cue);
            }
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            _mixState.SetPausedDucked(false);
            ApplyAudioSettings();
            AudioSfxCue cue = AudioCueResolver.ResolveBattleOutcomeCue(outcome);
            if (cue != AudioSfxCue.None)
            {
                PlaySfxCue(cue);
            }
        }

        public AudioClip ResolveBgmClip(BgmTrackKind track)
        {
            if (track == BgmTrackKind.None)
            {
                return null;
            }

            AudioClip assigned = GetAssignedBgmClip(track);
            if (assigned != null)
            {
                return assigned;
            }

            if (track == BgmTrackKind.Boss && _bgmBattle != null)
            {
                return _bgmBattle;
            }

            return _useProceduralFallback ? EnsureProceduralFactory().GetBgmClip(track) : null;
        }

        public AudioClip ResolveSfxClip(AudioSfxCue cue)
        {
            if (cue == AudioSfxCue.None)
            {
                return null;
            }

            AudioClip assigned = GetAssignedSfxClip(cue);
            if (assigned != null)
            {
                return assigned;
            }

            return _useProceduralFallback ? EnsureProceduralFactory().GetSfxClip(cue) : null;
        }

        private void PlayBgmTrack(BgmTrackKind track)
        {
            EnsureAudioSources();
            AudioClip clip = ResolveBgmClip(track);
            if (clip == null)
            {
                return;
            }

            // Avoid restarting seamlessly looping BGM when switching Menu <-> SquadPrep or re-confirming same track
            if (_activeBgmTrack == track && _bgmSource.clip == clip && _bgmSource.isPlaying)
            {
                ApplyAudioSettings();
                return;
            }

            _activeBgmTrack = track;
            _bgmSource.Stop();
            _bgmSource.clip = clip;
            _bgmSource.loop = true;
            ApplyAudioSettings();
            _bgmSource.Play();
        }

        private void PlaySfxCue(AudioSfxCue cue)
        {
            if (cue == AudioSfxCue.None)
            {
                return;
            }

            EnsureAudioSources();

            // Prevent stacking identical SFX multiple times on the exact same frame (e.g., AoE hitting 4 units simultaneously)
            int currentFrame = Time.frameCount;
            if (Application.isPlaying && currentFrame == _lastSfxFrame && cue == _lastPlayedCue)
            {
                return;
            }

            _lastPlayedCue = cue;
            _lastSfxFrame = currentFrame;

            if (_mixState.IsSfxMuted || _mixState.EffectiveSfxVolume <= 0.001f)
            {
                return;
            }

            AudioClip clip = ResolveSfxClip(cue);
            if (clip == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, _mixState.EffectiveSfxVolume);
            _sfxPlayCount++;
        }

        private AudioClip GetAssignedBgmClip(BgmTrackKind track)
        {
            switch (track)
            {
                case BgmTrackKind.Menu: return _bgmMenu;
                case BgmTrackKind.Battle: return _bgmBattle;
                case BgmTrackKind.Boss: return _bgmBoss;
                default: return null;
            }
        }

        private AudioClip GetAssignedSfxClip(AudioSfxCue cue)
        {
            switch (cue)
            {
                case AudioSfxCue.UiClick: return _sfxUiClick;
                case AudioSfxCue.Move: return _sfxMove;
                case AudioSfxCue.AttackMelee: return _sfxAttackMelee;
                case AudioSfxCue.AttackBow: return _sfxAttackBow;
                case AudioSfxCue.AttackFlank: return _sfxAttackFlank != null ? _sfxAttackFlank : _sfxAttackMelee;
                case AudioSfxCue.AttackCounter: return _sfxAttackCounter != null ? _sfxAttackCounter : _sfxAttackMelee;
                case AudioSfxCue.ShieldBlock: return _sfxShieldBlock != null ? _sfxShieldBlock : _sfxSkillGuard;
                case AudioSfxCue.SkillHeal: return _sfxSkillHeal;
                case AudioSfxCue.SkillAttackBuff: return _sfxSkillAttackBuff != null ? _sfxSkillAttackBuff : _sfxSkillPush;
                case AudioSfxCue.SkillWhirlwind: return _sfxSkillWhirlwind != null ? _sfxSkillWhirlwind : _sfxSkillPush;
                case AudioSfxCue.SkillPiercingThrust: return _sfxSkillPiercingThrust != null ? _sfxSkillPiercingThrust : _sfxSkillPush;
                case AudioSfxCue.SkillGuard: return _sfxSkillGuard;
                case AudioSfxCue.SkillRetreatShot: return _sfxSkillRetreatShot != null ? _sfxSkillRetreatShot : _sfxAttackBow;
                case AudioSfxCue.SkillSiegeQuake: return _sfxSkillSiegeQuake != null ? _sfxSkillSiegeQuake : _sfxSkillPush;
                case AudioSfxCue.SkillStoneBarrage: return _sfxSkillStoneBarrage != null ? _sfxSkillStoneBarrage : _sfxSkillPush;
                case AudioSfxCue.SkillFireArrowVolley: return _sfxSkillFireArrowVolley != null ? _sfxSkillFireArrowVolley : _sfxAttackBow;
                case AudioSfxCue.TurnEnd: return _sfxTurnEnd;
                case AudioSfxCue.UnitDefeated: return _sfxUnitDefeated;
                case AudioSfxCue.BossPhaseShift: return _sfxBossPhaseShift;
                case AudioSfxCue.Victory: return _sfxVictory;
                case AudioSfxCue.Defeat: return _sfxDefeat;
                case AudioSfxCue.Error: return _sfxError;
                default: return null;
            }
        }

        private ProceduralAudioClipFactory EnsureProceduralFactory()
        {
            if (_proceduralFactory == null)
            {
                _proceduralFactory = new ProceduralAudioClipFactory();
            }

            return _proceduralFactory;
        }

        private void EnsureAudioSources()
        {
            if (_bgmSource == null)
            {
                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.loop = true;
                _bgmSource.playOnAwake = false;
                _bgmSource.spatialBlend = 0f;
            }

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.loop = false;
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;
            }
        }

        private void ApplyAudioSettings()
        {
            if (_bgmSource != null)
            {
                _bgmSource.volume = _mixState.EffectiveBgmVolume;
                _bgmSource.mute = _mixState.IsBgmMuted;
            }

            if (_sfxSource != null)
            {
                _sfxSource.volume = _mixState.EffectiveSfxVolume;
                _sfxSource.mute = _mixState.IsSfxMuted;
            }
        }

        private void NotifyAudioStateChanged()
        {
            OnAudioStateChanged?.Invoke(_mixState.IsBgmMuted, _mixState.IsSfxMuted);
        }

        private void LoadAudioPreferences()
        {
            _mixState.SetBgmVolume(PlayerPrefs.GetFloat(BgmVolumePrefKey, AudioMixState.DefaultBgmVolume));
            _mixState.SetSfxVolume(PlayerPrefs.GetFloat(SfxVolumePrefKey, AudioMixState.DefaultSfxVolume));
            _mixState.SetBgmMuted(PlayerPrefs.GetInt(BgmMutedPrefKey, 0) == 1);
            _mixState.SetSfxMuted(PlayerPrefs.GetInt(SfxMutedPrefKey, 0) == 1);
        }

        private void SaveAudioPreferences()
        {
            if (!_persistPreferences)
            {
                return;
            }

            PlayerPrefs.SetFloat(BgmVolumePrefKey, _mixState.BgmVolume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _mixState.SfxVolume);
            PlayerPrefs.SetInt(BgmMutedPrefKey, _mixState.IsBgmMuted ? 1 : 0);
            PlayerPrefs.SetInt(SfxMutedPrefKey, _mixState.IsSfxMuted ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}

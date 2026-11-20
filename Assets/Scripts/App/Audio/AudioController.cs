using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;

namespace HexStrategy.App.Audio
{
    /// <summary>
    /// Thin Audio Adapter implementing IGameObserver.
    /// Separates BGM and SFX AudioSources, supports mute & volume toggles persisted to PlayerPrefs,
    /// and triggers >= 8 distinct SFX cues strictly from Core observer events.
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

        [Header("BGM Clips")]
        [SerializeField] private AudioClip _bgmMenu;
        [SerializeField] private AudioClip _bgmBattle;
        [SerializeField] private AudioClip _bgmBoss;

        [Header("SFX Clips (>= 3 required)")]
        [SerializeField] private AudioClip _sfxUiClick;
        [SerializeField] private AudioClip _sfxMove;
        [SerializeField] private AudioClip _sfxAttackMelee;
        [SerializeField] private AudioClip _sfxAttackBow;
        [SerializeField] private AudioClip _sfxSkillPush;
        [SerializeField] private AudioClip _sfxSkillGuard;
        [SerializeField] private AudioClip _sfxSkillHeal;
        [SerializeField] private AudioClip _sfxVictory;
        [SerializeField] private AudioClip _sfxDefeat;
        [SerializeField] private AudioClip _sfxError;

        private float _bgmVolume = 0.65f;
        private float _sfxVolume = 0.85f;
        private bool _isBgmMuted;
        private bool _isSfxMuted;
        private Func<string, WeaponType?> _weaponLookup;

        public float BgmVolume => _bgmVolume;
        public float SfxVolume => _sfxVolume;
        public bool IsBgmMuted => _isBgmMuted;
        public bool IsSfxMuted => _isSfxMuted;

        private void Awake()
        {
            EnsureAudioSources();
            LoadAudioPreferences();
            ApplyAudioSettings();
        }

        public void BindWeaponLookup(Func<string, WeaponType?> weaponLookup)
        {
            _weaponLookup = weaponLookup;
        }

        public void SetBgmVolume(float volume)
        {
            _bgmVolume = Mathf.Clamp01(volume);
            ApplyAudioSettings();
            SaveAudioPreferences();
        }

        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            ApplyAudioSettings();
            SaveAudioPreferences();
        }

        public void SetBgmMuted(bool muted)
        {
            _isBgmMuted = muted;
            ApplyAudioSettings();
            SaveAudioPreferences();
        }

        public void SetSfxMuted(bool muted)
        {
            _isSfxMuted = muted;
            ApplyAudioSettings();
            SaveAudioPreferences();
        }

        public void ToggleBgmMute()
        {
            SetBgmMuted(!_isBgmMuted);
        }

        public void ToggleSfxMute()
        {
            SetSfxMuted(!_isSfxMuted);
        }

        public void PlayMenuBgm()
        {
            PlayBgmClip(_bgmMenu);
        }

        public void PlayBattleBgm(bool isBossLevel)
        {
            PlayBgmClip(isBossLevel ? (_bgmBoss != null ? _bgmBoss : _bgmBattle) : _bgmBattle);
        }

        public void PlayUiClick()
        {
            PlaySfxClip(_sfxUiClick);
        }

        public void PlayErrorCue()
        {
            PlaySfxClip(_sfxError != null ? _sfxError : _sfxUiClick);
        }

        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            PlaySfxClip(_sfxMove);
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            WeaponType? attackerWeapon = _weaponLookup != null ? _weaponLookup(attackerId) : null;
            if (attackerWeapon == WeaponType.Bow && _sfxAttackBow != null)
            {
                PlaySfxClip(_sfxAttackBow);
            }
            else
            {
                PlaySfxClip(_sfxAttackMelee);
            }
        }

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
            switch (skillType)
            {
                case SkillType.Heal:
                    PlaySfxClip(_sfxSkillHeal);
                    break;
                case SkillType.Guard:
                    PlaySfxClip(_sfxSkillGuard);
                    break;
                case SkillType.RetreatShot:
                case SkillType.FireArrowVolley:
                    PlaySfxClip(_sfxAttackBow != null ? _sfxAttackBow : _sfxSkillPush);
                    break;
                case SkillType.Whirlwind:
                case SkillType.PiercingThrust:
                case SkillType.AttackBuff:
                case SkillType.SiegeQuake:
                case SkillType.StoneBarrage:
                    PlaySfxClip(_sfxSkillPush);
                    break;
            }
        }

        public void OnUnitDefeated(string unitId)
        {
            PlaySfxClip(_sfxAttackMelee);
        }

        public void OnBossPhaseChanged(string bossId)
        {
            if (_bgmBoss != null)
            {
                PlayBgmClip(_bgmBoss);
            }

            PlaySfxClip(_sfxSkillGuard != null ? _sfxSkillGuard : _sfxSkillPush);
        }

        public void OnTurnChanged(int round, TurnPhase phase)
        {
            if (phase == TurnPhase.PlayerPhase && round > 1)
            {
                PlaySfxClip(_sfxUiClick);
            }
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            if (outcome == BattleOutcome.Victory)
            {
                PlaySfxClip(_sfxVictory);
            }
            else if (outcome == BattleOutcome.Defeat)
            {
                PlaySfxClip(_sfxDefeat);
            }
        }

        private void EnsureAudioSources()
        {
            if (_bgmSource == null)
            {
                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.loop = true;
                _bgmSource.playOnAwake = false;
            }

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.loop = false;
                _sfxSource.playOnAwake = false;
            }
        }

        private void PlayBgmClip(AudioClip clip)
        {
            EnsureAudioSources();
            if (clip == null)
            {
                return;
            }

            if (_bgmSource.clip == clip && _bgmSource.isPlaying)
            {
                return;
            }

            _bgmSource.clip = clip;
            _bgmSource.loop = true;
            ApplyAudioSettings();
            _bgmSource.Play();
        }

        private void PlaySfxClip(AudioClip clip)
        {
            EnsureAudioSources();
            if (_isSfxMuted || _sfxVolume <= 0.001f || clip == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, _sfxVolume);
        }

        private void ApplyAudioSettings()
        {
            if (_bgmSource != null)
            {
                _bgmSource.volume = _bgmVolume;
                _bgmSource.mute = _isBgmMuted;
            }

            if (_sfxSource != null)
            {
                _sfxSource.volume = _sfxVolume;
                _sfxSource.mute = _isSfxMuted;
            }
        }

        private void LoadAudioPreferences()
        {
            _bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumePrefKey, _bgmVolume));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, _sfxVolume));
            _isBgmMuted = PlayerPrefs.GetInt(BgmMutedPrefKey, 0) == 1;
            _isSfxMuted = PlayerPrefs.GetInt(SfxMutedPrefKey, 0) == 1;
        }

        private void SaveAudioPreferences()
        {
            PlayerPrefs.SetFloat(BgmVolumePrefKey, _bgmVolume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolume);
            PlayerPrefs.SetInt(BgmMutedPrefKey, _isBgmMuted ? 1 : 0);
            PlayerPrefs.SetInt(SfxMutedPrefKey, _isSfxMuted ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}

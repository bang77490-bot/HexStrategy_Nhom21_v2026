using System;
using HexStrategy.App.Audio;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Coordinates Settings modal presentation, difficulty switching, unlock code redemption feedback,
    /// and BGM/SFX audio controls between HudView, AudioController, and CampaignProgressionService.
    /// </summary>
    public sealed class AppSettingsAndAudioCoordinator
    {
        private readonly CampaignProgressionService _progressionService;
        private readonly BalanceConfig _balanceConfig;
        private readonly Func<HudView> _hudProvider;
        private readonly Func<AudioController> _audioProvider;

        public AppSettingsAndAudioCoordinator(
            CampaignProgressionService progressionService,
            BalanceConfig balanceConfig,
            Func<HudView> hudProvider,
            Func<AudioController> audioProvider)
        {
            _progressionService = progressionService ?? throw new ArgumentNullException(nameof(progressionService));
            _balanceConfig = balanceConfig ?? throw new ArgumentNullException(nameof(balanceConfig));
            _hudProvider = hudProvider;
            _audioProvider = audioProvider;
        }

        public void OpenSettingsMenu()
        {
            AudioController audio = _audioProvider?.Invoke();
            float bgmVolume = audio != null ? audio.BgmVolume : 0.55f;
            float sfxVolume = audio != null ? audio.SfxVolume : 0.80f;
            _hudProvider?.Invoke()?.ShowSettingsModal(
                bgmVolume,
                sfxVolume,
                _progressionService.UnlockedLevelIndex,
                _progressionService.CurrentDifficulty);
        }

        public void CloseSettingsMenu()
        {
            _hudProvider?.Invoke()?.HideSettingsModal();
        }

        public void SetDifficulty(DifficultyLevel difficulty)
        {
            _progressionService.SetDifficulty(difficulty);
            HudView hud = _hudProvider?.Invoke();
            hud?.SetSelectedDifficulty(_progressionService.CurrentDifficulty);
            _audioProvider?.Invoke()?.PlayUiClick();

            DifficultyConfig cfg = _balanceConfig.GetDifficultyConfig(_progressionService.CurrentDifficulty);
            string displayName = cfg != null ? cfg.DisplayName : _progressionService.CurrentDifficulty.ToString();
            hud?.ShowNotification($"Đã chọn mức độ khó: {displayName}.");
        }

        public bool TryRedeemUnlockCode(string code, out string message)
        {
            HudView hud = _hudProvider?.Invoke();
            AudioController audio = _audioProvider?.Invoke();

            if (_progressionService.TryRedeemUnlockCode(code, out bool wasAlreadyUnlockedAll))
            {
                audio?.PlayUiClick();
                message = !wasAlreadyUnlockedAll
                    ? "Mã hợp lệ! Đã mở khóa toàn bộ 7/7 màn chơi."
                    : "Mã hợp lệ! Toàn bộ 7/7 màn chơi đã được mở khóa sẵn.";
                hud?.SetMainMenuContinueLevel(_progressionService.UnlockedLevelIndex);
                hud?.ShowUnlockCodeResult(true, message, _progressionService.UnlockedLevelIndex);
                hud?.ShowNotification(message);
                return true;
            }

            audio?.PlayErrorCue();
            message = "Mã mở khóa không đúng. Vui lòng kiểm tra lại!";
            hud?.ShowUnlockCodeResult(false, message, _progressionService.UnlockedLevelIndex);
            return false;
        }

        public void HandleAudioStateChanged(bool isBgmMuted, bool isSfxMuted)
        {
            _hudProvider?.Invoke()?.RefreshAudioButtonStates(isBgmMuted, isSfxMuted);
        }

        public void HandleBgmVolumeChanged(float volume)
        {
            AudioController audio = _audioProvider?.Invoke();
            if (audio == null)
            {
                return;
            }

            if (volume > 0.001f && audio.IsBgmMuted)
            {
                audio.SetBgmMuted(false);
            }

            audio.SetBgmVolume(volume);
        }

        public void HandleSfxVolumeChanged(float volume)
        {
            AudioController audio = _audioProvider?.Invoke();
            if (audio == null)
            {
                return;
            }

            if (volume > 0.001f && audio.IsSfxMuted)
            {
                audio.SetSfxMuted(false);
            }

            audio.SetSfxVolume(volume);
        }

        public void HandleToggleBgmMute()
        {
            AudioController audio = _audioProvider?.Invoke();
            if (audio == null)
            {
                return;
            }

            audio.ToggleBgmMute();
            audio.PlayUiClick();
            _hudProvider?.Invoke()?.ShowNotification(audio.IsBgmMuted ? "Đã tắt nhạc nền (BGM)." : "Đã bật nhạc nền (BGM).");
        }

        public void HandleToggleSfxMute()
        {
            AudioController audio = _audioProvider?.Invoke();
            if (audio == null)
            {
                return;
            }

            audio.ToggleSfxMute();
            if (!audio.IsSfxMuted)
            {
                audio.PlayUiClick();
            }

            _hudProvider?.Invoke()?.ShowNotification(audio.IsSfxMuted ? "Đã tắt hiệu ứng âm thanh (SFX)." : "Đã bật hiệu ứng âm thanh (SFX).");
        }

        public void HandleToggleAllAudioMute()
        {
            AudioController audio = _audioProvider?.Invoke();
            if (audio == null)
            {
                return;
            }

            bool nextMuted = audio.ToggleAllMute();
            if (!nextMuted)
            {
                audio.PlayUiClick();
            }

            _hudProvider?.Invoke()?.ShowNotification(nextMuted ? "Đã tắt toàn bộ âm thanh (BGM & SFX)." : "Đã bật lại âm thanh (BGM & SFX).");
        }
    }
}

using System;
using System.Collections.Generic;
using HexStrategy.App.Audio;
using HexStrategy.App.Input;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using UnityEngine;

namespace HexStrategy.App.Bootstrap
{
    public enum CommandPostAction
    {
        None = 0,
        ClearSelection = 1,
        RefreshSelection = 2,
        KeepSkillCasterSelected = 3,
        DeploymentRepositioned = 4,
        ClearTacticalAndSelection = 5
    }

    public readonly struct CommandDispatchResult
    {
        public readonly bool Executed;
        public readonly CommandPostAction PostAction;
        public readonly string ActiveCasterId;
        public readonly string MovedPlayerUnitId;
        public readonly int MpSpent;
        public readonly int RemainingMp;
        public readonly int MaxMp;

        public bool HasPlayerMoved => !string.IsNullOrEmpty(MovedPlayerUnitId);

        public CommandDispatchResult(
            bool executed,
            CommandPostAction postAction,
            string activeCasterId = null,
            string movedPlayerUnitId = null,
            int mpSpent = 0,
            int remainingMp = 0,
            int maxMp = 0)
        {
            Executed = executed;
            PostAction = postAction;
            ActiveCasterId = activeCasterId;
            MovedPlayerUnitId = movedPlayerUnitId;
            MpSpent = mpSpent;
            RemainingMp = remainingMp;
            MaxMp = maxMp;
        }
    }

    /// <summary>
    /// Dispatches BattleCommands from IInputProvider to TurnManager, handles domain exception feedback,
    /// creates save snapshots, and supports unit cycling across ready friendly units.
    /// </summary>
    public sealed class BattleCommandDispatcher
    {
        private readonly IInputProvider _inputProvider;
        private readonly TurnManager _turnManager;
        private readonly ISaveStorage _saveStorage;
        private readonly HudView _hudView;
        private readonly AudioController _audioController;
        private readonly UnityInputAdapter _unityInputAdapter;
        private readonly Func<int> _getUnlockedLevelIndex;
        private readonly Func<int> _getCampaignScore;
        private readonly Func<string> _getPlayerName;

        public BattleCommandDispatcher(
            IInputProvider inputProvider,
            TurnManager turnManager,
            ISaveStorage saveStorage,
            HudView hudView,
            AudioController audioController,
            UnityInputAdapter unityInputAdapter,
            Func<int> getUnlockedLevelIndex,
            Func<int> getCampaignScore,
            Func<string> getPlayerName)
        {
            _inputProvider = inputProvider ?? throw new ArgumentNullException(nameof(inputProvider));
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
            _saveStorage = saveStorage ?? throw new ArgumentNullException(nameof(saveStorage));
            _hudView = hudView;
            _audioController = audioController;
            _unityInputAdapter = unityInputAdapter;
            _getUnlockedLevelIndex = getUnlockedLevelIndex;
            _getCampaignScore = getCampaignScore;
            _getPlayerName = getPlayerName;
        }

        public void PollAndDispatch(Action<CommandDispatchResult> onCommandExecuted)
        {
            TurnPhase phase = _turnManager.Session.CurrentPhase;
            if (phase == TurnPhase.Victory || phase == TurnPhase.Defeat)
            {
                return;
            }

            while (_inputProvider.HasPendingCommand())
            {
                BattleCommand cmd = _inputProvider.PollNextCommand();
                CommandDispatchResult result = ExecuteBattleCommand(cmd);
                onCommandExecuted?.Invoke(result);

                TurnPhase updatedPhase = _turnManager.Session.CurrentPhase;
                if (updatedPhase == TurnPhase.Victory || updatedPhase == TurnPhase.Defeat)
                {
                    onCommandExecuted?.Invoke(new CommandDispatchResult(true, CommandPostAction.ClearSelection));
                    break;
                }
            }
        }

        public void EnqueueOrExecute(BattleCommand command, Action<CommandDispatchResult> onExecuted)
        {
            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.EnqueueCommand(command);
            }
            else
            {
                CommandDispatchResult result = ExecuteBattleCommand(command);
                onExecuted?.Invoke(result);
            }
        }

        public CommandDispatchResult ExecuteBattleCommand(BattleCommand cmd)
        {
            try
            {
                switch (cmd.CommandType)
                {
                    case BattleCommandType.Move:
                        return ExecuteMoveCommand(cmd);

                    case BattleCommandType.Attack:
                        _turnManager.ExecutePlayerAttack(cmd.ActorUnitId, cmd.TargetUnitId);
                        return new CommandDispatchResult(true, CommandPostAction.ClearSelection);

                    case BattleCommandType.UseSkill:
                        return ExecuteSkillCommand(cmd);

                    case BattleCommandType.UseTacticalSkill:
                        _turnManager.ExecutePlayerTacticalSkill(cmd.SkillId, cmd.TargetCoord.Value);
                        _hudView?.RefreshTacticalSkillButtons(_turnManager.Session, null);
                        return new CommandDispatchResult(true, CommandPostAction.ClearTacticalAndSelection);

                    case BattleCommandType.RepositionDeployment:
                        _turnManager.RepositionDeploymentUnit(cmd.ActorUnitId, cmd.TargetCoord.Value);
                        return new CommandDispatchResult(true, CommandPostAction.DeploymentRepositioned);

                    case BattleCommandType.ConfirmDeployment:
                        _turnManager.ConfirmDeployment();
                        return new CommandDispatchResult(true, CommandPostAction.ClearSelection);

                    case BattleCommandType.Wait:
                        _turnManager.ExecutePlayerWait(cmd.ActorUnitId);
                        return new CommandDispatchResult(true, CommandPostAction.ClearSelection);

                    case BattleCommandType.EndTurn:
                        _turnManager.EndPlayerTurn();
                        return new CommandDispatchResult(true, CommandPostAction.ClearSelection);

                    default:
                        return new CommandDispatchResult(false, CommandPostAction.None);
                }
            }
            catch (InvalidMoveException ex)
            {
                Debug.LogWarning($"[BattleCommandDispatcher] Invalid move rejected by Core: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatInvalidMoveError(ex), isError: true);
                return new CommandDispatchResult(false, CommandPostAction.None);
            }
            catch (GameException ex)
            {
                Debug.LogError($"[BattleCommandDispatcher] Domain error: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatGeneralDomainError(ex), isError: true);
                return new CommandDispatchResult(false, CommandPostAction.None);
            }
        }

        public bool TryCreatePendingSaveSnapshot(
            bool isEnemyTurnPlaying,
            out BattleSnapshot snapshot,
            out string defaultSaveName)
        {
            snapshot = null;
            defaultSaveName = string.Empty;

            if (isEnemyTurnPlaying)
            {
                _hudView?.ShowNotification("Vui lòng đợi lượt Địch (AI) kết thúc trước khi lưu trận.", isError: true);
                return false;
            }

            try
            {
                int unlockedLevel = _getUnlockedLevelIndex != null ? _getUnlockedLevelIndex() : _turnManager.Session.LevelIndex;
                int campaignScore = _getCampaignScore != null ? _getCampaignScore() : 0;
                string playerName = _getPlayerName != null ? _getPlayerName() : CampaignProfile.DefaultPlayerName;
                snapshot = _turnManager.Session.CreateSnapshot(unlockedLevel, campaignScore, savedAtUtc: null, playerName: playerName);
                defaultSaveName = JsonSaveStorage.FormatDefaultSaveName(snapshot.LevelId, snapshot.CurrentRound);
                return true;
            }
            catch (InvalidMoveException ex)
            {
                Debug.LogWarning($"[BattleCommandDispatcher] Save rejected: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public bool SaveCurrentBattle(bool isEnemyTurnPlaying)
        {
            if (!TryCreatePendingSaveSnapshot(isEnemyTurnPlaying, out BattleSnapshot snapshot, out string defaultSaveName))
            {
                return false;
            }

            try
            {
                if (_saveStorage is ISaveSlotStorage slotStorage)
                {
                    int emptySlot = slotStorage.FindFirstEmptySlot();
                    if (emptySlot < 1)
                    {
                        _audioController?.PlayErrorCue();
                        _hudView?.ShowNotification("Cả 5 ô lưu đều đã đầy. Vui lòng chọn 1 tệp cũ để xóa trước khi lưu mới.", isError: true);
                        return false;
                    }

                    SaveSlotInfo saved = slotStorage.SaveBattleToSlot(emptySlot, snapshot, defaultSaveName);
                    _audioController?.PlayUiClick();
                    _hudView?.ShowNotification($"Đã lưu \"{saved.SaveName}\" vào Ô {saved.SlotIndex}/{slotStorage.MaxSaveSlots}!");
                    return true;
                }

                _saveStorage.SaveBattle(snapshot);
                _audioController?.PlayUiClick();
                _hudView?.ShowNotification("Đã lưu trạng thái trận đấu thành công!");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[BattleCommandDispatcher] Save failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public Unit FindNextReadyPlayerUnit(string currentSelectedUnitId)
        {
            IReadOnlyList<Unit> alivePlayers = _turnManager.Session.GetAliveUnits(Faction.Player);
            var readyUnits = new List<Unit>();
            for (int i = 0; i < alivePlayers.Count; i++)
            {
                if (!alivePlayers[i].HasActed)
                {
                    readyUnits.Add(alivePlayers[i]);
                }
            }

            if (readyUnits.Count == 0)
            {
                return null;
            }

            int currentIndex = readyUnits.FindIndex(u => string.Equals(u.Id, currentSelectedUnitId, StringComparison.Ordinal));
            return readyUnits[(currentIndex + 1) % readyUnits.Count];
        }

        private CommandDispatchResult ExecuteMoveCommand(BattleCommand cmd)
        {
            Unit mover = _turnManager.Session.GetUnitById(cmd.ActorUnitId);
            int mpBefore = mover != null ? mover.RemainingMovePoints : 0;
            _turnManager.ExecutePlayerMove(cmd.ActorUnitId, cmd.TargetCoord.Value);
            int mpAfter = mover != null ? mover.RemainingMovePoints : 0;
            int mpSpent = Math.Max(0, mpBefore - mpAfter);

            bool isPlayerUnit = mover != null && mover.Faction == Faction.Player;
            return new CommandDispatchResult(
                executed: true,
                postAction: CommandPostAction.RefreshSelection,
                movedPlayerUnitId: isPlayerUnit ? mover.Id : null,
                mpSpent: mpSpent,
                remainingMp: mpAfter,
                maxMp: mover != null ? mover.MovePoints : 0);
        }

        private CommandDispatchResult ExecuteSkillCommand(BattleCommand cmd)
        {
            _turnManager.ExecutePlayerSkill(cmd.ActorUnitId, cmd.SkillId, cmd.TargetCoord.Value);
            Unit afterSkillUnit = _turnManager.Session.GetUnitById(cmd.ActorUnitId);
            if (afterSkillUnit != null &&
                afterSkillUnit.IsAlive &&
                !afterSkillUnit.HasActed &&
                _turnManager.Session.CurrentPhase == TurnPhase.PlayerPhase)
            {
                _hudView?.ShowNotification(
                    $"{afterSkillUnit.Id} đã kích hoạt {cmd.SkillId} — Vẫn còn lượt đánh ngay trong lượt này!");
                return new CommandDispatchResult(
                    executed: true,
                    postAction: CommandPostAction.KeepSkillCasterSelected,
                    activeCasterId: afterSkillUnit.Id);
            }

            return new CommandDispatchResult(true, CommandPostAction.ClearSelection);
        }
    }
}

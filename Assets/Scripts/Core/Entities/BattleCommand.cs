using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct BattleCommand
    {
        private readonly BattleCommandType _commandType;
        private readonly string _actorUnitId;
        private readonly string _targetUnitId;
        private readonly HexCoord? _targetCoord;
        private readonly string _skillId;

        private BattleCommand(
            BattleCommandType commandType,
            string actorUnitId,
            string targetUnitId,
            HexCoord? targetCoord,
            string skillId)
        {
            _commandType = commandType;
            _actorUnitId = actorUnitId;
            _targetUnitId = targetUnitId;
            _targetCoord = targetCoord;
            _skillId = skillId;
        }

        public BattleCommandType CommandType => _commandType;
        public string ActorUnitId => _actorUnitId;
        public string TargetUnitId => _targetUnitId;
        public HexCoord? TargetCoord => _targetCoord;
        public string SkillId => _skillId;

        public static BattleCommand CreateMove(string unitId, HexCoord destination)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                throw new InvalidMoveException("Move command requires a valid unitId.");
            }

            return new BattleCommand(BattleCommandType.Move, unitId, null, destination, null);
        }

        public static BattleCommand CreateAttack(string attackerId, string targetId)
        {
            if (string.IsNullOrWhiteSpace(attackerId) || string.IsNullOrWhiteSpace(targetId))
            {
                throw new InvalidMoveException("Attack command requires valid attackerId and targetId.");
            }

            return new BattleCommand(BattleCommandType.Attack, attackerId, targetId, null, null);
        }

        public static BattleCommand CreateSkill(string casterId, string skillId, HexCoord targetCoord)
        {
            if (string.IsNullOrWhiteSpace(casterId) || string.IsNullOrWhiteSpace(skillId))
            {
                throw new InvalidMoveException("Skill command requires valid casterId and skillId.");
            }

            return new BattleCommand(BattleCommandType.UseSkill, casterId, null, targetCoord, skillId);
        }

        public static BattleCommand CreateWait(string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                throw new InvalidMoveException("Wait command requires a valid unitId.");
            }

            return new BattleCommand(BattleCommandType.Wait, unitId, null, null, null);
        }

        public static BattleCommand CreateEndTurn()
        {
            return new BattleCommand(BattleCommandType.EndTurn, null, null, null, null);
        }

        public static BattleCommand CreateTacticalSkill(string skillId, HexCoord targetCoord)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                throw new InvalidMoveException("Tactical skill command requires a valid skillId.");
            }

            return new BattleCommand(BattleCommandType.UseTacticalSkill, null, null, targetCoord, skillId);
        }

        public static BattleCommand CreateRepositionDeployment(string unitId, HexCoord destination)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                throw new InvalidMoveException("Deployment reposition command requires a valid unitId.");
            }

            return new BattleCommand(BattleCommandType.RepositionDeployment, unitId, null, destination, null);
        }

        public static BattleCommand CreateConfirmDeployment()
        {
            return new BattleCommand(BattleCommandType.ConfirmDeployment, null, null, null, null);
        }
    }
}

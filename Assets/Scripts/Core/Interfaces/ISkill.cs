using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface ISkill
    {
        string SkillId { get; }
        SkillType SkillType { get; }
        int MaxCooldown { get; }
        int CurrentCooldown { get; }
        int MinRange { get; }
        int MaxRange { get; }
        bool IsReady { get; }

        bool CanExecute(BattleSession session, Unit caster, HexCoord targetCoord);
        bool CanExecuteFromPosition(BattleSession session, Unit caster, HexCoord castPos, HexCoord targetCoord);
        SkillPreview PreviewEffect(BattleSession session, Unit caster, HexCoord castPos, HexCoord targetCoord);
        SkillExecutionResult Execute(BattleSession session, Unit caster, HexCoord targetCoord);
        void TickCooldown();
        void RestoreCooldown(int cooldown);
    }
}

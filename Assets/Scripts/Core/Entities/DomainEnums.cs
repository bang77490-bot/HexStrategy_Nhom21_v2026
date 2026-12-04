namespace HexStrategy.Core.Entities
{
    public enum UnitClass
    {
        Sword = 0,
        Axe = 1,
        Lance = 2,
        Archer = 3,
        Shield = 4,
        Boss = 5
    }

    public enum WeaponType
    {
        Sword = 0,
        Axe = 1,
        Lance = 2,
        Bow = 3,
        Shield = 4,
        BossHeavy = 5
    }

    public enum TerrainType
    {
        Plain = 0,
        Forest = 1,
        Hill = 2,
        Obstacle = 3
    }

    public enum TurnPhase
    {
        SquadPrep = 0,
        PlayerPhase = 1,
        EnemyPhase = 2,
        Victory = 3,
        Defeat = 4
    }

    public enum ObjectiveType
    {
        Elimination = 0,
        Defense = 1,
        BossKill = 2
    }

    public enum AIType
    {
        Aggressive = 0,
        TriangleHunter = 1,
        Boss = 2
    }

    public enum SkillType
    {
        Heal = 0,
        Whirlwind = 1,
        PiercingThrust = 2,
        AttackBuff = 3,
        Guard = 4,
        RetreatShot = 5,
        SiegeQuake = 6,
        StoneBarrage = 7,
        FireArrowVolley = 8
    }

    public enum TriangleRelation
    {
        Advantage = 0,
        Neutral = 1,
        Disadvantage = 2
    }

    public enum AIActionType
    {
        Wait = 0,
        Attack = 1,
        UseSkill = 2
    }

    public enum BattleOutcome
    {
        Ongoing = 0,
        Victory = 1,
        Defeat = 2
    }

    public enum Faction
    {
        Player = 0,
        Enemy = 1
    }

    public enum BuffType
    {
        Guarding = 0,
        AttackBoost = 1,
        DamageImmunity = 2,
        MovePenalty = 3
    }

    public enum BattleCommandType
    {
        Move = 0,
        Attack = 1,
        UseSkill = 2,
        Wait = 3,
        EndTurn = 4,
        UseTacticalSkill = 5,
        RepositionDeployment = 6,
        ConfirmDeployment = 7
    }

    public enum MoveBlockReason
    {
        None = 0,
        OutOfBounds = 1,
        SameTile = 2,
        AlreadyActed = 3,
        ImpassableTerrain = 4,
        OccupiedTile = 5,
        OutOfMovePoints = 6,
        InsufficientMovePoints = 7,
        PathBlocked = 8
    }

    public enum DifficultyLevel
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }
}

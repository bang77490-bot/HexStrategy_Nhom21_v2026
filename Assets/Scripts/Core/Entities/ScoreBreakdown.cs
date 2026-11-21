using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct ScoreBreakdown
    {
        public static readonly ScoreBreakdown Zero = new ScoreBreakdown(0, 0, 0, 0, 0);

        private readonly int _baseClearScore;
        private readonly int _killScore;
        private readonly int _survivalScore;
        private readonly int _parTurnScore;
        private readonly int _flankScore;

        public ScoreBreakdown(
            int baseClearScore,
            int killScore,
            int survivalScore,
            int parTurnScore,
            int flankScore)
        {
            if (baseClearScore < 0 || killScore < 0 || survivalScore < 0 ||
                parTurnScore < 0 || flankScore < 0)
            {
                throw new InvalidMoveException("Score breakdown components cannot be negative.");
            }

            _baseClearScore = baseClearScore;
            _killScore = killScore;
            _survivalScore = survivalScore;
            _parTurnScore = parTurnScore;
            _flankScore = flankScore;
        }

        public int BaseClearScore => _baseClearScore;
        public int KillScore => _killScore;
        public int SurvivalScore => _survivalScore;
        public int ParTurnScore => _parTurnScore;
        public int FlankScore => _flankScore;

        public int TotalScore =>
            _baseClearScore + _killScore + _survivalScore +
            _parTurnScore + _flankScore;
    }
}

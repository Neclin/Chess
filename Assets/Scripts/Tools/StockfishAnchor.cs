using System;
using System.Collections.Generic;

namespace Chess.Tools
{
    public sealed class AnchorLevelResult
    {
        public int UciElo;
        public int Games;
        public int TaperedWins;
        public int TaperedLosses;
        public int Draws;

        public double TaperedScoreFraction => Games == 0 ? 0.0 : (TaperedWins + 0.5 * Draws) / Games;
        public double TaperedScorePercent => TaperedScoreFraction * 100.0;
    }

    public readonly struct AnchorCrossover
    {
        public readonly double EstimatedElo;
        public readonly bool BelowFloor;
        public readonly bool AboveCeiling;

        public AnchorCrossover(double estimatedElo, bool belowFloor, bool aboveCeiling)
        {
            EstimatedElo = estimatedElo;
            BelowFloor = belowFloor;
            AboveCeiling = aboveCeiling;
        }
    }

    public static partial class StockfishAnchor
    {
        public static double EloDifference(int wins, int losses, int draws)
        {
            double score = wins + 0.5 * draws;
            double counterScore = losses + 0.5 * draws;
            if (score <= 0.0) return -800.0;
            if (counterScore <= 0.0) return 800.0;
            return 400.0 * Math.Log10(score / counterScore);
        }

        public static double EloMargin(int games) => games <= 0 ? 0.0 : 400.0 / Math.Sqrt(games);

        public static AnchorCrossover InterpolateCrossover(IReadOnlyList<AnchorLevelResult> levelResults)
        {
            if (levelResults == null || levelResults.Count == 0)
                throw new ArgumentException("levelResults must be non-empty");

            var sortedLevels = new List<AnchorLevelResult>(levelResults);
            sortedLevels.Sort((first, second) => first.UciElo.CompareTo(second.UciElo));

            if (sortedLevels[0].TaperedScoreFraction < 0.5)
                return new AnchorCrossover(sortedLevels[0].UciElo, belowFloor: true, aboveCeiling: false);

            int lastIndex = sortedLevels.Count - 1;
            if (sortedLevels[lastIndex].TaperedScoreFraction > 0.5)
                return new AnchorCrossover(sortedLevels[lastIndex].UciElo, belowFloor: false, aboveCeiling: true);

            for (int levelIndex = 0; levelIndex < sortedLevels.Count - 1; levelIndex++)
            {
                double scoreLow = sortedLevels[levelIndex].TaperedScoreFraction;
                double scoreHigh = sortedLevels[levelIndex + 1].TaperedScoreFraction;
                if (scoreLow >= 0.5 && scoreHigh <= 0.5)
                {
                    int eloLow = sortedLevels[levelIndex].UciElo;
                    int eloHigh = sortedLevels[levelIndex + 1].UciElo;
                    double fraction = scoreLow == scoreHigh ? 0.0 : (scoreLow - 0.5) / (scoreLow - scoreHigh);
                    double estimatedElo = eloLow + fraction * (eloHigh - eloLow);
                    return new AnchorCrossover(estimatedElo, belowFloor: false, aboveCeiling: false);
                }
            }

            throw new InvalidOperationException("No crossover found despite bracketing guards.");
        }
    }
}

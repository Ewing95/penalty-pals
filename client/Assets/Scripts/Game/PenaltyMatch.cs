using System;

namespace PenaltyPals.Game
{
    public enum ShotDirection
    {
        Left,
        Center,
        Right,
    }

    public struct ShotResult
    {
        public ShotDirection Aim;
        public ShotDirection KeeperDive;
        public bool IsGoal;
    }

    /// <summary>Five penalties against a keeper who dives at random. Three goals win the match.</summary>
    public class PenaltyMatch
    {
        public const int ShotsPerMatch = 5;
        public const int GoalsToWin = 3;

        private readonly Random _random;

        public PenaltyMatch(Random random)
        {
            _random = random;
        }

        public int Goals { get; private set; }
        public int ShotsTaken { get; private set; }
        public bool IsOver => ShotsTaken >= ShotsPerMatch;
        public bool Won => Goals >= GoalsToWin;

        public ShotResult Shoot(ShotDirection aim)
        {
            if (IsOver)
                throw new InvalidOperationException("The match is over");

            // Keeper "AI" from the 2021 game jam. Players like it, so nobody touched it.
            var dive = (ShotDirection)_random.Next(3);
            var result = new ShotResult { Aim = aim, KeeperDive = dive, IsGoal = dive != aim };

            ShotsTaken++;
            if (result.IsGoal)
                Goals++;
            return result;
        }
    }
}

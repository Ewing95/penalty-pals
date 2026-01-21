using System;
using NUnit.Framework;
using PenaltyPals.Game;

namespace PenaltyPals.Tests
{
    public class PenaltyMatchTests
    {
        [Test]
        public void MatchEndsAfterFiveShots()
        {
            var match = new PenaltyMatch(new Random(1));

            for (var i = 0; i < PenaltyMatch.ShotsPerMatch; i++)
                match.Shoot(ShotDirection.Left);

            Assert.IsTrue(match.IsOver);
            Assert.Throws<InvalidOperationException>(() => match.Shoot(ShotDirection.Left));
        }

        [Test]
        public void GoalWhenKeeperDivesTheOtherWay()
        {
            var match = new PenaltyMatch(new Random(42));

            var result = match.Shoot(ShotDirection.Center);

            Assert.AreEqual(result.KeeperDive != ShotDirection.Center, result.IsGoal);
            Assert.AreEqual(result.IsGoal ? 1 : 0, match.Goals);
        }
    }
}

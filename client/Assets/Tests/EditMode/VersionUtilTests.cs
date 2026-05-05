using NUnit.Framework;
using PenaltyPals.Services;

namespace PenaltyPals.Tests
{
    public class VersionUtilTests
    {
        [TestCase("2.3.2", "2.4", true)]
        [TestCase("2.4.0", "2.4", false)]
        [TestCase("2.10.0", "2.9", false)]
        [TestCase("2.6.0", null, false)]
        public void IsOlderThan(string version, string minimum, bool expected)
        {
            Assert.AreEqual(expected, VersionUtil.IsOlderThan(version, minimum));
        }
    }
}

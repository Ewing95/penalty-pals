using MockPlayFab.CloudScript.Versioning;

namespace MockPlayFab.Tests;

public class VersionGateTests
{
    [Theory]
    [InlineData("2.5", 2, 5)]
    [InlineData("2.5.3", 2, 5)]
    [InlineData(" 2.10 ", 2, 10)]
    public void Parse_ReadsMajorAndMinor(string value, int major, int minor)
    {
        Assert.True(ClientVersion.TryParse(value, out var version));
        Assert.Equal(new ClientVersion(major, minor), version);
    }

    [Fact]
    public void MissingHeader_IsTreatedAsLatest()
    {
        Assert.Equal(ClientVersion.Latest, VersionGate.FromHeader(null));
    }

    [Fact]
    public void Compare_UsesMinorWhenMajorIsEqual()
    {
        Assert.True(new ClientVersion(2, 10) > new ClientVersion(2, 9));
    }

    [Fact]
    public void ToString_IsMajorDotMinor()
    {
        Assert.Equal("2.4", new ClientVersion(2, 4).ToString());
    }

    [Fact]
    public void IsSupported_WithoutMinimum_IsTrue()
    {
        Assert.True(VersionGate.IsSupported(new ClientVersion(2, 0), null));
    }
}

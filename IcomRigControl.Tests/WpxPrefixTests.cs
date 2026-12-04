using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class WpxPrefixTests
{
    [Theory]
    [InlineData("K5ZD", "K5")]
    [InlineData("W1AW", "W1")]
    [InlineData("VE3XYZ", "VE3")]
    [InlineData("2E0ABC", "2E0")]   // call that begins with a digit
    [InlineData("KH6XX", "KH6")]
    [InlineData("RAEM", "RA0")]     // no digit → append 0
    [InlineData("N8BJQ", "N8")]
    public void Of_NormalCalls(string call, string expected)
        => Assert.Equal(expected, WpxPrefix.Of(call));

    [Theory]
    [InlineData("W1AW/4", "W4")]    // single-digit designator replaces the digit
    [InlineData("K5ZD/7", "K7")]
    [InlineData("N8BJQ/9", "N9")]
    [InlineData("PA/K5ZD", "PA0")]  // prefix designator, no digit → append 0
    [InlineData("K5ZD/VE3", "VE3")] // prefix designator carrying a digit
    [InlineData("K5ZD/P", "K5")]    // pure qualifier ignored
    [InlineData("W1AW/QRP", "W1")]
    public void Of_PortableCalls(string call, string expected)
        => Assert.Equal(expected, WpxPrefix.Of(call));

    [Fact]
    public void Of_NullOrEmpty_ReturnsEmpty()
    {
        Assert.Equal("", WpxPrefix.Of(null));
        Assert.Equal("", WpxPrefix.Of("   "));
    }
}

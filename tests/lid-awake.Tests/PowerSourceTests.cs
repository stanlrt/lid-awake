using FluentAssertions;
using LidAwake;
using Xunit;

namespace LidAwake.Tests;

public class PowerSourceTests
{
    [Theory]
    [InlineData((byte)1, PowerSourceKind.AC)]   // online / plugged in
    [InlineData((byte)0, PowerSourceKind.DC)]   // offline / on battery
    [InlineData((byte)255, PowerSourceKind.DC)] // unknown -> conservative DC
    public void MapAcLineStatus_MapsRawByteToExpectedKind(byte acLineStatus, PowerSourceKind expected)
    {
        PowerSourceKind result = PowerSource.MapAcLineStatus(acLineStatus);

        result.Should().Be(expected);
    }
}

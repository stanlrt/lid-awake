using FluentAssertions;
using LidAwake;
using Xunit;

namespace LidAwake.Tests;

public class TogglePolicyTests
{
    [Fact]
    public void DefaultPreferred_IsSleep_ForBothSources()
    {
        TogglePolicy policy = new();

        policy.PreferredFor(PowerSourceKind.AC).Should().Be(LidAction.Sleep);
        policy.PreferredFor(PowerSourceKind.DC).Should().Be(LidAction.Sleep);
    }

    [Fact]
    public void Seed_WithSleepAction_RemembersIt()
    {
        TogglePolicy policy = new();

        policy.Seed(PowerSourceKind.DC, LidAction.Hibernate);

        policy.PreferredFor(PowerSourceKind.DC).Should().Be(LidAction.Hibernate);
    }

    [Fact]
    public void Seed_WithStayAwake_KeepsDefaultSleep()
    {
        TogglePolicy policy = new();

        policy.Seed(PowerSourceKind.AC, LidAction.StayAwake);

        policy.PreferredFor(PowerSourceKind.AC).Should().Be(LidAction.Sleep);
    }

    [Fact]
    public void NextForToggle_FromStayAwake_GoesToPreferred()
    {
        TogglePolicy policy = new();
        policy.RememberMenuChoice(PowerSourceKind.AC, LidAction.Hibernate);

        policy.NextForToggle(PowerSourceKind.AC, LidAction.StayAwake)
            .Should().Be(LidAction.Hibernate);
    }

    [Theory]
    [InlineData(LidAction.Sleep)]
    [InlineData(LidAction.Hibernate)]
    public void NextForToggle_FromAnySleepAction_GoesToStayAwake(LidAction current)
    {
        TogglePolicy policy = new();

        policy.NextForToggle(PowerSourceKind.DC, current)
            .Should().Be(LidAction.StayAwake);
    }

    [Fact]
    public void RememberMenuChoice_StayAwake_DoesNotChangePreferred()
    {
        TogglePolicy policy = new();
        policy.RememberMenuChoice(PowerSourceKind.DC, LidAction.Hibernate);

        policy.RememberMenuChoice(PowerSourceKind.DC, LidAction.StayAwake);

        policy.PreferredFor(PowerSourceKind.DC).Should().Be(LidAction.Hibernate);
    }
}

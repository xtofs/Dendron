using Dendron;
using Xunit;

namespace Dendron.Core.Tests;

// Reads and writes a process-wide environment variable, so these run one after another.
[Collection("environment")]
public class DeveloperToolsTests
{
    private static bool IsOn(DeveloperTools tools, string? variable)
    {
        var before = Environment.GetEnvironmentVariable(DeveloperToolsExtensions.Variable);
        try
        {
            Environment.SetEnvironmentVariable(DeveloperToolsExtensions.Variable, variable);
            return tools.IsOn();
        }
        finally
        {
            Environment.SetEnvironmentVariable(DeveloperToolsExtensions.Variable, before);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("yes")]
    public void Without_a_request_the_default_is_off(string? variable) =>
        Assert.False(IsOn(DeveloperTools.WhenRequested, variable));

    [Theory]
    [InlineData("1")]
    [InlineData("true")]
    public void The_variable_turns_it_on_when_requested(string variable) =>
        Assert.True(IsOn(DeveloperTools.WhenRequested, variable));

    [Theory]
    [InlineData(null)]
    [InlineData("1")]
    public void Never_ignores_the_variable(string? variable) =>
        Assert.False(IsOn(DeveloperTools.Never, variable));

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    public void Always_ignores_the_variable(string? variable) =>
        Assert.True(IsOn(DeveloperTools.Always, variable));
}

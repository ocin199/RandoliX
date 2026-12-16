using RandoliX.Console.CommandLine;

namespace RandoliX.Console.Test;

public sealed class CommandLineOptionsTests
{
    [Fact]
    public void RequiresControlDeckPath()
    {
        var options = CommandLineOptions.Parse([]);

        Assert.NotNull(options.Error);
        Assert.Null(options.ControlDeckPath);
        Assert.False(options.ShowHelp);
        Assert.False(options.ShowVersion);
    }

    [Fact]
    public void ParsesControlDeckPath()
    {
        var options = CommandLineOptions.Parse(["case.inp"]);

        Assert.Null(options.Error);
        Assert.Equal("case.inp", options.ControlDeckPath);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    public void ShowsHelp(string flag)
    {
        var options = CommandLineOptions.Parse([flag]);

        Assert.True(options.ShowHelp);
        Assert.Null(options.Error);
    }

    [Theory]
    [InlineData("-v")]
    [InlineData("--version")]
    public void ShowsVersion(string flag)
    {
        var options = CommandLineOptions.Parse([flag]);

        Assert.True(options.ShowVersion);
        Assert.Null(options.Error);
    }

    [Fact]
    public void RejectsUnknownOption()
    {
        var options = CommandLineOptions.Parse(["--nope"]);

        Assert.Equal("Unknown option '--nope'.", options.Error);
    }

    [Fact]
    public void RejectsMultiplePaths()
    {
        var options = CommandLineOptions.Parse(["a.inp", "b.inp"]);

        Assert.Equal("Only one control deck path is allowed.", options.Error);
    }

    [Fact]
    public void HelpTextDocumentsUsage()
    {
        Assert.Contains("<control-deck>", CommandLineOptions.HelpText);
    }
}

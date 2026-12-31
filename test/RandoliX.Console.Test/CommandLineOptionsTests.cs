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
        Assert.Contains("-core", CommandLineOptions.HelpText);
        Assert.Contains("-mem", CommandLineOptions.HelpText);
    }

    [Fact]
    public void ParsesCoreCountAndMemoryLimit()
    {
        var options = CommandLineOptions.Parse(["-core", "4", "-mem", "8.5", "case.inp"]);

        Assert.Null(options.Error);
        Assert.Equal("case.inp", options.ControlDeckPath);
        Assert.Equal(4, options.CoreCount);
        Assert.Equal(8.5, options.MemoryLimitGb);
    }

    [Fact]
    public void ParsesOptionsAfterControlDeckPath()
    {
        var options = CommandLineOptions.Parse(["case.inp", "-mem", "16", "-core", "2"]);

        Assert.Null(options.Error);
        Assert.Equal("case.inp", options.ControlDeckPath);
        Assert.Equal(2, options.CoreCount);
        Assert.Equal(16.0, options.MemoryLimitGb);
    }

    [Theory]
    [InlineData("-core")]
    [InlineData("-mem")]
    public void RejectsMissingOptionValue(string option)
    {
        var options = CommandLineOptions.Parse([option]);

        Assert.NotNull(options.Error);
        Assert.Null(options.ControlDeckPath);
    }

    [Theory]
    [InlineData("-core", "0")]
    [InlineData("-core", "-1")]
    [InlineData("-core", "1.5")]
    [InlineData("-core", "abc")]
    [InlineData("-mem", "0")]
    [InlineData("-mem", "-1")]
    [InlineData("-mem", "NaN")]
    [InlineData("-mem", "Infinity")]
    [InlineData("-mem", "abc")]
    public void RejectsInvalidNumericOptionValues(string option, string value)
    {
        var options = CommandLineOptions.Parse([option, value, "case.inp"]);

        Assert.NotNull(options.Error);
        Assert.Null(options.CoreCount);
        Assert.Null(options.MemoryLimitGb);
        Assert.Null(options.ControlDeckPath);
    }

    [Fact]
    public void RejectsDuplicateOptions()
    {
        var core = CommandLineOptions.Parse(["-core", "2", "-core", "4", "case.inp"]);
        var memory = CommandLineOptions.Parse(["-mem", "4", "-mem", "8", "case.inp"]);

        Assert.NotNull(core.Error);
        Assert.NotNull(memory.Error);
    }
}

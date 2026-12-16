namespace RandoliX.Console.CommandLine;

public sealed record CommandLineOptions(
    string? ControlDeckPath,
    bool ShowHelp,
    bool ShowVersion,
    string? Error)
{
    public const string VersionText = "RandoliX 0.1.0";

    public const string HelpText = """
        RandoliX modal random-vibration solver

        Usage:
          randolix <control-deck>

        Options:
          -h, --help       Show this help.
          -v, --version    Show the version.
        """;

    public static CommandLineOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Length == 0)
        {
            return new CommandLineOptions(null, false, false, "Missing control deck path. Use --help for usage.");
        }

        string? path = null;
        foreach (var arg in args)
        {
            if (arg is "-h" or "--help")
            {
                return new CommandLineOptions(null, true, false, null);
            }

            if (arg is "-v" or "--version")
            {
                return new CommandLineOptions(null, false, true, null);
            }

            if (arg.StartsWith('-'))
            {
                return new CommandLineOptions(null, false, false, $"Unknown option '{arg}'.");
            }

            if (path is not null)
            {
                return new CommandLineOptions(null, false, false, "Only one control deck path is allowed.");
            }

            path = arg;
        }

        return path is null
            ? new CommandLineOptions(null, false, false, "Missing control deck path.")
            : new CommandLineOptions(path, false, false, null);
    }
}

namespace RandoliX.Console.CommandLine;

public sealed record CommandLineOptions(
    string? ControlDeckPath,
    bool ShowHelp,
    bool ShowVersion,
    int? CoreCount,
    double? MemoryLimitGb,
    string? Error)
{
    public const string VersionText = "RandoliX 0.1.0";

    public const string HelpText = """
        RandoliX modal random-vibration solver

        Usage:
          randolix <control-deck>

        Options:
          -h, --help        Show this help.
          -v, --version     Show the version.
          -core <n>         Number of CPU cores to use (positive integer).
          -mem <GB>         Memory limit in GB (positive number).
        """;

    public static CommandLineOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Length == 0)
        {
            return new CommandLineOptions(
                null,
                false,
                false,
                null,
                null,
                "Missing control deck path. Use --help for usage.");
        }

        string? path = null;
        int? coreCount = null;
        double? memoryLimitGb = null;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];

            if (arg is "-h" or "--help")
            {
                return new CommandLineOptions(null, true, false, null, null, null);
            }

            if (arg is "-v" or "--version")
            {
                return new CommandLineOptions(null, false, true, null, null, null);
            }

            if (arg is "-core")
            {
                if (coreCount is not null)
                {
                    return ErrorResult("Option '-core' was specified more than once.");
                }

                if (!TryTakeValue(args, ref i, "-core", out var value, out var error))
                {
                    return ErrorResult(error!);
                }

                if (!int.TryParse(
                        value,
                        System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var parsedCoreCount)
                    || parsedCoreCount <= 0)
                {
                    return ErrorResult($"Invalid value '{value}' for '-core'. Expected a positive integer.");
                }

                coreCount = parsedCoreCount;
                continue;
            }

            if (arg is "-mem")
            {
                if (memoryLimitGb is not null)
                {
                    return ErrorResult("Option '-mem' was specified more than once.");
                }

                if (!TryTakeValue(args, ref i, "-mem", out var value, out var error))
                {
                    return ErrorResult(error!);
                }

                if (!double.TryParse(
                        value,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var parsedMemoryLimitGb)
                    || !double.IsFinite(parsedMemoryLimitGb)
                    || parsedMemoryLimitGb <= 0)
                {
                    return ErrorResult($"Invalid value '{value}' for '-mem'. Expected a positive number in GB.");
                }

                memoryLimitGb = parsedMemoryLimitGb;
                continue;
            }

            if (arg.StartsWith('-'))
            {
                return ErrorResult($"Unknown option '{arg}'.");
            }

            if (path is not null)
            {
                return ErrorResult("Only one control deck path is allowed.");
            }

            path = arg;
        }

        return path is null
            ? ErrorResult("Missing control deck path.")
            : new CommandLineOptions(path, false, false, coreCount, memoryLimitGb, null);
    }

    private static CommandLineOptions ErrorResult(string error)
        => new(null, false, false, null, null, error);

    private static bool TryTakeValue(
        string[] args,
        ref int index,
        string option,
        out string? value,
        out string? error)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith('-'))
        {
            value = null;
            error = $"Missing value for '{option}'.";
            return false;
        }

        index++;
        value = args[index];
        error = null;
        return true;
    }
}

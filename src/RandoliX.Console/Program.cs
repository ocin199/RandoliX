using RandoliX.Console.CommandLine;
using RandoliX.Console.Diagnostics;
using RandoliX.Console.Io;
using RandoliX.Core;

namespace RandoliX.Console;

public static class Program
{
    public static int Main(string[] args)
    {
        var options = CommandLineOptions.Parse(args);

        if (options.ShowHelp)
        {
            System.Console.Out.WriteLine(CommandLineOptions.HelpText);
            return ExitCodes.Success;
        }

        if (options.ShowVersion)
        {
            System.Console.Out.WriteLine(CommandLineOptions.VersionText);
            return ExitCodes.Success;
        }

        if (options.Error is not null)
        {
            System.Console.Error.WriteLine(options.Error);
            return ExitCodes.UserError;
        }

        var fileSystem = new FileDeckFileSystem();
        var result = RandolixPipeline.Run(options.ControlDeckPath!, fileSystem);

        ConsoleDiagnosticRenderer.Render(result.Diagnostics, System.Console.Error);

        if (!result.IsSuccess)
        {
            return ExitCodes.FromDiagnostics(result.Diagnostics);
        }

        var input = result.Input!;
        System.Console.Out.WriteLine($"Job: {input.JobName}");
        System.Console.Out.WriteLine($"Gravity: {input.Gravity.ToString("G17", System.Globalization.CultureInfo.InvariantCulture)}");
        System.Console.Out.WriteLine($"Output: {input.OutputDirectory}");
        System.Console.Out.WriteLine($"Spectra: {input.Spectra.Count}");
        System.Console.Out.WriteLine($"Steps: {input.Steps.Count}");

        return ExitCodes.Success;
    }
}

using System.Globalization;
using Microsoft.Extensions.Logging;
using RandoliX.Console.CommandLine;
using RandoliX.Console.Diagnostics;
using RandoliX.Console.Io;
using RandoliX.Core;
using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Slices.BindControlDeck.Inputs;

namespace RandoliX.Console;

public static class Program
{
    public static int Main(string[] args)
    {
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddProvider(new ConsoleLoggerProvider());
        });
        var logger = loggerFactory.CreateLogger("RandoliX.Console");

        var options = CommandLineOptions.Parse(args);

        if (options.ShowHelp)
        {
            LogMessage(logger, LogLevel.Information, CommandLineOptions.HelpText);
            return ExitCodes.Success;
        }

        if (options.ShowVersion)
        {
            LogMessage(logger, LogLevel.Information, CommandLineOptions.VersionText);
            return ExitCodes.Success;
        }

        if (options.Error is not null)
        {
            LogMessage(logger, LogLevel.Information, CommandLineOptions.HelpText);

            LogMessage(logger, LogLevel.Error, options.Error);

            
            return ExitCodes.UserError;
        }

        var fileSystem = new FileDeckFileSystem();
        string? logPath = null;
        RandolixRunResult result;

        try
        {
            result = RandolixPipeline.Run(
                options.ControlDeckPath!,
                fileSystem,
                logger,
                onInputBound: input =>
                {
                    logPath = GetLogPath(input);
                    loggerFactory.AddProvider(new FileLoggerProvider(logPath));
                });
        }
        catch (Exception ex) when (
            ex is IOException
                or UnauthorizedAccessException
                or ArgumentException
                or NotSupportedException
                or System.Security.SecurityException)
        {
            LogMessage(logger, LogLevel.Error, $"Cannot open log file '{logPath}': {ex.Message}");
            return ExitCodes.IoError;
        }

        if (!result.IsSuccess)
        {
            LogDiagnostics(logger, result.Diagnostics);
            return ExitCodes.FromDiagnostics(result.Diagnostics);
        }

        var input = result.Input!;

        LogDiagnostics(logger, result.Diagnostics);

        LogMessage(logger, LogLevel.Information, $"Job: {input.JobName}");
        LogMessage(
            logger,
            LogLevel.Information,
            $"Gravity: {input.Gravity.ToString("G17", CultureInfo.InvariantCulture)}");
        LogMessage(logger, LogLevel.Information, $"Output: {input.OutputDirectory}");
        LogMessage(logger, LogLevel.Information, $"Spectra: {input.Spectra.Count}");
        LogMessage(logger, LogLevel.Information, $"Steps: {input.Steps.Count}");

        return ExitCodes.Success;
    }

    private static string GetLogPath(RandolixInput input)
    {
        var logFileName = $"{Path.GetFileName(input.ControlDeckPath)}.psd.log";
        return Path.Combine(input.OutputDirectory, logFileName);
    }

    private static void LogDiagnostics(ILogger logger, IReadOnlyList<Diagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            var level = diagnostic.Severity == DiagnosticSeverity.Error
                ? LogLevel.Error
                : LogLevel.Warning;
            LogMessage(logger, level, diagnostic.ToString());
        }
    }

    private static void LogMessage(ILogger logger, LogLevel level, string message)
    {
        logger.Log(level, default, message, null, static (state, _) => state);
    }
}

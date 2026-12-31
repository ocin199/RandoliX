using Microsoft.Extensions.Logging;
using RandoliX.Console.Diagnostics;

namespace RandoliX.Console.Test;

public sealed class LoggingTests
{
    private const string MinimalDeck = """
        *JOB, demo
        *GRAVITY, 1
        *DAMPINGRAYLEIGH, 0.1, 0.001
        *PSD, s, "S"
        *PSDPOINT, s, 1, 1
        *PSDPOINT, s, 2, 1
        *STEP, only
        *EXCITATION, s, 0, 0, 1
        *END STEP
        """;

    [Fact]
    public void RoutesConsoleOutputBySeverity()
    {
        var standardOutput = new StringWriter();
        var standardError = new StringWriter();
        using var provider = new ConsoleLoggerProvider(standardOutput, standardError);
        var logger = provider.CreateLogger("test");

        logger.LogInformation("info message");
        logger.LogWarning("warning message");
        logger.LogError("error message");

        Assert.Contains("info message", standardOutput.ToString());
        Assert.DoesNotContain("warning message", standardOutput.ToString());
        Assert.DoesNotContain("error message", standardOutput.ToString());
        Assert.Contains("warning message", standardError.ToString());
        Assert.Contains("error message", standardError.ToString());
        Assert.DoesNotContain("info message", standardError.ToString());
    }

    [Fact]
    public void FileLoggerWritesImmediatelyAndFlushes()
    {
        var directory = CreateTempDirectory();
        try
        {
            var path = Path.Combine(directory, "nested", "deck.inp.psd.log");
            using var provider = new FileLoggerProvider(path);
            var logger = provider.CreateLogger("test");

            logger.LogInformation("first message");
            Assert.Contains("first message", ReadWhileOpen(path));

            logger.LogWarning("second message");
            var content = ReadWhileOpen(path);
            Assert.Contains("first message", content);
            Assert.Contains("second message", content);
            Assert.Contains("[Warning]", content);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void AddedFileProviderReceivesMessagesFromExistingLogger()
    {
        var directory = CreateTempDirectory();
        try
        {
            var standardOutput = new StringWriter();
            var standardError = new StringWriter();
            var logPath = Path.Combine(directory, "run.psd.log");

            using var loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.SetMinimumLevel(LogLevel.Information);
                builder.AddProvider(new ConsoleLoggerProvider(standardOutput, standardError));
            });
            var logger = loggerFactory.CreateLogger("test");

            logger.LogInformation("before file");
            loggerFactory.AddProvider(new FileLoggerProvider(logPath));
            logger.LogInformation("after file");

            Assert.Contains("before file", standardOutput.ToString());
            Assert.Contains("after file", standardOutput.ToString());
            var content = ReadWhileOpen(logPath);
            Assert.Contains("after file", content);
            Assert.DoesNotContain("before file", content);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ProgramWritesSuccessfulRunToConsoleAndLogFile()
    {
        var directory = CreateTempDirectory();
        var originalOutput = System.Console.Out;
        var originalError = System.Console.Error;
        try
        {
            var deckPath = Path.Combine(directory, "deck.inp");
            File.WriteAllText(deckPath, MinimalDeck);
            var standardOutput = new StringWriter();
            var standardError = new StringWriter();

            System.Console.SetOut(standardOutput);
            System.Console.SetError(standardError);
            var exitCode = global::RandoliX.Console.Program.Main([deckPath]);

            Assert.Equal(0, exitCode);
            Assert.Contains("Job: demo", standardOutput.ToString());
            Assert.Equal(string.Empty, standardError.ToString());

            var logPath = Path.Combine(directory, "deck.inp.psd.log");
            Assert.True(File.Exists(logPath));
            var logContent = File.ReadAllText(logPath);
            Assert.Contains("Control deck bound:", logContent);
            Assert.Contains("Job: demo", logContent);
            Assert.Contains("Gravity: 1", logContent);
            Assert.Contains("Output:", logContent);
            Assert.Contains("Spectra: 1", logContent);
            Assert.Contains("Steps: 1", logContent);
        }
        finally
        {
            System.Console.SetOut(originalOutput);
            System.Console.SetError(originalError);
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ProgramWritesFailedRunOnlyToConsole()
    {
        var directory = CreateTempDirectory();
        var originalOutput = System.Console.Out;
        var originalError = System.Console.Error;
        try
        {
            var deckPath = Path.Combine(directory, "broken.inp");
            File.WriteAllText(deckPath, MinimalDeck.Replace("*GRAVITY, 1\n", string.Empty));
            var standardOutput = new StringWriter();
            var standardError = new StringWriter();

            System.Console.SetOut(standardOutput);
            System.Console.SetError(standardError);
            var exitCode = global::RandoliX.Console.Program.Main([deckPath]);

            Assert.Equal(1, exitCode);
            Assert.Equal(string.Empty, standardOutput.ToString());
            Assert.Contains("error", standardError.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.Empty(Directory.GetFiles(directory, "*.psd.log"));
        }
        finally
        {
            System.Console.SetOut(originalOutput);
            System.Console.SetError(originalError);
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string ReadWhileOpen(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string CreateTempDirectory()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "RandoliX.Tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}

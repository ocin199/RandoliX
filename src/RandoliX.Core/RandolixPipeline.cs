using Microsoft.Extensions.Logging;
using RandoliX.Core.Abstractions.Io;
using RandoliX.Core.Slices.BindControlDeck;
using RandoliX.Core.Slices.BindControlDeck.Inputs;
using RandoliX.Core.Slices.ParseControlDeck;

namespace RandoliX.Core;

public static class RandolixPipeline
{
    public static RandolixRunResult Run(
        string controlDeckPath,
        IDeckFileSystem fileSystem,
        ILogger logger,
        Action<RandolixInput>? onInputBound = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(controlDeckPath);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(logger);

        var parse = ParseControlDeckHandler.Handle(
            new ParseControlDeckInput(controlDeckPath, fileSystem),
            cancellationToken);

        if (parse.HasErrors)
        {
            return RandolixRunResult.Failed(parse.Diagnostics);
        }

        var bind = BindControlDeckHandler.Handle(
            new BindControlDeckInput(parse.Document),
            cancellationToken);

        if (bind.HasErrors)
        {
            return RandolixRunResult.Failed(bind.Diagnostics);
        }

        var input = bind.Input!;
        onInputBound?.Invoke(input);

        logger.LogInformation(
            "Control deck bound: {ControlDeckPath} (job '{JobName}').",
            input.ControlDeckPath,
            input.JobName);

        return RandolixRunResult.Succeeded(input, bind.Diagnostics);
    }
}

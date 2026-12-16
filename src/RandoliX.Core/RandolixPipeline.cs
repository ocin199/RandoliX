using RandoliX.Core.Abstractions.Io;
using RandoliX.Core.Slices.BindControlDeck;
using RandoliX.Core.Slices.ParseControlDeck;

namespace RandoliX.Core;

public static class RandolixPipeline
{
    public static RandolixRunResult Run(
        string controlDeckPath,
        IDeckFileSystem fileSystem,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(controlDeckPath);
        ArgumentNullException.ThrowIfNull(fileSystem);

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

        return bind.HasErrors
            ? RandolixRunResult.Failed(bind.Diagnostics)
            : RandolixRunResult.Succeeded(bind.Input!, bind.Diagnostics);
    }
}

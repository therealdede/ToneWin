namespace ToneWin.Windows.Models;

public sealed class ToneCatalog
{
    public static ToneCatalog Empty { get; } = new([], []);

    public ToneCatalog(IReadOnlyList<ToneDefinition> fdma, IReadOnlyList<ToneDefinition> tdma)
    {
        Fdma = fdma;
        Tdma = tdma;
    }

    public IReadOnlyList<ToneDefinition> Fdma { get; init; }

    public IReadOnlyList<ToneDefinition> Tdma { get; init; }

    public IReadOnlyList<ToneDefinition> GetTones(bool useTdmaProfile) => useTdmaProfile ? Tdma : Fdma;
}

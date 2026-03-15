namespace ToneWin.Windows.Models;

public sealed class PlaybackTimings
{
    public int ToneADurationMs { get; init; } = 1000;

    public int ToneBDurationMs { get; init; } = 3000;

    public int GapAfterToneAMs { get; init; } = 1000;

    public int GapAfterPairMs { get; init; } = 750;
}

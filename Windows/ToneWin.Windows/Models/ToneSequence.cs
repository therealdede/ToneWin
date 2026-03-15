namespace ToneWin.Windows.Models;

public sealed class ToneSequence
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int Order { get; set; }

    public string FirstToneId { get; set; } = string.Empty;

    public string SecondToneId { get; set; } = string.Empty;
}

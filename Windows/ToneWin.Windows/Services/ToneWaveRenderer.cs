using System.Text;
using ToneWin.Windows.Models;

namespace ToneWin.Windows.Services;

public static class ToneWaveRenderer
{
    private const int SampleRate = 44_100;
    private const short BitsPerSample = 16;
    private const short ChannelCount = 1;
    private const double Amplitude = 0.25;
    private const double FadeDurationSeconds = 0.01;

    public static WaveRenderResult Render(
        IReadOnlyList<ToneSequence> sequences,
        IReadOnlyDictionary<string, ToneDefinition> toneLookup,
        PlaybackTimings timings)
    {
        List<short> samples = new();
        samples.Capacity = Math.Max(1, sequences.Count) * SampleRate * 6;

        for (int index = 0; index < sequences.Count; index++)
        {
            ToneSequence sequence = sequences[index];

            if (!toneLookup.TryGetValue(sequence.FirstToneId, out ToneDefinition? firstTone) ||
                !toneLookup.TryGetValue(sequence.SecondToneId, out ToneDefinition? secondTone))
            {
                throw new InvalidOperationException("One or more selected tones could not be found in the active tone set.");
            }

            AppendSineWave(samples, firstTone.Frequency, timings.ToneADurationMs);
            AppendSilence(samples, timings.GapAfterToneAMs);
            AppendSineWave(samples, secondTone.Frequency, timings.ToneBDurationMs);

            if (index < sequences.Count - 1)
            {
                AppendSilence(samples, timings.GapAfterPairMs);
            }
        }

        byte[] bytes = BuildWaveFile(samples);
        TimeSpan duration = TimeSpan.FromSeconds((double)samples.Count / SampleRate);
        return new WaveRenderResult(bytes, duration);
    }

    private static void AppendSineWave(List<short> samples, double frequency, int durationMs)
    {
        int frameCount = MillisecondsToFrames(durationMs);
        if (frameCount <= 0)
        {
            return;
        }

        int fadeFrames = Math.Max(1, (int)(FadeDurationSeconds * SampleRate));

        for (int frame = 0; frame < frameCount; frame++)
        {
            double t = (double)frame / SampleRate;
            double envelope = 1.0;

            if (frame < fadeFrames)
            {
                envelope = (double)frame / fadeFrames;
            }
            else if (frame >= frameCount - fadeFrames)
            {
                envelope = (double)(frameCount - frame - 1) / fadeFrames;
            }

            double sample = Math.Sin(2.0 * Math.PI * frequency * t) * Amplitude * Math.Max(0.0, envelope);
            samples.Add((short)(sample * short.MaxValue));
        }
    }

    private static void AppendSilence(List<short> samples, int durationMs)
    {
        int frameCount = MillisecondsToFrames(durationMs);
        if (frameCount <= 0)
        {
            return;
        }

        samples.AddRange(Enumerable.Repeat((short)0, frameCount));
    }

    private static int MillisecondsToFrames(int durationMs)
    {
        int sanitized = Math.Max(0, durationMs);
        return (int)Math.Round(sanitized / 1000.0 * SampleRate);
    }

    private static byte[] BuildWaveFile(IReadOnlyList<short> samples)
    {
        int subChunkSize = samples.Count * sizeof(short);
        int byteRate = SampleRate * ChannelCount * BitsPerSample / 8;
        short blockAlign = (short)(ChannelCount * BitsPerSample / 8);
        int chunkSize = 36 + subChunkSize;

        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream, Encoding.ASCII, leaveOpen: true);

        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(chunkSize);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(ChannelCount);
        writer.Write(SampleRate);
        writer.Write(byteRate);
        writer.Write(blockAlign);
        writer.Write(BitsPerSample);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(subChunkSize);

        foreach (short sample in samples)
        {
            writer.Write(sample);
        }

        writer.Flush();
        return stream.ToArray();
    }
}

public sealed record WaveRenderResult(byte[] Data, TimeSpan Duration);

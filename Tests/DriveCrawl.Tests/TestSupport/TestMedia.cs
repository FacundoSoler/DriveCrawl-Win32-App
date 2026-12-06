using System.Text;

namespace DriveCrawl.Tests.TestSupport;

/// <summary>
/// Writes tiny media files TagLib can read, so metadata tests need no binary fixtures.
/// </summary>
public static class TestMedia
{
    public static void WriteSilentWav(string path, int sampleRate, int seconds)
    {
        const short channels = 1;
        const short bitsPerSample = 8;
        int dataSize = sampleRate * seconds;

        using var writer = new BinaryWriter(File.Create(path));
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataSize);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * bitsPerSample / 8);
        writer.Write((short)(channels * bitsPerSample / 8));
        writer.Write(bitsPerSample);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(dataSize);
        writer.Write(Enumerable.Repeat((byte)128, dataSize).ToArray());
    }
}

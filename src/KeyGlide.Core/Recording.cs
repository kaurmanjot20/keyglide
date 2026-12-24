namespace KeyGlide.Core;

/// <summary>Text format for raw report samples: a header with the device descriptor,
/// then one "milliseconds base64" line per report.</summary>
public static class Recording
{
    private const string Header = "keyglide-recording 1 ";

    public static void WriteHeader(TextWriter writer, byte[] preparsed) =>
        writer.WriteLine(Header + Convert.ToBase64String(preparsed));

    public static void WriteReport(TextWriter writer, long milliseconds, byte[] report) =>
        writer.WriteLine($"{milliseconds} {Convert.ToBase64String(report)}");

    public static (byte[] Preparsed, IReadOnlyList<(long Milliseconds, byte[] Bytes)> Reports) Read(TextReader reader)
    {
        var first = reader.ReadLine();
        if (first?.StartsWith(Header) != true)
            throw new InvalidDataException("Not a KeyGlide recording, or an unsupported version.");

        var reports = new List<(long, byte[])>();
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(' ');
            reports.Add((long.Parse(parts[0]), Convert.FromBase64String(parts[1])));
        }
        return (Convert.FromBase64String(first[Header.Length..]), reports);
    }
}

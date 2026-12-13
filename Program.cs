using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("Pass one JSON input file");
    using var data = JsonDocument.Parse(File.ReadAllText(args[0]));
    Console.WriteLine(JsonSerializer.Serialize(Analyze(data.RootElement)));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or OverflowException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static object Analyze(JsonElement input)
{
    long resolution = input.GetProperty("ticksPerQuarter").GetInt64();
    var events = input.GetProperty("tempos").EnumerateArray().Select(row =>
    {
        if (row.GetArrayLength() != 2) throw new ArgumentException("Tempo rows need a tick and BPM");
        return (Tick: row[0].GetInt64(), Bpm: row[1].GetDecimal());
    }).OrderBy(item => item.Tick).ToArray();
    long[] positions = input.GetProperty("ticks").EnumerateArray().Select(item => item.GetInt64()).ToArray();
    if (resolution <= 0 || events.Length == 0 || events[0].Tick != 0 ||
        events.Any(item => item.Bpm is < 1 or > 10000) ||
        events.Select(item => item.Tick).Distinct().Count() != events.Length || positions.Any(tick => tick < 0))
        throw new ArgumentException("Require distinct nonnegative changes starting at zero and BPM between 1 and 10,000");
    long[] ticks = events.Select(item => item.Tick).ToArray();
    var elapsed = new decimal[events.Length];
    var ticksPerMinute = events.Select(item => resolution * item.Bpm).ToArray();
    for (int i = 1; i < ticks.Length; i++)
        elapsed[i] = elapsed[i - 1] + Duration(i - 1, ticks[i] - ticks[i - 1]);
    decimal Duration(int segment, long delta) => 60m * delta / ticksPerMinute[segment];
    var seconds = positions.Select(tick =>
    {
        int index = Array.BinarySearch(ticks, tick);
        if (index < 0) index = ~index - 1;
        return Math.Round(elapsed[index] + Duration(index, tick - ticks[index]), 8);
    });
    var ticksFromSeconds = input.TryGetProperty("secondsToTicks", out var times)
        ? times.EnumerateArray().Select(item =>
        {
            var time = item.GetDecimal();
            if (time < 0) throw new ArgumentException("Elapsed seconds must be nonnegative");
            int segment = Array.BinarySearch(elapsed, time);
            if (segment < 0) segment = ~segment - 1;
            var offset = (time - elapsed[segment]) * ticksPerMinute[segment] / 60m;
            var nearest = decimal.ToInt64(decimal.Round(offset, 0, MidpointRounding.AwayFromZero));
            return checked(ticks[segment] + nearest);
        }).ToArray()
        : Array.Empty<long>();
    return new { seconds, tempoChanges = events.Length, ticksFromSeconds };
}

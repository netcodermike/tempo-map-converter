# Tempo Map Converter

Translate musical tick offsets into elapsed seconds while accounting for tempo changes.

![Sample run from Tempo Map Converter](docs/demo.webp)

## Run

Install .NET 8 SDK and runtime. Run these commands from the repository root.

```sh
dotnet build --nologo
dotnet bin/Debug/net8.0/App.dll sample.json
```

Replace `sample.json` with a JSON file following the same structure. The app prints a JSON report to standard output.

Give a positive ticks-per-quarter resolution, [tick, quarter-note BPM] changes, and tick positions to look up. Include a tempo at tick zero and use at most one change per tick.

Add an optional `secondsToTicks` array of elapsed times to look up the nearest tick in the same tempo map. Halfway values round to the later tick. The `ticksFromSeconds` result preserves input order. Forward results are rounded to eight decimal places. Supply unrounded times to the inverse lookup when you need sub-tick accuracy.

## Verify

Run `python check.py` with Python 3.11 or newer after the build step when applicable. The check verifies the bundled scenario and confirms that an invalid input returns an error.

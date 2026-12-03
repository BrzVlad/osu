# Android gameplay benchmark (android-gc-bench branch)

This branch adds an opt-in automated mode to `osu.Game.Tests.Android` for measuring runtime and GC behaviour on Android while the game actually runs.
The build, run and analysis harness lives outside this repository (`benchmarks/android/osu`), which uses this branch as a submodule.

## Launch extras

- `--ez run-gameplay-benchmark true`: plays the `TestSceneAutoplay` beatmap at normal speed for osu!, taiko, catch and mania with autoplay.
  - `--ei benchmark-seconds N` (default 180): measured time, split evenly between the four rulesets.
  - `--ei warmup-seconds N` (default 10): unmeasured gameplay before each ruleset's measurement.
- `--ez run-autoplay-test true`: runs the original `TestSceneAutoplay` functional test.

Without extras, the app starts the normal interactive test browser.

## Logcat output (tag `OSUBENCH`)

| Line | Meaning |
| --- | --- |
| `INFO key=value` | Runtime, device and configuration details. |
| `FRAMELOG frequency=F window_ms=500 slow_ms=30` | `Stopwatch` frequency used by every `ts` value. |
| `FPS ts= start_ts= frames= window_ms= fps= max_ms=` | Draw-loop iterations in one window of at least 500 ms. |
| `SLOW ts= delta_ms=` | An interval longer than 30 ms between consecutive draw-loop iterations, ending at `ts`. |
| `PHASE ts= name=` | `started`, `warmup-start:<ruleset>`, `measure-start:<ruleset>`, `measure-end:<ruleset>`, `finished`. |
| `CASE ruleset= elapsed_s= gameplay_s= score_before= score_after= gc_latency_mode=` | Sanity data for each measured ruleset. |
| `RESULT PASS` or `RESULT FAIL: ...` | Final status. |

Phase markers are also written to the `OsuBench` EventSource (`PhaseMarker(name, timestamp)`), so `ts` values can be aligned with an EventPipe trace.

Draw intervals are measured with a callback on the draw thread scheduler. They include frame limiting, scheduling and any GC suspension. They are not Android display presentation times.

`global.json` on this branch allows newer and prerelease SDKs, so the APK can be built with .NET 11 or with a locally built dotnet/android SDK.
Set `AndroidTestTargetFramework` (for example `net11.0-android`) to change the test APK target framework; shared game projects stay on `net10.0`.

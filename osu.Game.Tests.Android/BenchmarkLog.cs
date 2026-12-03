// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Globalization;

namespace osu.Game.Tests
{
    /// <summary>
    /// Writes machine-readable benchmark lines to logcat (tag <see cref="TAG"/>).
    /// Phase markers are also emitted through the "OsuBench" EventSource so that a host-side analyzer can map
    /// the <see cref="Stopwatch"/> timestamps in logcat onto the timeline of an EventPipe trace.
    /// </summary>
    [EventSource(Name = "OsuBench")]
    public sealed class BenchmarkLog : EventSource
    {
        public const string TAG = "OSUBENCH";

        private static readonly BenchmarkLog instance = new BenchmarkLog();

        private BenchmarkLog()
        {
        }

        public static void Line(string message) => global::Android.Util.Log.Info(TAG, message);

        public static void Info(string key, object? value) => Line(string.Create(CultureInfo.InvariantCulture, $"INFO {key}={value}"));

        public static void Phase(string name)
        {
            long timestamp = Stopwatch.GetTimestamp();
            instance.PhaseMarker(name, timestamp);
            Line(string.Create(CultureInfo.InvariantCulture, $"PHASE ts={timestamp} name={name}"));
        }

        [Event(1, Level = EventLevel.Informational)]
        public void PhaseMarker(string name, long timestamp) => WriteEvent(1, name, timestamp);
    }
}

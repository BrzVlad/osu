// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Diagnostics;
using System.Globalization;
using osu.Framework.Platform;
using osu.Framework.Threading;

namespace osu.Game.Tests
{
    /// <summary>
    /// Timestamps every draw-loop iteration and logs to logcat:
    /// <list type="bullet">
    /// <item>an FPS line for every window of at least <see cref="WINDOW_MILLISECONDS"/>;</item>
    /// <item>a SLOW line for every interval between consecutive frames longer than <see cref="SLOW_FRAME_MILLISECONDS"/>.</item>
    /// </list>
    /// Per-frame work does not allocate; strings are only built when a line is written.
    /// </summary>
    public sealed class FrameStatsLogger : IDisposable
    {
        public const double WINDOW_MILLISECONDS = 500;
        public const double SLOW_FRAME_MILLISECONDS = 30;

        private readonly ScheduledDelegate sampler;

        private long previous;
        private long windowStart;
        private int frames;
        private double maxMilliseconds;

        public FrameStatsLogger(GameHost host)
        {
            BenchmarkLog.Line(string.Create(CultureInfo.InvariantCulture,
                $"FRAMELOG frequency={Stopwatch.Frequency} window_ms={WINDOW_MILLISECONDS} slow_ms={SLOW_FRAME_MILLISECONDS}"));
            sampler = host.DrawThread.Scheduler.AddDelayed(onFrame, 0, true);
        }

        private void onFrame()
        {
            long now = Stopwatch.GetTimestamp();

            if (previous == 0)
            {
                previous = windowStart = now;
                return;
            }

            double delta = Stopwatch.GetElapsedTime(previous, now).TotalMilliseconds;
            previous = now;
            frames++;
            maxMilliseconds = Math.Max(maxMilliseconds, delta);

            if (delta > SLOW_FRAME_MILLISECONDS)
                BenchmarkLog.Line(string.Create(CultureInfo.InvariantCulture, $"SLOW ts={now} delta_ms={delta:F3}"));

            double window = Stopwatch.GetElapsedTime(windowStart, now).TotalMilliseconds;

            if (window >= WINDOW_MILLISECONDS)
            {
                BenchmarkLog.Line(string.Create(CultureInfo.InvariantCulture,
                    $"FPS ts={now} start_ts={windowStart} frames={frames} window_ms={window:F3} fps={frames * 1000 / window:F2} max_ms={maxMilliseconds:F3}"));
                windowStart = now;
                frames = 0;
                maxMilliseconds = 0;
            }
        }

        public void Dispose() => sampler.Cancel();
    }
}

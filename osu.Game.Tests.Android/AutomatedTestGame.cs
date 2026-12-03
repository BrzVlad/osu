// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;
using osu.Framework.Allocation;
using osu.Framework.Configuration;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Tests.Visual.Gameplay;

namespace osu.Game.Tests
{
    /// <summary>
    /// Runs either the original autoplay functional test or the timed gameplay benchmark without user interaction.
    /// Progress and the final result are written to logcat with the <see cref="BenchmarkLog.TAG"/> tag.
    /// </summary>
    public partial class AutomatedTestGame : OsuGameBase
    {
        [Cached]
        private readonly GameplayBenchmarkOptions options;

        private readonly bool benchmark;
        private FrameStatsLogger? frameLogger;

        public AutomatedTestGame(GameplayBenchmarkOptions? options = null)
        {
            benchmark = options != null;
            this.options = options ?? new GameplayBenchmarkOptions();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (benchmark)
            {
                var config = Host.Dependencies.Get<FrameworkConfigManager>();
                BenchmarkLog.Info("runtime", RuntimeInformation.FrameworkDescription);
                BenchmarkLog.Info("corelib", informationalVersion(typeof(object).Assembly));
                BenchmarkLog.Info("mono_android", informationalVersion(typeof(global::Android.App.Activity).Assembly));
                BenchmarkLog.Info("device", global::Android.OS.Build.Manufacturer + " " + global::Android.OS.Build.Model);
                BenchmarkLog.Info("android_api", (int)global::Android.OS.Build.VERSION.SdkInt);
                BenchmarkLog.Info("processors", Environment.ProcessorCount);
                BenchmarkLog.Info("gc_server", GCSettings.IsServerGC);
                BenchmarkLog.Info("gc_latency_mode", GCSettings.LatencyMode);
                BenchmarkLog.Info("execution_mode", config.Get<ExecutionMode>(FrameworkSetting.ExecutionMode));
                BenchmarkLog.Info("frame_sync", config.Get<FrameSync>(FrameworkSetting.FrameSync));
                BenchmarkLog.Info("measure_seconds", options.TotalSeconds);
                BenchmarkLog.Info("warmup_seconds_per_ruleset", options.WarmupSeconds);
                BenchmarkLog.Phase("started");
                frameLogger = new FrameStatsLogger(Host);
            }

            Add(new AutoplayTestBrowser(benchmark, result =>
            {
                frameLogger?.Dispose();
                BenchmarkLog.Phase("finished");
                BenchmarkLog.Line($"RESULT {result}");
            }));
        }

        private static string? informationalVersion(Assembly assembly) =>
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        private partial class AutoplayTestBrowser : TestBrowser
        {
            private readonly Action<string> completed;

            public AutoplayTestBrowser(bool benchmark, Action<string> completed)
            {
                this.completed = completed;
                TestTypes.Clear();
                TestTypes.Add(benchmark ? typeof(GameplayBenchmarkScene) : typeof(TestSceneAutoplay));
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                var test = CurrentTest;
                test.OnLoadComplete += _ => Schedule(() => test.RunAllSteps(
                    onCompletion: () => completed("PASS"),
                    onError: (step, error) => completed($"FAIL: {step.Text}: {error}")));
            }
        }
    }
}

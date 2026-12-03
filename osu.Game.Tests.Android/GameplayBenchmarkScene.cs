// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using osu.Framework.Allocation;
using osu.Framework.Testing.Drawables.Steps;
using osu.Game.Rulesets.Scoring;
using osu.Game.Tests.Visual.Gameplay;

namespace osu.Game.Tests
{
    public sealed class GameplayBenchmarkOptions
    {
        public int TotalSeconds { get; }
        public int WarmupSeconds { get; }

        public GameplayBenchmarkOptions(int totalSeconds = 180, int warmupSeconds = 10)
        {
            if (totalSeconds < 4 || totalSeconds > 600)
                throw new ArgumentOutOfRangeException(nameof(totalSeconds), "Measurement duration must be between 4 and 600 seconds.");

            if (warmupSeconds < 0 || warmupSeconds > 30)
                throw new ArgumentOutOfRangeException(nameof(warmupSeconds), "Warmup must be between 0 and 30 seconds per ruleset.");

            TotalSeconds = totalSeconds;
            WarmupSeconds = warmupSeconds;
        }
    }

    public partial class GameplayBenchmarkScene : TestSceneAutoplay
    {
        [Resolved]
        private GameplayBenchmarkOptions options { get; set; } = null!;

        private readonly Stopwatch measurement = new Stopwatch();

        protected override void AddCheckSteps()
        {
            long scoreBefore = 0;
            double gameplayTimeBefore = 0;

            AddUntilStep("autoplay is scoring", () => Player.ScoreProcessor.TotalScore.Value > 0);
            AddStep("start warmup", () => BenchmarkLog.Phase($"warmup-start:{Ruleset.Value.ShortName}"));
            AddStep(new DurationStep("warm up gameplay", () => options.WarmupSeconds) { IsSetupStep = false });
            AddStep("start measurement", () =>
            {
                scoreBefore = Player.ScoreProcessor.TotalScore.Value;
                gameplayTimeBefore = Player.GameplayClockContainer.CurrentTime;
                measurement.Restart();
                BenchmarkLog.Phase($"measure-start:{Ruleset.Value.ShortName}");
            });
            AddStep(new DurationStep("measure normal-speed gameplay", () => options.TotalSeconds / 4.0) { IsSetupStep = false });
            AddStep("finish measurement", () =>
            {
                measurement.Stop();
                BenchmarkLog.Phase($"measure-end:{Ruleset.Value.ShortName}");
                BenchmarkLog.Line(string.Create(CultureInfo.InvariantCulture,
                    $"CASE ruleset={Ruleset.Value.ShortName} elapsed_s={measurement.Elapsed.TotalSeconds:F3} "
                    + $"gameplay_s={(Player.GameplayClockContainer.CurrentTime - gameplayTimeBefore) / 1000:F3} "
                    + $"score_before={scoreBefore} score_after={Player.ScoreProcessor.TotalScore.Value} gc_latency_mode={GCSettings.LatencyMode}"));
            });
            AddAssert("score advanced during measurement", () => Player.ScoreProcessor.TotalScore.Value > scoreBefore);
            AddAssert("gameplay advanced at normal speed", () =>
                Math.Abs((Player.GameplayClockContainer.CurrentTime - gameplayTimeBefore) / 1000 - measurement.Elapsed.TotalSeconds) < 1);
            AddAssert("autoplay has no misses", () => Player.ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Miss) == 0);
        }

        private partial class DurationStep : StepButton
        {
            private readonly Stopwatch timer = new Stopwatch();
            private readonly Func<double> seconds;

            public override int RequiredRepetitions => timer.Elapsed.TotalSeconds >= seconds() ? 0 : int.MaxValue;

            public DurationStep(string text, Func<double> seconds)
            {
                Text = text;
                this.seconds = seconds;
                Action = () =>
                {
                    timer.Start();
                    if (timer.Elapsed.TotalSeconds >= seconds())
                        Success();
                };
            }

            public override void Reset()
            {
                base.Reset();
                timer.Reset();
            }
        }
    }
}

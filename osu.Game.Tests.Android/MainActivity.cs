// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Reflection;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using osu.Framework.Android;

namespace osu.Game.Tests.Android
{
    [Activity(ConfigurationChanges = DEFAULT_CONFIG_CHANGES, Exported = true, LaunchMode = DEFAULT_LAUNCH_MODE, MainLauncher = true)]
    public class MainActivity : AndroidGameActivity
    {
        protected override Framework.Game CreateGame()
        {
            if (Intent?.GetBooleanExtra("run-gameplay-benchmark", false) == true)
            {
                return new AutomatedTestGame(new GameplayBenchmarkOptions(
                    Intent.GetIntExtra("benchmark-seconds", 180),
                    Intent.GetIntExtra("warmup-seconds", 10)));
            }

            return Intent?.GetBooleanExtra("run-autoplay-test", false) == true ? new AutomatedTestGame() : new OsuTestBrowser();
        }

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            if (Intent?.GetBooleanExtra("run-autoplay-test", false) == true || Intent?.GetBooleanExtra("run-gameplay-benchmark", false) == true)
            {
                RequestedOrientation = ScreenOrientation.Landscape;
                Window!.AddFlags(WindowManagerFlags.KeepScreenOn);

                // Allow unattended runs on a locked device without unlocking it.
                if (OperatingSystem.IsAndroidVersionAtLeast(27))
                {
                    SetShowWhenLocked(true);
                    SetTurnScreenOn(true);
                }
            }

            // See the comment in OsuGameActivity
            Assembly.Load("osu.Game.Rulesets.Osu");
            Assembly.Load("osu.Game.Rulesets.Taiko");
            Assembly.Load("osu.Game.Rulesets.Catch");
            Assembly.Load("osu.Game.Rulesets.Mania");
        }
    }
}

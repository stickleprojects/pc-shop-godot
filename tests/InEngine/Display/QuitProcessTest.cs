using System.Diagnostics;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Display;

/// <summary>
/// AC6, the real path: Quit with the default action ends the game. The other PauseMenu tests swap
/// the action so the test run survives; this one starts the game in its own headless Godot process,
/// opens the Esc menu and presses Quit, and the process must exit by itself with code 0.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class QuitProcessTest
{
    // Chosen, not derived: a headless Godot starts, opens the menu and quits well inside this, even on a loaded CI runner.
    private const int TimeoutMs = 30_000;

    [TestCase]
    public void Pressing_Quit_with_the_default_action_ends_the_process_with_exit_code_0()
    {
        var start = new ProcessStartInfo(OS.GetExecutablePath())
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in new[] { "--headless", "--path", ProjectSettings.GlobalizePath("res://"), "res://tests/Game/quit_driver.tscn" })
        {
            start.ArgumentList.Add(arg);
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        var exited = process.WaitForExit(TimeoutMs);
        if (!exited)
        {
            process.Kill(true);
            process.WaitForExit();
        }

        AssertThat(exited).OverrideFailureMessage($"the game did not quit within {TimeoutMs} ms of Quit being pressed\n{output.Result}\n{errors.Result}").IsTrue();
        AssertThat(process.ExitCode).OverrideFailureMessage($"exit code, output:\n{output.Result}\n{errors.Result}").IsEqual(0);
    }
}

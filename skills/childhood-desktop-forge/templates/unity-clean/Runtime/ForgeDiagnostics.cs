using System;
using System.IO;
using System.Threading;
using UnityEngine;

namespace ChildhoodForge
{
    /// <summary>
    /// Frame watchdog that writes a heartbeat from a background thread. It exists
    /// because "the controls stopped working" has four very different causes and
    /// only a heartbeat can tell them apart after the fact:
    ///
    /// | Heartbeat | Meaning |
    /// | --- | --- |
    /// | frames keep rising | the loop is alive; the problem is input or game state |
    /// | heartbeat continues, `frames` frozen | the main thread hung |
    /// | heartbeat stops too | macOS suspended the whole app (App Nap, sleep) |
    /// | file never written | the build never reached the game bootstrap |
    ///
    /// On by default in a macOS standalone build (`-forgeNoDiag` turns it off)
    /// because the interesting failures cannot be reproduced in the editor. Other
    /// platforms only write it when `-forgeDiag` is passed.
    ///
    /// Usage, from the game bootstrap:
    ///
    /// ```csharp
    /// ForgeDiagnostics.Start();
    /// // every frame
    /// ForgeDiagnostics.Tick();
    /// // a few times a second, whatever you will want to know later
    /// ForgeDiagnostics.Report(
    ///     $"move={move} held={held} os={heldNative} unity={heldUnity} "
    ///     + $"focus={(Application.isFocused ? 1 : 0)} paused={paused} run={state}");
    /// ```
    /// </summary>
    public static class ForgeDiagnostics
    {
        private const int HeartbeatIntervalMilliseconds = 5000;
        private const long MaxLogBytes = 256 * 1024;

        private static volatile int _frames;
        private static volatile string _state = "not sampled yet";
        private static volatile bool _running;
        private static int _lastReportFrame = -1000;
        private static string _path;

        /// <summary>Full path of the log, once <see cref="Start"/> has run.</summary>
        public static string Path => _path;

        public static void Start()
        {
            if (_running || HasArgument("-forgeNoDiag"))
            {
                return;
            }

#if !UNITY_STANDALONE_OSX || UNITY_EDITOR
            if (!HasArgument("-forgeDiag"))
            {
                return;
            }
#endif

            _path = System.IO.Path.Combine(
                Application.persistentDataPath,
                "forge-diag.log");

            try
            {
                File.AppendAllText(
                    _path,
                    $"--- diag session {DateTime.Now:yyyy-MM-dd HH:mm:ss} ---"
                    + Environment.NewLine);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Forge] diag log unavailable: {exception.Message}");
                return;
            }

            _running = true;
            Debug.Log($"[Forge] diagnostics writing to {_path}");

            var thread = new Thread(Loop)
            {
                IsBackground = true,
                Name = "ForgeDiag"
            };
            thread.Start();
        }

        /// <summary>
        /// Records what the main thread sees right now. Rate limited to roughly
        /// four times a second: a heartbeat is a snapshot, not a trace.
        /// </summary>
        public static void Report(string state)
        {
            if (!_running || Time.frameCount - _lastReportFrame < 15)
            {
                return;
            }

            _lastReportFrame = Time.frameCount;
            _state = state;
        }

        /// <summary>Counts one frame. Call once per Update.</summary>
        public static void Tick()
        {
            if (_running)
            {
                _frames++;
            }
        }

        private static void Loop()
        {
            var previousFrames = 0;
            var stalledSamples = 0;

            while (_running)
            {
                Thread.Sleep(HeartbeatIntervalMilliseconds);
                var frames = _frames;
                var delta = frames - previousFrames;
                previousFrames = frames;

                stalledSamples = delta == 0 ? stalledSamples + 1 : 0;

                var line = $"{DateTime.Now:HH:mm:ss} frames={frames} "
                           + $"delta={delta}/{HeartbeatIntervalMilliseconds / 1000}s "
                           + (delta == 0
                               ? $"MAIN THREAD STALLED {stalledSamples} samples"
                               : "ok")
                           + $" | {_state}";

                try
                {
                    var info = new FileInfo(_path);
                    if (info.Exists && info.Length > MaxLogBytes)
                    {
                        File.WriteAllText(
                            _path,
                            $"--- diag log trimmed {DateTime.Now:yyyy-MM-dd HH:mm:ss} ---"
                            + Environment.NewLine);
                    }

                    File.AppendAllText(_path, line + Environment.NewLine);
                }
                catch
                {
                    // Diagnostics must never take the game down.
                }
            }
        }

        /// <summary>
        /// `open --args` does not reach a Unity build: the player receives its own
        /// argument list, so launch the inner executable directly when a flag has
        /// to arrive. Defaults are the other way around for exactly this reason.
        /// </summary>
        private static bool HasArgument(string flag)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                if (string.Equals(arguments[index], flag, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

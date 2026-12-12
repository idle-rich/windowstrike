using System;
using System.IO;
using System.Threading;
using UnityEngine;

namespace ChildhoodForge
{
    /// <summary>
    /// Opt-in heartbeat. A worker can still report a stationary frame counter
    /// while the main loop is blocked. All Unity reads stay on the main thread.
    /// </summary>
    internal sealed class ForgeDiagnostics : IDisposable
    {
        private const int IntervalMs = 5000;
        private const long MaxLogBytes = 256 * 1024;
        private readonly string _path;
        private readonly Timer _timer;
        private volatile int _frames;
        private volatile bool _focused;
        private volatile bool _manualPause;
        private volatile bool _focusPause;
        private int _unityInput;
        private int _nativeInput;
        private int _lastFrame;
        private int _writing;
        private volatile bool _disposed;

        private ForgeDiagnostics(string path)
        {
            _path = path;
            _timer = new Timer(Write, null, IntervalMs, IntervalMs);
        }

        public static ForgeDiagnostics Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-forgeDiag") < 0 || Array.IndexOf(args, "-forgeNoDiag") >= 0)
            {
                return null;
            }

            try
            {
                var path = Path.Combine(Application.persistentDataPath, "forge-diag.log");
                File.AppendAllText(path, $"--- {DateTime.UtcNow:O} ---{Environment.NewLine}");
                return new ForgeDiagnostics(path);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Forge] Diagnostics unavailable: {error.Message}");
                return null;
            }
        }

        public void Tick(bool focused, bool manualPause, bool focusPause)
        {
            _focused = focused;
            _manualPause = manualPause;
            _focusPause = focusPause;
            _frames++;
        }

        public void RecordInput(bool unity, bool native)
        {
            if (unity) Interlocked.Exchange(ref _unityInput, 1);
            if (native) Interlocked.Exchange(ref _nativeInput, 1);
        }

        public void Dispose()
        {
            _disposed = true;
            _timer.Dispose();
        }

        private void Write(object state)
        {
            if (_disposed || Interlocked.Exchange(ref _writing, 1) != 0)
            {
                return;
            }

            try
            {
                var frames = _frames;
                var line = $"{DateTime.UtcNow:O} frames={frames} delta={frames - _lastFrame}"
                    + $" focus={_focused} manualPause={_manualPause} focusPause={_focusPause}"
                    + $" unityInput={Interlocked.Exchange(ref _unityInput, 0) != 0}"
                    + $" nativeInput={Interlocked.Exchange(ref _nativeInput, 0) != 0}"
                    + Environment.NewLine;
                _lastFrame = frames;
                if (new FileInfo(_path).Length >= MaxLogBytes)
                {
                    File.WriteAllText(_path, line);
                }
                else
                {
                    File.AppendAllText(_path, line);
                }
            }
            catch (Exception)
            {
                // A missing or unwritable diagnostic log must not stop gameplay.
                Dispose();
            }
            finally
            {
                Interlocked.Exchange(ref _writing, 0);
            }
        }
    }
}

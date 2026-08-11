using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace ECHO_OS.Services
{
    // OOP: ENCAPSULATION - TTS logic hidden
    // OOP: IDisposable - Cleanup pattern
    // DEVELOPED BY: Armash Talha
    // RELATED TO: MainWindow.xaml.cs - Imp(), Norm(), ExecuteSpeech(), Welcome()
    public class TtsService : IDisposable
    {
        private string? _espeakPath;
        private Process? _current;
        private bool _disposed;
        private readonly object _lock = new();

        public bool IsAvailable => !string.IsNullOrEmpty(_espeakPath) && File.Exists(_espeakPath);

        public TtsService(string baseDir)
        {
            try
            {
                string local = Path.Combine(baseDir ?? AppDomain.CurrentDomain.BaseDirectory, "espeak.exe");
                _espeakPath = File.Exists(local) ? local : (File.Exists("espeak.exe") ? "espeak.exe" : null);
            }
            catch { _espeakPath = null; }
        }

        // Called from Imp() in MainWindow - stops current speech
        public void Stop()
        {
            lock (_lock)
            {
                try { _current?.Kill(); } catch { }
                try { _current?.Dispose(); } catch { }
                _current = null;
            }
        }

        // Called from ExecuteSpeech() in MainWindow
        public void Speak(string text)
        {
            if (!IsAvailable || string.IsNullOrWhiteSpace(text)) return;
            Task.Run(() => SpeakInternal(text));
        }

        private void SpeakInternal(string text)
        {
            lock (_lock)
            {
                try
                {
                    if (_current != null && !_current.HasExited)
                    {
                        try { _current.Kill(); } catch { }
                        _current?.Dispose();
                        _current = null;
                    }

                    string safe = text.Replace("\"", "'").Replace("\n", " ");
                    string args = $"\"{safe}\" -v en-us+f4 -s 120 -a 200";
                    var psi = new ProcessStartInfo(_espeakPath!, args) { CreateNoWindow = true, UseShellExecute = false };
                    _current = Process.Start(psi);
                    if (_current != null)
                    {
                        _current.EnableRaisingEvents = true;
                        _current.Exited += (s, e) => { lock (_lock) { _current?.Dispose(); _current = null; } };
                    }
                }
                catch (Exception ex) { Debug.WriteLine($"TTS Error: {ex.Message}"); }
            }
        }

        // OOP: POLYMORPHISM - Method overloading
        public void Speak(string text, int customSpeed) => Speak(text);

        // OOP: IDisposable PATTERN
        public void Dispose()
        {
            if (_disposed) return;
            Stop();
            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
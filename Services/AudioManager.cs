using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Threading.Tasks;

namespace ECHO_OS.Services
{
    // OOP: ENCAPSULATION - Audio logic hidden
    // OOP: IDisposable - Cleanup pattern
    // DEVELOPED BY: Armash Talha
    // RELATED TO: MainWindow.xaml.cs - Play(), PlayAlienSound(), ActivateWarningState()
    public class AudioManager : IDisposable
    {
        private readonly Dictionary<string, string> _paths = new();
        private readonly List<MediaPlayer> _players = new();
        private MediaPlayer? _ambient, _warning;
        private bool _disposed;

        public AudioManager(string baseDir)
        {
            string dir = Path.Combine(baseDir ?? AppDomain.CurrentDomain.BaseDirectory, "Assets");
            string[] files = { "ambient.wav", "anomaly.wav", "glitch.wav", "hover.wav", "module_open.wav", "startup.wav", "warning.wav", "o1.mp3", "o2.mp3", "o3.mp3", "o4.mp3" };
            foreach (var f in files) { string p = Path.Combine(dir, f); if (File.Exists(p)) _paths[f] = p; }
        }

        // OOP: POLYMORPHISM - Different behavior for ambient vs one-shot
        public void PlayAudioFile(string file, bool restart = true)
        {
            if (!_paths.ContainsKey(file)) return;
            if (file == "ambient.wav") PlayAmbient(restart);
            else PlayOneShot(file);
        }

        private void PlayAmbient(bool restart)
        {
            if (_ambient == null)
            {
                _ambient = new MediaPlayer();
                _ambient.Open(new Uri(_paths["ambient.wav"], UriKind.Absolute));
                _ambient.Volume = 1.0;
                _ambient.MediaEnded += (s, e) => { if (_ambient != null) { _ambient.Position = TimeSpan.Zero; _ambient.Play(); } };
                _ambient.Play();
            }
            else if (restart) { _ambient.Stop(); _ambient.Position = TimeSpan.Zero; _ambient.Play(); }
        }

        private void PlayOneShot(string file)
        {
            var p = new MediaPlayer();
            _players.Add(p);
            p.Open(new Uri(_paths[file], UriKind.Absolute));
            p.Volume = 1.0;
            p.MediaOpened += (s, e) => p.Play();
            p.MediaEnded += (s, e) => { p.Close(); _players.Remove(p); };
            p.MediaFailed += (s, e) => { p.Close(); _players.Remove(p); };
        }

        // OOP: POLYMORPHISM - Async version for alien sounds
        public async Task<bool> PlayAlienSoundAsync(int key)
        {
            string file = key switch { 1 => "o1.mp3", 2 => "o2.mp3", 3 => "o3.mp3", 4 => "o4.mp3", _ => "" };
            if (string.IsNullOrEmpty(file) || !_paths.ContainsKey(file)) return false;

            var tcs = new TaskCompletionSource<bool>();
            var p = new MediaPlayer();
            p.Open(new Uri(_paths[file], UriKind.Absolute));
            p.Volume = 1.0;
            p.MediaOpened += (s, e) => p.Play();
            p.MediaEnded += (s, e) => { p.Close(); tcs.TrySetResult(true); };
            p.MediaFailed += (s, e) => { p.Close(); tcs.TrySetResult(false); };

            var timeout = Task.Delay(3000);
            var completed = await Task.WhenAny(tcs.Task, timeout);
            if (completed == timeout) { p.Stop(); p.Close(); return false; }
            return await tcs.Task;
        }

        // Called from ActivateWarningState() in MainWindow
        public void StartWarningLoop()
        {
            try
            {
                StopWarningLoop();
                if (!_paths.ContainsKey("warning.wav")) return;
                _warning = new MediaPlayer();
                _warning.Open(new Uri(_paths["warning.wav"], UriKind.Absolute));
                _warning.Volume = 1.0;
                _warning.MediaEnded += (s, e) => { if (_warning != null) { _warning.Position = TimeSpan.Zero; _warning.Play(); } };
                _warning.Play();
            }
            catch { }
        }

        // Called from DeactivateWarningState() in MainWindow
        public void StopWarningLoop()
        {
            if (_warning != null) { _warning.Stop(); _warning.Close(); _warning = null; }
        }

        public void StopAmbient() { if (_ambient != null) { _ambient.Stop(); _ambient.Close(); _ambient = null; } }

        // OOP: IDisposable PATTERN
        public void Dispose()
        {
            if (_disposed) return;
            StopWarningLoop(); StopAmbient();
            foreach (var p in _players) { p.Stop(); p.Close(); }
            _players.Clear();
            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
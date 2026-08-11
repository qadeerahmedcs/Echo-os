using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using ECHO_OS.Services;

namespace ECHO_OS
{
    // OOP: INHERITANCE - MainWindow inherits from Window
    // DEVELOPED BY: Ebad Akram (Lead/UI), Qadeer Ahmed (Logic), Jazib Kamran (Alien Game), Armash Talha (Audio/Speech)
    // RELATED FILES: AudioManager.cs, TtsService.cs
    public partial class MainWindow : Window
    {
        // ================================================== FIELDS ==================================================
        private DispatcherTimer? _mainTimer, _fastTimer, _partTimer, _scanTimer;
        private readonly Random _rnd = new();

        private readonly List<Ellipse> _orbParts = new(), _alienParts = new(), _ripples = new();
        private readonly List<string> _logs = new(), _obs = new(), _mems = new(), _timeline = new();
        private DateTime _start;
        private double _w = 1920, _h = 1080;

        private Rectangle? _line1, _line2;
        private double _p1, _p2;
        private bool _down1 = true, _up2 = true, _scanActive, _isScanning;

        private double _sig, _noise, _sync, _stab, _drift, _obsStr, _conf;
        private int _layers = 1, _anchors = 1, _aware = 1, _mem, _obsCnt, _anom, _egg;
        private readonly double _tSig = 92, _tSync = 45, _tStab = 85, _tObs = 45;

        private AudioManager? _audio;
        private TtsService? _tts;

        private readonly Queue<Action> _speechQ = new();
        private bool _speaking, _welcomeDone, _alienActive;
        private DateTime _lastImportant = DateTime.MinValue;

        private int _clickCount;

        private bool _inAlien, _waitKey, _playingSound, _hasPlayed;
        private int _cycle, _step, _completed;
        private readonly List<List<int>> _cycles = new() { new() { 1, 2, 3, 4 }, new() { 1, 2, 3, 4 }, new() { 1, 2, 3 }, new() { 3, 2, 4 } };

        private double _orbScale = 1.0;
        private bool _orbGrowing = true;
        private double _partAngle, _alienAngle;
        // ============================================================================================================

        public MainWindow()
        {
            try
            {
                InitializeComponent();
                Setup();
                _audio = new AudioManager(AppDomain.CurrentDomain.BaseDirectory);
                _tts = new TtsService(AppDomain.CurrentDomain.BaseDirectory);
                StartTimers();
                this.PreviewKeyDown += OnAlienKey;

                _audio?.PlayAudioFile("ambient.wav");
                _audio?.PlayAudioFile("startup.wav");
                FillBars();

                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
                t.Tick += (s, e) => { t.Stop(); Welcome(); };
                t.Start();
            }
            catch (Exception ex) { Log($"FATAL: {ex.Message}"); }
        }

        // ================================================ SETUP ================================================
        private void Setup()
        {
            try
            {
                WindowState = WindowState.Maximized;
                WindowStyle = WindowStyle.None;
                var wa = SystemParameters.WorkArea;
                Left = wa.Left; Top = wa.Top;
                Width = wa.Width; Height = wa.Height;
                _w = wa.Width; _h = wa.Height;
            }
            catch (Exception ex) { Log($"Setup Error: {ex.Message}"); }
        }

        private void FillBars()
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            t.Tick += (s, e) =>
            {
                bool done = true;
                if (_sig < _tSig) { _sig = Math.Min(_tSig, _sig + 2); done = false; }
                if (_sync < _tSync) { _sync = Math.Min(_tSync, _sync + 1); done = false; }
                if (_stab < _tStab) { _stab = Math.Min(_tStab, _stab + 2); done = false; }
                if (_obsStr < _tObs) { _obsStr = Math.Min(_tObs, _obsStr + 1); done = false; }
                UpdateUI();
                if (done) t.Stop();
            };
            t.Start();
        }

        private void StartTimers()
        {
            _start = DateTime.Now;
            _mainTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _mainTimer.Tick += (s, e) => OnTick();
            _mainTimer.Start();

            _fastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _fastTimer.Tick += (s, e) => OnFastTick();
            _fastTimer.Start();

            var proc = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            proc.Tick += (s, e) => ProcessSpeech();
            proc.Start();

            StartParticles(); StartAlienParts(); StartOrbScale();
            Log("> ECHO OS ready");
        }
        // ============================================================================================================

        // ============================================= SPEECH SYSTEM - RELATED TO TtsService.cs ===================
        private void Imp(string text, Action? onDone = null)
        {
            if (_alienActive || _isScanning || string.IsNullOrEmpty(text)) { onDone?.Invoke(); return; }
            _lastImportant = DateTime.Now;
            _tts?.Stop();
            _speaking = false;
            _speechQ.Clear();
            Log($"🔊 IMP: \"{text}\"");
            _speechQ.Enqueue(() => ExecuteSpeech(text, onDone));
            ProcessSpeech();
        }

        private void Norm(string text, Action? onDone = null)
        {
            if (_alienActive || _isScanning || !_welcomeDone || string.IsNullOrEmpty(text)) { onDone?.Invoke(); return; }
            if ((DateTime.Now - _lastImportant).TotalSeconds < 7)
            {
                Log($"⏸ DELAY: \"{text}\"");
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
                t.Tick += (s, e) => { t.Stop(); Norm(text, onDone); };
                t.Start();
                return;
            }
            Log($"🔊 \"{text}\"");
            _speechQ.Enqueue(() => ExecuteSpeech(text, onDone));
            ProcessSpeech();
        }

        private void ExecuteSpeech(string text, Action? onDone)
        {
            _speaking = true;
            _tts?.Speak(text);
            int dur = Math.Max(600, text.Length * 60);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(dur) };
            t.Tick += (s, e) => { t.Stop(); _speaking = false; onDone?.Invoke(); ProcessSpeech(); };
            t.Start();
        }

        private void ProcessSpeech()
        {
            if (_speaking || _alienActive || _isScanning) return;
            if (_speechQ.Count > 0) _speechQ.Dequeue()?.Invoke();
        }

        private void Welcome()
        {
            string msg = "Welcome Sir, I am ECHO OS. A living, reactive, operating system.";
            Log($"> {msg}");
            Imp(msg, () => { _welcomeDone = true; Log("> Welcome complete"); });
        }
        // ============================================================================================================

        // ============================================= AUDIO HELPERS - RELATED TO AudioManager.cs =================
        private void Play(string f) => _audio?.PlayAudioFile(f);
        private async Task PlayAlienSound(int k) { if (_audio != null) await _audio.PlayAlienSoundAsync(k); }
        private void Beep(int f, int d) { try { Console.Beep(f, d); } catch { } }
        // ============================================================================================================

        // ============================================= UI METHODS =================================================
        private void Log(string m)
        {
            string ts = $"{DateTime.Now:HH:mm:ss} {m}";
            _logs.Add(ts);
            if (_logs.Count > 100) _logs.RemoveAt(0);
            Dispatcher.Invoke(() => { if (ConsoleListBox != null) { ConsoleListBox.Items.Clear(); foreach (var x in _logs) ConsoleListBox.Items.Add(x); } });
        }

        private void UpdateUI()
        {
            Dispatcher.Invoke(() =>
            {
                if (SignalStrengthBar != null) SignalStrengthBar.Value = _sig;
                if (SignalStrengthValue != null) SignalStrengthValue.Text = $"{_sig:F0}%";
                if (SignalNoiseBar != null) SignalNoiseBar.Value = _noise;
                if (SignalNoiseValue != null) SignalNoiseValue.Text = $"{_noise:F0}%";
                if (SyncBar != null) SyncBar.Value = _sync;
                if (SyncValue != null) SyncValue.Text = $"{_sync:F0}%";
                if (RealityStabilityBar != null) RealityStabilityBar.Value = _stab;
                if (RealityDriftBar != null) RealityDriftBar.Value = _drift;
                if (ObsStrengthBar != null) ObsStrengthBar.Value = _obsStr;
                if (RealityConfidenceBar != null) RealityConfidenceBar.Value = _conf;
                if (RealityLayersText != null) RealityLayersText.Text = _layers.ToString();
                if (RealityAnchorsText != null) RealityAnchorsText.Text = _anchors.ToString();
                if (AwarenessText != null) AwarenessText.Text = $"AWARENESS: {_aware}%";
                if (StabilityText != null) StabilityText.Text = $"STABILITY: {_stab:F0}%";
                if (FooterMemoryCount != null) FooterMemoryCount.Text = $"MEM: {_mem}";
                if (FooterObsCount != null) FooterObsCount.Text = $"OBS: {_obsCnt}";
                if (FooterAnomalyCount != null) FooterAnomalyCount.Text = $"ANOM: {_anom}";
                if (FooterUptimeText != null) FooterUptimeText.Text = $"UPTIME: {(DateTime.Now - _start):hh\\:mm\\:ss}";
                if (FooterEasterEggCounter != null) FooterEasterEggCounter.Text = $"🎮 {_egg}/7";
            });
        }
        // ============================================================================================================

        // ============================================= TIMER EVENTS ===============================================
        private void OnTick()
        {
            string ob = GenObs();
            _obs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {ob}");
            if (_obs.Count > 30) _obs.RemoveAt(_obs.Count - 1);
            Dispatcher.Invoke(() => { if (ObservationListBox != null) { ObservationListBox.Items.Clear(); foreach (var o in _obs) ObservationListBox.Items.Add(o); } });
            _obsCnt++;

            string ev = GenEvent();
            _timeline.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {ev}");
            if (_timeline.Count > 10) _timeline.RemoveAt(_timeline.Count - 1);
            Dispatcher.Invoke(() => { if (TimelineListBox != null) { TimelineListBox.Items.Clear(); foreach (var t in _timeline) TimelineListBox.Items.Add(t); } });

            if (_rnd.NextDouble() < 0.3)
            {
                string mem = $"[{DateTime.Now:HH:mm:ss}] MEM: {ob[..Math.Min(40, ob.Length)]}...";
                _mems.Insert(0, mem);
                if (_mems.Count > 15) _mems.RemoveAt(_mems.Count - 1);
                Dispatcher.Invoke(() => { if (MemoryListBox != null) { MemoryListBox.Items.Clear(); foreach (var m in _mems) MemoryListBox.Items.Add(m); } });
                Beep(660, 30);
            }

            if (_rnd.NextDouble() < 0.1)
            {
                _anom++;
                Play(_rnd.NextDouble() < 0.2 ? "glitch.wav" : "anomaly.wav");
                Norm("Anomaly detected");
                UpdateUI();
            }

            _mem = Math.Min(100, _mem + _rnd.Next(0, 2));
            if (LiveStatusText != null) LiveStatusText.Text = new[] { "OBSERVING", "ANALYZING", "SCANNING", "LEARNING" }[_rnd.Next(4)];
            UpdateUI();
        }

        private void OnFastTick()
        {
            _sig = Math.Clamp(_sig + (_rnd.NextDouble() - 0.5) * 2, 0, 100);
            _noise = Math.Clamp(100 - _sig + (_rnd.NextDouble() - 0.5), 0, 100);
            _sync = Math.Clamp(_sync + (_rnd.NextDouble() - 0.5) * 1.5, 0, 100);
            _stab = Math.Clamp(_stab + (_rnd.NextDouble() - 0.5) * 1.5, 0, 100);
            _drift = Math.Clamp(_drift + (_rnd.NextDouble() - 0.5), 0, 100);
            _obsStr = Math.Clamp(_obsStr + (_rnd.NextDouble() - 0.5) * 1.5, 0, 100);
            _conf = Math.Clamp(_conf + (_rnd.NextDouble() - 0.5), 0, 100);
            UpdateUI();
        }

        private string GenObs()
        {
            string[] t = { "Anchor at layer {0}", "Pattern +{1}%", "Quantum state", "Coherence {2}%" };
            return string.Format(t[_rnd.Next(t.Length)], _rnd.Next(1, 20), _rnd.Next(5, 95), _rnd.Next(70, 100));
        }

        private string GenEvent()
        {
            string[] e = { $"Flux {_rnd.Next(10, 100)}%", $"Anchor #{_anchors} pulse", $"Sync {_sync:F0}%", $"Layer {_layers} stable", "Observer effect", "Wave collapsed", $"Drift {_drift:F1}%" };
            return e[_rnd.Next(e.Length)];
        }
        // ============================================================================================================

        // ============================================= SCANLINE ===================================================
        private void CreateLines()
        {
            Dispatcher.Invoke(() =>
            {
                if (_line1 != null) return;
                _line1 = new Rectangle { Height = 3, Fill = new SolidColorBrush(Colors.Cyan), Opacity = 0.6, Width = _w };
                _line2 = new Rectangle { Height = 3, Fill = new SolidColorBrush(Colors.Cyan), Opacity = 0.6, Width = _w };
                Canvas.SetTop(_line1, 0); Canvas.SetTop(_line2, _h);
                if (ParticleCanvas != null) { ParticleCanvas.Children.Add(_line1); ParticleCanvas.Children.Add(_line2); }
                _line1.Visibility = _line2.Visibility = Visibility.Collapsed;
            });
        }

        private void StartScan()
        {
            if (_scanActive) return;
            _scanActive = _isScanning = true;
            _p1 = 0; _p2 = _h; _down1 = _up2 = true;
            Dispatcher.Invoke(() => { if (_line1 != null) _line1.Visibility = Visibility.Visible; if (_line2 != null) _line2.Visibility = Visibility.Visible; });
            if (_scanTimer == null) { _scanTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) }; _scanTimer.Tick += (s, e) => AnimateScan(); _scanTimer.Start(); }
        }

        private void AnimateScan()
        {
            if (!_scanActive) return;
            double sp = 6;
            bool c1 = false, c2 = false;
            if (_down1) { _p1 += sp; if (_p1 >= _h) { _p1 = _h; _down1 = false; } }
            else { _p1 -= sp; if (_p1 <= 0) { _p1 = 0; c1 = true; } }
            if (_up2) { _p2 -= sp; if (_p2 <= 0) { _p2 = 0; _up2 = false; } }
            else { _p2 += sp; if (_p2 >= _h) { _p2 = _h; c2 = true; } }
            Dispatcher.Invoke(() => { if (_line1 != null) Canvas.SetTop(_line1, _p1); if (_line2 != null) Canvas.SetTop(_line2, _p2); });
            if (c1 && c2) StopScan();
        }

        private void StopScan()
        {
            _scanActive = _isScanning = false;
            Dispatcher.Invoke(() => { if (_line1 != null) _line1.Visibility = Visibility.Collapsed; if (_line2 != null) _line2.Visibility = Visibility.Collapsed; });
            if (_scanTimer != null) { _scanTimer.Stop(); _scanTimer = null; }
            Imp("Scan complete");
            Play("module_open.wav");
        }
        // ============================================================================================================

        // ============================================= PARTICLES & ORB ============================================
        private void StartParticles()
        {
            for (int i = 0; i < 12; i++)
            {
                var p = new Ellipse { Width = 4, Height = 4, Fill = new SolidColorBrush(Colors.Cyan) };
                if (CoreCanvas != null) CoreCanvas.Children.Add(p);
                _orbParts.Add(p);
            }
            _partTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            _partTimer.Tick += (s, e) => AnimateParts();
            _partTimer.Start();
        }

        private void AnimateParts()
        {
            if (CoreCanvas == null) return;
            double t = DateTime.Now.Millisecond / 1000.0;
            for (int i = 0; i < _orbParts.Count; i++)
            {
                double a = _partAngle + (i * Math.PI * 2 / _orbParts.Count);
                double r = 70 + Math.Sin(t * 2 + i) * 5;
                double x = 110 + Math.Cos(a) * r - 2;
                double y = 110 + Math.Sin(a) * r - 2;
                Canvas.SetLeft(_orbParts[i], x); Canvas.SetTop(_orbParts[i], y);
                _orbParts[i].Opacity = 0.4 + Math.Sin(t * 3 + i) * 0.3;
            }
            _partAngle += 0.05;
        }

        private void StartAlienParts()
        {
            for (int i = 0; i < 12; i++)
            {
                var p = new Ellipse { Width = 4, Height = 4, Fill = new SolidColorBrush(Colors.Cyan) };
                if (AlienOrbCanvas != null) AlienOrbCanvas.Children.Add(p);
                _alienParts.Add(p);
            }
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            t.Tick += (s, e) => AnimateAlienParts();
            t.Start();
        }

        private void AnimateAlienParts()
        {
            if (AlienOrbCanvas == null) return;
            double tm = DateTime.Now.Millisecond / 1000.0;
            for (int i = 0; i < _alienParts.Count; i++)
            {
                double a = _alienAngle + (i * Math.PI * 2 / _alienParts.Count);
                double r = 70 + Math.Sin(tm * 2 + i) * 5;
                double x = 110 + Math.Cos(a) * r - 2;
                double y = 110 + Math.Sin(a) * r - 2;
                Canvas.SetLeft(_alienParts[i], x); Canvas.SetTop(_alienParts[i], y);
                _alienParts[i].Opacity = 0.4 + Math.Sin(tm * 3 + i) * 0.3;
            }
            _alienAngle += 0.05;
        }

        private void StartOrbScale()
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            t.Tick += (s, e) =>
            {
                _orbScale += _orbGrowing ? 0.015 : -0.015;
                if (_orbScale >= 1.25) _orbGrowing = false;
                if (_orbScale <= 0.75) _orbGrowing = true;
                Dispatcher.Invoke(() => { if (CoreOrb != null) { CoreOrb.RenderTransform = new ScaleTransform(_orbScale, _orbScale); CoreOrb.RenderTransformOrigin = new Point(0.5, 0.5); } });
            };
            t.Start();
        }
        // ============================================================================================================

        // ============================================= ORB CLICK & WARNING =========================================
        private void Orb_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                var pos = e.GetPosition(this);
                Ripple(pos.X, pos.Y);

                if (++_clickCount >= 8) { ActivateWarningState(); _clickCount = 0; }

                Log("✨ Core activated! ✨");
                Play("hover.wav"); Play("module_open.wav");
                _aware = Math.Min(100, _aware + 5);
                UpdateUI();
                Norm("ouch");
            }
            catch (Exception ex) { Log($"Orb Error: {ex.Message}"); }
        }

        private void Ripple(double x, double y)
        {
            var r = new Ellipse { Width = 8, Height = 8, Stroke = new SolidColorBrush(Colors.Cyan), StrokeThickness = 1.5 };
            Canvas.SetLeft(r, x - 4); Canvas.SetTop(r, y - 4);
            if (RippleCanvas != null) RippleCanvas.Children.Add(r);
            _ripples.Add(r);
            var g = new DoubleAnimation(8, 80, TimeSpan.FromSeconds(0.8));
            var f = new DoubleAnimation(0.6, 0, TimeSpan.FromSeconds(0.8));
            g.Completed += (s, e) => { if (RippleCanvas != null) RippleCanvas.Children.Remove(r); _ripples.Remove(r); };
            r.BeginAnimation(Ellipse.WidthProperty, g); r.BeginAnimation(Ellipse.HeightProperty, g); r.BeginAnimation(Ellipse.OpacityProperty, f);
        }

        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var pos = e.GetPosition(this);
            Ripple(pos.X, pos.Y);
            Beep(880, 20);
        }

        private void ActivateWarningState()
        {
            try
            {
                Log("⚠️ WARNING: System integrity compromised! ⚠️");
                Imp("Warning system crash imminent");
                _audio?.StartWarningLoop();
                MainGrid.Background = new SolidColorBrush(Colors.Red);
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                t.Tick += (s, e) => { t.Stop(); DeactivateWarningState(); };
                t.Start();
            }
            catch (Exception ex) { Log($"Warning Error: {ex.Message}"); }
        }

        private void DeactivateWarningState()
        {
            try
            {
                _audio?.StopWarningLoop();
                MainGrid.Background = new SolidColorBrush(Colors.Black);
                Log("✅ Warning cleared. System stable.");
                Imp("System recovery complete");
            }
            catch (Exception ex) { Log($"Recovery Error: {ex.Message}"); }
        }

        private void ResetClickCount() => _clickCount = 0;
        // ============================================================================================================

        // ============================================= ALIEN GAME ==================================================
        private void PatternGameButton_Click(object sender, RoutedEventArgs e)
        {
            Log("Starting Alien...");
            Play("module_open.wav");
            StartAlien();
        }

        private void StartAlien()
        {
            if (GameOverlay == null) return;
            Dispatcher.Invoke(() => GameOverlay.Visibility = Visibility.Visible);
            _inAlien = _alienActive = true; _waitKey = _playingSound = _hasPlayed = false;
            _completed = _cycle = _step = 0;
            _speechQ.Clear(); _tts?.Stop(); _speaking = false;
            _tts?.Speak("Let's talk with aliens");
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            t.Tick += (s, ev) => { t.Stop(); Focus(); ShowPrompt(); };
            t.Start();
            Log("Alien Game! Press A,B,C,D");
        }

        private void ShowPrompt()
        {
            if (!_inAlien) return;
            if (_cycle >= _cycles.Count)
            {
                _cycle = _step = 0; _completed++;
                Log($"🎉 Cycle {_completed} complete!");
                _tts?.Speak("Communication successful");
                Dispatcher.Invoke(() => { if (AlienBottomText != null) AlienBottomText.Text = "New cycle..."; });
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                t.Tick += (s, e) => { t.Stop(); ShowPrompt(); };
                t.Start();
                return;
            }
            var p = _cycles[_cycle];
            if (_step >= p.Count) { _cycle++; _step = 0; ShowPrompt(); return; }
            int exp = p[_step];
            string pr = exp switch { 1 => "Press A", 2 => "Press B", 3 => "Press C", 4 => "Press D", _ => "Press A" };
            Dispatcher.Invoke(() => { if (AlienBottomText != null) AlienBottomText.Text = $"{pr}\n(Cycle {_cycle + 1}/{_cycles.Count} - Step {_step + 1}/{p.Count})"; PulseOrb(); });
            _waitKey = true; _playingSound = false;
        }

        private void PulseOrb()
        {
            if (AlienCoreOrb == null) return;
            var s = new ScaleTransform(1, 1);
            AlienCoreOrb.RenderTransform = s;
            AlienCoreOrb.RenderTransformOrigin = new Point(0.5, 0.5);
            var p = new DoubleAnimation(1.0, 1.1, TimeSpan.FromMilliseconds(300)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(1) };
            s.BeginAnimation(ScaleTransform.ScaleXProperty, p); s.BeginAnimation(ScaleTransform.ScaleYProperty, p);
        }

        private async void OnAlienKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (!_inAlien) return;
            int k = e.Key switch { System.Windows.Input.Key.A => 1, System.Windows.Input.Key.B => 2, System.Windows.Input.Key.C => 3, System.Windows.Input.Key.D => 4, _ => 0 };
            if (k == 0) return;

            _playingSound = true;
            await PlayAlienSound(k);

            Dispatcher.Invoke(() =>
            {
                if (AlienCoreOrb != null)
                {
                    var f = new DoubleAnimation(1.0, 1.3, TimeSpan.FromMilliseconds(100)) { AutoReverse = true };
                    var s = new ScaleTransform(1, 1);
                    AlienCoreOrb.RenderTransform = s;
                    s.BeginAnimation(ScaleTransform.ScaleXProperty, f);
                    s.BeginAnimation(ScaleTransform.ScaleYProperty, f);
                }
                if (AlienOuterGlow != null) AlienOuterGlow.Opacity = 0.6;
            });
            await Task.Delay(150);
            Dispatcher.Invoke(() => { if (AlienOuterGlow != null) AlienOuterGlow.Opacity = 0.15; });
            _playingSound = false;
            _hasPlayed = true;

            if (_waitKey && _cycle < _cycles.Count)
            {
                var p = _cycles[_cycle];
                if (_step < p.Count)
                {
                    if (k == p[_step])
                    {
                        Log($"Correct! ({KeyName(k)})");
                        _waitKey = false;
                        _step++;
                        ShowPrompt();
                    }
                    else
                    {
                        Log($"Wrong! Expected {KeyName(p[_step])}");
                        Dispatcher.Invoke(() =>
                        {
                            if (AlienCoreOrb != null)
                            {
                                var r = new SolidColorBrush(Colors.Red);
                                var o = AlienCoreOrb.Fill;
                                AlienCoreOrb.Fill = r;
                                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                                t.Tick += (s, ev) => { AlienCoreOrb.Fill = o; t.Stop(); };
                                t.Start();
                            }
                        });
                        _waitKey = true;
                    }
                }
            }
        }

        private string KeyName(int k) => k switch { 1 => "A", 2 => "B", 3 => "C", 4 => "D", _ => "?" };

        private void CloseGameButton_Click(object sender, RoutedEventArgs e)
        {
            _inAlien = _alienActive = _waitKey = false;
            Dispatcher.Invoke(() => GameOverlay.Visibility = Visibility.Collapsed);
            if (_hasPlayed) { Log($"Session ended. Completed {_completed} cycles."); _tts?.Speak("Communication successful"); }
            else Log("Alien closed.");
        }
        // ============================================================================================================

        // ============================================= COMMANDS ===================================================
        private void ScanButton_Click(object sender, RoutedEventArgs e)
        {
            ResetClickCount();
            Log("Initiating deep scan...");
            CreateLines();
            Imp("System scanning", () =>
            {
                StartScan();
                for (int s = 1; s <= 10; s++)
                {
                    int st = s;
                    var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(st * 100) };
                    t.Tick += (tm, ev) => { t.Stop(); _obsStr = Math.Min(100, _obsStr + 2); UpdateUI(); Log($"> Scan {st * 10}%"); Beep(440 + st * 50, 30); };
                    t.Start();
                }
            });
        }

        private void BoostButton_Click(object sender, RoutedEventArgs e)
        {
            ResetClickCount();
            Log("BOOST!");
            Imp("System boosting", () =>
            {
                Beep(1318, 80); Beep(1568, 80);
                _sig = Math.Min(100, _sig + 15);
                _sync = Math.Min(100, _sync + 10);
                _aware = Math.Min(100, _aware + 3);
                UpdateUI();
                Log("Signal +15%, Sync +10%, Aware +3%");
            });
        }

        // ============================================= RESET BUTTON - COMPLETE SYSTEM RESET =======================
        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            ResetClickCount();
            Log("SYSTEM RESET INITIATED");
            Imp("System resetting", () =>
            {
                Beep(698, 200); Beep(523, 200);

                // Reset all metrics to target values
                _sig = _tSig; _noise = 8; _sync = _tSync; _stab = _tStab; _drift = 12;
                _obsStr = _tObs; _conf = 78; _layers = 7; _anchors = 12; _aware = 1;

                // Clear all collections (remove all background data)
                _obs.Clear(); _mems.Clear(); _timeline.Clear(); _logs.Clear(); _ripples.Clear();

                // Reset UI listboxes
                Dispatcher.Invoke(() =>
                {
                    if (ObservationListBox != null) ObservationListBox.Items.Clear();
                    if (MemoryListBox != null) MemoryListBox.Items.Clear();
                    if (TimelineListBox != null) TimelineListBox.Items.Clear();
                    if (ConsoleListBox != null) ConsoleListBox.Items.Clear();
                });

                // Reset all counters
                _obsCnt = 0; _anom = 0; _mem = 0; _egg = 0; _clickCount = 0;

                // Close alien game if active
                if (_inAlien)
                {
                    _inAlien = false; _alienActive = false; _waitKey = false;
                    Dispatcher.Invoke(() => { if (GameOverlay != null) GameOverlay.Visibility = Visibility.Collapsed; });
                }

                // Stop any active warning or scan
                if (_scanActive) StopScan();
                _audio?.StopWarningLoop();
                MainGrid.Background = new SolidColorBrush(Colors.Black);

                // Reset speech system
                _speechQ.Clear(); _tts?.Stop(); _speaking = false; _lastImportant = DateTime.MinValue;

                // Reset scanlines
                if (_line1 != null) _line1.Visibility = Visibility.Collapsed;
                if (_line2 != null) _line2.Visibility = Visibility.Collapsed;
                _scanActive = false; _isScanning = false;

                // Update UI after reset
                UpdateUI();
                Log("System reset complete. All systems cleared.");

                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                t.Tick += (tm, ev) => { t.Stop(); Imp("System reset complete"); };
                t.Start();
            });
        }
        // ============================================================================================================

        private void ExecuteCommand_Click(object sender, RoutedEventArgs e)
        {
            if (CommandInput == null) return;
            string c = CommandInput.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(c)) return;
            Log($"> {c}");
            switch (c)
            {
                case "help": Log("scan, boost, reset, evolve, clear"); break;
                case "scan": ScanButton_Click(null, null); break;
                case "boost": BoostButton_Click(null, null); break;
                case "reset": ResetButton_Click(null, null); break;
                case "evolve": _aware = Math.Min(100, _aware + 10); Log($"Evolved! +10%"); Imp("Evolution complete", () => { Beep(880, 100); Beep(1046, 100); UpdateUI(); }); break;
                case "clear": _logs.Clear(); Dispatcher.Invoke(() => ConsoleListBox?.Items.Clear()); break;
                default: if (c.StartsWith("speak ")) Imp(c[6..]); else if (c == "hello") Imp("Hello, user."); else if (c == "sudo make me a sandwich") { Imp("No."); _egg++; UpdateUI(); } else Imp($"Unknown: {c}"); break;
            }
            CommandInput.Text = "";
        }

        private void CommandInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter) ExecuteCommand_Click(sender, e);
        }

        private void MemoryGrid_Drop(object sender, DragEventArgs e)
        {
            Log("Memory merged!");
            Norm("Memory fragment merged");
            _mem = Math.Min(100, _mem + 1);
            UpdateUI();
            Play("module_open.wav");
        }
        // ============================================================================================================

        // ============================================= WINDOW CONTROLS =============================================
        private void MinimizeButton_Click(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void MaximizeButton_Click(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void CloseButton_Click(object s, RoutedEventArgs e) => Close();
        private void Header_MouseLeftButtonDown(object s, System.Windows.Input.MouseButtonEventArgs e) { try { DragMove(); } catch { } }
        private void Window_Loaded(object s, RoutedEventArgs e) { _w = ActualWidth; _h = ActualHeight; }
        private void Window_SizeChanged(object s, SizeChangedEventArgs e) { _w = e.NewSize.Width; _h = e.NewSize.Height; }

        protected override void OnClosed(EventArgs e)
        {
            _audio?.Dispose();
            _tts?.Dispose();
            base.OnClosed(e);
        }
        // ============================================================================================================
    }
}
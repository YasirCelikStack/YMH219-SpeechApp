namespace SpeechApp
{
    /// <summary>
    /// İki sekmeli ana pencere:
    ///  - Metinden Sese (TTS): yazılan metni okur, kelimeyi vurgular, ses/hız seçimi, WAV kaydı
    ///  - Sesten Metne (STT): mikrofondan konuşmayı metne çevirir, zaman damgalı liste, .txt kaydı
    /// Alttaki durum çubuğu hangi işlemin aktif olduğunu gösterir.
    /// </summary>
    public class MainForm : Form
    {
        private TextToSpeechService? _tts;                  // ses aygıtı yoksa null kalır
        // İki konuşma tanıma motoru; hangisinin kullanılacağı listeden seçilir (ortak arayüz: ISpeechToTextService)
        private readonly ISpeechToTextService[] _sttEngines =
        {
            new ModernSpeechToTextService(),
            new ClassicSpeechToTextService()
        };
        private ISpeechToTextService _stt;
        private readonly List<TranscriptEntry> _transcript = new();

        // Vurgulanan son kelimenin konumu (vurguyu kaldırmak için)
        private int _highlightStart = -1;
        private int _highlightLength;

        private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };

        // ---------- TTS kontrolleri ----------
        private readonly RichTextBox _rtbTts = new()
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 12),
            Text = "Merhaba! Bu uygulama Nesne Tabanlı Programlama dersi için hazırlandı. " +
                   "Buraya yazdığınız metin sesli olarak okunur ve okunan kelime sarı renkle işaretlenir."
        };
        private readonly ComboBox _cmbVoice = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
        private readonly TrackBar _trkRate = new() { Minimum = -10, Maximum = 10, Value = 0, Width = 130, TickFrequency = 5 };
        private readonly TrackBar _trkVolume = new() { Minimum = 0, Maximum = 100, Value = 100, Width = 130, TickFrequency = 25 };
        private readonly Label _lblRate = new() { AutoSize = true, Margin = new Padding(0, 12, 8, 0) };
        private readonly Label _lblVolume = new() { AutoSize = true, Margin = new Padding(0, 12, 8, 0) };
        private readonly Button _btnSpeak = new() { Text = "▶ Oku", Width = 90, Height = 30 };
        private readonly Button _btnPause = new() { Text = "⏸ Duraklat", Width = 100, Height = 30, Enabled = false };
        private readonly Button _btnStopTts = new() { Text = "⏹ Durdur", Width = 90, Height = 30, Enabled = false };
        private readonly Button _btnClearTts = new() { Text = "Temizle", Width = 80, Height = 30 };
        private readonly Button _btnSaveWav = new() { Text = "WAV Olarak Kaydet", Width = 140, Height = 30 };
        private readonly Label _lblTtsState = new() { AutoSize = true, Margin = new Padding(10, 8, 0, 0), Font = new Font("Segoe UI", 10, FontStyle.Bold) };

        // ---------- STT kontrolleri ----------
        private readonly ComboBox _cmbEngine = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
        private readonly ComboBox _cmbRecognizer = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        private readonly Button _btnListen = new() { Text = "🎤 Dinlemeyi Başlat", Width = 150, Height = 30 };
        private readonly Button _btnStopListen = new() { Text = "⏹ Durdur", Width = 90, Height = 30, Enabled = false };
        private readonly Button _btnClearStt = new() { Text = "Temizle", Width = 80, Height = 30 };
        private readonly Button _btnSaveTxt = new() { Text = "Metni Kaydet (.txt)", Width = 140, Height = 30 };
        private readonly ProgressBar _prgMicLevel = new() { Width = 120, Height = 16, Maximum = 100, Margin = new Padding(10, 10, 0, 0) };
        private readonly Label _lblSttState = new() { AutoSize = true, Margin = new Padding(10, 8, 0, 0), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
        private readonly Label _lblHypothesis = new()
        {
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 10, FontStyle.Italic)
        };
        private readonly TextBox _txtStt = new()
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 12)
        };
        private readonly ListBox _lstTranscript = new() { Dock = DockStyle.Right, Width = 320, Font = new Font("Segoe UI", 9.5f), HorizontalScrollbar = true };

        // ---------- Durum çubuğu ----------
        private readonly StatusStrip _statusStrip = new();
        private readonly ToolStripStatusLabel _lblActive = new() { Font = new Font("Segoe UI", 9, FontStyle.Bold) };

        public MainForm()
        {
            Text = "Speech-to-Text ve Text-to-Speech - YMH219";
            Size = new Size(960, 600);
            MinimumSize = new Size(860, 480);
            StartPosition = FormStartPosition.CenterScreen;

            _stt = _sttEngines[0];

            BuildUi();
            InitTextToSpeech();
            InitSpeechToText();
            UpdateActiveOperation();

            FormClosing += (s, e) =>
            {
                foreach (ISpeechToTextService engine in _sttEngines) engine.Dispose();
                _tts?.Dispose();
            };
        }

        // =====================================================================
        // Arayüz
        // =====================================================================

        private void BuildUi()
        {
            // --- TTS sekmesi ---
            var ttsTab = new TabPage("Metinden Sese (TTS)");
            var ttsBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 92, Padding = new Padding(6) };
            ttsBar.Controls.Add(MakeLabel("Ses:"));
            ttsBar.Controls.Add(_cmbVoice);
            ttsBar.Controls.Add(MakeLabel("Hız:"));
            ttsBar.Controls.Add(_trkRate);
            ttsBar.Controls.Add(_lblRate);
            ttsBar.Controls.Add(MakeLabel("Ses düzeyi:"));
            ttsBar.Controls.Add(_trkVolume);
            ttsBar.Controls.Add(_lblVolume);
            ttsBar.SetFlowBreak(_lblVolume, true);
            ttsBar.Controls.AddRange(new Control[] { _btnSpeak, _btnPause, _btnStopTts, _btnClearTts, _btnSaveWav, _lblTtsState });

            ttsTab.Controls.Add(_rtbTts);
            ttsTab.Controls.Add(ttsBar);

            // --- STT sekmesi ---
            var sttTab = new TabPage("Sesten Metne (STT)");
            var sttBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, Padding = new Padding(6) };
            sttBar.Controls.Add(MakeLabel("Motor:"));
            sttBar.Controls.Add(_cmbEngine);
            sttBar.Controls.Add(MakeLabel("Dil:"));
            sttBar.Controls.AddRange(new Control[] { _cmbRecognizer, _btnListen, _btnStopListen, _btnClearStt, _btnSaveTxt, _prgMicLevel, _lblSttState });

            var transcriptHeader = new Label
            {
                Text = "Tanınan cümleler (zaman damgalı, güven %)",
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            var transcriptPanel = new Panel { Dock = DockStyle.Right, Width = 330, Padding = new Padding(8, 0, 0, 0) };
            _lstTranscript.Dock = DockStyle.Fill;
            transcriptPanel.Controls.Add(_lstTranscript);
            transcriptPanel.Controls.Add(transcriptHeader);

            // Dock sırası: Fill önce, kenarlar sonra
            sttTab.Controls.Add(_txtStt);
            sttTab.Controls.Add(transcriptPanel);
            sttTab.Controls.Add(_lblHypothesis);
            sttTab.Controls.Add(sttBar);

            _tabs.TabPages.Add(ttsTab);
            _tabs.TabPages.Add(sttTab);

            _statusStrip.Items.Add(_lblActive);
            Controls.Add(_tabs);
            Controls.Add(_statusStrip);
        }

        private static Label MakeLabel(string text) =>
            new() { Text = text, AutoSize = true, Margin = new Padding(6, 9, 2, 0) };

        /// <summary>Alttaki durum çubuğunda hangi işlemin aktif olduğunu gösterir.</summary>
        private void UpdateActiveOperation()
        {
            var active = new List<string>();

            if (_tts?.State == TtsState.Speaking) active.Add("Metin okunuyor");
            if (_tts?.State == TtsState.Paused) active.Add("Okuma duraklatıldı");
            if (_stt.IsListening) active.Add($"Mikrofon dinleniyor — {_stt.CurrentLanguage}");

            _lblActive.Text = active.Count == 0 ? "Aktif işlem: Yok" : "Aktif işlem: " + string.Join("  |  ", active);
            _lblActive.ForeColor = active.Count == 0 ? Color.Gray : Color.DarkGreen;
        }

        // =====================================================================
        // Metinden Sese (TTS)
        // =====================================================================

        private void InitTextToSpeech()
        {
            try
            {
                _tts = new TextToSpeechService();
            }
            catch (Exception ex)
            {
                _tts = null;
                SetTtsControlsEnabled(false);
                SetLabel(_lblTtsState, $"Ses aygıtına erişilemedi: {ex.Message}", Color.Red);
                return;
            }

            TextToSpeechService tts = _tts; // lambda'larda null uyarısı olmasın diye yerel değişken
            List<string> voices = tts.GetVoiceNames();
            if (voices.Count == 0)
            {
                SetTtsControlsEnabled(false);
                SetLabel(_lblTtsState, "Bilgisayarda yüklü bir okuma sesi bulunamadı.", Color.Red);
                return;
            }

            _cmbVoice.Items.AddRange(voices.Cast<object>().ToArray());
            _cmbVoice.SelectedItem = voices.Contains(tts.CurrentVoiceName) ? tts.CurrentVoiceName : voices[0];

            _cmbVoice.SelectedIndexChanged += (s, e) =>
            {
                if (_cmbVoice.SelectedItem is string name) tts.SelectVoice(name);
            };
            _trkRate.ValueChanged += (s, e) => { tts.Rate = _trkRate.Value; UpdateTrackLabels(); };
            _trkVolume.ValueChanged += (s, e) => { tts.Volume = _trkVolume.Value; UpdateTrackLabels(); };

            _btnSpeak.Click += BtnSpeak_Click;
            _btnPause.Click += BtnPause_Click;
            _btnStopTts.Click += (s, e) => tts.Stop();
            _btnClearTts.Click += (s, e) => { tts.Stop(); _rtbTts.Clear(); };
            _btnSaveWav.Click += BtnSaveWav_Click;

            // Servis olayları başka iş parçacığından gelebilir → arayüze aktar
            tts.StateChanged += state => RunOnUi(() => OnTtsStateChanged(state));
            tts.WordSpoken += (pos, len) => RunOnUi(() => HighlightWord(pos, len));

            UpdateTrackLabels();
            OnTtsStateChanged(TtsState.Ready);
        }

        private void BtnSpeak_Click(object? sender, EventArgs e)
        {
            if (_tts == null) return;

            if (string.IsNullOrWhiteSpace(_rtbTts.Text))
            {
                MessageBox.Show("Okunacak bir metin yazın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ClearHighlight();
            _tts.Speak(_rtbTts.Text);
        }

        private void BtnPause_Click(object? sender, EventArgs e)
        {
            if (_tts == null) return;

            if (_tts.State == TtsState.Speaking) _tts.Pause();
            else if (_tts.State == TtsState.Paused) _tts.Resume();
        }

        private void BtnSaveWav_Click(object? sender, EventArgs e)
        {
            if (_tts == null) return;

            if (string.IsNullOrWhiteSpace(_rtbTts.Text))
            {
                MessageBox.Show("Kaydedilecek bir metin yazın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "WAV ses dosyası (*.wav)|*.wav",
                FileName = $"okuma_{DateTime.Now:yyyyMMdd_HHmmss}.wav"
            };
            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                Cursor = Cursors.WaitCursor;
                _tts.SaveToWave(_rtbTts.Text, dialog.FileName);
                MessageBox.Show("Ses dosyası kaydedildi.", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                MessageBox.Show($"Dosya kaydedilemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void OnTtsStateChanged(TtsState state)
        {
            switch (state)
            {
                case TtsState.Speaking:
                    SetLabel(_lblTtsState, "● Okunuyor", Color.Green);
                    _btnPause.Text = "⏸ Duraklat";
                    break;
                case TtsState.Paused:
                    SetLabel(_lblTtsState, "● Duraklatıldı", Color.DarkOrange);
                    _btnPause.Text = "▶ Devam Et";
                    break;
                default:
                    SetLabel(_lblTtsState, "● Hazır", Color.Gray);
                    _btnPause.Text = "⏸ Duraklat";
                    ClearHighlight();
                    break;
            }

            bool busy = state != TtsState.Ready;
            _btnPause.Enabled = busy;
            _btnStopTts.Enabled = busy;
            _btnSaveWav.Enabled = !busy;
            _cmbVoice.Enabled = !busy;
            _rtbTts.ReadOnly = busy; // okurken metin değişirse vurgu kayar

            UpdateActiveOperation();
        }

        /// <summary>Okunan kelimeyi sarı arka planla işaretler.</summary>
        private void HighlightWord(int start, int length)
        {
            if (start < 0 || start + length > _rtbTts.TextLength) return;

            ClearHighlight();
            _rtbTts.Select(start, length);
            _rtbTts.SelectionBackColor = Color.Yellow;
            _rtbTts.SelectionLength = 0;

            _highlightStart = start;
            _highlightLength = length;
        }

        private void ClearHighlight()
        {
            if (_highlightStart < 0) return;

            if (_highlightStart + _highlightLength <= _rtbTts.TextLength)
            {
                _rtbTts.Select(_highlightStart, _highlightLength);
                _rtbTts.SelectionBackColor = _rtbTts.BackColor;
                _rtbTts.SelectionLength = 0;
            }
            _highlightStart = -1;
        }

        private void UpdateTrackLabels()
        {
            _lblRate.Text = _trkRate.Value.ToString("+0;-0;0");
            _lblVolume.Text = $"%{_trkVolume.Value}";
        }

        private void SetTtsControlsEnabled(bool enabled)
        {
            foreach (Control c in new Control[] { _cmbVoice, _trkRate, _trkVolume, _btnSpeak, _btnPause, _btnStopTts, _btnSaveWav })
            {
                c.Enabled = enabled;
            }
        }

        // =====================================================================
        // Sesten Metne (STT)
        // =====================================================================

        private void InitSpeechToText()
        {
            _btnListen.Click += BtnListen_Click;
            _btnStopListen.Click += async (s, e) => await _stt.StopAsync();
            _btnClearStt.Click += (s, e) => { _txtStt.Clear(); _lstTranscript.Items.Clear(); _transcript.Clear(); };
            _btnSaveTxt.Click += BtnSaveTxt_Click;

            // Her iki motorun olaylarını bağla (aynı anda sadece seçili olan çalışır)
            foreach (ISpeechToTextService engine in _sttEngines)
            {
                engine.TextRecognized += (text, confidence) => RunOnUi(() => OnTextRecognized(text, confidence));
                engine.Hypothesis += text => RunOnUi(() => _lblHypothesis.Text = $"Duyulan: {text}...");
                engine.QualityWarning += warning => RunOnUi(() => { if (warning.Length > 0) _lblHypothesis.Text = $"⚠ {warning}"; });
                engine.AudioLevelChanged += level => RunOnUi(() =>
                {
                    if (_prgMicLevel.Style == ProgressBarStyle.Blocks) _prgMicLevel.Value = Math.Clamp(level, 0, 100);
                });
                engine.ErrorOccurred += message => RunOnUi(() =>
                    MessageBox.Show(message, "Konuşma tanıma", MessageBoxButtons.OK, MessageBoxIcon.Warning));
                engine.ListeningStopped += () => RunOnUi(OnListeningStopped);

                _cmbEngine.Items.Add(engine.EngineName);
            }

            _cmbEngine.SelectedIndexChanged += (s, e) =>
            {
                _stt = _sttEngines[_cmbEngine.SelectedIndex];
                LoadLanguages();
            };
            _cmbEngine.SelectedIndex = 0; // LoadLanguages() burada çağrılır
        }

        /// <summary>Seçili motorun desteklediği dilleri listeye doldurur.</summary>
        private void LoadLanguages()
        {
            List<RecognizerOption> languages = _stt.GetLanguages();

            _cmbRecognizer.Items.Clear();
            _cmbRecognizer.Items.AddRange(languages.Cast<object>().ToArray());
            _cmbRecognizer.Enabled = languages.Count > 0;
            _btnListen.Enabled = true;

            if (languages.Count == 0)
            {
                SetLabel(_lblSttState, "Bu motor için dil bulunamadı", Color.Red);
                _lblHypothesis.Text = "Ayarlar > Saat ve dil > Dil ve bölge bölümünden English (US) dilini konuşma tanıma ile yükleyin veya diğer motoru deneyin.";
                return;
            }

            // Türkçe destekleniyorsa onu, yoksa İngilizce (ABD), o da yoksa ilk dili seç
            _cmbRecognizer.SelectedItem =
                languages.FirstOrDefault(r => r.CultureName == "tr-TR") ??
                languages.FirstOrDefault(r => r.CultureName == "en-US") ??
                languages[0];

            SetLabel(_lblSttState, "● Hazır", Color.Gray);
            _lblHypothesis.Text = _stt is ModernSpeechToTextService
                ? "Modern motor: internet ve 'Çevrimiçi konuşma tanıma' ayarı gerekir."
                : "Klasik motor: internet gerekmez; konuşunca yeşil çubuk mikrofon seviyesini gösterir.";
        }

        private async void BtnListen_Click(object? sender, EventArgs e)
        {
            if (_cmbRecognizer.SelectedItem is not RecognizerOption option)
            {
                MessageBox.Show("Seçili motor için konuşma tanıma dili yok.\n\n" +
                                "Diğer motoru deneyin veya Ayarlar > Saat ve dil > Dil ve bölge bölümünden English (United States) dilini konuşma tanıma ile yükleyip uygulamayı yeniden başlatın.",
                    "Konuşma servisi bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _btnListen.Enabled = false;
            SetLabel(_lblSttState, "● Hazırlanıyor...", Color.DarkOrange);

            try
            {
                await _stt.StartAsync(option);
            }
            catch (SpeechServiceException ex)
            {
                _btnListen.Enabled = true;
                SetLabel(_lblSttState, "● Hazır", Color.Gray);
                MessageBox.Show(ex.Message, "Konuşma servisi hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _btnListen.Enabled = false;
            _btnStopListen.Enabled = true;
            _cmbRecognizer.Enabled = false;
            _cmbEngine.Enabled = false;
            SetLabel(_lblSttState, "● Dinleniyor", Color.Red);

            // Modern motor ses seviyesi vermez → kayan çubuk; klasik motorda çubuk mikrofon seviyesini gösterir
            _prgMicLevel.Style = _stt is ModernSpeechToTextService ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
            _lblHypothesis.Text = "Konuşabilirsiniz...";
            UpdateActiveOperation();
        }

        private void OnTextRecognized(string text, float confidence)
        {
            var entry = new TranscriptEntry(DateTime.Now, text, confidence);
            _transcript.Add(entry);

            _txtStt.AppendText(text + " ");
            _lstTranscript.Items.Add(entry);
            _lstTranscript.TopIndex = _lstTranscript.Items.Count - 1;
            _lblHypothesis.Text = $"Son tanınan: {text} (güven %{confidence * 100:0})";
        }

        private void OnListeningStopped()
        {
            _btnListen.Enabled = true;
            _btnStopListen.Enabled = false;
            _cmbRecognizer.Enabled = _cmbRecognizer.Items.Count > 0;
            _cmbEngine.Enabled = true;
            _prgMicLevel.Style = ProgressBarStyle.Blocks;
            _prgMicLevel.Value = 0;
            SetLabel(_lblSttState, "● Durduruldu", Color.Gray);
            UpdateActiveOperation();
        }

        private void BtnSaveTxt_Click(object? sender, EventArgs e)
        {
            if (_transcript.Count == 0 && _txtStt.TextLength == 0)
            {
                MessageBox.Show("Kaydedilecek metin yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"konusma_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            };
            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                var lines = new List<string>
                {
                    "Speech-to-Text Kaydı",
                    $"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}",
                    "",
                    "--- Metin ---",
                    _txtStt.Text.Trim(),
                    "",
                    "--- Zaman damgalı cümleler ---"
                };
                lines.AddRange(_transcript.Select(t => t.ToString()));

                File.WriteAllLines(dialog.FileName, lines, System.Text.Encoding.UTF8);
                MessageBox.Show("Metin kaydedildi.", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show($"Dosya kaydedilemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        // Yardımcılar
        // =====================================================================

        private static void SetLabel(Label label, string text, Color color)
        {
            label.Text = text;
            label.ForeColor = color;
        }

        /// <summary>Başka iş parçacığından geliniyorsa işi arayüz iş parçacığına gönderir.</summary>
        private void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(action); } catch (InvalidOperationException) { }
            }
            else
            {
                action();
            }
        }
    }
}

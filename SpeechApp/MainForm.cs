using System.Text;

namespace SpeechApp
{
    /// <summary>
    /// Ana pencere ("Konuşma Stüdyosu"). Üstteki iki düğmeyle bölümler arasında geçilir:
    ///  - Metinden Sese (TTS): metni okur, okunan kelimeyi işaretler, ilerleme gösterir, .txt açar, WAV kaydeder
    ///  - Sesten Metne (STT): üç motor (Komut modu / Klasik dikte / Modern çevrimiçi), büyük mikrofon butonu,
    ///    seviye ölçer, renkli tanıma listesi; Komut modunda uygulama sesle yönetilir
    /// Alttaki durum çubuğu hangi işlemin aktif olduğunu gösterir.
    /// </summary>
    public class MainForm : Form
    {
        private TextToSpeechService? _tts;                  // ses aygıtı yoksa null kalır

        // Konuşma tanıma motorları; hangisinin kullanılacağı listeden seçilir (ortak arayüz: ISpeechToTextService)
        private readonly CommandSpeechToTextService _commandEngine = new();
        private readonly ISpeechToTextService[] _sttEngines;
        private ISpeechToTextService _stt;
        private readonly List<TranscriptEntry> _transcript = new();

        // Vurgulanan son kelimenin konumu (vurguyu kaldırmak için)
        private int _highlightStart = -1;
        private int _highlightLength;

        // Komuta cevap olarak konuşurken (ör. saati söylerken) metindeki kelimeler işaretlenmesin
        private bool _speakingReply;

        private readonly System.Windows.Forms.Timer _animationTimer = new() { Interval = 50 };

        // ---------- Üst çubuk ----------
        private readonly RadioButton _rdoTts = SegmentButton("🔊  Metinden Sese");
        private readonly RadioButton _rdoStt = SegmentButton("🎤  Sesten Metne");
        private readonly Panel _ttsPage = new() { Dock = DockStyle.Fill, Padding = new Padding(12) };
        private readonly Panel _sttPage = new() { Dock = DockStyle.Fill, Padding = new Padding(12), Visible = false };

        // ---------- TTS kontrolleri ----------
        private readonly RichTextBox _rtbTts = new()
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 13),
            BorderStyle = BorderStyle.None,
            Text = "Merhaba! Bu uygulama Nesne Tabanlı Programlama dersi için hazırlandı. " +
                   "Buraya yazdığınız metin sesli olarak okunur ve okunan kelime sarı renkle işaretlenir."
        };
        private readonly ComboBox _cmbVoice = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, Margin = new Padding(0, 10, 16, 0) };
        private readonly TrackBar _trkRate = new() { Minimum = -10, Maximum = 10, Value = 0, Width = 140, TickFrequency = 5, AutoSize = false, Height = 32, Margin = new Padding(0, 6, 0, 0) };
        private readonly TrackBar _trkVolume = new() { Minimum = 0, Maximum = 100, Value = 100, Width = 140, TickFrequency = 25, AutoSize = false, Height = 32, Margin = new Padding(0, 6, 0, 0) };
        private readonly Label _lblRate = new() { AutoSize = true, Margin = new Padding(2, 12, 16, 0), Font = new Font("Segoe UI", 9.75f, FontStyle.Bold) };
        private readonly Label _lblVolume = new() { AutoSize = true, Margin = new Padding(2, 12, 0, 0), Font = new Font("Segoe UI", 9.75f, FontStyle.Bold) };
        private readonly Button _btnSpeak = new() { Text = "▶  Oku", Width = 100, Height = 36, Tag = "accent" };
        private readonly Button _btnPause = new() { Text = "⏸  Duraklat", Width = 112, Height = 36, Enabled = false };
        private readonly Button _btnStopTts = new() { Text = "⏹  Durdur", Width = 100, Height = 36, Enabled = false };
        private readonly Button _btnOpenTxt = new() { Text = "📂  .txt Aç", Width = 104, Height = 36 };
        private readonly Button _btnClearTts = new() { Text = "Temizle", Width = 84, Height = 36 };
        private readonly Button _btnSaveWav = new() { Text = "💾  WAV Kaydet", Width = 124, Height = 36 };
        private readonly Label _lblTtsState = new() { AutoSize = true, Margin = new Padding(12, 9, 0, 0), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
        private readonly ProgressBar _prgReading = new() { Dock = DockStyle.Bottom, Height = 6, Maximum = 1000, Style = ProgressBarStyle.Continuous };
        private readonly Label _lblReading = new() { Dock = DockStyle.Bottom, Height = 24, ForeColor = Palette.Muted, TextAlign = ContentAlignment.MiddleLeft };

        // ---------- STT kontrolleri ----------
        private readonly ComboBox _cmbEngine = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280, Margin = new Padding(0, 10, 16, 0) };
        private readonly ComboBox _cmbRecognizer = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, Margin = new Padding(0, 10, 16, 0) };
        private readonly Label _lblEngineInfo = new() { AutoSize = true, ForeColor = Palette.Muted, Margin = new Padding(0, 14, 0, 0) };
        private readonly MicButton _mic = new() { Dock = DockStyle.Top, Height = 170 };
        private readonly Label _lblSttState = new() { Dock = DockStyle.Top, Height = 28, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
        private readonly LevelMeter _levelMeter = new() { Dock = DockStyle.Top, Height = 12 };
        private readonly Label _lblHypothesis = new() { Dock = DockStyle.Fill, ForeColor = Palette.Muted, Font = new Font("Segoe UI", 9.75f, FontStyle.Italic), TextAlign = ContentAlignment.TopCenter, Padding = new Padding(0, 10, 0, 0) };
        private readonly Button _btnClearStt = new() { Text = "Temizle", Width = 110, Height = 34 };
        private readonly Button _btnSaveTxt = new() { Text = "💾  .txt Kaydet", Width = 130, Height = 34 };
        private readonly ListBox _lstCommands = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.75f), IntegralHeight = false };
        private readonly Label _lblCommandsTitle = new() { Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 10, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        private readonly TextBox _txtStt = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 12.5f), BorderStyle = BorderStyle.None };
        private readonly TranscriptListBox _lstTranscript = new() { Dock = DockStyle.Fill };

        // ---------- Durum çubuğu ----------
        private readonly StatusStrip _statusStrip = new() { SizingGrip = false, BackColor = Palette.Card };
        private readonly ToolStripStatusLabel _lblActive = new() { Font = new Font("Segoe UI", 9, FontStyle.Bold) };

        public MainForm()
        {
            Text = "Konuşma Stüdyosu - Speech-to-Text / Text-to-Speech - YMH219";
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Palette.Background;
            ForeColor = Palette.Text;
            Size = new Size(1100, 700);
            MinimumSize = new Size(960, 600);
            StartPosition = FormStartPosition.CenterScreen;

            // Komut modu ilk sırada: çevrimdışı ve en yüksek doğrulukla çalışan motor
            _sttEngines = new ISpeechToTextService[]
            {
                _commandEngine,
                new ClassicSpeechToTextService(),
                new ModernSpeechToTextService()
            };
            _stt = _sttEngines[0];

            BuildUi();
            InitTextToSpeech();
            InitSpeechToText();
            UpdateActiveOperation();

            _animationTimer.Tick += (s, e) => _mic.Tick(hasLevelInfo: _stt is SystemSpeechServiceBase);
            _animationTimer.Start();

            FormClosing += (s, e) =>
            {
                _animationTimer.Stop();
                foreach (ISpeechToTextService engine in _sttEngines) engine.Dispose();
                _tts?.Dispose();
            };
        }

        // =====================================================================
        // Arayüz
        // =====================================================================

        private void BuildUi()
        {
            // --- Üst çubuk: başlık + bölüm seçici ---
            var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Palette.Card, Padding = new Padding(16, 12, 16, 12) };
            var title = new Label { Text = "🗣  Konuşma Stüdyosu", AutoSize = true, Font = new Font("Segoe UI", 15, FontStyle.Bold), Dock = DockStyle.Left };
            var segments = new TableLayoutPanel { Dock = DockStyle.Right, Width = 380, ColumnCount = 2 };
            segments.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            segments.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            segments.Controls.Add(_rdoTts, 0, 0);
            segments.Controls.Add(_rdoStt, 1, 0);
            header.Controls.Add(segments);
            header.Controls.Add(title);
            header.Paint += (s, e) => BottomLine(e.Graphics, header);
            _rdoTts.Checked = true;
            _rdoTts.CheckedChanged += (s, e) => ShowPage(_rdoTts.Checked);

            BuildTtsPage();
            BuildSttPage();

            _statusStrip.Items.Add(_lblActive);
            Controls.Add(_sttPage);
            Controls.Add(_ttsPage);
            Controls.Add(header);
            Controls.Add(_statusStrip);

            foreach (Button button in new[] { _btnSpeak, _btnPause, _btnStopTts, _btnOpenTxt, _btnClearTts, _btnSaveWav, _btnClearStt, _btnSaveTxt })
            {
                StyleButton(button);
            }
        }

        private void BuildTtsPage()
        {
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            toolbar.Controls.AddRange(new Control[] { _btnSpeak, _btnPause, _btnStopTts, Spacer(), _btnOpenTxt, _btnClearTts, _btnSaveWav, _lblTtsState });
            foreach (Control c in toolbar.Controls) if (c is Button) c.Margin = new Padding(0, 0, 8, 0);
            var toolbarCard = Card(null, toolbar, DockStyle.Top, 60);

            var textHost = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Card };
            textHost.Controls.Add(_rtbTts);
            textHost.Controls.Add(_lblReading);
            textHost.Controls.Add(_prgReading);
            var textCard = Card("Okunacak metin", textHost, DockStyle.Fill, 0);

            var settings = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            settings.Controls.AddRange(new Control[]
            {
                SmallLabel("Ses"), _cmbVoice,
                SmallLabel("Hız"), _trkRate, _lblRate,
                SmallLabel("Ses düzeyi"), _trkVolume, _lblVolume
            });
            var settingsCard = Card(null, settings, DockStyle.Bottom, 64);

            _ttsPage.Controls.Add(textCard);
            _ttsPage.Controls.Add(Gap(DockStyle.Bottom));
            _ttsPage.Controls.Add(settingsCard);
            _ttsPage.Controls.Add(Gap(DockStyle.Top));
            _ttsPage.Controls.Add(toolbarCard);
        }

        private void BuildSttPage()
        {
            // Üst: motor ve dil seçimi
            var settings = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            settings.Controls.AddRange(new Control[] { SmallLabel("Motor"), _cmbEngine, SmallLabel("Dil"), _cmbRecognizer, _lblEngineInfo });
            var settingsCard = Card(null, settings, DockStyle.Top, 60);

            // Sol sütun: mikrofon kartı + komutlar kartı
            var micHost = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Card, Padding = new Padding(16, 0, 16, 8) };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(20, 0, 0, 0) };
            buttons.Controls.AddRange(new Control[] { _btnClearStt, _btnSaveTxt });
            _btnClearStt.Margin = new Padding(0, 0, 8, 0);
            micHost.Controls.Add(_lblHypothesis);
            micHost.Controls.Add(buttons);
            micHost.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6 });
            micHost.Controls.Add(_levelMeter);
            micHost.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6 });
            micHost.Controls.Add(_lblSttState);
            micHost.Controls.Add(_mic);
            var micCard = Card(null, micHost, DockStyle.Top, 380);

            var commandsHost = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Card };
            commandsHost.Controls.Add(_lstCommands);
            commandsHost.Controls.Add(_lblCommandsTitle);
            var commandsCard = Card(null, commandsHost, DockStyle.Fill, 0);

            var left = new Panel { Dock = DockStyle.Left, Width = 340 };
            left.Controls.Add(commandsCard);
            left.Controls.Add(Gap(DockStyle.Top));
            left.Controls.Add(micCard);

            // Sağ sütun: tanınan metin + zaman damgalı liste
            var textCard = Card("Tanınan metin", _txtStt, DockStyle.Top, 210);
            var transcriptCard = Card("Tanınan cümleler (zaman ve güven yüzdesi)", _lstTranscript, DockStyle.Fill, 0);
            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 0, 0) };
            right.Controls.Add(transcriptCard);
            right.Controls.Add(Gap(DockStyle.Top));
            right.Controls.Add(textCard);

            var body = new Panel { Dock = DockStyle.Fill };
            body.Controls.Add(right);
            body.Controls.Add(left);

            _sttPage.Controls.Add(body);
            _sttPage.Controls.Add(Gap(DockStyle.Top));
            _sttPage.Controls.Add(settingsCard);
        }

        private void ShowPage(bool tts)
        {
            _ttsPage.Visible = tts;
            _sttPage.Visible = !tts;
        }

        // ---------- Görünüm yardımcıları ----------

        private static RadioButton SegmentButton(string text)
        {
            var button = new RadioButton
            {
                Text = text,
                Appearance = Appearance.Button,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(3, 0, 3, 0),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Palette.Card,
                ForeColor = Palette.Text
            };
            button.FlatAppearance.BorderColor = Palette.Border;
            button.FlatAppearance.CheckedBackColor = Color.FromArgb(228, 235, 255);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 243, 250);
            button.CheckedChanged += (s, e) => button.ForeColor = button.Checked ? Palette.Accent : Palette.Text;
            return button;
        }

        /// <summary>Beyaz, kenarlıklı kart. Başlık verilirse üstte kalın yazıyla gösterilir.</summary>
        private static Panel Card(string? title, Control content, DockStyle dock, int height)
        {
            var card = new Panel { Dock = dock, Height = height, BackColor = Palette.Card, Padding = new Padding(14, title == null ? 10 : 6, 14, 10) };
            card.Paint += (s, e) =>
            {
                using var pen = new Pen(Palette.Border);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            content.BackColor = Palette.Card;
            card.Controls.Add(content);
            if (title != null)
            {
                card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 10, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            }
            return card;
        }

        private static Panel Gap(DockStyle dock) => new() { Dock = dock, Height = 12, Width = 12 };

        private static Control Spacer() => new Panel { Width = 14, Height = 1, Margin = new Padding(0) };

        private static Label SmallLabel(string text) =>
            new() { Text = text, AutoSize = true, ForeColor = Palette.Muted, Margin = new Padding(0, 13, 6, 0) };

        private static void BottomLine(Graphics g, Control control)
        {
            using var pen = new Pen(Palette.Border);
            g.DrawLine(pen, 0, control.Height - 1, control.Width, control.Height - 1);
        }

        private static void StyleButton(Button button)
        {
            bool accent = button.Tag as string == "accent";
            button.FlatStyle = FlatStyle.Flat;
            button.Cursor = Cursors.Hand;
            button.BackColor = accent ? Palette.Accent : Palette.Card;
            button.ForeColor = accent ? Color.White : Palette.Text;
            button.FlatAppearance.BorderColor = accent ? Palette.Accent : Palette.Border;
            button.FlatAppearance.MouseOverBackColor = accent ? ControlPaint.Light(Palette.Accent, 0.15f) : Color.FromArgb(240, 243, 250);
            button.Font = new Font("Segoe UI", 9.75f, accent ? FontStyle.Bold : FontStyle.Regular);
        }

        /// <summary>Alttaki durum çubuğunda hangi işlemin aktif olduğunu gösterir.</summary>
        private void UpdateActiveOperation()
        {
            var active = new List<string>();

            if (_tts?.State == TtsState.Speaking) active.Add("Metin okunuyor");
            if (_tts?.State == TtsState.Paused) active.Add("Okuma duraklatıldı");
            if (_stt.IsListening) active.Add($"Mikrofon dinleniyor — {_stt.EngineName}, {_stt.CurrentLanguage}");

            _lblActive.Text = active.Count == 0 ? "Aktif işlem: Yok" : "Aktif işlem: " + string.Join("  |  ", active);
            _lblActive.ForeColor = active.Count == 0 ? Palette.Muted : Palette.Success;
        }

        // =====================================================================
        // Metinden Sese (TTS)
        // =====================================================================

        private void InitTextToSpeech()
        {
            _btnOpenTxt.Click += BtnOpenTxt_Click;
            _rtbTts.TextChanged += (s, e) => UpdateReadingInfo(0);

            try
            {
                _tts = new TextToSpeechService();
            }
            catch (Exception ex)
            {
                _tts = null;
                SetTtsControlsEnabled(false);
                SetLabel(_lblTtsState, $"Ses aygıtına erişilemedi: {ex.Message}", Palette.Listening);
                return;
            }

            TextToSpeechService tts = _tts; // lambda'larda null uyarısı olmasın diye yerel değişken
            List<string> voices = tts.GetVoiceNames();
            if (voices.Count == 0)
            {
                SetTtsControlsEnabled(false);
                SetLabel(_lblTtsState, "Bilgisayarda yüklü bir okuma sesi bulunamadı.", Palette.Listening);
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

            _btnSpeak.Click += (s, e) => SpeakText();
            _btnPause.Click += (s, e) => TogglePause();
            _btnStopTts.Click += (s, e) => tts.Stop();
            _btnClearTts.Click += (s, e) => { tts.Stop(); _rtbTts.Clear(); };
            _btnSaveWav.Click += BtnSaveWav_Click;

            // Servis olayları başka iş parçacığından gelebilir → arayüze aktar
            tts.StateChanged += state => RunOnUi(() => OnTtsStateChanged(state));
            tts.WordSpoken += (pos, len) => RunOnUi(() => OnWordSpoken(pos, len));

            UpdateTrackLabels();
            UpdateReadingInfo(0);
            OnTtsStateChanged(TtsState.Ready);
        }

        private void SpeakText()
        {
            if (_tts == null) return;

            if (string.IsNullOrWhiteSpace(_rtbTts.Text))
            {
                MessageBox.Show("Okunacak bir metin yazın veya .txt dosyası açın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _speakingReply = false;
            ClearHighlight();
            _tts.Speak(_rtbTts.Text);
        }

        /// <summary>Sesli komuta kısa bir cevap okur (metin kutusundaki yazıyı değiştirmeden).</summary>
        private void SpeakReply(string reply)
        {
            if (_tts == null) return;
            _speakingReply = true;
            ClearHighlight();
            _tts.Speak(reply);
        }

        private void TogglePause()
        {
            if (_tts == null) return;

            if (_tts.State == TtsState.Speaking) _tts.Pause();
            else if (_tts.State == TtsState.Paused) _tts.Resume();
        }

        /// <summary>.txt dosyasındaki metni okuma alanına yükler. UTF-8 değilse Türkçe Windows kodlamasıyla (1254) okunur.</summary>
        private void BtnOpenTxt_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog { Filter = "Metin dosyası (*.txt)|*.txt|Tüm dosyalar (*.*)|*.*" };
            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                var info = new FileInfo(dialog.FileName);
                if (info.Length > 500_000 &&
                    MessageBox.Show("Dosya çok büyük (500 KB'den fazla); okuması uzun sürebilir. Yine de açılsın mı?", "Büyük dosya",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                _tts?.Stop();
                _rtbTts.Text = ReadTextFile(dialog.FileName);
                SetLabel(_lblTtsState, $"● {Path.GetFileName(dialog.FileName)} yüklendi", Palette.Accent);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show($"Dosya açılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string ReadTextFile(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text = new UTF8Encoding(false, throwOnInvalidBytes: false).GetString(bytes);

            // Geçersiz UTF-8 baytı varsa (eski Not Defteri dosyaları) Türkçe Windows kodlamasıyla tekrar dene
            if (text.Contains('�'))
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                text = Encoding.GetEncoding(1254).GetString(bytes);
            }

            return text.TrimStart('﻿'); // BOM karakterini at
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
                    SetLabel(_lblTtsState, _speakingReply ? "● Cevap veriliyor" : "● Okunuyor", Palette.Success);
                    _btnPause.Text = "⏸  Duraklat";
                    break;
                case TtsState.Paused:
                    SetLabel(_lblTtsState, "● Duraklatıldı", Palette.Warning);
                    _btnPause.Text = "▶  Devam Et";
                    break;
                default:
                    SetLabel(_lblTtsState, "● Hazır", Palette.Muted);
                    _btnPause.Text = "⏸  Duraklat";
                    ClearHighlight();
                    if (!_speakingReply) UpdateReadingInfo(0);
                    _speakingReply = false;
                    break;
            }

            bool busy = state != TtsState.Ready;
            _btnPause.Enabled = busy;
            _btnStopTts.Enabled = busy;
            _btnSaveWav.Enabled = !busy;
            _btnOpenTxt.Enabled = !busy;
            _cmbVoice.Enabled = !busy;
            _rtbTts.ReadOnly = busy; // okurken metin değişirse vurgu kayar

            UpdateActiveOperation();
        }

        private void OnWordSpoken(int start, int length)
        {
            if (_speakingReply) return;
            HighlightWord(start, length);
            UpdateReadingInfo(start + length);
        }

        /// <summary>Okunan kelimeyi sarı arka planla işaretler ve görünür alana kaydırır.</summary>
        private void HighlightWord(int start, int length)
        {
            if (start < 0 || start + length > _rtbTts.TextLength) return;

            ClearHighlight();
            _rtbTts.Select(start, length);
            _rtbTts.SelectionBackColor = Palette.Highlight;
            _rtbTts.SelectionLength = 0;
            _rtbTts.ScrollToCaret();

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

        /// <summary>İlerleme çubuğu ve "okunan %x" bilgisi.</summary>
        private void UpdateReadingInfo(int position)
        {
            int length = Math.Max(1, _rtbTts.TextLength);
            int words = _rtbTts.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
            int percent = (int)Math.Round(100.0 * Math.Min(position, length) / length);

            _prgReading.Value = Math.Clamp(percent * 10, 0, 1000);
            _lblReading.Text = position > 0
                ? $"Okunan: %{percent}   •   {words} kelime"
                : $"{words} kelime  •  {_rtbTts.TextLength} karakter  •  tahmini okuma ~{Math.Max(1, (int)Math.Ceiling(words / 150.0))} dk";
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
            _mic.Click += async (s, e) =>
            {
                if (_stt.IsListening) await _stt.StopAsync();
                else await StartListeningAsync();
            };
            _btnClearStt.Click += (s, e) => { _txtStt.Clear(); _lstTranscript.Items.Clear(); _transcript.Clear(); };
            _btnSaveTxt.Click += BtnSaveTxt_Click;

            // Tüm motorların olaylarını bağla (aynı anda sadece seçili olan çalışır)
            foreach (ISpeechToTextService engine in _sttEngines)
            {
                engine.TextRecognized += (text, confidence) => RunOnUi(() => OnTextRecognized(text, confidence));
                engine.Hypothesis += text => RunOnUi(() => _lblHypothesis.Text = text.EndsWith('.') ? text : $"Duyulan: {text}...");
                engine.QualityWarning += warning => RunOnUi(() => { if (warning.Length > 0) _lblHypothesis.Text = $"⚠ {warning}"; });
                engine.AudioLevelChanged += level => RunOnUi(() =>
                {
                    _levelMeter.Level = level;
                    _mic.SetLevel(level);
                });
                engine.ErrorOccurred += message => RunOnUi(() =>
                    MessageBox.Show(message, "Konuşma tanıma", MessageBoxButtons.OK, MessageBoxIcon.Warning));
                engine.ListeningStopped += () => RunOnUi(OnListeningStopped);

                _cmbEngine.Items.Add(engine.EngineName);
            }

            _commandEngine.CommandRecognized += (command, confidence) => RunOnUi(() => ExecuteCommand(command, confidence));

            _cmbEngine.SelectedIndexChanged += (s, e) =>
            {
                _stt = _sttEngines[_cmbEngine.SelectedIndex];
                LoadLanguages();
            };
            _cmbRecognizer.SelectedIndexChanged += (s, e) => UpdateCommandList();
            _cmbEngine.SelectedIndex = 0; // LoadLanguages() burada çağrılır
        }

        /// <summary>Seçili motorun desteklediği dilleri listeye doldurur.</summary>
        private void LoadLanguages()
        {
            List<RecognizerOption> languages = _stt.GetLanguages();

            _cmbRecognizer.Items.Clear();
            _cmbRecognizer.Items.AddRange(languages.Cast<object>().ToArray());
            _cmbRecognizer.Enabled = languages.Count > 0;
            _mic.Enabled = true;

            _lblEngineInfo.Text = _stt switch
            {
                CommandSpeechToTextService => "Sadece listedeki cümleleri tanır → çok doğru. İnternet gerekmez.",
                ClassicSpeechToTextService => "Serbest konuşma, internet gerekmez; doğruluğu düşüktür.",
                _ => "Serbest konuşma, en doğru motor; internet ve Windows ayarı gerekir."
            };

            if (languages.Count == 0)
            {
                SetLabel(_lblSttState, "Bu motor için dil bulunamadı", Palette.Listening);
                _lblHypothesis.Text = "Ayarlar > Saat ve dil > Dil ve bölge bölümünden English (US) dilini konuşma tanıma ile yükleyin veya diğer motoru deneyin.";
                UpdateCommandList();
                return;
            }

            // Türkçe destekleniyorsa onu, yoksa İngilizce (ABD), o da yoksa ilk dili seç
            _cmbRecognizer.SelectedItem =
                languages.FirstOrDefault(r => r.CultureName == "tr-TR") ??
                languages.FirstOrDefault(r => r.CultureName == "en-US") ??
                languages[0];

            SetLabel(_lblSttState, "Başlamak için mikrofona tıklayın", Palette.Muted);
            _lblHypothesis.Text = _stt is CommandSpeechToTextService
                ? "Aşağıdaki komutlardan birini söyleyin; uygulama komutu uygular."
                : _stt is ClassicSpeechToTextService
                    ? "Konuşunca seviye çubuğu hareket eder."
                    : "Modern motor: internet ve 'Çevrimiçi konuşma tanıma' ayarı gerekir.";
            UpdateCommandList();
        }

        /// <summary>Komut modunda, seçili dile ait komut listesini gösterir; diğer motorlarda bilgi verir.</summary>
        private void UpdateCommandList()
        {
            _lstCommands.Items.Clear();

            if (_stt is not CommandSpeechToTextService)
            {
                _lblCommandsTitle.Text = "Sesli komutlar";
                _lstCommands.Items.Add("Uygulamayı sesle yönetmek için");
                _lstCommands.Items.Add("motor olarak \"Komut modu\"nu seçin.");
                return;
            }

            string culture = (_cmbRecognizer.SelectedItem as RecognizerOption)?.CultureName ?? "en-US";
            _commandEngine.PrepareCommands(culture);
            _lblCommandsTitle.Text = $"Sesli komutlar ({(VoiceCommandSet.IsTurkish(culture) ? "Türkçe" : "İngilizce")})";
            foreach (VoiceCommand command in _commandEngine.Commands) _lstCommands.Items.Add(command);
        }

        private async Task StartListeningAsync()
        {
            if (_cmbRecognizer.SelectedItem is not RecognizerOption option)
            {
                MessageBox.Show("Seçili motor için konuşma tanıma dili yok.\n\n" +
                                "Diğer motoru deneyin veya Ayarlar > Saat ve dil > Dil ve bölge bölümünden English (United States) dilini konuşma tanıma ile yükleyip uygulamayı yeniden başlatın.",
                    "Konuşma servisi bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _mic.Enabled = false;
            SetLabel(_lblSttState, "Hazırlanıyor...", Palette.Warning);

            try
            {
                await _stt.StartAsync(option);
            }
            catch (SpeechServiceException ex)
            {
                _mic.Enabled = true;
                SetLabel(_lblSttState, "Başlamak için mikrofona tıklayın", Palette.Muted);
                MessageBox.Show(ex.Message, "Konuşma servisi hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _mic.Enabled = true;
            _mic.Listening = true;
            _cmbRecognizer.Enabled = false;
            _cmbEngine.Enabled = false;
            SetLabel(_lblSttState, "● Dinleniyor — durdurmak için tıklayın", Palette.Listening);
            _lblHypothesis.Text = _stt is CommandSpeechToTextService ? "Bir komut söyleyin..." : "Konuşabilirsiniz...";
            UpdateActiveOperation();
        }

        private void OnTextRecognized(string text, float confidence)
        {
            var entry = new TranscriptEntry(DateTime.Now, text, confidence);
            _transcript.Add(entry);

            _txtStt.AppendText(text + (_stt is CommandSpeechToTextService ? Environment.NewLine : " "));
            _lstTranscript.Items.Add(entry);
            _lstTranscript.TopIndex = _lstTranscript.Items.Count - 1;
            _lblHypothesis.Text = $"Son tanınan: {text} (güven %{confidence * 100:0})";
        }

        /// <summary>Komut modunda tanınan komutu uygular.</summary>
        private void ExecuteCommand(VoiceCommand command, float confidence)
        {
            _lstCommands.SelectedItem = command; // listede hangi komutun tanındığı görünsün
            _lblHypothesis.Text = $"✓ Komut: \"{command.Phrase}\" → {command.Description} (güven %{confidence * 100:0})";
            bool turkish = _commandEngine.IsTurkish;

            switch (command.Action)
            {
                case VoiceAction.ReadText:
                    _rdoTts.Checked = true;
                    SpeakText();
                    break;
                case VoiceAction.StopReading:
                    _tts?.Stop();
                    break;
                case VoiceAction.PauseReading:
                    TogglePause();
                    break;
                case VoiceAction.ClearText:
                    _tts?.Stop();
                    _rtbTts.Clear();
                    break;
                case VoiceAction.Hello:
                    SpeakReply(turkish ? "Merhaba! Size nasıl yardımcı olabilirim?" : "Hello! How can I help you?");
                    break;
                case VoiceAction.WhatTime:
                    SpeakReply(turkish ? $"Saat {DateTime.Now:HH:mm}" : $"It is {DateTime.Now:h:mm tt}");
                    break;
                case VoiceAction.Faster:
                    _trkRate.Value = Math.Min(_trkRate.Maximum, _trkRate.Value + 2);
                    break;
                case VoiceAction.Slower:
                    _trkRate.Value = Math.Max(_trkRate.Minimum, _trkRate.Value - 2);
                    break;
                case VoiceAction.Louder:
                    _trkVolume.Value = Math.Min(_trkVolume.Maximum, _trkVolume.Value + 20);
                    break;
                case VoiceAction.Quieter:
                    _trkVolume.Value = Math.Max(_trkVolume.Minimum, _trkVolume.Value - 20);
                    break;
                case VoiceAction.ShowReader:
                    _rdoTts.Checked = true;
                    break;
                case VoiceAction.ShowListener:
                    _rdoStt.Checked = true;
                    break;
                case VoiceAction.StopListening:
                    _ = _stt.StopAsync();
                    break;
            }
        }

        private void OnListeningStopped()
        {
            _mic.Enabled = true;
            _mic.Listening = false;
            _levelMeter.Level = 0;
            _cmbRecognizer.Enabled = _cmbRecognizer.Items.Count > 0;
            _cmbEngine.Enabled = true;
            SetLabel(_lblSttState, "Durduruldu — tekrar başlamak için tıklayın", Palette.Muted);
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

                File.WriteAllLines(dialog.FileName, lines, Encoding.UTF8);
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

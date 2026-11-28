using System.Drawing.Drawing2D;

namespace SpeechApp
{
    /// <summary>Uygulamanın renkleri (tek yerde toplanır).</summary>
    public static class Palette
    {
        public static readonly Color Background = Color.FromArgb(243, 244, 248);
        public static readonly Color Card = Color.White;
        public static readonly Color Text = Color.FromArgb(30, 33, 40);
        public static readonly Color Muted = Color.FromArgb(108, 114, 128);
        public static readonly Color Border = Color.FromArgb(218, 221, 230);
        public static readonly Color Accent = Color.FromArgb(79, 110, 247);
        public static readonly Color Listening = Color.FromArgb(229, 57, 53);
        public static readonly Color Success = Color.FromArgb(46, 160, 67);
        public static readonly Color Warning = Color.FromArgb(240, 140, 20);
        public static readonly Color Highlight = Color.FromArgb(255, 236, 120);
    }

    /// <summary>
    /// Büyük yuvarlak mikrofon butonu. Dinlerken kırmızı olur ve etrafındaki halka
    /// mikrofon ses seviyesine göre büyüyüp küçülür (konuştuğunuzu görürsünüz).
    /// Çizim MicButtonRenderer sınıfındadır.
    /// </summary>
    public class MicButton : Control
    {
        private bool _listening;
        private bool _hover;
        private float _level;    // 0..1, yumuşatılmış ses seviyesi
        private float _pulse;    // seviye bilgisi olmayan motorlarda yapay nabız

        public bool Listening
        {
            get => _listening;
            set
            {
                _listening = value;
                Invalidate();
            }
        }

        public MicButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Size = new Size(150, 150);
        }

        /// <summary>Gelen ses seviyesi (0..100). Ani sıçramalar yumuşatılır.</summary>
        public void SetLevel(int level)
        {
            float target = Math.Clamp(level / 100f, 0f, 1f);
            _level = target > _level ? target : _level * 0.85f + target * 0.15f;
            Invalidate();
        }

        /// <summary>Zamanlayıcıdan çağrılır: seviye yavaşça söner, nabız ilerler.</summary>
        public void Tick(bool hasLevelInfo)
        {
            if (!_listening) return;

            _level *= 0.9f;
            _pulse += 0.12f;
            if (!hasLevelInfo) _level = Math.Max(_level, 0.25f + 0.2f * MathF.Sin(_pulse));
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Palette.Card);
            MicButtonRenderer.Draw(e.Graphics, ClientRectangle, _listening, Enabled, _hover, _listening ? _level : 0f);
        }
    }

    /// <summary>Mikrofon butonunun çizimi (kontrolden ayrı: test edilebilir).</summary>
    public static class MicButtonRenderer
    {
        public static void Draw(Graphics g, Rectangle bounds, bool listening, bool enabled, bool hover, float level)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float size = Math.Min(bounds.Width, bounds.Height);
            float cx = bounds.X + bounds.Width / 2f;
            float cy = bounds.Y + bounds.Height / 2f;
            float radius = size * 0.32f;

            Color main = !enabled ? Color.FromArgb(190, 194, 204) : listening ? Palette.Listening : Palette.Accent;
            if (hover && enabled && !listening) main = ControlPaint.Light(main, 0.15f);

            // Ses seviyesi halkaları
            if (listening)
            {
                float outer = radius + (size / 2f - radius) * Math.Clamp(level, 0f, 1f);
                using (var ring = new SolidBrush(Color.FromArgb(45, main)))
                {
                    g.FillEllipse(ring, cx - outer, cy - outer, outer * 2, outer * 2);
                }
                float middle = radius + (outer - radius) * 0.5f;
                using (var ring = new SolidBrush(Color.FromArgb(70, main)))
                {
                    g.FillEllipse(ring, cx - middle, cy - middle, middle * 2, middle * 2);
                }
            }

            // Gölge + daire
            using (var shadow = new SolidBrush(Color.FromArgb(35, 0, 0, 0)))
            {
                g.FillEllipse(shadow, cx - radius, cy - radius + 3, radius * 2, radius * 2);
            }
            using (var circle = new LinearGradientBrush(new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2),
                       ControlPaint.Light(main, 0.25f), main, LinearGradientMode.Vertical))
            {
                g.FillEllipse(circle, cx - radius, cy - radius, radius * 2, radius * 2);
            }

            if (listening)
            {
                // Dinlerken ortada "durdur" karesi
                float s = radius * 0.62f;
                using var white = new SolidBrush(Color.White);
                using GraphicsPath square = Rounded(new RectangleF(cx - s / 2, cy - s / 2, s, s), s * 0.18f);
                g.FillPath(white, square);
                return;
            }

            // Mikrofon simgesi: kapsül gövde + U şeklinde tutucu + ayak
            float w = radius * 0.42f;
            float h = radius * 0.72f;
            var capsule = new RectangleF(cx - w / 2, cy - h * 0.78f, w, h);
            using (var white = new SolidBrush(Color.White))
            using (GraphicsPath body = Rounded(capsule, w / 2))
            {
                g.FillPath(white, body);
            }

            using var pen = new Pen(Color.White, radius * 0.09f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            float arcW = w * 1.75f;
            g.DrawArc(pen, cx - arcW / 2, cy - h * 0.55f, arcW, h * 0.95f, 0, 180);
            float stemTop = cy - h * 0.55f + h * 0.95f;
            g.DrawLine(pen, cx, stemTop, cx, stemTop + radius * 0.18f);
            g.DrawLine(pen, cx - w * 0.6f, stemTop + radius * 0.18f, cx + w * 0.6f, stemTop + radius * 0.18f);
        }

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>Mikrofon seviyesini yeşil-sarı-kırmızı çubuklarla gösteren ölçer (ProgressBar yerine).</summary>
    public class LevelMeter : Control
    {
        private int _level;

        public int Level
        {
            get => _level;
            set
            {
                _level = Math.Clamp(value, 0, 100);
                Invalidate();
            }
        }

        public LevelMeter()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 14;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Palette.Card);
            LevelMeterRenderer.Draw(e.Graphics, ClientRectangle, _level, Enabled);
        }
    }

    public static class LevelMeterRenderer
    {
        public static void Draw(Graphics g, Rectangle bounds, int level, bool enabled)
        {
            const int segments = 24;
            const float gap = 2f;
            float w = (bounds.Width - gap * (segments - 1)) / segments;
            int lit = (int)Math.Round(level / 100f * segments);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Color on = t < 0.6f ? Palette.Success : t < 0.85f ? Palette.Warning : Palette.Listening;
                Color color = enabled && i < lit ? on : Color.FromArgb(226, 229, 236);

                using var brush = new SolidBrush(color);
                using GraphicsPath path = MicButtonRenderer.Rounded(new RectangleF(bounds.X + i * (w + gap), bounds.Y, w, bounds.Height), 2);
                g.FillPath(brush, path);
            }
        }
    }

    /// <summary>
    /// Tanınan cümlelerin listesi: zaman, metin ve güven yüzdesi. Güven yüksekse yeşil, ortaysa turuncu, düşükse kırmızı etiket.
    /// </summary>
    public class TranscriptListBox : ListBox
    {
        private readonly Font _smallFont = new("Segoe UI", 8.5f);
        private readonly Font _textFont = new("Segoe UI", 10f);

        public TranscriptListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            using Graphics g = CreateGraphics();
            ItemHeight = (int)(44 * g.DpiY / 96f);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count || Items[e.Index] is not TranscriptEntry entry) return;

            Graphics g = e.Graphics;
            float scale = g.DpiY / 96f;
            bool selected = (e.State & DrawItemState.Selected) != 0;

            using (var back = new SolidBrush(selected ? Color.FromArgb(232, 238, 255) : Palette.Card))
            {
                g.FillRectangle(back, e.Bounds);
            }
            using (var line = new Pen(Color.FromArgb(238, 240, 245)))
            {
                g.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }

            // Sağda güven etiketi
            int percent = (int)Math.Round(entry.Confidence * 100);
            Color pillColor = percent >= 70 ? Palette.Success : percent >= 40 ? Palette.Warning : Palette.Listening;
            string pillText = $"%{percent}";
            Size pillSize = TextRenderer.MeasureText(pillText, _smallFont);
            int pillW = pillSize.Width + (int)(10 * scale);
            int pillH = (int)(20 * scale);
            var pill = new Rectangle(e.Bounds.Right - pillW - (int)(8 * scale), e.Bounds.Y + (e.Bounds.Height - pillH) / 2, pillW, pillH);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pillBrush = new SolidBrush(Color.FromArgb(40, pillColor)))
            using (GraphicsPath path = MicButtonRenderer.Rounded(pill, pillH / 2f))
            {
                g.FillPath(pillBrush, path);
            }
            TextRenderer.DrawText(g, pillText, _smallFont, pill, pillColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // Solda saat ve metin
            int left = e.Bounds.X + (int)(8 * scale);
            int textWidth = pill.Left - left - (int)(6 * scale);
            var timeRect = new Rectangle(left, e.Bounds.Y + (int)(3 * scale), textWidth, e.Bounds.Height / 2 - (int)(2 * scale));
            var textRect = new Rectangle(left, e.Bounds.Y + e.Bounds.Height / 2 - (int)(3 * scale), textWidth, e.Bounds.Height / 2);

            TextRenderer.DrawText(g, entry.Time.ToString("HH:mm:ss"), _smallFont, timeRect, Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, entry.Text, _textFont, textRect, Palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _smallFont.Dispose();
                _textFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

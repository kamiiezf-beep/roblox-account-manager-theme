using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

#nullable disable  // the host project targets net472, where nullable annotations do not exist

namespace Ollie.Theme
{
    /// <summary>
    /// One palette and one set of drawing primitives, so every control in the
    /// app agrees on what "raised" and "border" mean. Edit the colours here and
    /// the whole window follows.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Background = Color.FromArgb(0x0E, 0x10, 0x14);
        public static readonly Color Surface    = Color.FromArgb(0x12, 0x15, 0x1B);
        public static readonly Color Raised     = Color.FromArgb(0x17, 0x1B, 0x23);
        public static readonly Color Raised2    = Color.FromArgb(0x1D, 0x22, 0x2C);

        public static readonly Color Line       = Color.FromArgb(0x26, 0x2C, 0x38);
        public static readonly Color LineSoft   = Color.FromArgb(0x1E, 0x24, 0x2E);

        public static readonly Color Text       = Color.FromArgb(0xE7, 0xEA, 0xF0);
        public static readonly Color Muted      = Color.FromArgb(0x87, 0x90, 0xA3);
        public static readonly Color Faint      = Color.FromArgb(0x5B, 0x64, 0x78);

        public static readonly Color Accent     = Color.FromArgb(0x7C, 0x5C, 0xFF);
        public static readonly Color AccentSoft = Color.FromArgb(0xA7, 0x8B, 0xFA);
        public static readonly Color AccentDeep = Color.FromArgb(0x4B, 0x32, 0xC3);

        public static readonly Color Online     = Color.FromArgb(0x35, 0xD0, 0xBA);
        public static readonly Color Warn       = Color.FromArgb(0xF5, 0xA5, 0x24);
        public static readonly Color Danger     = Color.FromArgb(0xFF, 0x61, 0x61);
    }

    /// <summary>Fonts picked once. Segoe UI Variable exists on Windows 11; the fallback covers 10.</summary>
    public static class Fonts
    {
        private static string _family = PickFamily();

        private static string PickFamily()
        {
            foreach (string candidate in new[] { "Segoe UI Variable Text", "Segoe UI", "Tahoma" })
            {
                try
                {
                    using var probe = new FontFamily(candidate);
                    return candidate;
                }
                catch (ArgumentException)
                {
                    // not installed, try the next one
                }
            }
            return FontFamily.GenericSansSerif.Name;
        }

        public static Font Body    { get; } = new Font(_family, 9.0f, FontStyle.Regular, GraphicsUnit.Point);
        public static Font Strong  { get; } = new Font(_family, 9.0f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Small   { get; } = new Font(_family, 8.0f, FontStyle.Regular, GraphicsUnit.Point);
        public static Font Tiny    { get; } = new Font(_family, 7.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Title   { get; } = new Font(_family, 10.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Hero    { get; } = new Font(_family, 13.0f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Mono    { get; } = PickMono();

        private static Font PickMono()
        {
            foreach (string candidate in new[] { "Cascadia Mono", "Consolas", "Courier New" })
            {
                using var probe = new FontFamily(candidate);
                if (probe.Name.Length > 0)
                    return new Font(candidate, 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            }
            return new Font(FontFamily.GenericMonospace, 8.5f);
        }
    }

    public static class Draw
    {
        public static GraphicsPath Rounded(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();

            if (radius <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));

            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, Rectangle bounds, int radius, Color colour)
        {
            using var path = Rounded(bounds, radius);
            using var brush = new SolidBrush(colour);
            g.FillPath(brush, path);
        }

        public static void StrokeRounded(Graphics g, Rectangle bounds, int radius, Color colour)
        {
            // Inset by one so the 1px stroke lands inside the control's bounds.
            var inner = new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            using var path = Rounded(inner, radius);
            using var pen = new Pen(colour);
            g.DrawPath(pen, path);
        }

        public static void FillRoundedGradient(Graphics g, Rectangle bounds, int radius, Color top, Color bottom)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            using var path = Rounded(bounds, radius);
            using var brush = new LinearGradientBrush(
                new Rectangle(bounds.X, bounds.Y, bounds.Width, Math.Max(1, bounds.Height)),
                top, bottom, LinearGradientMode.Vertical);
            g.FillPath(brush, path);
        }

        /// <summary>Text trimmed with an ellipsis, vertically centred in <paramref name="bounds"/>.</summary>
        public static void Text(Graphics g, string text, Font font, Color colour, Rectangle bounds,
            ContentAlignment align = ContentAlignment.MiddleLeft)
        {
            if (string.IsNullOrEmpty(text)) return;

            using var brush = new SolidBrush(colour);
            using var format = new StringFormat(StringFormatFlags.NoWrap)
            {
                Trimming = StringTrimming.EllipsisCharacter,
                LineAlignment = StringAlignment.Center,
                Alignment = align switch
                {
                    ContentAlignment.MiddleCenter => StringAlignment.Center,
                    ContentAlignment.MiddleRight => StringAlignment.Far,
                    _ => StringAlignment.Near
                }
            };

            g.DrawString(text, font, brush, bounds, format);
        }

        public static void Avatar(Graphics g, Rectangle bounds, string initials, Color fill)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var brush = new LinearGradientBrush(bounds, Lighten(fill, 0.12f), fill, LinearGradientMode.ForwardDiagonal))
                g.FillEllipse(brush, bounds);

            using var font = new Font(Fonts.Strong.FontFamily, bounds.Height * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(initials, font, textBrush, bounds, format);
        }

        public static Color Lighten(Color colour, float amount)
        {
            int Lift(int channel) => Math.Min(255, (int)(channel + (255 - channel) * amount));
            return Color.FromArgb(colour.A, Lift(colour.R), Lift(colour.G), Lift(colour.B));
        }

        public static Color Darken(Color colour, float amount)
        {
            int Drop(int channel) => Math.Max(0, (int)(channel * (1f - amount)));
            return Color.FromArgb(colour.A, Drop(colour.R), Drop(colour.G), Drop(colour.B));
        }

        /// <summary>Stable colour per name, so an account keeps the same avatar tint forever.</summary>
        public static Color ColourFor(string seed)
        {
            Color[] wheel =
            {
                Color.FromArgb(0x4A, 0x3F, 0xB5), Color.FromArgb(0x2B, 0x6F, 0x63),
                Color.FromArgb(0x7A, 0x3D, 0x5C), Color.FromArgb(0x3D, 0x5A, 0x8A),
                Color.FromArgb(0x6B, 0x54, 0x30), Color.FromArgb(0x4D, 0x3A, 0x6B),
                Color.FromArgb(0x2F, 0x5F, 0x4A), Color.FromArgb(0x6A, 0x3A, 0x3A)
            };

            if (string.IsNullOrEmpty(seed)) return wheel[0];

            int hash = 17;
            foreach (char c in seed) hash = unchecked(hash * 31 + c);
            return wheel[Math.Abs(hash) % wheel.Length];
        }
    }

    public enum ButtonKind { Subtle, Primary, Danger, Ghost }

    /// <summary>
    /// A button that paints itself. WinForms' FlatStyle.Flat still draws a
    /// system border on hover, so every theme ends up fighting it; painting in
    /// OnPaint is the only way to get a colour that stays put.
    /// </summary>
    public sealed class ThemedButton : Control
    {
        private bool _hover;
        private bool _down;

        public ButtonKind Kind { get; set; } = ButtonKind.Subtle;
        public int CornerRadius { get; set; } = 8;
        public bool Compact { get; set; }

        public ThemedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Palette.Text;
            Font = Fonts.Body;
            Cursor = Cursors.Hand;
            Height = 30;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Palette.Background);

            var bounds = new Rectangle(0, 0, Width, Height);
            Color text = ForeColor;

            switch (Kind)
            {
                case ButtonKind.Primary:
                    Draw.FillRoundedGradient(g, bounds, CornerRadius,
                        _down ? Palette.AccentDeep : Draw.Lighten(Palette.Accent, 0.08f),
                        _down ? Draw.Darken(Palette.AccentDeep, 0.1f) : Palette.AccentDeep);
                    text = Color.White;
                    break;

                case ButtonKind.Danger:
                    Draw.FillRounded(g, bounds, CornerRadius,
                        _hover ? Color.FromArgb(0x2A, 0x1A, 0x1E) : Color.FromArgb(0x20, 0x16, 0x1A));
                    Draw.StrokeRounded(g, bounds, CornerRadius, Color.FromArgb(0x5A, 0x2E, 0x33));
                    text = Palette.Danger;
                    break;

                case ButtonKind.Ghost:
                    if (_hover || _down)
                        Draw.FillRounded(g, bounds, CornerRadius, Palette.Raised);
                    text = _hover ? Palette.Text : Palette.Muted;
                    break;

                default:
                    Draw.FillRounded(g, bounds, CornerRadius,
                        _down ? Palette.Raised2 : _hover ? Draw.Lighten(Palette.Raised, 0.06f) : Palette.Raised);
                    Draw.StrokeRounded(g, bounds, CornerRadius, Palette.Line);
                    break;
            }

            if (!Enabled) text = Palette.Faint;

            var textBounds = new Rectangle(bounds.X + 10, bounds.Y, bounds.Width - 20, bounds.Height);
            Draw.Text(g, Text, Font, text, textBounds, ContentAlignment.MiddleCenter);
        }
    }

    /// <summary>
    /// A TextBox cannot paint its own border, so it gets a panel that draws one
    /// and a borderless child that sits inside it.
    /// </summary>
    public sealed class ThemedTextBox : Control
    {
        private readonly TextBox _box = new TextBox();
        private bool _focused;

        public int CornerRadius { get; set; } = 8;
        public TextBox Inner => _box;

        public override string Text
        {
            get => _box.Text;
            set => _box.Text = value;
        }

        public string Placeholder
        {
            get => _box.PlaceholderText;
            set => _box.PlaceholderText = value;
        }

        public ThemedTextBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 30;

            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Palette.Raised;
            _box.ForeColor = Palette.Text;
            _box.Font = Fonts.Body;
            _box.GotFocus += (sender, args) => { _focused = true; Invalidate(); };
            _box.LostFocus += (sender, args) => { _focused = false; Invalidate(); };
            Controls.Add(_box);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _box.SetBounds(10, (Height - _box.PreferredHeight) / 2, Math.Max(1, Width - 20), _box.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Palette.Background);

            var bounds = new Rectangle(0, 0, Width, Height);
            Draw.FillRounded(g, bounds, CornerRadius, Palette.Raised);
            Draw.StrokeRounded(g, bounds, CornerRadius, _focused ? Palette.Accent : Palette.Line);
        }
    }

    /// <summary>Rounded card. Children are laid out by the caller.</summary>
    public sealed class Card : Panel
    {
        public int CornerRadius { get; set; } = 10;

        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Palette.Surface);

            var bounds = new Rectangle(0, 0, Width, Height);
            Draw.FillRounded(g, bounds, CornerRadius, Palette.Raised);
            Draw.StrokeRounded(g, bounds, CornerRadius, Palette.Line);

            // Panel.OnPaint is what raises the Paint event, so the caller's own
            // content (card rows, titles) only appears if this runs.
            base.OnPaint(e);
        }
    }

    /// <summary>Circular avatar with initials and a status pip, drawn in one control.</summary>
    public sealed class Avatar : Control
    {
        public string Initials { get; set; } = "?";
        public Color Tint { get; set; } = Palette.Accent;
        public Color? Status { get; set; }

        public Avatar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int pad = Status is null ? 0 : 3;
            var circle = new Rectangle(pad, pad, Width - pad * 2, Height - pad * 2);
            Draw.Avatar(g, circle, Initials, Tint);

            if (Status is Color status)
            {
                int d = Math.Max(7, Width / 4);
                var pip = new Rectangle(Width - d - 1, Height - d - 1, d, d);
                using var ring = new SolidBrush(Parent?.BackColor ?? Palette.Surface);
                g.FillEllipse(ring, pip);
                var dot = Rectangle.Inflate(pip, -2, -2);
                using var brush = new SolidBrush(status);
                g.FillEllipse(brush, dot);
            }
        }
    }

    /// <summary>
    /// Pill switch. The stock CheckBox draws a white system square that cannot be
    /// recoloured, so this replaces it wherever the mockup shows a toggle.
    /// </summary>
    public sealed class ThemedSwitch : Control
    {
        private bool _on;

        public bool Checked
        {
            get => _on;
            set { _on = value; Invalidate(); OnCheckedChanged(EventArgs.Empty); }
        }

        public event EventHandler CheckedChanged = delegate { };

        public ThemedSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Fonts.Small;
            ForeColor = Palette.Muted;
            Cursor = Cursors.Hand;
            Size = new Size(120, 20);
        }

        private void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Palette.Background);

            const int trackWidth = 30;
            const int trackHeight = 17;

            int textWidth = string.IsNullOrEmpty(Text) ? 0 : TextRenderer.MeasureText(Text, Font).Width + 8;
            var track = new Rectangle(Width - trackWidth, (Height - trackHeight) / 2, trackWidth, trackHeight);

            if (!string.IsNullOrEmpty(Text))
                Draw.Text(g, Text, Font, ForeColor, new Rectangle(0, 0, Width - trackWidth - 8, Height));

            Draw.FillRounded(g, track, trackHeight / 2,
                _on ? Color.FromArgb(0x2A, 0x22, 0x4A) : Palette.Raised2);
            Draw.StrokeRounded(g, track, trackHeight / 2,
                _on ? Color.FromArgb(0x8C, 0x70, 0xFF) : Palette.Line);

            int knob = 11;
            int knobX = _on ? track.Right - knob - 3 : track.X + 3;
            var knobBox = new Rectangle(knobX, track.Y + 3, knob, knob);

            using var brush = new SolidBrush(_on ? Palette.AccentSoft : Palette.Muted);
            g.FillEllipse(brush, knobBox);
        }
    }

    /// <summary>Menu strip renderer, so the top menu matches the palette instead of Windows grey.</summary>
    public sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new MenuColours()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item?.Enabled == false ? Palette.Faint
                : e.Item?.Selected == true ? Color.White : Palette.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Palette.Muted;
            base.OnRenderArrow(e);
        }

        private sealed class MenuColours : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => Palette.Raised;
            public override Color ImageMarginGradientBegin => Palette.Raised;
            public override Color ImageMarginGradientMiddle => Palette.Raised;
            public override Color ImageMarginGradientEnd => Palette.Raised;
            public override Color MenuBorder => Palette.Line;
            public override Color MenuItemBorder => Palette.Line;
            public override Color MenuItemSelected => Palette.Raised2;
            public override Color MenuItemSelectedGradientBegin => Palette.Raised2;
            public override Color MenuItemSelectedGradientEnd => Palette.Raised2;
            public override Color MenuStripGradientBegin => Palette.Surface;
            public override Color MenuStripGradientEnd => Palette.Surface;
            public override Color SeparatorDark => Palette.Line;
            public override Color SeparatorLight => Palette.Line;
        }
    }

    /// <summary>
    /// Walks a control tree and recolours the boring controls (labels, panels,
    /// checkboxes, status strips) that were dropped on the form designer. The
    /// custom-painted ones above look after themselves.
    /// </summary>
    public static class ThemeApplier
    {
        public static void Apply(Control root)
        {
            switch (root)
            {
                case Label label:
                    label.BackColor = Color.Transparent;
                    label.ForeColor = Palette.Text;
                    break;

                case CheckBox check:
                    check.BackColor = Color.Transparent;
                    check.ForeColor = Palette.Muted;
                    check.FlatStyle = FlatStyle.Flat;
                    break;

                case GroupBox group:
                    group.BackColor = Palette.Surface;
                    group.ForeColor = Palette.Muted;
                    break;

                case TextBox box when !(box.Parent is ThemedTextBox):
                    box.BorderStyle = BorderStyle.FixedSingle;
                    box.BackColor = Palette.Raised;
                    box.ForeColor = Palette.Text;
                    break;

                case ComboBox combo:
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.BackColor = Palette.Raised;
                    combo.ForeColor = Palette.Text;
                    break;

                case ProgressBar bar:
                    bar.BackColor = Palette.Raised;
                    bar.ForeColor = Palette.Accent;
                    break;

                case Form form:
                    form.BackColor = Palette.Background;
                    form.ForeColor = Palette.Text;
                    break;

                case Panel panel:
                    panel.BackColor = panel.BackColor.A == 0 ? Color.Transparent : Palette.Surface;
                    break;

                case StatusStrip strip:
                    strip.BackColor = Palette.Surface;
                    strip.ForeColor = Palette.Muted;
                    strip.SizingGrip = false;
                    break;
            }

            foreach (Control child in root.Controls)
                Apply(child);
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;

namespace DevStart.UI
{
    /// <summary>画面共通の色・文字・部品。</summary>
    internal static class Ui
    {
        public static readonly Color Accent = Color.FromArgb(29, 95, 191);
        public static readonly Color Background = Color.FromArgb(245, 246, 248);
        public static readonly Color Line = Color.FromArgb(218, 221, 226);
        public static readonly Color SubText = Color.FromArgb(90, 96, 105);
        public static readonly Color Error = Color.FromArgb(180, 35, 24);
        public static readonly Color Caution = Color.FromArgb(138, 83, 0);

        public static readonly Font Normal = new Font("Yu Gothic UI", 10.5f);
        public static readonly Font Bold = new Font("Yu Gothic UI", 10.5f, FontStyle.Bold);
        public static readonly Font Title = new Font("Yu Gothic UI", 18f, FontStyle.Bold);

        private static readonly float Scale = GetScale();

        private static float GetScale()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
        }

        /// <summary>画面の拡大率（125%や150%）に合わせて寸法を変換する。</summary>
        public static int Px(int value) => (int)Math.Round(value * Scale);

        public static int ToLogical(int pixels) => (int)Math.Round(pixels / Scale);

        public static Padding Pad(int left, int top, int right, int bottom) =>
            new Padding(Px(left), Px(top), Px(right), Px(bottom));

        public static Button Button(string text, EventHandler onClick, bool primary = false)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(Px(96), Px(36)),
                Padding = Pad(8, 2, 8, 2),
                Margin = Pad(4, 4, 4, 4),
                FlatStyle = FlatStyle.Flat,
                Font = primary ? Bold : Normal,
                Anchor = AnchorStyles.None,
                UseMnemonic = false,
            };
            b.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(170, 176, 186);
            void ApplyColor()
            {
                b.BackColor = !b.Enabled ? Color.FromArgb(230, 232, 236) : primary ? Accent : Color.White;
                b.ForeColor = primary && b.Enabled ? Color.White : Color.FromArgb(32, 36, 42);
            }
            b.EnabledChanged += (s, e) => ApplyColor();
            ApplyColor();
            if (onClick != null) b.Click += onClick;
            return b;
        }

        /// <summary>幅に合わせて折り返す説明文。</summary>
        public static Label Text(string text, Color? color = null, Font font = null) => new Label
        {
            Text = text,
            AutoSize = true,
            UseMnemonic = false,
            Font = font ?? Normal,
            ForeColor = color ?? Color.FromArgb(32, 36, 42),
            Margin = Pad(4, 4, 4, 4),
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
        };

        /// <summary>長いときに末尾を「…」で省略する1行の文字。</summary>
        public static Label OneLine(string text, Color? color = null, Font font = null)
        {
            var l = Text(text, color, font);
            l.AutoSize = false;
            l.AutoEllipsis = true;
            l.Height = Px(28);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        public static TableLayoutPanel Table(params ColumnStyle[] columns)
        {
            var t = new TableLayoutPanel
            {
                ColumnCount = columns.Length,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Margin = Padding.Empty,
            };
            foreach (var c in columns) t.ColumnStyles.Add(c);
            return t;
        }

        public static ColumnStyle Fill => new ColumnStyle(SizeType.Percent, 100);
        public static ColumnStyle Auto => new ColumnStyle(SizeType.AutoSize);

        public static FlowLayoutPanel ButtonBar(params Button[] rightToLeft)
        {
            var bar = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Bottom,
                AutoSize = true,
                WrapContents = false,
                Padding = Pad(12, 8, 12, 12),
            };
            bar.Controls.AddRange(rightToLeft);
            return bar;
        }

        public static void SetupDialog(Form form, string title, int width, int height, bool resizable = false)
        {
            form.Text = title;
            form.Font = Normal;
            form.BackColor = Color.White;
            form.AutoScaleMode = AutoScaleMode.None;
            form.ClientSize = new Size(Px(width), Px(height));
            form.FormBorderStyle = resizable ? FormBorderStyle.Sizable : FormBorderStyle.FixedDialog;
            if (resizable) form.MinimumSize = form.Size;
            form.MaximizeBox = false;
            form.MinimizeBox = false;
            form.StartPosition = FormStartPosition.CenterParent;
            form.Icon = AppIcon;
        }

        public static readonly Icon AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        public static void ShowError(IWin32Window owner, string message) =>
            MessageBox.Show(owner, message, "DevStart", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool Ask(IWin32Window owner, string message) =>
            MessageBox.Show(owner, message, "DevStart", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }
}

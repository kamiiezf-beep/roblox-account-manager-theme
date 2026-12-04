using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Ollie.Theme;

namespace Ollie.Demo
{
    internal sealed record AccountRow(
        string Username,
        string UserId,
        string Alias,
        string Description,
        string Group,
        string LastUsed,
        bool Online);

    internal sealed class DemoForm : Form
    {
        private static readonly AccountRow[] Accounts =
        {
            new("KairoVex",      "81234490117", "main",     "Primary account - 2FA on",    "Main",  "Now", true),
            new("NyxFarms04",    "77410038551", "farm alt", "Level 40 - no trade lock",    "Farm",  "18m", true),
            new("SolsticeKid",   "69027713004", "solly",    "Aged 2021 - verified email",  "Farm",  "41m", true),
            new("AshenVale",     "55301184992", "-",        "Backup main",                 "Main",  "3d",  false),
            new("RuneCollector", "44198802337", "runes",    "Group payout account",        "Farm",  "4d",  false),
            new("PixelDrift_99", "33205518106", "pxl",      "Trades only",                 "Trade", "6d",  false),
            new("TidalOxide",    "22149930448", "tidal",    "Second trade alt",            "Trade", "1w",  false),
            new("VantaHex",      "11084427775", "-",        "Password locked",             "Trade", "2w",  false),
            new("MarrowBloom",   "99320118447", "-",        "Farm - no email",             "Farm",  "3w",  false)
        };

        private readonly ListView _table = new();
        private readonly Panel _sidebarList = new();
        private bool _hideUsernames;

        public DemoForm()
        {
            Text = "Account Manager";
            ClientSize = new Size(1180, 720);
            MinimumSize = new Size(1040, 640);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(80, 80);
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Palette.Background;
            ForeColor = Palette.Text;
            DoubleBuffered = true;

            // WinForms lays docked siblings out in reverse-add order: the last one
            // added claims space first. Fill therefore has to be added first, or
            // it takes the whole client area before the edges are measured.
            BuildMain();
            BuildDetail();
            BuildSidebar();
            BuildTitleBar();
            BuildStatusBar();
        }

        /* ---------------- title bar ---------------- */

        private void BuildTitleBar()
        {
            var bar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Palette.Surface
            };
            bar.Paint += (_, e) =>
            {
                using var pen = new Pen(Palette.LineSoft);
                e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
            };

            var mark = new Avatar
            {
                Initials = "R",
                Tint = Palette.Accent,
                Size = new Size(22, 22),
                Location = new Point(14, 12)
            };

            var title = new Label
            {
                Text = "Account Manager",
                Font = Fonts.Strong,
                ForeColor = Palette.Text,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(44, 15)
            };

            var search = new ThemedTextBox
            {
                Placeholder = "Search accounts, aliases, groups...",
                Width = 380,
                Height = 28,
                Location = new Point(180, 9)
            };

            var close = new ThemedButton
            {
                Text = "X",
                Kind = ButtonKind.Ghost,
                Size = new Size(46, 46),
                CornerRadius = 0,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            close.Click += (_, _) => Close();

            var min = new ThemedButton
            {
                Text = "_",
                Kind = ButtonKind.Ghost,
                Size = new Size(46, 46),
                CornerRadius = 0,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            min.Click += (_, _) => WindowState = FormWindowState.Minimized;

            bar.Resize += (_, _) =>
            {
                close.Location = new Point(bar.Width - 46, 0);
                min.Location = new Point(bar.Width - 92, 0);
            };

            // Dragging a borderless window is the window's job, not the panel's.
            bar.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, 0x2, 0);
            };

            bar.Controls.AddRange(new Control[] { mark, title, search, min, close });
            Controls.Add(bar);
        }

        /* ---------------- status bar ---------------- */

        private void BuildStatusBar()
        {
            var bar = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = Palette.Surface };
            bar.Paint += (_, e) =>
            {
                var g = e.Graphics;
                using var pen = new Pen(Palette.LineSoft);
                g.DrawLine(pen, 0, 0, bar.Width, 0);

                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var dot = new SolidBrush(Palette.Online))
                    g.FillEllipse(dot, 16, 12, 6, 6);

                Draw.Text(g, "3 sessions live", Fonts.Small, Palette.Online, new Rectangle(28, 0, 120, 30));
                Draw.Text(g, "14 accounts - 3 groups", Fonts.Small, Palette.Faint, new Rectangle(152, 0, 220, 30));
                Draw.Text(g, "Encryption: on", Fonts.Small, Palette.Faint, new Rectangle(bar.Width - 190, 0, 120, 30), ContentAlignment.MiddleRight);
                Draw.Text(g, "v4.2.0", Fonts.Small, Palette.Faint, new Rectangle(bar.Width - 64, 0, 48, 30), ContentAlignment.MiddleRight);
            };

            Controls.Add(bar);
        }

        /* ---------------- sidebar ---------------- */

        private void BuildSidebar()
        {
            var side = new Panel { Dock = DockStyle.Left, Width = 236, BackColor = Palette.Surface };
            side.Paint += (_, e) =>
            {
                using var pen = new Pen(Palette.LineSoft);
                e.Graphics.DrawLine(pen, side.Width - 1, 0, side.Width - 1, side.Height);
            };

            var add = new ThemedButton
            {
                Text = "Add account",
                Kind = ButtonKind.Primary,
                Dock = DockStyle.Fill
            };

            var addHost = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                BackColor = Palette.Surface,
                Padding = new Padding(9, 6, 9, 10)
            };
            addHost.Controls.Add(add);

            _sidebarList.Dock = DockStyle.Fill;
            _sidebarList.BackColor = Palette.Surface;
            _sidebarList.AutoScroll = true;

            int y = 4;
            bool first = true;
            foreach (AccountRow account in Accounts)
            {
                var row = new Panel
                {
                    Location = new Point(8, y),
                    Size = new Size(212, 42),
                    BackColor = first ? Palette.Raised2 : Palette.Surface
                };

                if (first)
                {
                    row.Paint += (_, e) =>
                    {
                        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        using var accent = new SolidBrush(Palette.Accent);
                        e.Graphics.FillRectangle(accent, 0, 8, 3, row.Height - 16);
                    };
                }

                var avatar = new Avatar
                {
                    Initials = account.Username[..1].ToUpperInvariant(),
                    Tint = Draw.ColourFor(account.Username),
                    Status = account.Online ? Palette.Online : Palette.Faint,
                    Size = new Size(30, 30),
                    Location = new Point(6, 6)
                };

                var name = new Label
                {
                    Text = account.Username,
                    Font = Fonts.Body,
                    ForeColor = Palette.Text,
                    BackColor = Color.Transparent,
                    AutoSize = false,
                    Size = new Size(162, 18),
                    Location = new Point(44, 5)
                };

                var sub = new Label
                {
                    Text = account.Group + " - used " + account.LastUsed + " ago",
                    Font = Fonts.Small,
                    ForeColor = Palette.Faint,
                    BackColor = Color.Transparent,
                    AutoSize = false,
                    Size = new Size(162, 16),
                    Location = new Point(44, 21)
                };

                row.Controls.AddRange(new Control[] { avatar, name, sub });
                _sidebarList.Controls.Add(row);
                y += 42;
                first = false;
            }

            side.Controls.Add(_sidebarList);
            side.Controls.Add(addHost);
            side.Controls.Add(BuildChips());
            side.Controls.Add(BuildSidebarHeader());
            Controls.Add(side);
        }

        private Control BuildSidebarHeader()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Palette.Surface };
            header.Paint += (_, e) =>
            {
                Draw.Text(e.Graphics, "ACCOUNTS", Fonts.Tiny, Palette.Faint, new Rectangle(16, 14, 100, 20));

                var pill = new Rectangle(header.Width - 48, 13, 32, 18);
                Draw.FillRounded(e.Graphics, pill, 9, Palette.Raised);
                Draw.StrokeRounded(e.Graphics, pill, 9, Palette.Line);
                Draw.Text(e.Graphics, "14", Fonts.Small, Palette.Muted, pill, ContentAlignment.MiddleCenter);
            };
            return header;
        }

        private Control BuildChips()
        {
            var host = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Palette.Surface };
            string[] labels = { "All", "Online", "Main", "Farm" };
            int x = 16;

            foreach (string label in labels)
            {
                bool on = label == "All";
                int width = TextRenderer.MeasureText(label, Fonts.Small).Width + 18;

                var chip = new Panel
                {
                    Size = new Size(width, 22),
                    Location = new Point(x, 4),
                    BackColor = Palette.Surface
                };

                Color fill = on ? Color.FromArgb(0x2A, 0x22, 0x4A) : Palette.Surface;
                Color border = on ? Color.FromArgb(0x8C, 0x70, 0xFF) : Palette.Line;
                Color text = on ? Color.White : Palette.Muted;

                chip.Paint += (_, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.Clear(host.BackColor);
                    Draw.FillRounded(e.Graphics, new Rectangle(0, 0, chip.Width, chip.Height), 11, fill);
                    Draw.StrokeRounded(e.Graphics, new Rectangle(0, 0, chip.Width, chip.Height), 11, border);
                    Draw.Text(e.Graphics, label, Fonts.Small, text,
                        new Rectangle(0, 0, chip.Width, chip.Height), ContentAlignment.MiddleCenter);
                };

                host.Controls.Add(chip);
                x += width + 6;
            }

            return host;
        }

        /* ---------------- main table ---------------- */

        private void BuildMain()
        {
            var main = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Background };

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Palette.Background };

            var login = new ThemedButton { Text = "Quick Log In", Kind = ButtonKind.Primary, Size = new Size(112, 30), Location = new Point(16, 10) };
            var join = new ThemedButton { Text = "Join Server", Size = new Size(96, 30), Location = new Point(136, 10) };
            var utils = new ThemedButton { Text = "Utilities", Size = new Size(82, 30), Location = new Point(240, 10) };
            var groups = new ThemedButton { Text = "Groups", Size = new Size(76, 30), Location = new Point(330, 10) };

            var hide = new ThemedSwitch
            {
                Text = "Hide usernames",
                Size = new Size(148, 24),
                Location = new Point(600, 13),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            hide.CheckedChanged += (_, _) => { _hideUsernames = hide.Checked; _table.Invalidate(); };

            toolbar.Controls.AddRange(new Control[] { login, join, utils, groups, hide });
            toolbar.Resize += (_, _) => hide.Left = toolbar.Width - 150;

            _table.Dock = DockStyle.Fill;
            _table.View = View.Details;
            _table.FullRowSelect = true;
            _table.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _table.OwnerDraw = true;
            _table.BorderStyle = BorderStyle.None;
            _table.BackColor = Palette.Background;
            _table.MultiSelect = false;
            _table.SmallImageList = new ImageList { ImageSize = new Size(1, 44) };

            _table.Columns.Add("Account", 190, HorizontalAlignment.Left);
            _table.Columns.Add("Alias", 94, HorizontalAlignment.Left);
            _table.Columns.Add("Description", 160, HorizontalAlignment.Left);
            _table.Columns.Add("Group", 76, HorizontalAlignment.Left);
            _table.Columns.Add("Last used", 112, HorizontalAlignment.Left);
            _table.Scrollable = false;

            foreach (AccountRow account in Accounts)
            {
                var item = new ListViewItem(account.Username) { ImageIndex = 0 };
                item.SubItems.Add(account.Alias);
                item.SubItems.Add(account.Description);
                item.SubItems.Add(account.Group);
                item.SubItems.Add(account.LastUsed);
                _table.Items.Add(item);
            }

            _table.Items[0].Selected = true;

            // ListView paints the strip past the last column in pure white and
            // never owner-draws it, so the final column has to absorb the slack.
            void FitColumns()
            {
                int fixedWidth = 0;
                for (int i = 0; i < _table.Columns.Count - 1; i++)
                    fixedWidth += _table.Columns[i].Width;

                int rest = _table.ClientSize.Width - fixedWidth;
                if (rest > 80) _table.Columns[^1].Width = rest;
            }

            _table.Resize += (_, _) => FitColumns();
            FitColumns();

            _table.DrawColumnHeader += DrawHeader;
            _table.DrawItem += DrawRow;
            _table.DrawSubItem += DrawCell;

            main.Controls.Add(_table);
            main.Controls.Add(toolbar);
            Controls.Add(main);
        }

        private static void DrawHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (var brush = new SolidBrush(Palette.Surface))
                e.Graphics.FillRectangle(brush, e.Bounds);

            using (var pen = new Pen(Palette.LineSoft))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            if (string.IsNullOrEmpty(e.Header?.Text)) return;

            Draw.Text(e.Graphics, e.Header!.Text.ToUpperInvariant(), Fonts.Tiny, Palette.Faint,
                new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height));
        }

        private void DrawRow(object? sender, DrawListViewItemEventArgs e)
        {
            bool selected = e.Item!.Selected;
            Color fill = selected ? Palette.Raised : Palette.Background;

            using (var brush = new SolidBrush(fill))
                e.Graphics.FillRectangle(brush, e.Bounds);

            using (var pen = new Pen(Palette.LineSoft))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            if (selected)
            {
                using var accent = new SolidBrush(Palette.Accent);
                e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top, 3, e.Bounds.Height);
            }
        }

        private void DrawCell(object? sender, DrawListViewSubItemEventArgs e)
        {
            AccountRow account = Accounts[e.ItemIndex];
            Rectangle cell = e.Bounds;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            switch (e.ColumnIndex)
            {
                case 0:
                    var avatarBox = new Rectangle(cell.X + 10, cell.Y + (cell.Height - 26) / 2, 26, 26);
                    Draw.Avatar(g, avatarBox, account.Username[..1].ToUpperInvariant(), Draw.ColourFor(account.Username));

                    string shown = _hideUsernames
                        ? new string('*', Math.Min(10, account.Username.Length))
                        : account.Username;

                    Draw.Text(g, shown, Fonts.Body, Palette.Text,
                        new Rectangle(cell.X + 46, cell.Y + 3, cell.Width - 52, 20));
                    Draw.Text(g, "id " + account.UserId, Fonts.Small, Palette.Faint,
                        new Rectangle(cell.X + 46, cell.Y + 21, cell.Width - 52, 18));
                    break;

                case 2:
                    Draw.Text(g, e.SubItem!.Text, Fonts.Body, Palette.Muted,
                        new Rectangle(cell.X + 10, cell.Y, cell.Width - 14, cell.Height));
                    break;

                case 3:
                    var pill = new Rectangle(cell.X + 10, cell.Y + (cell.Height - 20) / 2, 58, 20);
                    Draw.FillRounded(g, pill, 10, Palette.Raised2);
                    Draw.StrokeRounded(g, pill, 10, Palette.Line);
                    Draw.Text(g, account.Group, Fonts.Small, Palette.Muted, pill, ContentAlignment.MiddleCenter);
                    break;

                case 4:
                    bool online = account.Online;
                    Color dotColour = online ? Palette.Online : Palette.Faint;

                    using (var dot = new SolidBrush(dotColour))
                        g.FillEllipse(dot, cell.X + 8, cell.Y + (cell.Height - 6) / 2, 6, 6);

                    Draw.Text(g, account.LastUsed, Fonts.Body, online ? Palette.Online : Palette.Muted,
                        new Rectangle(cell.X + 20, cell.Y, cell.Width - 20, cell.Height));

                    Draw.Text(g, "...", Fonts.Body, Palette.Faint,
                        new Rectangle(cell.Right - 34, cell.Y, 26, cell.Height), ContentAlignment.MiddleRight);
                    break;

                default:
                    Draw.Text(g, e.SubItem!.Text, Fonts.Body, Palette.Text,
                        new Rectangle(cell.X + 10, cell.Y, cell.Width - 14, cell.Height));
                    break;
            }
        }

        /* ---------------- detail rail ---------------- */

        private void BuildDetail()
        {
            var detail = new Panel
            {
                Dock = DockStyle.Right,
                Width = 292,
                BackColor = Palette.Surface,
                Padding = new Padding(16, 16, 16, 14)
            };
            detail.Paint += (_, e) =>
            {
                using var pen = new Pen(Palette.LineSoft);
                e.Graphics.DrawLine(pen, 0, 0, 0, detail.Height);
            };

            var remove = new ThemedButton
            {
                Text = "Remove account",
                Kind = ButtonKind.Danger,
                Dock = DockStyle.Bottom,
                Height = 32
            };

            // No FlowLayoutPanel: it forces a horizontal scrollbar the moment a
            // child is one pixel wider than the rail. Manual stacking keeps it clean.
            var stack = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Palette.Surface,
                AutoScroll = false
            };

            var hero = new Panel { Size = new Size(256, 130), BackColor = Palette.Surface };
            hero.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Draw.Avatar(g, new Rectangle(96, 0, 64, 64), "K", Palette.Accent);
                Draw.Text(g, "KairoVex", Fonts.Hero, Palette.Text, new Rectangle(0, 70, 256, 22), ContentAlignment.MiddleCenter);
                Draw.Text(g, "@kairovex", Fonts.Small, Palette.Faint, new Rectangle(0, 92, 256, 18), ContentAlignment.MiddleCenter);
            };

            var heroButtons = new Panel { Size = new Size(256, 30), BackColor = Palette.Surface };
            heroButtons.Controls.Add(new ThemedButton { Text = "Copy password", Size = new Size(126, 28), Location = new Point(0, 0) });
            heroButtons.Controls.Add(new ThemedButton { Text = "Profile", Size = new Size(74, 28), Location = new Point(132, 0) });

            stack.Controls.Add(hero);
            stack.Controls.Add(heroButtons);

            var accountCard = Card("ACCOUNT", new[]
            {
                ("User ID", "81234490117"), ("Group", "Main"), ("Alias", "main"),
                ("Email", "verified"), ("Last used", "2 min ago")
            });
            accountCard.Location = new Point(0, 140);

            var sessionCard = Card("SESSION", new[]
            {
                ("Status", "In game"), ("Place", "Tower Defense"), ("Server", "35.2.9.136:53640")
            });
            sessionCard.Location = new Point(0, 296);

            var quick = QuickActions();
            quick.Location = new Point(0, 408);

            stack.Controls.Add(accountCard);
            stack.Controls.Add(sessionCard);
            stack.Controls.Add(quick);

            hero.Location = new Point(0, 0);
            heroButtons.Location = new Point(0, 138);

            detail.Controls.Add(stack);
            detail.Controls.Add(remove);
            Controls.Add(detail);
        }

        private static Card Card(string title, (string Key, string Value)[] rows)
        {
            var card = new Card
            {
                Size = new Size(256, 34 + rows.Length * 22),
                Margin = new Padding(0, 0, 0, 12)
            };

            card.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Draw.Text(g, title, Fonts.Tiny, Palette.Faint, new Rectangle(12, 9, card.Width - 24, 16));

                int y = 28;
                foreach ((string key, string value) in rows)
                {
                    Draw.Text(g, key, Fonts.Body, Palette.Muted, new Rectangle(12, y, 110, 20));
                    Draw.Text(g, value, Fonts.Mono, Palette.Text,
                        new Rectangle(card.Width - 150, y, 138, 20), ContentAlignment.MiddleRight);
                    y += 22;
                }
            };

            return card;
        }

        private static Card QuickActions()
        {
            var card = new Card
            {
                Size = new Size(256, 112),
                Margin = new Padding(0, 0, 0, 12)
            };

            string[] labels = { "Auth ticket", "Cookie", "User:Pass", "Join link" };

            for (int i = 0; i < labels.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;

                var button = new ThemedButton
                {
                    Text = labels[i],
                    Size = new Size(114, 30),
                    Location = new Point(12 + col * 120, 32 + row * 36)
                };
                card.Controls.Add(button);
            }

            card.Paint += (_, e) =>
                Draw.Text(e.Graphics, "QUICK ACTIONS", Fonts.Tiny, Palette.Faint, new Rectangle(12, 9, card.Width - 24, 16));

            return card;
        }

        /* ---------------- win32 for borderless drag ---------------- */

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
    }
}

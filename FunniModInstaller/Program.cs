using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FunniModInstaller
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Optional: pass a game folder to use instead of the detected one.
            Application.Run(new MainWindow(args.FirstOrDefault() ?? Game.Find()));
        }
    }

    internal sealed class MainWindow : Form
    {
        /// <summary>One mod in the list.</summary>
        private sealed class Entry
        {
            public string Dll, Name;
            public Func<Task<RemoteFile>> Lookup;
            public RemoteFile Newest;
            public CheckBox Tick;
            public Label State;
        }

        private readonly Entry[] _mods;
        private readonly Label _folder, _loader, _status;
        private readonly Button _browse, _install, _remove, _open;
        private readonly ProgressBar _progress;
        private Game _game;

        public MainWindow(string folder)
        {
            Text = "Funni Mod Installer";
            Icon = Icon.FromHandle(Art.Monke(64).GetHicon());
            BackColor = Art.Background;
            ForeColor = Art.Text;
            Font = new Font("Segoe UI", 10f);
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 600);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            Controls.Add(new PictureBox { Image = Art.Monke(256), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(24, 18, 76, 76) });
            Write(this, "Funni Mod Installer", 112, 22, 424, 40, 20f, Art.Banana, FontStyle.Bold);
            Write(this, "Puts mods into Gorilla Tag so you don't have to", 114, 62, 424, 24, 10f, Art.Dim);

            var gameCard = Card(112, 76);
            Write(gameCard, "Gorilla Tag folder", 16, 10, 300, 22, 10f, Art.Text, FontStyle.Bold);
            _folder = Write(gameCard, "", 16, 32, 370, 20, 9f, Art.Dim);
            _folder.AutoEllipsis = true;
            _loader = Write(gameCard, "", 16, 51, 370, 20, 9f, Art.Dim);
            _browse = Push(gameCard, "Change", 404, 20, 92, 36, false);

            _mods = new[]
            {
                new Entry { Dll = "Monke231.dll", Name = "Monke 231", Lookup = GitHub.Monke231 },
                new Entry { Dll = "Utilla.dll", Name = "Utilla", Lookup = GitHub.Utilla }
            };
            AddMod(_mods[0], 200, "231 mods in one menu. Hold Y in game to open it.");
            AddMod(_mods[1], 288, "Adds MODDED lobbies, which the illegal mods need.");

            var warning = Card(376, 62);
            warning.BackColor = Color.FromArgb(74, 32, 40);
            Write(warning, "WE ARE NOT RESPONSIBLE FOR BANS", 16, 9, 480, 22, 10.5f, Color.White, FontStyle.Bold);
            Write(warning, "Mods can get you banned. If that happens, it's on you.", 16, 32, 480, 20, 9f, Color.FromArgb(255, 205, 210));

            _status = Write(this, "", 24, 450, 512, 42, 9.5f, Art.Dim);
            _progress = new ProgressBar { Bounds = new Rectangle(24, 496, 512, 6), Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 25, Visible = false };
            Controls.Add(_progress);

            _install = Push(this, "Install", 24, 520, 270, 52, true);
            _remove = Push(this, "Remove", 306, 520, 110, 52, false);
            _open = Push(this, "Open folder", 426, 520, 110, 52, false);

            _browse.Click += async (s, e) => await Browse();
            _install.Click += async (s, e) => await Install();
            _remove.Click += async (s, e) => await Remove();
            _open.Click += (s, e) => Process.Start("explorer.exe", "\"" + (Directory.Exists(_game.Plugins) ? _game.Plugins : _game.Folder) + "\"");
            foreach (var mod in _mods) mod.Tick.CheckedChanged += (s, e) => UpdateButtons(false);

            if (Game.IsGame(folder)) _game = new Game(folder);
            ShowGame();
            UpdateButtons(false);
            Shown += async (s, e) => await CheckForUpdates();
        }

        private async Task CheckForUpdates()
        {
            await Run("Checking GitHub for the newest versions...", async () =>
            {
                foreach (var mod in _mods) mod.Newest = await mod.Lookup();
                return _game == null ? "Click Change and pick your Gorilla Tag folder." : "Ready.";
            });
        }

        private async Task Browse()
        {
            using (var picker = new OpenFileDialog { Title = "Pick Gorilla Tag.exe", Filter = "Gorilla Tag|Gorilla Tag.exe" })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                _game = new Game(Path.GetDirectoryName(picker.FileName));
            }
            ShowGame();
            if (_mods.Any(m => m.Newest == null)) await CheckForUpdates();
            else Say("Ready.", Art.Dim);
        }

        private async Task Install()
        {
            var chosen = _mods.Where(m => m.Tick.Checked).ToList();
            await Run("Starting...", async () =>
            {
                MustBeClosed();
                if (!_game.HasLoader)
                {
                    Say("Downloading BepInEx, which loads the mods...", Art.Dim);
                    byte[] zip = await GitHub.Download(await GitHub.BepInEx());
                    await Task.Run(() => _game.InstallLoader(zip));
                }
                foreach (var mod in chosen)
                {
                    Say("Downloading " + mod.Name + "...", Art.Dim);
                    // Look it up again in case a newer version came out while the app was open.
                    mod.Newest = await mod.Lookup();
                    if (_game.StateOf(mod.Dll, mod.Newest) == ModState.Current) continue;
                    byte[] data = await GitHub.Download(mod.Newest);
                    MustBeClosed();
                    _game.InstallMod(mod.Dll, data);
                }
                return "Done! Start Gorilla Tag and have fun.";
            });
        }

        private async Task Remove()
        {
            var chosen = _mods.Where(m => m.Tick.Checked && _game.Copies(m.Dll).Length > 0).ToList();
            if (chosen.Count == 0) { Say("The ticked mods aren't installed.", Art.Dim); return; }
            string names = string.Join(" and ", chosen.Select(m => m.Name));
            string extra = chosen.Any(m => m.Dll == "Utilla.dll") ? "\n\nOther mods might need Utilla to work." : "";
            if (MessageBox.Show(this, "Remove " + names + " from Gorilla Tag?" + extra, Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            await Run("Removing...", () =>
            {
                MustBeClosed();
                foreach (var mod in chosen) _game.RemoveMod(mod.Dll);
                return Task.FromResult("Removed " + names + ".");
            });
        }

        private static void MustBeClosed()
        {
            if (Game.IsRunning) throw new InstallException("Gorilla Tag is open. Close it and try again.");
        }

        /// <summary>Runs a job with the buttons locked and turns any problem into a readable message.</summary>
        private async Task Run(string start, Func<Task<string>> job)
        {
            UpdateButtons(true);
            Say(start, Art.Dim);
            string result;
            Color color = Art.Good;
            try { result = await job(); }
            catch (InstallException e) { result = e.Message; color = Art.Bad; }
            catch (UnauthorizedAccessException)
            {
                result = "Windows blocked writing to that folder. Close this app, right-click it and pick Run as administrator.";
                color = Art.Bad;
            }
            catch (Exception e) { result = "Something went wrong: " + e.Message; color = Art.Bad; }
            if (IsDisposed) return;
            ShowGame();
            Say(result, color);
            UpdateButtons(false);
        }

        private void ShowGame()
        {
            _folder.Text = _game?.Folder ?? "Not found";
            _loader.Text = _game == null ? "" : _game.HasLoader ? "BepInEx is installed" : "BepInEx is missing, so it will be installed too";
            foreach (var mod in _mods)
            {
                if (mod.Newest == null) { SetState(mod, "Unknown", Art.Dim); continue; }
                if (_game == null) { SetState(mod, "Newest: " + mod.Newest.Version, Art.Dim); continue; }
                switch (_game.StateOf(mod.Dll, mod.Newest))
                {
                    case ModState.Current: SetState(mod, "Up to date\n" + mod.Newest.Version, Art.Good); break;
                    case ModState.Outdated: SetState(mod, "Update to\n" + mod.Newest.Version, Art.Banana); break;
                    default: SetState(mod, "Not installed\n" + mod.Newest.Version, Art.Dim); break;
                }
            }
        }

        private static void SetState(Entry mod, string words, Color color)
        {
            mod.State.Text = words;
            mod.State.ForeColor = color;
        }

        private void Say(string words, Color color)
        {
            _status.Text = words;
            _status.ForeColor = color;
        }

        private void UpdateButtons(bool busy)
        {
            bool ready = !busy && _game != null && _mods.Any(m => m.Tick.Checked);
            _install.Enabled = _remove.Enabled = ready;
            _open.Enabled = !busy && _game != null;
            _browse.Enabled = !busy;
            foreach (var mod in _mods) mod.Tick.Enabled = !busy;
            _progress.Visible = busy;
        }

        private void AddMod(Entry mod, int top, string about)
        {
            var card = Card(top, 76);
            mod.Tick = new CheckBox
            {
                Text = mod.Name,
                Checked = true,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Bounds = new Rectangle(16, 10, 330, 30),
                Cursor = Cursors.Hand
            };
            card.Controls.Add(mod.Tick);
            Write(card, about, 33, 42, 340, 22, 9f, Art.Dim);
            mod.State = Write(card, "", 372, 14, 128, 48, 9f, Art.Dim);
            mod.State.TextAlign = ContentAlignment.MiddleRight;
        }

        private Panel Card(int top, int height)
        {
            var card = new Panel { BackColor = Art.Card, Bounds = new Rectangle(24, top, 512, height) };
            Controls.Add(card);
            return card;
        }

        private static Label Write(Control parent, string words, int x, int y, int width, int height, float size, Color color, FontStyle style = FontStyle.Regular)
        {
            var label = new Label { Text = words, Bounds = new Rectangle(x, y, width, height), Font = new Font("Segoe UI", size, style), ForeColor = color };
            parent.Controls.Add(label);
            return label;
        }

        private static Button Push(Control parent, string words, int x, int y, int width, int height, bool main)
        {
            var button = new Button
            {
                Text = words,
                Bounds = new Rectangle(x, y, width, height),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", main ? 14f : 9.5f, main ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            void Paint()
            {
                button.BackColor = !button.Enabled ? Color.FromArgb(52, 47, 64) : main ? Art.Banana : Color.FromArgb(66, 58, 86);
                button.ForeColor = main ? Color.FromArgb(40, 30, 10) : Art.Text;
            }
            button.EnabledChanged += (s, e) => Paint();
            Paint();
            parent.Controls.Add(button);
            return button;
        }
    }
}

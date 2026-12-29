using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Monke231
{
    /// <summary>The hand menu. Hold Y to open it and poke buttons with your other hand.</summary>
    public static class Menu
    {
        public const string BanWarning =
            "WE ARE NOT RESPONSIBLE\nFOR BANS\n\n" +
            "These mods break the rules in normal lobbies. If you get banned, that's on you.\n\n" +
            "They only turn on offline or in MODDED lobbies.";

        public static bool RightHanded;
        public static bool RainbowTheme;

        private enum Screen { Home, Warning, Categories, Mods }

        private sealed class MenuButton
        {
            public GameObject Back;
            public TextMeshPro Label;
            public Vector2 Center, Size;
            public Action Press;
        }

        private const int RowsPerPage = 8;
        private const float Width = 0.30f, Height = 0.42f;

        private static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.12f, 0.96f);
        private static readonly Color Idle = new Color(0.18f, 0.20f, 0.28f);
        private static readonly Color Active = new Color(0.13f, 0.60f, 0.33f);
        private static readonly Color Danger = new Color(0.65f, 0.16f, 0.16f);

        private static GameObject _root, _panel, _pointer;
        private static TextMeshPro _title, _body, _footer;
        private static readonly List<MenuButton> Rows = new List<MenuButton>();
        private static MenuButton _previous, _home, _next;

        private static Screen _screen = Screen.Home;
        private static Side _side;
        private static Category _category;
        private static int _page;
        private static bool _acceptedWarning, _armed;
        private static float _nextPress, _nextRefresh;
        private static string _lastInfo = "";

        internal static void Update()
        {
            // The menu opens with the hand that holds it.
            bool lower = Plugin.OpenWithX.Value;
            bool open = RightHanded ? (lower ? Keys.A : Keys.B) : (lower ? Keys.X : Keys.Y);
            if (!open)
            {
                if (_root != null) _root.SetActive(false);
                return;
            }
            if (_root == null) Build();
            if (!_root.activeSelf)
            {
                _root.SetActive(true);
                _armed = false;
                Refresh();
            }

            Transform holder = RightHanded ? Me.Right : Me.Left;
            Transform finger = RightHanded ? Me.Left : Me.Right;
            float scale = Me.P.transform.localScale.x;
            Vector3 at = holder.position + Vector3.up * 0.22f * scale;
            _root.transform.position = at;
            _root.transform.rotation = Quaternion.LookRotation(at - Me.Head.position);
            _root.transform.localScale = Vector3.one * scale;

            Vector3 tip = finger.position + finger.forward * 0.08f * scale;
            _pointer.transform.position = tip;
            if (RainbowTheme) Fx.Paint(_panel, Fx.Rainbow() * new Color(0.35f, 0.35f, 0.35f, 1f));
            if (Time.time > _nextRefresh) Refresh();
            Poke(_root.transform.InverseTransformPoint(tip));
        }

        private static void Poke(Vector3 tip)
        {
            // The finger has to leave the panel before it can press again.
            if (Mathf.Abs(tip.z) > 0.035f) { _armed = true; return; }
            if (!_armed || Time.time < _nextPress || Mathf.Abs(tip.z) > 0.02f) return;

            foreach (var button in Rows.Concat(new[] { _previous, _home, _next }))
            {
                if (!button.Back.activeSelf || button.Press == null) continue;
                if (Mathf.Abs(tip.x - button.Center.x) > button.Size.x * 0.5f) continue;
                if (Mathf.Abs(tip.y - button.Center.y) > button.Size.y * 0.5f) continue;
                _armed = false;
                _nextPress = Time.time + 0.2f;
                Me.Buzz(RightHanded, 0.5f, 0.05f);
                button.Press();
                Refresh();
                return;
            }
        }

        private static void Go(Screen screen)
        {
            _screen = screen;
            _page = 0;
            _lastInfo = "";
        }

        private static void OpenSide(Side side)
        {
            _side = side;
            Go(side == Side.Illegal && !_acceptedWarning ? Screen.Warning : Screen.Categories);
        }

        private static void Refresh()
        {
            _nextRefresh = Time.time + 0.25f;
            foreach (var row in Rows) Hide(row);
            _body.text = "";
            int pages = 1;
            if (!RainbowTheme) Fx.Paint(_panel, PanelColor);

            switch (_screen)
            {
                case Screen.Home:
                    _title.text = "MONKE 231";
                    Show(Rows[1], $"LEGAL MODS ({Registry.Count(Side.Legal)})", Active, () => OpenSide(Side.Legal));
                    Show(Rows[2], $"ILLEGAL MODS ({Registry.Count(Side.Illegal)})", Danger, () => OpenSide(Side.Illegal));
                    Show(Rows[4], "Turn everything off", Idle, () => Registry.DisableAll());
                    _lastInfo = $"{Registry.All.Count(m => m.Enabled)} mods on";
                    break;

                case Screen.Warning:
                    _title.text = "WARNING";
                    _body.text = BanWarning;
                    Show(Rows[6], "I understand", Danger, () => { _acceptedWarning = true; Go(Screen.Categories); });
                    Show(Rows[7], "Go back", Idle, () => Go(Screen.Home));
                    break;

                case Screen.Categories:
                {
                    _title.text = _side == Side.Legal ? "LEGAL MODS" : "ILLEGAL MODS";
                    var list = Registry.Categories.Where(c => c.Side == _side).ToList();
                    pages = Fill(list.Count, (row, i) =>
                    {
                        var category = list[i];
                        Show(row, $"{category.Name} ({category.Mods.Count})", Idle, () => { _category = category; Go(Screen.Mods); });
                    });
                    if (_side == Side.Illegal)
                        _lastInfo = Gate.IllegalUnlocked ? "Not responsible for bans" : "LOCKED: join a MODDED lobby";
                    break;
                }

                case Screen.Mods:
                    _title.text = _category.Name.ToUpperInvariant();
                    pages = Fill(_category.Mods.Count, (row, i) =>
                    {
                        var mod = _category.Mods[i];
                        Show(row, mod.Name, mod.Enabled ? Active : Idle, () =>
                        {
                            _lastInfo = Gate.Allows(mod) ? mod.Info : "LOCKED: join a MODDED lobby";
                            mod.Press();
                        });
                    });
                    break;
            }

            _footer.text = pages > 1 ? $"{_lastInfo}\nPage {_page + 1}/{pages}" : _lastInfo;
            int last = pages - 1;
            Show(_previous, "<", Idle, () => _page = _page == 0 ? last : _page - 1);
            Show(_next, ">", Idle, () => _page = _page == last ? 0 : _page + 1);
            Show(_home, _screen == Screen.Mods ? "Back" : "Home", Idle,
                () => Go(_screen == Screen.Mods ? Screen.Categories : Screen.Home));
        }

        private static int Fill(int count, Action<MenuButton, int> show)
        {
            int pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)RowsPerPage));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            for (int i = 0; i < RowsPerPage; i++)
            {
                int index = _page * RowsPerPage + i;
                if (index < count) show(Rows[i], index);
            }
            return pages;
        }

        private static void Show(MenuButton button, string label, Color color, Action press)
        {
            button.Back.SetActive(true);
            button.Label.gameObject.SetActive(true);
            button.Label.text = label;
            button.Press = press;
            Fx.Paint(button.Back, color);
        }

        private static void Hide(MenuButton button)
        {
            button.Back.SetActive(false);
            button.Label.gameObject.SetActive(false);
            button.Press = null;
        }

        private static void Build()
        {
            _root = new GameObject("Monke231 Menu");
            _root.transform.SetParent(Fx.Root, false);
            _panel = Quad(Vector2.zero, new Vector2(Width, Height), PanelColor, 100);
            _title = Label(new Vector2(0f, 0.187f), new Vector2(0.28f, 0.03f), 22f);
            _body = Label(new Vector2(0f, 0.045f), new Vector2(0.27f, 0.23f), 16f);
            _footer = Label(new Vector2(0f, -0.148f), new Vector2(0.28f, 0.03f), 11f);

            for (int i = 0; i < RowsPerPage; i++)
                Rows.Add(MakeButton(new Vector2(0f, 0.15f - i * 0.036f), new Vector2(0.27f, 0.031f)));
            _previous = MakeButton(new Vector2(-0.1f, -0.186f), new Vector2(0.07f, 0.034f));
            _home = MakeButton(new Vector2(0f, -0.186f), new Vector2(0.11f, 0.034f));
            _next = MakeButton(new Vector2(0.1f, -0.186f), new Vector2(0.07f, 0.034f));

            _pointer = Fx.Shape(PrimitiveType.Sphere, Vector3.one * 0.012f, Color.white);
            _pointer.transform.SetParent(_root.transform, false);
            _pointer.GetComponent<Renderer>().sortingOrder = 103;
            _root.SetActive(false);
        }

        private static MenuButton MakeButton(Vector2 center, Vector2 size) => new MenuButton
        {
            Center = center,
            Size = size,
            Back = Quad(center, size, Idle, 101),
            Label = Label(center, size * 0.95f, 15f)
        };

        private static GameObject Quad(Vector2 center, Vector2 size, Color color, int order)
        {
            var quad = Fx.Shape(PrimitiveType.Quad, new Vector3(size.x, size.y, 1f), color);
            quad.transform.SetParent(_root.transform, false);
            quad.transform.localPosition = new Vector3(center.x, center.y, order == 100 ? 0f : -0.001f);
            quad.GetComponent<Renderer>().sortingOrder = order;
            return quad;
        }

        private static TextMeshPro Label(Vector2 center, Vector2 size, float fontSize)
        {
            var text = Fx.Text(_root.transform, size.x, size.y, fontSize);
            text.transform.localPosition = new Vector3(center.x, center.y, -0.002f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 6f;
            text.fontSizeMax = fontSize;
            text.GetComponent<Renderer>().sortingOrder = 102;
            return text;
        }
    }
}

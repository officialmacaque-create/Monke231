using System;
using System.Linq;
using UnityEngine;

namespace Monke231.LegalMods
{
    internal static class HudMods
    {
        private static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        internal static void Register()
        {
            var c = Registry.Legal("HUD");

            c.Add("FPS Counter", "Shows your frames per second")
                .Tick(() => Hud.Line($"{Me.Tagger.SmoothedFramerate} FPS"));

            float frame = 0f;
            c.Add("Frame Time", "Shows how long each frame takes")
                .Tick(() =>
                {
                    frame = Mathf.Lerp(frame, Time.unscaledDeltaTime * 1000f, 0.05f);
                    Hud.Line($"{frame:0.0} ms");
                });

            c.Add("Clock 12h", "Real world time, 12 hour").Tick(() => Hud.Line(DateTime.Now.ToString("h:mm tt")));
            c.Add("Clock 24h", "Real world time, 24 hour").Tick(() => Hud.Line(DateTime.Now.ToString("HH:mm:ss")));
            c.Add("Date", "Today's date").Tick(() => Hud.Line(DateTime.Now.ToString("ddd d MMM")));

            c.Add("Session Timer", "How long the game has been open")
                .Tick(() => Hud.Line("Played " + Clock(Time.realtimeSinceStartup)));

            float started = 0f;
            c.Add("Stopwatch", "Counts up from when you turn it on")
                .On(() => started = Time.time)
                .Tick(() => Hud.Line("Stopwatch " + Clock(Time.time - started)));

            c.Add("Room Code", "The lobby you're in")
                .Tick(() => Hud.Line(Gate.Offline ? "Not in a room" : "Room " + NetworkSystem.Instance.RoomName));
            c.Add("Player Count", "How many people are in the lobby")
                .Tick(() => Hud.Line($"{(Gate.Offline ? 1 : NetworkSystem.Instance.RoomPlayerCount)} players"));
            c.Add("Game Mode", "The current game mode")
                .Tick(() => Hud.Line(GorillaGameManager.instance == null ? "No game mode" : GorillaGameManager.instance.GameModeName()));
            c.Add("Lobby Type", "Public, private, modded or offline")
                .Tick(() => Hud.Line(Gate.Offline ? "Offline"
                    : Gate.InModdedLobby ? "Modded lobby"
                    : NetworkSystem.Instance.SessionIsPrivate ? "Private lobby" : "Public lobby"));

            c.Add("Speedometer", "How fast you're going").Tick(() => Hud.Line($"{Me.Velocity.magnitude:0.0} m/s"));

            float top = 0f;
            c.Add("Top Speed", "Your best speed since you turned it on")
                .On(() => top = 0f)
                .Tick(() =>
                {
                    top = Mathf.Max(top, Me.Velocity.magnitude);
                    Hud.Line($"Top {top:0.0} m/s");
                });

            float floor = 0f;
            c.Add("Altitude", "Height compared to where you turned it on")
                .On(() => floor = Me.Head.position.y)
                .Tick(() => Hud.Line($"Height {Me.Head.position.y - floor:0.0} m"));

            c.Add("Position", "Your map coordinates").Tick(() =>
            {
                Vector3 p = Me.Head.position;
                Hud.Line($"{p.x:0} / {p.y:0} / {p.z:0}");
            });

            c.Add("Compass", "Which way you're facing").Tick(() =>
            {
                float angle = Me.Head.eulerAngles.y;
                Hud.Line($"{Compass[Mathf.RoundToInt(angle / 45f) % 8]} {angle:0}°");
            });

            float walked = 0f;
            c.Add("Distance Travelled", "How far you've gone since you turned it on")
                .On(() => walked = 0f)
                .Tick(() =>
                {
                    walked += Me.Velocity.magnitude * Time.deltaTime;
                    Hud.Line($"Travelled {walked:0} m");
                });

            c.Add("Hand Speed", "How fast each hand is moving").Tick(() =>
            {
                float left = Me.P.GetHandVelocityTracker(true).GetAverageVelocity(true, 0.15f, false).magnitude;
                float right = Me.P.GetHandVelocityTracker(false).GetAverageVelocity(true, 0.15f, false).magnitude;
                Hud.Line($"L {left:0.0}  R {right:0.0}");
            });

            c.Add("Map Time", "Time of day on the map")
                .Tick(() => Hud.Line("Map: " + BetterDayNightManager.instance.currentTimeOfDay));
            c.Add("Map Weather", "Whether it's raining")
                .Tick(() => Hud.Line(BetterDayNightManager.instance.CurrentWeather() == BetterDayNightManager.WeatherType.Raining ? "Raining" : "Clear sky"));
            c.Add("Active Mods", "Lists the mods you have on").Tick(() =>
            {
                foreach (var mod in Registry.All.Where(m => m.Enabled).Take(10)) Hud.Line(mod.Name);
            });
            c.Add("Color Code", "Your monke color in 0 to 9 numbers").Tick(() =>
            {
                Color color = Me.Rig.playerColor * 9f;
                Hud.Line($"Color {color.r:0} {color.g:0} {color.b:0}");
            });
        }

        private static string Clock(float seconds) => TimeSpan.FromSeconds(seconds).ToString(@"h\:mm\:ss");
    }

    internal static class HudStyleMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("HUD Style");
            Size(c, "Big HUD", 1.5f);
            Size(c, "Small HUD", 0.65f);
            Spot(c, "HUD Up High", HudSpot.High);
            Spot(c, "HUD Down Low", HudSpot.Low);
            Spot(c, "HUD On Wrist", HudSpot.Wrist);
            Tint(c, "Rainbow HUD", () => Fx.Rainbow());
            Tint(c, "Pink HUD", () => new Color(1f, 0.5f, 0.8f));
            Tint(c, "Gold HUD", () => new Color(1f, 0.8f, 0.2f));
            Tint(c, "Green HUD", () => new Color(0.3f, 1f, 0.4f));
            Tint(c, "Blue HUD", () => new Color(0.4f, 0.7f, 1f));
        }

        private static void Size(Category c, string name, float scale) =>
            c.Add(name, "Changes the HUD text size").Group("hud size")
                .On(() => Hud.Scale = scale).Off(() => Hud.Scale = 1f);

        private static void Spot(Category c, string name, HudSpot spot) =>
            c.Add(name, "Moves the HUD text").Group("hud spot")
                .On(() => Hud.Spot = spot).Off(() => Hud.Spot = HudSpot.Normal);

        private static void Tint(Category c, string name, Func<Color> color) =>
            c.Add(name, "Changes the HUD text color").Group("hud color")
                .On(() => Hud.Color = color).Off(() => Hud.Color = null);
    }
}

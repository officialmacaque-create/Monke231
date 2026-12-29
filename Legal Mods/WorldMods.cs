using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Monke231.LegalMods
{
    internal static class TimeAndWeatherMods
    {
        private const int Night = 0, Morning = 1, Day = 3, Evening = 7;
        private static BetterDayNightManager Sky => BetterDayNightManager.instance;

        internal static void Register()
        {
            var c = Registry.Legal("Time And Weather");
            Fixed(c, "Always Night", Night);
            Fixed(c, "Always Morning", Morning);
            Fixed(c, "Always Day", Day);
            Fixed(c, "Always Evening", Evening);

            int shown = -1;
            c.Add("Real World Time", "The map follows your real clock").Group("time")
                .On(() => shown = -1)
                .Tick(() =>
                {
                    int hour = DateTime.Now.Hour;
                    int now = hour < 6 || hour >= 21 ? Night : hour < 10 ? Morning : hour < 17 ? Day : Evening;
                    if (now == shown) return;
                    shown = now;
                    Sky.SetTimeOfDay(now, true);
                })
                .Off(() => Sky.ClearTimeOfDay(true));

            int step = 0;
            float next = 0f;
            c.Add("Fast Day Cycle", "A whole day goes by in under a minute").Group("time")
                .On(() => next = 0f)
                .Tick(() =>
                {
                    if (Time.time < next) return;
                    next = Time.time + 5f;
                    step = (step + 1) % Sky.timeOfDayRange.Length;
                    Sky.SetTimeOfDay(step, true);
                })
                .Off(() => Sky.ClearTimeOfDay(true));

            int manual = 0;
            c.Add("Next Time Of Day", "Press to skip ahead (turn on a time mod to undo)")
                .Button(() =>
                {
                    manual = (manual + 1) % Sky.timeOfDayRange.Length;
                    Sky.SetTimeOfDay(manual, true);
                });

            Weather(c, "Always Rain", BetterDayNightManager.WeatherType.Raining);
            Weather(c, "Never Rain", BetterDayNightManager.WeatherType.None);
        }

        private static void Fixed(Category c, string name, int index) =>
            c.Add(name, "Only you see this").Group("time")
                .On(() => Sky.SetTimeOfDay(index, true)).Off(() => Sky.ClearTimeOfDay(true));

        private static void Weather(Category c, string name, BetterDayNightManager.WeatherType type) =>
            c.Add(name, "Only you see this").Group("weather")
                .On(() => Sky.SetFixedWeather(type, true)).Off(() => Sky.ClearFixedWeather(true));
    }

    internal static class AirEffectMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("Air Effects");
            Air(c, "Snowfall", Hex(0xFFFFFF), Hex(0xDDEEFF), 0.035f, 0.7f, 90f, 0.2f);
            Air(c, "Blizzard", Hex(0xFFFFFF), Hex(0xC8E0FF), 0.04f, 2.2f, 230f, 2.5f);
            Air(c, "Fireflies", Hex(0xE8FF6A), Hex(0x9CFF4A), 0.03f, 0f, 12f, 0.35f);
            Air(c, "Embers", Hex(0xFF7A1A), Hex(0xFFD23A), 0.022f, -0.6f, 50f, 0.3f);
            Air(c, "Autumn Leaves", Hex(0xC8501E), Hex(0xE0A030), 0.06f, 0.5f, 25f, 0.6f);
            Air(c, "Cherry Blossom", Hex(0xFFB7D5), Hex(0xFFE3EE), 0.045f, 0.4f, 35f, 0.5f);
            Air(c, "Bubbles", new Color(0.6f, 0.9f, 1f, 0.35f), new Color(1f, 0.8f, 1f, 0.35f), 0.1f, -0.35f, 15f, 0.15f);
            Air(c, "Confetti", Hex(0xFF3B6B), Hex(0x3BC8FF), 0.04f, 0.9f, 80f, 0.4f);
            Air(c, "Stardust", Hex(0xFFFFFF), Hex(0xA98BFF), 0.015f, 0.03f, 100f, 0.05f);
            Air(c, "Gold Dust", Hex(0xFFD700), Hex(0xFFF2A8), 0.018f, 0.15f, 60f, 0.15f);
            Air(c, "Volcano Ash", Hex(0x555555), Hex(0x999999), 0.03f, 0.35f, 70f, 0.25f);
            Air(c, "Toxic Spores", Hex(0x7CFF3A), Hex(0x2E8B2E), 0.03f, -0.1f, 40f, 0.2f);
            Air(c, "Deep Sea", Hex(0x4AC8E8), Hex(0x1E6FB8), 0.025f, -0.2f, 45f, 0.1f);
            Air(c, "Blood Moon Dust", Hex(0xB01030), Hex(0x500010), 0.025f, 0.1f, 50f, 0.2f);
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        private static void Air(Category c, string name, Color a, Color b, float size, float fall, float rate, float sway)
        {
            GameObject cloud = null;
            c.Add(name, "Particles around you that only you see")
                .On(() => cloud = Fx.Particles(a, b, size, fall, rate, sway))
                .Tick(() => cloud.transform.position = Me.Head.position + Vector3.up * Mathf.Sign(fall) * 1.5f)
                .Off(() => Object.Destroy(cloud));
        }
    }
}

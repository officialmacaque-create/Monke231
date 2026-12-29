namespace Monke231.LegalMods
{
    /// <summary>Cosmetic, HUD and comfort mods. None of them change how you move or tag.</summary>
    internal static class LegalList
    {
        internal static void Register()
        {
            HudMods.Register();
            HudStyleMods.Register();
            TimeAndWeatherMods.Register();
            AirEffectMods.Register();
            TrailMods.Register();
            GlowAndBuddyMods.Register();
            BodyColorMods.Register();
            SoundAndHapticMods.Register();
            PerformanceMods.Register();
            MenuMods.Register();
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Monke231.LegalMods
{
    internal static class SoundAndHapticMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("Sound And Haptics");

            Taps(c, "Strong Haptics", 2f, 1f);
            Taps(c, "Soft Haptics", 0.4f, 1f);
            Taps(c, "Long Haptics", 1f, 3f);
            Taps(c, "No Haptics", 0f, 1f);

            float next = 0f;
            c.Add("Heartbeat", "Your controllers beat like a heart").Tick(() =>
            {
                if (Time.time < next) return;
                next = Time.time + 0.9f;
                Me.Buzz(true, 0.4f, 0.08f);
                Me.Buzz(false, 0.4f, 0.08f);
            });

            float rumble = 0f;
            c.Add("Speed Rumble", "The faster you go, the more it shakes").Tick(() =>
            {
                float speed = Me.Velocity.magnitude;
                if (speed < 3f || Time.time < rumble) return;
                rumble = Time.time + 0.1f;
                float strength = Mathf.Clamp01(speed / 20f) * 0.5f;
                Me.Buzz(true, strength, 0.1f);
                Me.Buzz(false, strength, 0.1f);
            });

            c.Add("Trigger Clicks", "A small click when you pull a trigger").Tick(() =>
            {
                if (Keys.LTrigDown) Me.Buzz(true, 0.5f, 0.02f);
                if (Keys.RTrigDown) Me.Buzz(false, 0.5f, 0.02f);
            });

            Volume(c, "Volume 75%", 0.75f);
            Volume(c, "Volume 50%", 0.5f);
            Volume(c, "Volume 25%", 0.25f);

            Filter<AudioLowPassFilter>(c, "Muffled Sound", "Everything sounds underwater", f => f.cutoffFrequency = 900f);
            Filter<AudioReverbFilter>(c, "Cave Reverb", "Everything sounds like a cave", f => f.reverbPreset = AudioReverbPreset.Cave);
            Filter<AudioEchoFilter>(c, "Echo", "Everything echoes", f => { f.delay = 300f; f.decayRatio = 0.35f; });
        }

        private static void Taps(Category c, string name, float strength, float length)
        {
            float oldStrength = 0f, oldLength = 0f;
            c.Add(name, "Changes the buzz when your hands land").Group("haptics")
                .On(() =>
                {
                    oldStrength = Me.Tagger.tapHapticStrength;
                    oldLength = Me.Tagger.tapHapticDuration;
                    Me.Tagger.tapHapticStrength = Mathf.Clamp01(oldStrength * strength);
                    Me.Tagger.tapHapticDuration = oldLength * length;
                })
                .Off(() =>
                {
                    Me.Tagger.tapHapticStrength = oldStrength;
                    Me.Tagger.tapHapticDuration = oldLength;
                });
        }

        private static void Volume(Category c, string name, float volume)
        {
            float old = 1f;
            c.Add(name, "Turns down all game sound, voices too").Group("volume")
                .On(() => { old = AudioListener.volume; AudioListener.volume = volume; })
                .Off(() => AudioListener.volume = old);
        }

        private static void Filter<T>(Category c, string name, string info, Action<T> setup) where T : Behaviour
        {
            T filter = null;
            c.Add(name, info)
                .On(() =>
                {
                    var listener = Object.FindFirstObjectByType<AudioListener>();
                    if (listener == null) throw new InvalidOperationException("No audio listener found");
                    filter = listener.gameObject.AddComponent<T>();
                    setup(filter);
                })
                .Off(() => { if (filter != null) Object.Destroy(filter); });
        }
    }

    internal static class PerformanceMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("Performance");

            Setting(c, "No Shadows", "Turns shadows off for more FPS", null,
                () => UniversalRenderPipeline.asset.shadowDistance, v => UniversalRenderPipeline.asset.shadowDistance = v, 0f);
            Setting(c, "Low Textures", "Blurrier textures, less memory", null,
                () => QualitySettings.globalTextureMipmapLimit, v => QualitySettings.globalTextureMipmapLimit = v, 2);
            Setting(c, "Low Detail", "Far things get simpler sooner", "detail",
                () => QualitySettings.lodBias, v => QualitySettings.lodBias = v, 0.5f);
            Setting(c, "High Detail", "Far things stay detailed longer", "detail",
                () => QualitySettings.lodBias, v => QualitySettings.lodBias = v, 4f);
            Setting(c, "Sharp Textures", "Floors look sharper at an angle", null,
                () => QualitySettings.anisotropicFiltering, v => QualitySettings.anisotropicFiltering = v, AnisotropicFiltering.ForceEnable);

            Resolution(c, "Resolution 70%", 0.7f);
            Resolution(c, "Resolution 85%", 0.85f);
            Resolution(c, "Resolution 120%", 1.2f);
            Resolution(c, "Resolution 140%", 1.4f);

            float oldFar = 0f;
            c.Add("Short View Distance", "Stops drawing far away things")
                .On(() => { oldFar = Camera.main.farClipPlane; Camera.main.farClipPlane = 60f; })
                .Off(() => Camera.main.farClipPlane = oldFar);

            c.Add("No Desktop Camera", "Turns off the extra PC window camera")
                .On(() => Me.Tagger.thirdPersonCamera.SetActive(false))
                .Off(() => Me.Tagger.thirdPersonCamera.SetActive(true));

            c.Add("Clean Memory", "Press to free unused memory (short freeze)").Button(() =>
            {
                Resources.UnloadUnusedAssets();
                GC.Collect();
            });
        }

        private static void Resolution(Category c, string name, float scale) =>
            Setting(c, name, "Lower is faster, higher is sharper", "resolution",
                () => UniversalRenderPipeline.asset.renderScale, v => UniversalRenderPipeline.asset.renderScale = v, scale);

        private static void Setting<T>(Category c, string name, string info, string group, Func<T> read, Action<T> write, T value)
        {
            T old = default;
            c.Add(name, info).Group(group)
                .On(() => { old = read(); write(value); })
                .Off(() => write(old));
        }
    }

    internal static class MenuMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("Menu");
            c.Add("Right Hand Menu", "Puts the menu on your right hand")
                .On(() => Menu.RightHanded = true).Off(() => Menu.RightHanded = false);
            c.Add("Rainbow Menu", "Makes the menu background rainbow")
                .On(() => Menu.RainbowTheme = true).Off(() => Menu.RainbowTheme = false);
        }
    }
}

using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using GorillaLocomotion;
using HarmonyLib;
using UnityEngine;

namespace Monke231
{
    [BepInPlugin("com.monke231.menu", "Monke 231", "1.0.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> OpenWithX;

        private void Awake()
        {
            Log = Logger;
            OpenWithX = Config.Bind("Menu", "OpenWithX", false,
                "Hold X instead of Y to open the menu (A instead of B when it's on your right hand). Useful if another menu already uses Y.");
            Registry.Build();
            new Harmony("com.monke231.menu").PatchAll(typeof(Plugin).Assembly);

            var host = new GameObject("Monke231");
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            Fx.Root = host.transform;
            host.AddComponent<Runner>();
            Log.LogInfo($"Loaded {Registry.All.Count} mods: {Registry.Count(Side.Legal)} legal, {Registry.Count(Side.Illegal)} illegal.");
        }
    }

    /// <summary>
    /// Illegal mods only run offline or in MODDED lobbies, where everyone has agreed to play with mods.
    /// </summary>
    public static class Gate
    {
        public static bool InModdedLobby
        {
            get
            {
                var net = NetworkSystem.Instance;
                if (net == null || !net.InRoom) return false;
                string mode = net.GameModeString;
                return mode != null && mode.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        public static bool Offline => NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom;
        public static bool IllegalUnlocked => Offline || InModdedLobby;
        public static bool Allows(Mod mod) => mod.Category.Side == Side.Legal || IllegalUnlocked;
    }

    [DefaultExecutionOrder(10000)]
    internal sealed class Runner : MonoBehaviour
    {
        private void Update()
        {
            if (Me.Ready) Keys.Poll();
        }

        private void LateUpdate()
        {
            if (!Me.Ready) return;
            if (!Gate.IllegalUnlocked) Registry.DisableAll(Side.Illegal);

            Draw.Begin();
            Hud.Begin();
            Players.Track();
            foreach (var mod in Registry.All) if (mod.Enabled) mod.RunTick();
            Hud.End();
            Menu.Update();
            Draw.End();
        }

        private void FixedUpdate()
        {
            if (!Me.Ready || !Gate.IllegalUnlocked) return;
            foreach (var mod in Registry.All) if (mod.Enabled) mod.RunFixed();
        }
    }

    [HarmonyPatch(typeof(GTPlayer), "LateUpdate")]
    internal static class PreMovePatch
    {
        private static void Prefix()
        {
            if (!Me.Ready || !Gate.IllegalUnlocked) return;
            foreach (var mod in Registry.All) if (mod.Enabled) mod.RunPreMove();
        }
    }

    [HarmonyPatch(typeof(GTPlayer), nameof(GTPlayer.GetSlidePercentage))]
    internal static class SlidePatch
    {
        /// <summary>Null leaves the game's own value alone.</summary>
        internal static float? Override;

        private static void Postfix(ref float __result)
        {
            if (Override.HasValue && Gate.IllegalUnlocked) __result = Override.Value;
        }
    }
}

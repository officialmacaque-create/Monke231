namespace Monke231.IllegalMods
{
    /// <summary>
    /// WE ARE NOT RESPONSIBLE FOR BANS.
    /// These change how you play, so Gate only lets them run offline or in MODDED lobbies.
    /// </summary>
    internal static class IllegalList
    {
        internal static void Register()
        {
            SpeedMods.Register();
            GravityMods.Register();
            FlyMods.Register();
            PlatformMods.Register();
            ArmMods.Register();
            MovementMods.Register();
            WorldMods.Register();
            EspMods.Register();
            RigMods.Register();
        }
    }
}

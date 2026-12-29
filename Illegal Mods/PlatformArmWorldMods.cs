using System;
using System.Collections.Generic;
using GorillaLocomotion.Swimming;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Monke231.IllegalMods
{
    internal static class PlatformMods
    {
        private static readonly Vector3 Normal = new Vector3(0.28f, 0.02f, 0.28f);

        internal static void Register()
        {
            var c = Registry.Illegal("Platforms");
            Hands(c, "Platforms", "Hold grip to stand on air", Normal, () => Me.Rig.playerColor);
            Hands(c, "Invisible Platforms", "Platforms you can't see", Normal, () => Color.clear);
            Hands(c, "Rainbow Platforms", "Hold grip", Normal, () => Fx.Rainbow());
            Hands(c, "Glass Platforms", "Hold grip", Normal, () => new Color(0.7f, 0.9f, 1f, 0.3f));
            Hands(c, "Big Platforms", "Hold grip for a huge platform", new Vector3(1.2f, 0.02f, 1.2f), () => Me.Rig.playerColor);
            Hands(c, "Tiny Platforms", "Hold grip for a tiny platform", new Vector3(0.1f, 0.02f, 0.1f), () => Me.Rig.playerColor);
            Hands(c, "Trigger Platforms", "Hold trigger instead of grip", Normal, () => Me.Rig.playerColor, trigger: true);
            Hands(c, "Wall Platforms", "Hold grip for a platform that tilts with your hand", Normal, () => Me.Rig.playerColor, tilt: true);
            Trail(c);
            AirWalk(c);
        }

        private static GameObject Make(Vector3 size, Color color, Vector3 at, Quaternion turn)
        {
            var platform = Fx.Shape(PrimitiveType.Cube, size, color, solid: true);
            platform.transform.SetPositionAndRotation(at, turn);
            return platform;
        }

        private static void Hands(Category c, string name, string info, Vector3 size, Func<Color> color, bool trigger = false, bool tilt = false)
        {
            GameObject left = null, right = null;
            c.Add(name, info).Group("platforms")
                .Tick(() =>
                {
                    Hold(ref left, trigger ? Keys.LTrig : Keys.LGrip, Me.Left);
                    Hold(ref right, trigger ? Keys.RTrig : Keys.RGrip, Me.Right);
                })
                .Off(() =>
                {
                    if (left != null) Object.Destroy(left);
                    if (right != null) Object.Destroy(right);
                    left = right = null;
                });

            void Hold(ref GameObject platform, bool held, Transform hand)
            {
                if (!held)
                {
                    if (platform != null) Object.Destroy(platform);
                    platform = null;
                    return;
                }
                if (platform == null)
                {
                    Quaternion turn = tilt ? hand.rotation * Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;
                    platform = Make(size, color(), hand.position + turn * Vector3.down * 0.07f, turn);
                }
                Fx.Paint(platform, color());
            }
        }

        private static void Trail(Category c)
        {
            var placed = new Queue<(GameObject platform, float born)>();
            Vector3 last = Vector3.zero;
            c.Add("Platform Trail", "Hold right grip to leave a path under your hand").Group("platforms")
                .Tick(() =>
                {
                    Vector3 hand = Me.Right.position;
                    if (Keys.RGrip && Vector3.Distance(hand, last) > 0.25f)
                    {
                        last = hand;
                        placed.Enqueue((Make(Normal, Fx.Rainbow(), hand + Vector3.down * 0.07f, Quaternion.identity), Time.time));
                    }
                    while (placed.Count > 0 && Time.time - placed.Peek().born > 4f) Object.Destroy(placed.Dequeue().platform);
                })
                .Off(() => { while (placed.Count > 0) Object.Destroy(placed.Dequeue().platform); });
        }

        private static void AirWalk(Category c)
        {
            GameObject floor = null;
            c.Add("Air Walk", "Press X to make an invisible floor under you, X again to remove it")
                .Tick(() =>
                {
                    if (Keys.XDown)
                    {
                        if (floor != null) { Object.Destroy(floor); floor = null; }
                        else
                        {
                            float low = Mathf.Min(Me.Left.position.y, Me.Right.position.y) - 0.1f;
                            floor = Make(new Vector3(6f, 0.02f, 6f), new Color(1f, 1f, 1f, 0.08f), new Vector3(Me.Head.position.x, low, Me.Head.position.z), Quaternion.identity);
                        }
                    }
                    if (floor != null)
                        floor.transform.position = new Vector3(Me.Head.position.x, floor.transform.position.y, Me.Head.position.z);
                })
                .Off(() => { if (floor != null) Object.Destroy(floor); floor = null; });
        }
    }

    internal static class ArmMods
    {
        internal static void Register()
        {
            var c = Registry.Illegal("Arms");
            Arms(c, "Slightly Long Arms", "A bit longer", () => 1.1f);
            Arms(c, "Long Arms", "Clearly longer", () => 1.25f);
            Arms(c, "Very Long Arms", "Really long", () => 1.5f);
            Arms(c, "Giant Arms", "Twice as long", () => 2f);
            Arms(c, "Short Arms", "A bit shorter", () => 0.8f);
            Arms(c, "T-Rex Arms", "Half as long", () => 0.5f);
            Arms(c, "Grip Long Arms", "Long only while you hold left grip", () => Keys.LGrip ? 1.4f : 1f);
            Arms(c, "Stretchy Arms", "Longer and shorter over and over", () => Mathf.Lerp(0.8f, 1.6f, Mathf.PingPong(Time.time * 0.5f, 1f)));
        }

        // Scaling the whole player makes real hand movement count for more.
        private static void Arms(Category c, string name, string info, Func<float> scale) =>
            c.Add(name, info).Group("arms")
                .Tick(() => Me.P.transform.localScale = Vector3.one * scale())
                .Off(() => Me.P.transform.localScale = Vector3.one);
    }

    /// <summary>Turns map collision off and puts back exactly what it changed.</summary>
    internal static class Noclip
    {
        private static readonly HashSet<string> Users = new HashSet<string>();
        private static readonly List<Collider> Hidden = new List<Collider>();

        internal static void Set(string user, bool on)
        {
            bool before = Users.Count > 0;
            if (on) Users.Add(user); else Users.Remove(user);
            bool now = Users.Count > 0;
            if (before == now) return;

            if (now)
            {
                foreach (var collider in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
                {
                    if (!collider.enabled || collider.isTrigger) continue;
                    if ((Me.Ground & (1 << collider.gameObject.layer)) == 0) continue;
                    // Leave your own body and your own platforms solid.
                    if (collider.transform.IsChildOf(Me.P.transform) || collider.transform.IsChildOf(Fx.Root)) continue;
                    collider.enabled = false;
                    Hidden.Add(collider);
                }
                return;
            }
            foreach (var collider in Hidden) if (collider != null) collider.enabled = true;
            Hidden.Clear();
        }
    }

    internal static class WorldMods
    {
        internal static void Register()
        {
            var c = Registry.Illegal("World");
            Ghost(c, "Trigger Noclip", "Hold right trigger to pass through walls", () => Keys.RTrig);
            Ghost(c, "Grip Noclip", "Hold left grip to pass through walls", () => Keys.LGrip);
            Remove<ForceVolume>(c, "No Wind", "Wind and air streams stop pushing you");
            Remove<WaterVolume>(c, "No Water", "You fall through water instead of swimming");
        }

        private static void Ghost(Category c, string name, string info, Func<bool> held) =>
            c.Add(name, info).Tick(() => Noclip.Set(name, held())).Off(() => Noclip.Set(name, false));

        private static void Remove<T>(Category c, string name, string info) where T : Component
        {
            var hidden = new List<Collider>();
            c.Add(name, info)
                .On(() =>
                {
                    foreach (var volume in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
                        foreach (var collider in volume.GetComponents<Collider>())
                            if (collider.enabled) { collider.enabled = false; hidden.Add(collider); }
                })
                .Off(() =>
                {
                    foreach (var collider in hidden) if (collider != null) collider.enabled = true;
                    hidden.Clear();
                });
        }
    }
}

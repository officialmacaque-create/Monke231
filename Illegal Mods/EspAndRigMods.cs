using System;
using System.Collections.Generic;
using UnityEngine;

namespace Monke231.IllegalMods
{
    /// <summary>Shows where other players are, even behind walls.</summary>
    internal static class EspMods
    {
        internal static void Register()
        {
            var c = Registry.Illegal("ESP");

            Tracers(c, "Right Hand Tracers", () => Me.Right.position, Players.ColorOf);
            Tracers(c, "Left Hand Tracers", () => Me.Left.position, Players.ColorOf);
            Tracers(c, "Body Tracers", () => Me.Chest, Players.ColorOf);
            Tracers(c, "Rainbow Tracers", () => Me.Right.position, rig => Fx.Rainbow());
            Tracers(c, "Tagged Tracers", () => Me.Right.position, rig => Color.red, taggedOnly: true);

            Each(c, "Box ESP", "A box around everyone", rig => Draw.Box(rig.transform.position, 0.6f, 0.9f, Players.ColorOf(rig)));
            Each(c, "Rainbow Box ESP", "A rainbow box around everyone", rig => Draw.Box(rig.transform.position, 0.6f, 0.9f, Fx.Rainbow()));
            Each(c, "Beacons", "A tall beam on everyone", rig => Beam(rig, Players.ColorOf(rig)));
            Each(c, "Tagged Beacons", "A tall red beam on tagged players", rig => { if (Players.IsTagged(rig)) Beam(rig, Color.red); });
            Each(c, "Head Dots", "A dot on every head", rig => Draw.Dot(Players.HeadOf(rig), 0.2f, Players.ColorOf(rig)));
            Each(c, "Hand Dots", "Dots on everyone's hands", rig =>
            {
                Draw.Dot(rig.leftHandTransform.position, 0.1f, Players.ColorOf(rig));
                Draw.Dot(rig.rightHandTransform.position, 0.1f, Players.ColorOf(rig));
            });
            Each(c, "Skeleton ESP", "Lines along everyone's body and arms", rig =>
            {
                Color color = Players.ColorOf(rig);
                Vector3 chest = rig.transform.position;
                Draw.Line(Players.HeadOf(rig), chest, color);
                Draw.Line(chest, rig.leftHandTransform.position, color);
                Draw.Line(chest, rig.rightHandTransform.position, color);
            });

            Each(c, "Name Tags", "Names you can read through walls", rig => Tag(rig, 0.35f, rig.playerNameVisible));
            Each(c, "Distance Tags", "How far away everyone is", rig => Tag(rig, 0.5f, $"{Players.DistanceTo(rig):0} m"));
            Each(c, "Speed Tags", "How fast everyone is going", rig => Tag(rig, 0.65f, $"{Players.VelocityOf(rig).magnitude:0.0} m/s"));
            Each(c, "Height Tags", "How far above or below you they are", rig =>
                Tag(rig, 0.8f, $"{Players.HeadOf(rig).y - Me.Head.position.y:+0;-0;0} m high"));

            Each(c, "Look Lines", "Shows where everyone is looking", rig =>
            {
                if (rig.headMesh == null) return;
                Vector3 eyes = Players.HeadOf(rig);
                Draw.Line(eyes, eyes + rig.headMesh.transform.forward * 3f, Color.yellow, 0.008f);
            });
            Each(c, "Movement Arrows", "Shows where everyone is heading", rig =>
                Draw.Line(rig.transform.position, rig.transform.position + Players.VelocityOf(rig) * 0.5f, Color.green, 0.02f));

            c.Add("Nearest Player Pointer", "A small needle in view that points at the closest player").Tick(() =>
            {
                var rig = Players.Nearest();
                if (rig == null) return;
                Vector3 from = Me.Head.position + Me.Head.forward * 0.6f - Me.Head.up * 0.15f;
                Draw.Line(from, from + (Players.HeadOf(rig) - from).normalized * 0.12f, Players.ColorOf(rig), 0.008f);
            });

            c.Add("Nearest Player Distance", "Puts the closest player on your HUD").Tick(() =>
            {
                var rig = Players.Nearest();
                Hud.Line(rig == null ? "Nobody near" : $"{rig.playerNameVisible}: {Players.DistanceTo(rig):0} m");
            });

            float nextBuzz = 0f;
            c.Add("Tagger Alert", "Buzzes when a tagged player gets close").Tick(() =>
            {
                var rig = Players.Nearest(taggedOnly: true);
                if (rig == null) return;
                float distance = Players.DistanceTo(rig);
                if (distance > 10f) return;
                Hud.Line($"TAGGER {distance:0} m");
                if (Time.time < nextBuzz) return;
                nextBuzz = Time.time + Mathf.Lerp(0.15f, 1f, distance / 10f);
                Me.Buzz(true, 0.6f, 0.08f);
                Me.Buzz(false, 0.6f, 0.08f);
            });

            c.Add("Wrist Radar", "A small map above your left hand").Tick(() =>
            {
                const float range = 40f, size = 0.09f;
                Vector3 center = Me.Left.position + Vector3.up * 0.12f;
                Draw.Dot(center, 0.012f, Color.white);
                foreach (var rig in Players.Others)
                {
                    Vector3 offset = Vector3.ProjectOnPlane(Players.HeadOf(rig) - Me.Head.position, Vector3.up) / range;
                    Draw.Dot(center + Vector3.ClampMagnitude(offset, 1f) * size, 0.014f, Players.ColorOf(rig));
                }
            });

            var paths = new Dictionary<VRRig, List<Vector3>>();
            float nextStep = 0f;
            c.Add("Player Trails", "Shows where everyone has been")
                .Tick(() =>
                {
                    bool record = Time.time >= nextStep;
                    if (record) nextStep = Time.time + 0.25f;
                    foreach (var rig in Players.Others)
                    {
                        if (!paths.TryGetValue(rig, out var path)) paths[rig] = path = new List<Vector3>();
                        if (record) path.Add(rig.transform.position);
                        if (path.Count > 20) path.RemoveAt(0);
                        for (int i = 1; i < path.Count; i++) Draw.Line(path[i - 1], path[i], Players.ColorOf(rig), 0.01f);
                    }
                })
                .Off(() => paths.Clear());

            c.Add("Tagged Counter", "Counts tagged and untagged players").Tick(() =>
            {
                int tagged = 0;
                foreach (var rig in Players.Others) if (Players.IsTagged(rig)) tagged++;
                Hud.Line($"{tagged} tagged, {Players.Others.Count - tagged} safe");
            });
        }

        private static void Each(Category c, string name, string info, Action<VRRig> draw) =>
            c.Add(name, info).Tick(() => { foreach (var rig in Players.Others) draw(rig); });

        private static void Tracers(Category c, string name, Func<Vector3> from, Func<VRRig, Color> color, bool taggedOnly = false) =>
            c.Add(name, taggedOnly ? "Lines to tagged players only" : "Lines to every player").Tick(() =>
            {
                foreach (var rig in Players.Others)
                    if (!taggedOnly || Players.IsTagged(rig)) Draw.Line(from(), rig.transform.position, color(rig));
            });

        private static void Beam(VRRig rig, Color color)
        {
            Vector3 at = rig.transform.position;
            Draw.Line(at, at + Vector3.up * 60f, color, 0.06f);
        }

        private static void Tag(VRRig rig, float height, string words) =>
            Draw.Label(Players.HeadOf(rig) + Vector3.up * height, words, Players.ColorOf(rig));
    }

    /// <summary>Other players in the modded lobby can see these.</summary>
    internal static class RigMods
    {
        internal static void Register()
        {
            var c = Registry.Illegal("Rig Fun");
            Head(c, "Upside Down Head", () => new Vector3(0f, 0f, 180f));
            Head(c, "Backwards Head", () => new Vector3(0f, 180f, 0f));
            Head(c, "Broken Neck", () => new Vector3(0f, 0f, 90f));
            Head(c, "Spinning Head", () => new Vector3(0f, Time.time * 360f % 360f, 0f));
            Head(c, "Rolling Head", () => new Vector3(0f, 0f, Time.time * 360f % 360f));
            Head(c, "Nodding Head", () => new Vector3(Mathf.Sin(Time.time * 8f) * 30f, 0f, 0f));
            Head(c, "Head Shake", () => new Vector3(0f, Mathf.Sin(Time.time * 10f) * 40f, 0f));
            Head(c, "Glitchy Head", () => new Vector3(Noise(0f), Noise(10f), Noise(20f)));
            Hands(c, "Helicopter Hands", () => new Vector3(0f, Time.time * 720f % 360f, 0f));
            Hands(c, "Backwards Hands", () => new Vector3(0f, 180f, 0f));
        }

        private static float Noise(float seed) => (Mathf.PerlinNoise(Time.time * 12f, seed) - 0.5f) * 180f;

        private static void Head(Category c, string name, Func<Vector3> turn)
        {
            Vector3 old = Vector3.zero;
            c.Add(name, "Everyone in the modded lobby sees this").Group("head")
                .On(() => old = Me.Rig.head.trackingRotationOffset)
                .Tick(() => Me.Rig.head.trackingRotationOffset = old + turn())
                .Off(() => Me.Rig.head.trackingRotationOffset = old);
        }

        private static void Hands(Category c, string name, Func<Vector3> turn)
        {
            Vector3 oldLeft = Vector3.zero, oldRight = Vector3.zero;
            c.Add(name, "Everyone in the modded lobby sees this").Group("hands")
                .On(() =>
                {
                    oldLeft = Me.Rig.leftHand.trackingRotationOffset;
                    oldRight = Me.Rig.rightHand.trackingRotationOffset;
                })
                .Tick(() =>
                {
                    Me.Rig.leftHand.trackingRotationOffset = oldLeft + turn();
                    Me.Rig.rightHand.trackingRotationOffset = oldRight + turn();
                })
                .Off(() =>
                {
                    Me.Rig.leftHand.trackingRotationOffset = oldLeft;
                    Me.Rig.rightHand.trackingRotationOffset = oldRight;
                });
        }
    }
}

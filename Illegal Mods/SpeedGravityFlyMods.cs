using System;
using UnityEngine;

namespace Monke231.IllegalMods
{
    internal static class SpeedMods
    {
        private const float NormalLimit = 6.5f, NormalMultiplier = 1.1f;

        internal static void Register()
        {
            var c = Registry.Illegal("Speed");
            Speed(c, "Light Speed Boost", "Barely noticeable", () => (7f, 1.15f));
            Speed(c, "Mosa Boost", "The classic small boost", () => (7.5f, 1.25f));
            Speed(c, "Medium Speed Boost", "Clearly faster", () => (8.5f, 1.35f));
            Speed(c, "Big Speed Boost", "Very fast", () => (11f, 1.6f));
            Speed(c, "Huge Speed Boost", "Hard to control", () => (16f, 2.2f));
            Speed(c, "Insane Speed Boost", "Good luck", () => (35f, 3.5f));
            Speed(c, "Slow Monke", "Makes you slower", () => (4f, 0.9f));
            Speed(c, "Grip Speed Boost", "Only fast while you hold right grip", () => Keys.RGrip ? (11f, 1.6f) : (NormalLimit, NormalMultiplier));
            Speed(c, "Trigger Speed Boost", "Pull right trigger harder to go faster", () =>
            {
                float pull = ControllerInputPoller.instance.rightControllerIndexFloat;
                return (Mathf.Lerp(NormalLimit, 16f, pull), Mathf.Lerp(NormalMultiplier, 2.2f, pull));
            });
            Speed(c, "Pulsing Speed Boost", "Fast, slow, fast, slow", () =>
            {
                float wave = Mathf.PingPong(Time.time * 0.5f, 1f);
                return (Mathf.Lerp(5f, 13f, wave), Mathf.Lerp(1f, 1.8f, wave));
            });
        }

        // The game resets these numbers every frame, so they're set right before hand movement is worked out.
        private static void Speed(Category c, string name, string info, Func<(float limit, float multiplier)> speed) =>
            c.Add(name, info).Group("speed")
                .PreMove(() =>
                {
                    var (limit, multiplier) = speed();
                    Me.P.maxJumpSpeed = limit;
                    Me.P.jumpMultiplier = multiplier;
                })
                .Off(() =>
                {
                    Me.P.maxJumpSpeed = NormalLimit;
                    Me.P.jumpMultiplier = NormalMultiplier;
                });
    }

    internal static class GravityMods
    {
        internal static void Register()
        {
            var c = Registry.Illegal("Gravity");
            Gravity(c, "Low Gravity", "Half gravity", () => 0.5f);
            Gravity(c, "Mars Gravity", "Same as Mars", () => 0.38f);
            Gravity(c, "Moon Gravity", "Same as the Moon", () => 0.17f);
            Gravity(c, "Zero Gravity", "You float", () => 0f);
            Gravity(c, "Heavy Gravity", "You fall faster", () => 1.6f);
            Gravity(c, "Jupiter Gravity", "Same as Jupiter", () => 2.5f);
            Gravity(c, "Reverse Gravity", "You fall up", () => -1f);
            Gravity(c, "Grip Zero Gravity", "Float while you hold right grip", () => Keys.RGrip ? 0f : 1f);
            Gravity(c, "Trigger Reverse Gravity", "Fall up while you hold right trigger", () => Keys.RTrig ? -1f : 1f);

            c.Add("Feather Fall", "You can't fall fast").Group("gravity").Fixed(() =>
            {
                Vector3 v = Me.Velocity;
                if (v.y < -1.5f) Me.Velocity = new Vector3(v.x, -1.5f, v.z);
            });
        }

        // The game already applies gravity once, so add only the difference.
        private static void Gravity(Category c, string name, string info, Func<float> amount) =>
            c.Add(name, info).Group("gravity").Fixed(() => Me.Push(Physics.gravity * (amount() - 1f)));
    }

    internal static class FlyMods
    {
        internal static void Register()
        {
            var c = Registry.Illegal("Fly");
            HeadFly(c, "Slow Fly", 5f);
            HeadFly(c, "Fly", 12f);
            HeadFly(c, "Fast Fly", 25f);
            HeadFly(c, "Turbo Fly", 50f);

            c.Add("Hand Fly", "Hold A to fly where your right hand points").Group("fly")
                .Fixed(() => { if (Keys.A) Me.Velocity = Me.Right.forward * 14f; });

            c.Add("Joystick Fly", "Left stick moves, right stick goes up and down").Group("fly")
                .Fixed(() =>
                {
                    Vector3 move = Me.Head.forward * Keys.LStick.y + Me.Head.right * Keys.LStick.x + Vector3.up * Keys.RStick.y;
                    Me.Velocity = move * 12f;
                });

            c.Add("Superman", "Hold both grips and reach out to fly that way").Group("fly")
                .Fixed(() =>
                {
                    if (!Keys.LGrip || !Keys.RGrip) return;
                    Vector3 reach = (Me.Left.position + Me.Right.position) * 0.5f - Me.Head.position;
                    Me.Velocity = Vector3.Lerp(Me.Velocity, reach.normalized * 18f, 0.1f);
                });

            c.Add("Iron Monke", "Grips fire a jet out of each palm")
                .Fixed(() =>
                {
                    if (Keys.LGrip) Me.Push(Me.Left.right * 16f);
                    if (Keys.RGrip) Me.Push(-Me.Right.right * 16f);
                })
                .Tick(() =>
                {
                    if (Keys.LGrip) Me.Buzz(true, 0.2f);
                    if (Keys.RGrip) Me.Buzz(false, 0.2f);
                });

            c.Add("Jetpack", "Hold A to blast upwards")
                .Fixed(() => { if (Keys.A) Me.Push(Vector3.up * 24f); });

            float height = 0f;
            c.Add("Hover", "Hold right grip to stay at the same height")
                .Tick(() => { if (Keys.RGripDown) height = Me.Body.position.y; })
                .Fixed(() =>
                {
                    if (!Keys.RGrip) return;
                    Vector3 v = Me.Velocity;
                    Me.Velocity = new Vector3(v.x, (height - Me.Body.position.y) * 8f, v.z);
                });

            c.Add("Noclip Fly", "Hold A to fly through walls").Group("fly")
                .Tick(() => Noclip.Set("Noclip Fly", Keys.A))
                .Fixed(() => { if (Keys.A) Me.Velocity = Me.Head.forward * 14f; })
                .Off(() => Noclip.Set("Noclip Fly", false));

            c.Add("Dash", "Press A to shoot forward")
                .Tick(() => { if (Keys.ADown) Me.Velocity += Me.Head.forward * 12f; });

            c.Add("Elevator", "Right trigger goes up, left trigger goes down")
                .Fixed(() =>
                {
                    if (Keys.RTrig == Keys.LTrig) return;
                    Vector3 v = Me.Velocity;
                    Me.Velocity = new Vector3(v.x, Keys.RTrig ? 8f : -8f, v.z);
                });
        }

        private static void HeadFly(Category c, string name, float speed) =>
            c.Add(name, "Hold A to fly where you look").Group("fly")
                .Fixed(() => { if (Keys.A) Me.Velocity = Me.Head.forward * speed; });
    }
}

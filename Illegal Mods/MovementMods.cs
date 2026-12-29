using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Monke231.IllegalMods
{
    internal static class MovementMods
    {
        internal static void Register()
        {
            var c = Registry.Illegal("Movement");
            Climbing(c);
            Hooks(c);
            Teleports(c);
            Jumps(c);
            Surfaces(c);
            AirTricks(c);
        }

        private static void Climbing(Category c)
        {
            Vector3 wall = Vector3.zero;
            c.Add("Wall Walk", "Touch a wall while holding right grip to stick to it")
                .Fixed(() =>
                {
                    if (!Keys.RGrip) { wall = Vector3.zero; return; }
                    if (Me.P.IsHandTouching(false)) wall = Me.P.RightHand.hitInfo.normal;
                    else if (Me.P.IsHandTouching(true)) wall = Me.P.LeftHand.hitInfo.normal;
                    if (wall != Vector3.zero) Me.Push(-wall * 9.8f - Physics.gravity);
                });

            Vector3? left = null, right = null;
            c.Add("Spider Climb", "Hold grip on any surface to hang on")
                .Fixed(() =>
                {
                    Cling(true, Keys.LGrip, ref left);
                    Cling(false, Keys.RGrip, ref right);
                    if (left == null && right == null) return;
                    Vector3 pull = Vector3.zero;
                    if (left.HasValue) pull += left.Value - Me.Left.position;
                    if (right.HasValue) pull += right.Value - Me.Right.position;
                    if (left.HasValue && right.HasValue) pull *= 0.5f;
                    Me.Velocity = Vector3.ClampMagnitude(pull / Time.fixedDeltaTime * 0.5f, 12f);
                })
                .Off(() => left = right = null);
        }

        private static void Cling(bool isLeft, bool grip, ref Vector3? anchor)
        {
            if (!grip) anchor = null;
            else if (anchor == null && Me.P.IsHandTouching(isLeft)) anchor = (isLeft ? Me.Left : Me.Right).position;
        }

        private static bool Aim(Transform hand, out RaycastHit hit) =>
            Physics.Raycast(hand.position, hand.forward, out hit, 150f, Me.Ground, QueryTriggerInteraction.Ignore);

        private static void Hooks(Category c)
        {
            Vector3? hook = null;
            c.Add("Grapple Hook", "Hold right grip to pull yourself where you aim")
                .Tick(() =>
                {
                    if (!Keys.RGrip) hook = null;
                    else if (Keys.RGripDown && Aim(Me.Right, out var hit)) hook = hit.point;
                    if (hook.HasValue) Draw.Line(Me.Right.position, hook.Value, Color.white);
                })
                .Fixed(() => { if (hook.HasValue) Me.Push((hook.Value - Me.Chest).normalized * 28f); })
                .Off(() => hook = null);

            SpringJoint leftWeb = null, rightWeb = null;
            c.Add("Web Swing", "Hold grips to swing like a spider")
                .Tick(() =>
                {
                    Swing(ref leftWeb, Keys.LGrip, Me.Left);
                    Swing(ref rightWeb, Keys.RGrip, Me.Right);
                })
                .Off(() =>
                {
                    if (leftWeb != null) Object.Destroy(leftWeb);
                    if (rightWeb != null) Object.Destroy(rightWeb);
                    leftWeb = rightWeb = null;
                });

            Vector3 pulledFrom = Vector3.zero;
            bool pulling = false;
            c.Add("Slingshot", "Hold right trigger, pull back, let go")
                .Tick(() =>
                {
                    if (Keys.RTrigDown) { pulledFrom = Me.Right.position - Me.Head.position; pulling = true; }
                    if (!pulling) return;
                    Vector3 pull = pulledFrom - (Me.Right.position - Me.Head.position);
                    if (Keys.RTrig) { Draw.Line(Me.Right.position, Me.Right.position + pull * 3f, Color.yellow); return; }
                    pulling = false;
                    Me.Velocity += pull * 30f;
                })
                .Off(() => pulling = false);
        }

        private static void Swing(ref SpringJoint web, bool grip, Transform hand)
        {
            if (!grip)
            {
                if (web != null) Object.Destroy(web);
                web = null;
                return;
            }
            if (web == null)
            {
                if (!Aim(hand, out var hit)) return;
                web = Me.Body.gameObject.AddComponent<SpringJoint>();
                web.autoConfigureConnectedAnchor = false;
                web.connectedAnchor = hit.point;
                web.maxDistance = hit.distance * 0.8f;
                web.minDistance = hit.distance * 0.25f;
                web.spring = 10f;
                web.damper = 10f;
                web.massScale = 12f;
            }
            Draw.Line(hand.position, web.connectedAnchor, Color.white, 0.008f);
        }

        private static void Teleports(Category c)
        {
            Vector3? saved = null;
            c.Add("Checkpoint", "Press A to save your spot, B to go back to it")
                .Tick(() =>
                {
                    if (Keys.ADown) { saved = Me.Head.position; Me.Buzz(false, 0.6f, 0.1f); }
                    if (saved.HasValue) Draw.Dot(saved.Value, 0.2f, Color.green);
                    if (Keys.BDown && saved.HasValue) Me.Teleport(saved.Value);
                })
                .Off(() => saved = null);

            c.Add("Teleport Gun", "Hold right grip to aim, trigger to teleport")
                .Tick(() =>
                {
                    if (!Keys.RGrip || !Aim(Me.Right, out var hit)) return;
                    Draw.Line(Me.Right.position, hit.point, Color.cyan);
                    Draw.Dot(hit.point, 0.15f, Color.cyan);
                    if (Keys.RTrigDown) Me.Teleport(hit.point + hit.normal * 0.6f);
                });

            c.Add("Blink", "Press B to jump 6 meters forward")
                .Tick(() =>
                {
                    if (!Keys.BDown) return;
                    Vector3 from = Me.Head.position, way = Me.Head.forward;
                    float distance = Physics.SphereCast(from, 0.25f, way, out var hit, 6f, Me.Ground, QueryTriggerInteraction.Ignore)
                        ? Mathf.Max(0f, hit.distance - 0.2f) : 6f;
                    Me.Teleport(from + way * distance);
                });

            var past = new List<Vector3>();
            c.Add("Rewind", "Hold X to go back the way you came")
                .Fixed(() =>
                {
                    if (!Keys.X)
                    {
                        past.Add(Me.Body.position);
                        if (past.Count > 1500) past.RemoveAt(0);
                        return;
                    }
                    if (past.Count == 0) return;
                    Me.Body.position = past[past.Count - 1];
                    Me.Velocity = Vector3.zero;
                    past.RemoveAt(past.Count - 1);
                })
                .Off(() => past.Clear());
        }

        private static void Jumps(Category c)
        {
            c.Add("Super Jump", "Press A to jump really high while touching the ground")
                .Tick(() => { if (Keys.ADown && Me.HandsTouching) Me.Velocity += Vector3.up * 12f; });

            bool used = false;
            c.Add("Double Jump", "Press A once in the air to jump again")
                .Tick(() =>
                {
                    if (Me.HandsTouching) used = false;
                    if (!Keys.ADown || used || Me.HandsTouching) return;
                    used = true;
                    Vector3 v = Me.Velocity;
                    Me.Velocity = new Vector3(v.x, 7f, v.z);
                });

            float nextHop = 0f;
            c.Add("Bunny Hop", "Hold A to hop forward every time you land")
                .Tick(() =>
                {
                    if (!Keys.A || !Me.HandsTouching || Time.time < nextHop) return;
                    nextHop = Time.time + 0.3f;
                    Me.Velocity = Me.FlatForward * 7f + Vector3.up * 5f;
                });

            c.Add("Ground Slam", "Press B in the air to slam down")
                .Tick(() => { if (Keys.BDown && !Me.HandsTouching) Me.Velocity = Vector3.down * 25f; });
        }

        private static void Surfaces(Category c)
        {
            c.Add("No Slip", "Ice and slippery walls have full grip").Group("slip")
                .On(() => SlidePatch.Override = 0f).Off(() => SlidePatch.Override = null);
            c.Add("Everything Is Ice", "Every surface is slippery").Group("slip")
                .On(() => SlidePatch.Override = 1f).Off(() => SlidePatch.Override = null);

            Vector3 before = Vector3.zero;
            c.Add("Bouncy Monke", "You bounce when you land hard")
                .Fixed(() =>
                {
                    Vector3 now = Me.Velocity;
                    if (before.y < -4f && now.y > -1f) Me.Velocity = new Vector3(now.x, -before.y * 0.8f, now.z);
                    before = Me.Velocity;
                });

            bool was = false;
            c.Add("Pull Boost", "Hold right grip for an extra push when your hand leaves a surface")
                .Tick(() =>
                {
                    bool now = Me.HandsTouching;
                    if (was && !now && Keys.RGrip) Me.Velocity *= 1.25f;
                    was = now;
                });

            c.Add("Swim Everywhere", "The air acts like water")
                .Tick(() => Me.P.forcedUnderwater = true)
                .Off(() => Me.P.forcedUnderwater = false);
        }

        private static void AirTricks(Category c)
        {
            c.Add("Air Brake", "Hold left grip to stop in the air")
                .Fixed(() => { if (Keys.LGrip) Me.Velocity = Vector3.Lerp(Me.Velocity, Vector3.zero, 0.2f); });

            Vector3 spot = Vector3.zero;
            c.Add("Freeze In Place", "You stay exactly where you turned it on")
                .On(() => spot = Me.Body.position)
                .Fixed(() => { Me.Body.position = spot; Me.Velocity = Vector3.zero; });

            c.Add("Glider", "Spread your arms while falling to glide")
                .Fixed(() =>
                {
                    Vector3 v = Me.Velocity;
                    if (v.y > -0.5f || Vector3.Distance(Me.Left.position, Me.Right.position) < 1f) return;
                    Me.Velocity = Vector3.Lerp(v, Me.FlatForward * 9f + Vector3.down * 1.5f, 0.06f);
                });

            c.Add("Air Steering", "Left stick moves you in the air")
                .Fixed(() =>
                {
                    if (Me.HandsTouching) return;
                    Vector3 side = Vector3.Cross(Vector3.up, Me.FlatForward);
                    Me.Push((Me.FlatForward * Keys.LStick.y + side * Keys.LStick.x) * 14f);
                });

            c.Add("Updraft", "Hold left trigger to float upwards slowly")
                .Fixed(() =>
                {
                    if (!Keys.LTrig) return;
                    Vector3 v = Me.Velocity;
                    Me.Velocity = new Vector3(v.x, Mathf.Lerp(v.y, 4f, 0.1f), v.z);
                });

            c.Add("Speed Limiter", "You can't go faster than 8 m/s")
                .Fixed(() => Me.Velocity = Vector3.ClampMagnitude(Me.Velocity, 8f));

            c.Add("Spin Monke", "Hold right trigger to spin (can make you dizzy)")
                .Tick(() => { if (Keys.RTrig) Me.P.Turn(360f * Time.deltaTime); });

            c.Add("Quick 180", "Press X to turn around instantly")
                .Tick(() => { if (Keys.XDown) Me.P.Turn(180f); });
        }
    }
}

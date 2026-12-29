using System.Collections.Generic;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monke231
{
    /// <summary>Shortcuts to the local player.</summary>
    public static class Me
    {
        public static bool Ready => GTPlayer.hasInstance && GTPlayer.Instance != null
            && GorillaTagger.hasInstance && GorillaTagger.Instance != null
            && ControllerInputPoller.instance != null && Rig != null && Body != null;

        public static GTPlayer P => GTPlayer.Instance;
        public static GorillaTagger Tagger => GorillaTagger.Instance;
        public static VRRig Rig => GorillaTagger.Instance.offlineVRRig;
        public static Rigidbody Body => GorillaTagger.Instance.rigidbody;
        public static Transform Head => P.headCollider.transform;
        public static Transform Left => P.LeftHand.controllerTransform;
        public static Transform Right => P.RightHand.controllerTransform;
        public static Vector3 Chest => P.bodyCollider.transform.position;
        public static int Ground => P.locomotionEnabledLayers.value;

        public static Vector3 Velocity
        {
            get => Body.linearVelocity;
            set => Body.linearVelocity = value;
        }

        public static Vector3 FlatForward => Vector3.ProjectOnPlane(Head.forward, Vector3.up).normalized;
        public static bool HandsTouching => P.IsHandTouching(true) || P.IsHandTouching(false);

        public static void Push(Vector3 acceleration) => Body.AddForce(acceleration, ForceMode.Acceleration);
        public static void Teleport(Vector3 to) => P.TeleportTo(to, P.transform.rotation, false, true);
        public static void Buzz(bool left, float strength = 0.3f, float time = 0.05f) => Tagger.StartVibration(left, strength, time);
    }

    /// <summary>Controller state, read once per frame.</summary>
    public static class Keys
    {
        public static bool LGrip, RGrip, LTrig, RTrig, A, B, X, Y;
        public static bool RGripDown, LTrigDown, RTrigDown, ADown, BDown, XDown;
        public static Vector2 LStick, RStick;

        internal static void Poll()
        {
            var c = ControllerInputPoller.instance;
            RGripDown = Edge(ref RGrip, c.rightControllerGripFloat > 0.6f);
            LTrigDown = Edge(ref LTrig, c.leftControllerIndexFloat > 0.6f);
            RTrigDown = Edge(ref RTrig, c.rightControllerIndexFloat > 0.6f);
            ADown = Edge(ref A, c.rightControllerPrimaryButton);
            BDown = Edge(ref B, c.rightControllerSecondaryButton);
            XDown = Edge(ref X, c.leftControllerPrimaryButton);
            LGrip = c.leftControllerGripFloat > 0.6f;
            Y = c.leftControllerSecondaryButton;
            LStick = ControllerInputPoller.Primary2DAxis(XRNode.LeftHand);
            RStick = ControllerInputPoller.Primary2DAxis(XRNode.RightHand);
        }

        private static bool Edge(ref bool state, bool now)
        {
            bool down = now && !state;
            state = now;
            return down;
        }
    }

    /// <summary>The other people in the lobby.</summary>
    public static class Players
    {
        public static readonly List<VRRig> Others = new List<VRRig>();
        private static readonly Dictionary<VRRig, Vector3> Last = new Dictionary<VRRig, Vector3>();
        private static readonly Dictionary<VRRig, Vector3> Speeds = new Dictionary<VRRig, Vector3>();

        internal static void Track()
        {
            Others.Clear();
            if (Gate.Offline || !VRRigCache.isInitialized)
            {
                Last.Clear();
                Speeds.Clear();
                return;
            }
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            foreach (var rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.isLocal || rig.isOfflineVRRig) continue;
                Others.Add(rig);
                Vector3 now = rig.transform.position;
                Vector3 raw = Last.TryGetValue(rig, out var before) ? (now - before) / dt : Vector3.zero;
                Speeds.TryGetValue(rig, out var smooth);
                Speeds[rig] = Vector3.Lerp(smooth, raw, 0.15f);
                Last[rig] = now;
            }
        }

        public static Vector3 VelocityOf(VRRig rig) => Speeds.TryGetValue(rig, out var v) ? v : Vector3.zero;
        public static Vector3 HeadOf(VRRig rig) => rig.headMesh != null ? rig.headMesh.transform.position : rig.transform.position;
        public static float DistanceTo(VRRig rig) => Vector3.Distance(Me.Head.position, HeadOf(rig));
        /// <summary>Tagged players wear a different material from the default one.</summary>
        public static bool IsTagged(VRRig rig) => rig.setMatIndex != 0;
        public static Color ColorOf(VRRig rig) => IsTagged(rig) ? new Color(1f, 0.35f, 0f) : rig.playerColor;

        public static VRRig Nearest(bool taggedOnly = false)
        {
            VRRig best = null;
            float bestDistance = float.MaxValue;
            foreach (var rig in Others)
            {
                if (taggedOnly && !IsTagged(rig)) continue;
                float d = DistanceTo(rig);
                if (d < bestDistance) { bestDistance = d; best = rig; }
            }
            return best;
        }
    }
}

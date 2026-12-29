using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Monke231
{
    /// <summary>Builds local-only objects. Nothing made here is sent to other players.</summary>
    public static class Fx
    {
        internal static Transform Root;

        public static Color Rainbow(float offset = 0f, float speed = 0.3f) =>
            Color.HSVToRGB(Mathf.Repeat(Time.time * speed + offset, 1f), 0.85f, 1f);

        public static Material Flat(Color color) => new Material(Shader.Find("Sprites/Default")) { color = color };
        public static Material ThroughWalls(Color color) => new Material(Shader.Find("GUI/Text Shader")) { color = color };

        public static GameObject Shape(PrimitiveType type, Vector3 size, Color color, bool solid = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = "Monke231 " + type;
            go.transform.SetParent(Root, false);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().material = Flat(color);
            if (!solid)
            {
                var collider = go.GetComponent<Collider>();
                collider.enabled = false;
                Object.Destroy(collider);
            }
            return go;
        }

        public static void Paint(GameObject go, Color color) => go.GetComponent<Renderer>().material.color = color;

        public static LineRenderer Line(Material material, float width)
        {
            var go = new GameObject("Monke231 Line");
            go.transform.SetParent(Root, false);
            var line = go.AddComponent<LineRenderer>();
            line.material = material;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = width;
            line.positionCount = 2;
            return line;
        }

        public static LineRenderer Ring(int points, float width, Color color)
        {
            var line = Line(Flat(Color.white), width);
            line.loop = true;
            line.positionCount = points;
            line.startColor = line.endColor = color;
            return line;
        }

        public static void PlaceRing(LineRenderer ring, Vector3 center, float radius)
        {
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
            }
        }

        public static TrailRenderer Trail(float width, float seconds, Color color)
        {
            var go = new GameObject("Monke231 Trail");
            go.transform.SetParent(Root, false);
            var trail = go.AddComponent<TrailRenderer>();
            trail.material = Flat(Color.white);
            trail.time = seconds;
            trail.startWidth = width;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.02f;
            Tint(trail, color);
            return trail;
        }

        public static void Tint(TrailRenderer trail, Color color)
        {
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
        }

        public static TextMeshPro Text(Transform parent, float width, float height, float size)
        {
            var go = new GameObject("Monke231 Text");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 0.01f;
            var text = go.AddComponent<TextMeshPro>();
            var gameText = Me.Rig.playerText1;
            if (gameText != null && gameText.font != null) text.font = gameText.font;
            text.rectTransform.sizeDelta = new Vector2(width, height) * 100f;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.richText = true;
            return text;
        }

        public static GameObject Particles(Color a, Color b, float size, float fallSpeed, float rate, float sway)
        {
            var go = new GameObject("Monke231 Particles");
            go.transform.SetParent(Root, false);
            var system = go.AddComponent<ParticleSystem>();

            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.maxParticles = 1500;

            var emission = system.emission;
            emission.rateOverTime = rate;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 5f, 14f);

            // All three axes have to use the same curve mode.
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-sway, sway);
            velocity.y = new ParticleSystem.MinMaxCurve(-fallSpeed * 1.2f, -fallSpeed * 0.8f);
            velocity.z = new ParticleSystem.MinMaxCurve(-sway, sway);

            go.GetComponent<ParticleSystemRenderer>().material = Flat(Color.white);
            return go;
        }
    }

    /// <summary>Things redrawn every frame. Whatever isn't drawn again disappears.</summary>
    public static class Draw
    {
        private static readonly List<LineRenderer> Lines = new List<LineRenderer>();
        private static readonly List<GameObject> Dots = new List<GameObject>();
        private static readonly List<TextMeshPro> Labels = new List<TextMeshPro>();
        private static int _lines, _dots, _labels;

        internal static void Begin() => _lines = _dots = _labels = 0;

        internal static void End()
        {
            for (int i = _lines; i < Lines.Count; i++) Lines[i].enabled = false;
            for (int i = _dots; i < Dots.Count; i++) Dots[i].SetActive(false);
            for (int i = _labels; i < Labels.Count; i++) Labels[i].gameObject.SetActive(false);
        }

        public static void Line(Vector3 from, Vector3 to, Color color, float width = 0.012f)
        {
            if (_lines == Lines.Count) Lines.Add(Fx.Line(Fx.ThroughWalls(Color.white), width));
            var line = Lines[_lines++];
            line.enabled = true;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        public static void Dot(Vector3 at, float size, Color color)
        {
            if (_dots == Dots.Count)
            {
                var made = Fx.Shape(PrimitiveType.Sphere, Vector3.one, color);
                made.GetComponent<Renderer>().material = Fx.ThroughWalls(color);
                Dots.Add(made);
            }
            var dot = Dots[_dots++];
            dot.SetActive(true);
            dot.transform.position = at;
            dot.transform.localScale = Vector3.one * size;
            Fx.Paint(dot, color);
        }

        public static void Label(Vector3 at, string words, Color color)
        {
            if (_labels == Labels.Count)
            {
                var made = Fx.Text(Fx.Root, 2f, 0.3f, 100f);
                made.isOverlay = true;
                Labels.Add(made);
            }
            var label = Labels[_labels++];
            label.gameObject.SetActive(true);
            label.text = words;
            label.color = color;
            Vector3 away = at - Me.Head.position;
            label.transform.position = at;
            if (away.sqrMagnitude > 0.001f) label.transform.rotation = Quaternion.LookRotation(away);
            label.transform.localScale = Vector3.one * 0.01f * Mathf.Clamp(away.magnitude * 0.2f, 0.8f, 6f);
        }

        /// <summary>A rectangle that always faces you.</summary>
        public static void Box(Vector3 center, float width, float height, Color color)
        {
            Vector3 right = Vector3.Cross(Vector3.up, (center - Me.Head.position).normalized).normalized * width * 0.5f;
            Vector3 up = Vector3.up * height * 0.5f;
            Line(center - right - up, center + right - up, color);
            Line(center + right - up, center + right + up, color);
            Line(center + right + up, center - right + up, color);
            Line(center - right + up, center - right - up, color);
        }
    }

    public enum HudSpot { Normal, High, Low, Wrist }

    /// <summary>Text that floats in view. Mods add their line again each frame.</summary>
    public static class Hud
    {
        public static float Scale = 1f;
        public static HudSpot Spot = HudSpot.Normal;
        public static Func<Color> Color;

        private static readonly StringBuilder Words = new StringBuilder();
        private static TextMeshPro _text;

        internal static void Begin() => Words.Clear();
        public static void Line(string line) => Words.Append(line).Append('\n');

        internal static void End()
        {
            if (Words.Length == 0)
            {
                if (_text != null) _text.gameObject.SetActive(false);
                return;
            }
            if (_text == null)
            {
                _text = Fx.Text(Fx.Root, 0.6f, 0.5f, 18f);
                _text.isOverlay = true;
            }
            _text.gameObject.SetActive(true);
            _text.text = Words.ToString();
            _text.color = Color?.Invoke() ?? UnityEngine.Color.white;

            var head = Me.Head;
            Vector3 target;
            if (Spot == HudSpot.Wrist)
            {
                target = Me.Left.position + Vector3.up * 0.14f;
            }
            else
            {
                float height = Spot == HudSpot.High ? 0.22f : Spot == HudSpot.Low ? -0.28f : 0f;
                float side = Spot == HudSpot.Normal ? -0.24f : 0f;
                target = head.position + head.forward * 0.7f + head.up * height + head.right * side;
            }
            _text.transform.position = target;
            _text.transform.rotation = Quaternion.LookRotation(target - head.position, head.up);
            _text.transform.localScale = Vector3.one * 0.01f * Scale;
        }
    }
}

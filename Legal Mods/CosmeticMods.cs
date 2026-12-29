using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Monke231.LegalMods
{
    internal static class TrailMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("Trails");
            Hands(c, "White Hand Trails", 0.03f, 0.6f, () => Color.white);
            Hands(c, "Red Hand Trails", 0.03f, 0.6f, () => new Color(1f, 0.2f, 0.2f));
            Hands(c, "Blue Hand Trails", 0.03f, 0.6f, () => new Color(0.2f, 0.5f, 1f));
            Hands(c, "Green Hand Trails", 0.03f, 0.6f, () => new Color(0.2f, 1f, 0.35f));
            Hands(c, "Purple Hand Trails", 0.03f, 0.6f, () => new Color(0.65f, 0.25f, 1f));
            Hands(c, "Rainbow Hand Trails", 0.04f, 1f, () => Fx.Rainbow());
            Hands(c, "Fire Hand Trails", 0.07f, 0.35f, () => Color.Lerp(Color.red, Color.yellow, Mathf.PerlinNoise(Time.time * 8f, 0f)));
            Hands(c, "Long Ribbon Trails", 0.015f, 5f, () => Me.Rig.playerColor);
            Body(c, "Rainbow Body Trail", 0.3f, 1f, () => Fx.Rainbow());
            Body(c, "Ghost Body Trail", 0.4f, 0.8f, () => new Color(1f, 1f, 1f, 0.3f));
            Body(c, "Gold Body Trail", 0.25f, 1.2f, () => new Color(1f, 0.8f, 0.2f));
            Body(c, "Comet Body Trail", 0.5f, 2f, () => Color.Lerp(Color.cyan, Color.white, Mathf.Clamp01(Me.Velocity.magnitude / 10f)));
        }

        private static void Hands(Category c, string name, float width, float seconds, Func<Color> color) =>
            Make(c, name, "hand trail", width, seconds, color, () => Me.Left.position, () => Me.Right.position);

        private static void Body(Category c, string name, float width, float seconds, Func<Color> color) =>
            Make(c, name, "body trail", width, seconds, color, () => Me.Chest);

        private static void Make(Category c, string name, string group, float width, float seconds, Func<Color> color, params Func<Vector3>[] spots)
        {
            var trails = new TrailRenderer[spots.Length];
            c.Add(name, "Only you see this trail").Group(group)
                .On(() =>
                {
                    for (int i = 0; i < spots.Length; i++)
                    {
                        trails[i] = Fx.Trail(width, seconds, color());
                        trails[i].transform.position = spots[i]();
                        trails[i].Clear();
                    }
                })
                .Tick(() =>
                {
                    for (int i = 0; i < spots.Length; i++)
                    {
                        trails[i].transform.position = spots[i]();
                        Fx.Tint(trails[i], color());
                    }
                })
                .Off(() => { foreach (var trail in trails) if (trail != null) Object.Destroy(trail.gameObject); });
        }
    }

    internal static class GlowAndBuddyMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("Glow And Buddies");

            Halo(c, "Angel Halo", () => new Color(1f, 0.9f, 0.4f));
            Halo(c, "Rainbow Halo", () => Fx.Rainbow());
            Orbit(c, "Orbiting Moons", PrimitiveType.Sphere, 3, 0.05f, 0.45f, i => new Color(0.85f, 0.85f, 0.95f));
            Orbit(c, "Orbiting Cubes", PrimitiveType.Cube, 6, 0.04f, 0.55f, i => Fx.Rainbow(i / 6f));
            HandOrbs(c, "Hand Orbs", () => new Color(0.4f, 0.8f, 1f, 0.6f));
            HandOrbs(c, "Rainbow Hand Orbs", () => { var x = Fx.Rainbow(); x.a = 0.6f; return x; });

            Buddy(c, "Pet Cube", "A cube that follows you around", PrimitiveType.Cube, 0.12f,
                () => Me.Head.position + Me.Head.right * 0.6f + Vector3.up * 0.1f, 2.5f);
            Buddy(c, "Shoulder Buddy", "A little ball that sits on your shoulder", PrimitiveType.Sphere, 0.08f,
                () => Me.Head.position + Me.Head.right * 0.2f - Vector3.up * 0.12f, 25f);

            TapRings(c);
            TapSparks(c);
            AirDrawing(c);
        }

        private static void Halo(Category c, string name, Func<Color> color)
        {
            LineRenderer ring = null;
            c.Add(name, "A ring above your head").Group("halo")
                .On(() => ring = Fx.Ring(32, 0.02f, color()))
                .Tick(() =>
                {
                    ring.startColor = ring.endColor = color();
                    Fx.PlaceRing(ring, Me.Head.position + Vector3.up * 0.28f, 0.14f);
                })
                .Off(() => Object.Destroy(ring.gameObject));
        }

        private static void Orbit(Category c, string name, PrimitiveType type, int count, float size, float radius, Func<int, Color> color)
        {
            var things = new GameObject[count];
            c.Add(name, "They circle around your body")
                .On(() => { for (int i = 0; i < count; i++) things[i] = Fx.Shape(type, Vector3.one * size, color(i)); })
                .Tick(() =>
                {
                    for (int i = 0; i < count; i++)
                    {
                        float a = Time.time * 1.5f + i * Mathf.PI * 2f / count;
                        things[i].transform.position = Me.Chest + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 2f) * 0.25f, Mathf.Sin(a)) * radius;
                        things[i].transform.Rotate(60f * Time.deltaTime, 90f * Time.deltaTime, 0f);
                        Fx.Paint(things[i], color(i));
                    }
                })
                .Off(() => { foreach (var thing in things) Object.Destroy(thing); });
        }

        private static void HandOrbs(Category c, string name, Func<Color> color)
        {
            GameObject left = null, right = null;
            c.Add(name, "Glowing balls on your hands").Group("hand orbs")
                .On(() =>
                {
                    left = Fx.Shape(PrimitiveType.Sphere, Vector3.one * 0.13f, color());
                    right = Fx.Shape(PrimitiveType.Sphere, Vector3.one * 0.13f, color());
                })
                .Tick(() =>
                {
                    left.transform.position = Me.Left.position;
                    right.transform.position = Me.Right.position;
                    Fx.Paint(left, color());
                    Fx.Paint(right, color());
                })
                .Off(() => { Object.Destroy(left); Object.Destroy(right); });
        }

        private static void Buddy(Category c, string name, string info, PrimitiveType type, float size, Func<Vector3> home, float speed)
        {
            GameObject pet = null;
            c.Add(name, info)
                .On(() =>
                {
                    pet = Fx.Shape(type, Vector3.one * size, Me.Rig.playerColor);
                    pet.transform.position = home();
                })
                .Tick(() =>
                {
                    Vector3 bob = Vector3.up * Mathf.Sin(Time.time * 3f) * 0.03f;
                    pet.transform.position = Vector3.Lerp(pet.transform.position, home() + bob, 1f - Mathf.Exp(-speed * Time.deltaTime));
                    pet.transform.LookAt(Me.Head.position);
                    Fx.Paint(pet, Me.Rig.playerColor);
                })
                .Off(() => Object.Destroy(pet));
        }

        private static void TapRings(Category c)
        {
            var rings = new List<(LineRenderer line, Vector3 at, float born)>();
            bool wasLeft = false, wasRight = false;
            c.Add("Tap Rings", "Ripples wherever your hands land")
                .Tick(() =>
                {
                    if (Landed(true, ref wasLeft)) rings.Add((Fx.Ring(24, 0.015f, Me.Rig.playerColor), Me.Left.position, Time.time));
                    if (Landed(false, ref wasRight)) rings.Add((Fx.Ring(24, 0.015f, Me.Rig.playerColor), Me.Right.position, Time.time));
                    for (int i = rings.Count - 1; i >= 0; i--)
                    {
                        var (line, at, born) = rings[i];
                        float age = (Time.time - born) / 0.7f;
                        if (age >= 1f)
                        {
                            Object.Destroy(line.gameObject);
                            rings.RemoveAt(i);
                            continue;
                        }
                        Color color = line.startColor;
                        color.a = 1f - age;
                        line.startColor = line.endColor = color;
                        Fx.PlaceRing(line, at, 0.05f + age * 0.5f);
                    }
                })
                .Off(() =>
                {
                    foreach (var ring in rings) Object.Destroy(ring.line.gameObject);
                    rings.Clear();
                });
        }

        private static void TapSparks(Category c)
        {
            GameObject sparks = null;
            bool wasLeft = false, wasRight = false;
            c.Add("Tap Sparks", "Sparks wherever your hands land")
                .On(() =>
                {
                    sparks = Fx.Particles(Color.yellow, new Color(1f, 0.5f, 0.1f), 0.02f, -0.8f, 0f, 0.8f);
                    var system = sparks.GetComponent<ParticleSystem>();
                    var main = system.main;
                    main.startLifetime = 0.5f;
                    var shape = system.shape;
                    shape.scale = Vector3.one * 0.05f;
                })
                .Tick(() =>
                {
                    if (Landed(true, ref wasLeft)) Burst(sparks, Me.Left.position);
                    if (Landed(false, ref wasRight)) Burst(sparks, Me.Right.position);
                })
                .Off(() => Object.Destroy(sparks));
        }

        private static void Burst(GameObject sparks, Vector3 at)
        {
            sparks.transform.position = at;
            sparks.GetComponent<ParticleSystem>().Emit(20);
        }

        private static bool Landed(bool left, ref bool was)
        {
            bool now = Me.P.IsHandTouching(left);
            bool landed = now && !was;
            was = now;
            return landed;
        }

        private static void AirDrawing(Category c)
        {
            var strokes = new List<GameObject>();
            LineRenderer current = null;
            c.Add("Air Drawing", "Hold right trigger to draw. Turn off to stop, drawings stay")
                .Tick(() =>
                {
                    if (!Keys.RTrig) { current = null; return; }
                    Vector3 pen = Me.Right.position;
                    if (current == null)
                    {
                        current = Fx.Line(Fx.Flat(Color.white), 0.012f);
                        current.startColor = current.endColor = Fx.Rainbow(0f, 0.15f);
                        current.SetPosition(0, pen);
                        current.SetPosition(1, pen);
                        strokes.Add(current.gameObject);
                    }
                    if (Vector3.Distance(current.GetPosition(current.positionCount - 1), pen) < 0.01f) return;
                    current.positionCount++;
                    current.SetPosition(current.positionCount - 1, pen);
                })
                .Off(() => current = null);

            c.Add("Clear Drawings", "Press to erase everything you drew").Button(() =>
            {
                foreach (var stroke in strokes) Object.Destroy(stroke);
                strokes.Clear();
                current = null;
            });
        }
    }

    internal static class BodyColorMods
    {
        internal static void Register()
        {
            var c = Registry.Legal("Body Color");
            Skin(c, "Rainbow Monke", () => Fx.Rainbow());
            Skin(c, "Pulsing Monke", () => Me.Rig.playerColor * (0.6f + 0.4f * Mathf.Sin(Time.time * 4f)));
            Skin(c, "Disco Monke", () => Color.HSVToRGB(Mathf.Repeat(Mathf.Floor(Time.time * 4f) * 0.37f, 1f), 1f, 1f));
            Skin(c, "Speed Color Monke", () => Color.Lerp(Color.blue, Color.red, Me.Velocity.magnitude / 10f));
            Skin(c, "Shadow Monke", () => new Color(0.02f, 0.02f, 0.02f));
            Skin(c, "Snow Monke", () => Color.white);
            Skin(c, "Golden Monke", () => new Color(1f, 0.75f, 0.1f));
            Skin(c, "Bubblegum Monke", () => new Color(1f, 0.45f, 0.75f));
            Skin(c, "Ocean Monke", () => Color.Lerp(new Color(0f, 0.2f, 0.7f), new Color(0f, 0.9f, 0.9f), Mathf.PingPong(Time.time * 0.4f, 1f)));
            Skin(c, "Lava Monke", () => Color.Lerp(new Color(0.5f, 0f, 0f), new Color(1f, 0.6f, 0f), Mathf.PerlinNoise(Time.time, 0f)));
        }

        private static void Skin(Category c, string name, Func<Color> color) =>
            c.Add(name, "Only you see this color").Group("skin")
                .Tick(() =>
                {
                    Color now = color();
                    now.a = 1f;
                    Me.Rig.myDefaultSkinMaterialInstance.color = now;
                })
                .Off(() => Me.Rig.myDefaultSkinMaterialInstance.color = Me.Rig.playerColor);
    }
}

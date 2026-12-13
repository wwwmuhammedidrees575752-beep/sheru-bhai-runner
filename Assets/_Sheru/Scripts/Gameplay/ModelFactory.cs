using UnityEngine;

namespace Sheru
{
    /// <summary>Handles to the animated joints of the procedural Sheru Bhai model.</summary>
    public class LionRig
    {
        public Transform root, body, head, armL, armR, legL, legR, tail;
        public Renderer[] kurtaParts, trimParts, pantsParts;
    }

    /// <summary>
    /// Builds every procedural model. Each builder first checks Resources for a custom prefab
    /// (e.g. Resources/obstacles/Camel.prefab), so you can replace any placeholder with real art.
    /// </summary>
    public static class ModelFactory
    {
        // ---------------------------------------------------------------- palette
        static readonly Color Fur      = Gfx.Hex("#D9A35B");
        static readonly Color FurLight = Gfx.Hex("#F0CF94");
        static readonly Color Mane     = Gfx.Hex("#8A4A1C");
        static readonly Color Gold     = Gfx.Hex("#FFC629");
        static readonly Color Black    = Gfx.Hex("#111114");
        static readonly Color Shoe     = Gfx.Hex("#5A2E12");

        public static GameObject TryCustom(string resourcePath, Transform parent)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent, false);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return go;
        }

        // =============================================================== SHERU BHAI
        public static LionRig BuildLion(Transform parent, SkinDef skin)
        {
            var rig = new LionRig();
            var root = new GameObject("SheruBhai_Procedural").transform;
            root.SetParent(parent, false);
            rig.root = root;

            var kurta = Gfx.Lit(skin.kurta, 0.25f);
            var trim  = Gfx.Lit(skin.trim, 0.5f);
            var pants = Gfx.Lit(skin.pants);
            var fur   = Gfx.Lit(Fur);
            var furL  = Gfx.Lit(FurLight);
            var mane  = Gfx.Lit(Mane);
            var gold  = Gfx.Lit(Gold, 0.85f);
            var black = Gfx.Lit(Black, 0.9f);
            var shoe  = Gfx.Lit(Shoe);

            var kurtaParts = new System.Collections.Generic.List<Renderer>();
            var trimParts  = new System.Collections.Generic.List<Renderer>();
            var pantsParts = new System.Collections.Generic.List<Renderer>();

            // Body pivot at the hips
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localPosition = new Vector3(0, 0.85f, 0);
            rig.body = body;

            kurtaParts.Add(Gfx.Part(body, PrimitiveType.Capsule, new Vector3(0, 0.42f, 0), new Vector3(0.62f, 0.45f, 0.46f), kurta).GetComponent<Renderer>());
            float skirtLen = skin.longCoat ? 0.38f : 0.24f;
            kurtaParts.Add(Gfx.Part(body, PrimitiveType.Cylinder, new Vector3(0, 0.08f - (skirtLen - 0.24f), 0), new Vector3(0.6f, skirtLen, 0.46f), kurta).GetComponent<Renderer>());
            // placket / buttons strip & collar
            trimParts.Add(Gfx.Part(body, PrimitiveType.Cube, new Vector3(0, 0.55f, 0.225f), new Vector3(0.08f, 0.42f, 0.02f), trim).GetComponent<Renderer>());
            trimParts.Add(Gfx.Part(body, PrimitiveType.Cylinder, new Vector3(0, 0.84f, 0), new Vector3(0.3f, 0.04f, 0.3f), trim).GetComponent<Renderer>());
            if (skin.longCoat)
                trimParts.Add(Gfx.Part(body, PrimitiveType.Cylinder, new Vector3(0, -0.28f, 0), new Vector3(0.62f, 0.02f, 0.48f), trim).GetComponent<Renderer>());

            // Gold chains (the Bhai signature)
            Gfx.MeshPart(body, Gfx.Torus, new Vector3(0, 0.8f, 0.02f), new Vector3(0.2f, 0.5f, 0.2f), gold, new Vector3(-12, 0, 0), "Chain1");
            Gfx.MeshPart(body, Gfx.Torus, new Vector3(0, 0.7f, 0.05f), new Vector3(0.27f, 0.5f, 0.27f), gold, new Vector3(-28, 0, 0), "Chain2");
            Gfx.Part(body, PrimitiveType.Cylinder, new Vector3(0, 0.5f, 0.26f), new Vector3(0.12f, 0.015f, 0.12f), gold, new Vector3(90, 0, 0), "Pendant");

            // Head
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0, 0.9f, 0);
            rig.head = head;
            Gfx.Part(head, PrimitiveType.Sphere, new Vector3(0, 0.16f, -0.06f), new Vector3(0.78f, 0.74f, 0.62f), mane, default, "Mane");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2 / 8;
                Gfx.Part(head, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.36f, 0.16f + Mathf.Sin(a) * 0.34f, -0.1f),
                    Vector3.one * 0.26f, mane);
            }
            Gfx.Part(head, PrimitiveType.Sphere, new Vector3(0, 0.18f, 0.08f), new Vector3(0.46f, 0.48f, 0.44f), fur, default, "Face");
            Gfx.Part(head, PrimitiveType.Sphere, new Vector3(-0.17f, 0.4f, 0.04f), new Vector3(0.13f, 0.13f, 0.08f), fur);
            Gfx.Part(head, PrimitiveType.Sphere, new Vector3(0.17f, 0.4f, 0.04f), new Vector3(0.13f, 0.13f, 0.08f), fur);
            Gfx.Part(head, PrimitiveType.Sphere, new Vector3(0, 0.07f, 0.27f), new Vector3(0.26f, 0.18f, 0.2f), furL, default, "Snout");
            Gfx.Part(head, PrimitiveType.Sphere, new Vector3(0, 0.13f, 0.36f), new Vector3(0.09f, 0.06f, 0.06f), black, default, "Nose");
            // Black sunglasses
            Gfx.Part(head, PrimitiveType.Cube, new Vector3(-0.1f, 0.23f, 0.29f), new Vector3(0.17f, 0.09f, 0.03f), black, new Vector3(0, 0, 4));
            Gfx.Part(head, PrimitiveType.Cube, new Vector3(0.1f, 0.23f, 0.29f), new Vector3(0.17f, 0.09f, 0.03f), black, new Vector3(0, 0, -4));
            Gfx.Part(head, PrimitiveType.Cube, new Vector3(0, 0.245f, 0.3f), new Vector3(0.06f, 0.02f, 0.02f), black);
            Gfx.Part(head, PrimitiveType.Cube, new Vector3(-0.21f, 0.24f, 0.17f), new Vector3(0.015f, 0.02f, 0.24f), black);
            Gfx.Part(head, PrimitiveType.Cube, new Vector3(0.21f, 0.24f, 0.17f), new Vector3(0.015f, 0.02f, 0.24f), black);

            // Arms (pivot at shoulders)
            rig.armL = Limb(body, "ArmL", new Vector3(-0.36f, 0.72f, 0), kurta, fur, 0.3f, kurtaParts);
            rig.armR = Limb(body, "ArmR", new Vector3(0.36f, 0.72f, 0), kurta, fur, 0.3f, kurtaParts);
            // Gold bracelet
            Gfx.MeshPart(rig.armR, Gfx.Torus, new Vector3(0, -0.5f, 0), new Vector3(0.08f, 0.5f, 0.08f), gold);

            // Legs (pivot at hips, on the root so the body can bob separately)
            rig.legL = Leg(root, "LegL", new Vector3(-0.15f, 0.85f, 0), pants, shoe, pantsParts);
            rig.legR = Leg(root, "LegR", new Vector3(0.15f, 0.85f, 0), pants, shoe, pantsParts);

            // Tail
            var tail = new GameObject("Tail").transform;
            tail.SetParent(body, false);
            tail.localPosition = new Vector3(0, 0.05f, -0.22f);
            tail.localEulerAngles = new Vector3(-50, 0, 0);
            Gfx.Part(tail, PrimitiveType.Capsule, new Vector3(0, 0, -0.25f), new Vector3(0.06f, 0.26f, 0.06f), fur, new Vector3(90, 0, 0));
            Gfx.Part(tail, PrimitiveType.Sphere, new Vector3(0, 0, -0.52f), Vector3.one * 0.13f, mane);
            rig.tail = tail;

            rig.kurtaParts = kurtaParts.ToArray();
            rig.trimParts = trimParts.ToArray();
            rig.pantsParts = pantsParts.ToArray();

            foreach (var r in root.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return rig;
        }

        static Transform Limb(Transform parent, string name, Vector3 pivot, Material sleeve, Material skin, float len,
            System.Collections.Generic.List<Renderer> sleeveList)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pivot;
            sleeveList.Add(Gfx.Part(t, PrimitiveType.Capsule, new Vector3(0, -len, 0), new Vector3(0.17f, len, 0.17f), sleeve).GetComponent<Renderer>());
            Gfx.Part(t, PrimitiveType.Sphere, new Vector3(0, -len * 2f - 0.02f, 0), Vector3.one * 0.15f, skin, default, "Paw");
            return t;
        }

        static Transform Leg(Transform parent, string name, Vector3 pivot, Material pants, Material shoe,
            System.Collections.Generic.List<Renderer> list)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pivot;
            list.Add(Gfx.Part(t, PrimitiveType.Capsule, new Vector3(0, -0.4f, 0), new Vector3(0.19f, 0.41f, 0.19f), pants).GetComponent<Renderer>());
            Gfx.Part(t, PrimitiveType.Cube, new Vector3(0, -0.8f, 0.07f), new Vector3(0.16f, 0.09f, 0.3f), shoe, default, "Jutti");
            return t;
        }

        public static void ApplySkin(LionRig rig, SkinDef skin)
        {
            if (rig == null) return;
            foreach (var r in rig.kurtaParts) r.sharedMaterial = Gfx.Lit(skin.kurta, 0.25f);
            foreach (var r in rig.trimParts) r.sharedMaterial = Gfx.Lit(skin.trim, 0.5f);
            foreach (var r in rig.pantsParts) r.sharedMaterial = Gfx.Lit(skin.pants);
        }

        // =============================================================== OBSTACLES
        public static GameObject Cone(Transform parent)
        {
            var custom = TryCustom("obstacles/Cone", parent);
            if (custom) return custom;
            var go = new GameObject("Cone");
            go.transform.SetParent(parent, false);
            var orange = Gfx.Lit(Gfx.Hex("#FF6A13"), 0.4f);
            var white = Gfx.Lit(Color.white, 0.4f);
            Gfx.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.03f, 0), new Vector3(0.7f, 0.06f, 0.7f), Gfx.Lit(Gfx.Hex("#222")));
            Gfx.MeshPart(go.transform, Gfx.Cone, new Vector3(0, 0.06f, 0), new Vector3(0.6f, 0.95f, 0.6f), orange);
            Gfx.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0, 0.42f, 0), new Vector3(0.39f, 0.06f, 0.39f), white);
            Gfx.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0, 0.66f, 0), new Vector3(0.24f, 0.05f, 0.24f), white);
            Gfx.Bake(go, true);
            return go;
        }

        public static GameObject Camel(Transform parent)
        {
            var custom = TryCustom("obstacles/Camel", parent);
            if (custom) return custom;
            var go = new GameObject("Camel");
            go.transform.SetParent(parent, false);
            var sand = Gfx.Lit(Gfx.Hex("#C89A5E"));
            var dark = Gfx.Lit(Gfx.Hex("#8C6438"));
            var red = Gfx.Lit(Gfx.Hex("#B3122E"));
            var gold = Gfx.Lit(Gold, 0.8f);
            var t = go.transform;
            // facing -Z (towards the player)
            Gfx.Part(t, PrimitiveType.Sphere, new Vector3(0, 1.55f, 0), new Vector3(0.95f, 0.85f, 1.9f), sand);
            Gfx.Part(t, PrimitiveType.Sphere, new Vector3(0, 2.05f, 0.1f), new Vector3(0.7f, 0.65f, 0.8f), sand);
            Gfx.Part(t, PrimitiveType.Cube, new Vector3(0, 1.98f, -0.05f), new Vector3(1.0f, 0.12f, 0.9f), red);
            Gfx.Part(t, PrimitiveType.Cube, new Vector3(0, 1.93f, -0.05f), new Vector3(1.02f, 0.05f, 0.92f), gold);
            Gfx.Part(t, PrimitiveType.Capsule, new Vector3(0, 2.05f, -0.95f), new Vector3(0.32f, 0.5f, 0.32f), sand, new Vector3(-35, 0, 0));
            Gfx.Part(t, PrimitiveType.Sphere, new Vector3(0, 2.5f, -1.3f), new Vector3(0.38f, 0.36f, 0.66f), sand);
            Gfx.Part(t, PrimitiveType.Sphere, new Vector3(-0.12f, 2.62f, -1.45f), Vector3.one * 0.08f, Gfx.Lit(Black));
            Gfx.Part(t, PrimitiveType.Sphere, new Vector3(0.12f, 2.62f, -1.45f), Vector3.one * 0.08f, Gfx.Lit(Black));
            Gfx.Part(t, PrimitiveType.Sphere, new Vector3(0, 2.45f, -1.6f), new Vector3(0.3f, 0.22f, 0.2f), dark);
            foreach (var p in new[] { new Vector3(-0.3f, 0, -0.6f), new Vector3(0.3f, 0, -0.6f), new Vector3(-0.3f, 0, 0.6f), new Vector3(0.3f, 0, 0.6f) })
                Gfx.Part(t, PrimitiveType.Cylinder, p + new Vector3(0, 0.62f, 0), new Vector3(0.16f, 0.62f, 0.16f), sand);
            Gfx.Bake(go, true);
            return go;
        }

        /// <summary>Kuwait-style white police car with a blue stripe. Returns the root; the light bar stays un-baked so it can flash.</summary>
        public static GameObject PoliceCar(Transform parent, out Renderer redLight, out Renderer blueLight)
        {
            redLight = blueLight = null;
            var custom = TryCustom("obstacles/PoliceCar", parent);
            if (custom) return custom;
            var go = new GameObject("PoliceCar");
            go.transform.SetParent(parent, false);
            var bodyRoot = new GameObject("Body");
            bodyRoot.transform.SetParent(go.transform, false);
            var b = bodyRoot.transform;
            var white = Gfx.Lit(Gfx.Hex("#F4F6F8"), 0.7f);
            var blue = Gfx.Lit(Gfx.Hex("#1747A6"), 0.6f);
            var glass = Gfx.Lit(Gfx.Hex("#1B2533"), 0.95f);
            var tyre = Gfx.Lit(Gfx.Hex("#151515"));
            var rim = Gfx.Lit(Gfx.Hex("#B8BCC2"), 0.8f);
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 0.62f, 0), new Vector3(1.8f, 0.62f, 4.3f), white);
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 1.18f, 0.15f), new Vector3(1.6f, 0.55f, 2.2f), white);
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 1.17f, -0.97f), new Vector3(1.5f, 0.45f, 0.05f), glass, new Vector3(-25, 0, 0));
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 1.17f, 1.27f), new Vector3(1.5f, 0.45f, 0.05f), glass, new Vector3(25, 0, 0));
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 1.2f, 0.15f), new Vector3(1.62f, 0.36f, 1.9f), glass);
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 0.66f, 0), new Vector3(1.82f, 0.16f, 4.0f), blue);
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 0.55f, -2.16f), new Vector3(1.6f, 0.2f, 0.04f), Gfx.Lit(Gfx.Hex("#333")));
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(-0.65f, 0.78f, -2.16f), new Vector3(0.35f, 0.14f, 0.04f), Gfx.Unlit(Gfx.Hex("#FFF4C8")));
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0.65f, 0.78f, -2.16f), new Vector3(0.35f, 0.14f, 0.04f), Gfx.Unlit(Gfx.Hex("#FFF4C8")));
            foreach (var p in new[] { new Vector3(-0.85f, 0.36f, -1.35f), new Vector3(0.85f, 0.36f, -1.35f), new Vector3(-0.85f, 0.36f, 1.35f), new Vector3(0.85f, 0.36f, 1.35f) })
            {
                Gfx.Part(b, PrimitiveType.Cylinder, p, new Vector3(0.72f, 0.14f, 0.72f), tyre, new Vector3(0, 0, 90));
                Gfx.Part(b, PrimitiveType.Cylinder, p + new Vector3(Mathf.Sign(p.x) * 0.1f, 0, 0), new Vector3(0.42f, 0.06f, 0.42f), rim, new Vector3(0, 0, 90));
            }
            Gfx.Part(b, PrimitiveType.Cube, new Vector3(0, 1.49f, 0.15f), new Vector3(1.2f, 0.08f, 0.35f), Gfx.Lit(Gfx.Hex("#222")));
            Gfx.Bake(bodyRoot, true);
            redLight = Gfx.Part(go.transform, PrimitiveType.Cube, new Vector3(-0.32f, 1.58f, 0.15f), new Vector3(0.5f, 0.14f, 0.3f), Gfx.Unlit(Color.red)).GetComponent<Renderer>();
            blueLight = Gfx.Part(go.transform, PrimitiveType.Cube, new Vector3(0.32f, 1.58f, 0.15f), new Vector3(0.5f, 0.14f, 0.3f), Gfx.Unlit(Color.blue)).GetComponent<Renderer>();
            return go;
        }

        public static GameObject Chappal(Transform parent)
        {
            var custom = TryCustom("obstacles/Chappal", parent);
            if (custom) return custom;
            var go = new GameObject("Chappal");
            go.transform.SetParent(parent, false);
            var spin = new GameObject("Spin");
            spin.transform.SetParent(go.transform, false);
            var s = spin.transform;
            var sole = Gfx.Lit(Gfx.Hex("#6B3A1E"));
            var strap = Gfx.Lit(Gfx.Hex("#2E6FD8"), 0.5f);
            Gfx.Part(s, PrimitiveType.Cylinder, new Vector3(0, 0, 0.12f), new Vector3(0.34f, 0.03f, 0.36f), sole);
            Gfx.Part(s, PrimitiveType.Cylinder, new Vector3(0, 0, -0.14f), new Vector3(0.3f, 0.03f, 0.34f), sole);
            Gfx.Part(s, PrimitiveType.Cube, new Vector3(0, 0, -0.01f), new Vector3(0.3f, 0.06f, 0.3f), sole);
            Gfx.MeshPart(s, Gfx.Torus, new Vector3(0, 0.05f, 0.08f), new Vector3(0.15f, 0.8f, 0.12f), strap, new Vector3(90, 0, 0));
            Gfx.Bake(spin);
            spin.transform.localScale = Vector3.one * 1.35f;
            return go;
        }

        public static GameObject Coin(Transform parent)
        {
            var custom = TryCustom("pickups/Coin", parent);
            if (custom) return custom;
            var go = new GameObject("Coin");
            go.transform.SetParent(parent, false);
            var spin = new GameObject("Spin");
            spin.transform.SetParent(go.transform, false);
            var gold = Gfx.Lit(Gold, 0.9f);
            var dark = Gfx.Lit(Gfx.Hex("#E09A0B"), 0.9f);
            Gfx.Part(spin.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.62f, 0.05f, 0.62f), gold, new Vector3(90, 0, 0));
            Gfx.MeshPart(spin.transform, Gfx.Torus, Vector3.zero, new Vector3(0.3f, 0.6f, 0.3f), dark, new Vector3(90, 0, 0));
            Gfx.Part(spin.transform, PrimitiveType.Cube, new Vector3(0, 0, -0.04f), new Vector3(0.1f, 0.3f, 0.02f), dark);
            Gfx.Bake(spin);
            return go;
        }

        // =============================================================== ENVIRONMENT
        public const float SegmentLength = 20f;

        public static GameObject RoadSegment(Transform parent, int variant)
        {
            var go = new GameObject("RoadSegment");
            go.transform.SetParent(parent, false);
            var t = go.transform;
            float L = SegmentLength;
            var asphalt = Gfx.Lit(Gfx.Hex("#3A3640"), 0.3f);
            var walk = Gfx.Lit(Gfx.Hex("#D8C3A0"));
            var curb = Gfx.Lit(Gfx.Hex("#E9E3D6"));
            var curbRed = Gfx.Lit(Gfx.Hex("#C8323A"));
            var line = Gfx.Lit(Gfx.Hex("#F2EEE4"), 0.2f);
            var lineY = Gfx.Lit(Gfx.Hex("#F3C11B"), 0.2f);
            float half = GameConfig.LaneWidth * 1.5f + 0.6f;
            Gfx.Part(t, PrimitiveType.Cube, new Vector3(0, -0.05f, L / 2), new Vector3(half * 2, 0.1f, L), asphalt);
            for (int side = -1; side <= 1; side += 2)
            {
                Gfx.Part(t, PrimitiveType.Cube, new Vector3(side * (half + 2.2f), 0.05f, L / 2), new Vector3(4.4f, 0.2f, L), walk);
                for (int k = 0; k < 4; k++)
                    Gfx.Part(t, PrimitiveType.Cube, new Vector3(side * (half + 0.1f), 0.08f, k * 5 + 2.5f), new Vector3(0.22f, 0.22f, 5f), k % 2 == 0 ? curb : curbRed);
                Gfx.Part(t, PrimitiveType.Cube, new Vector3(side * (half - 0.25f), 0.005f, L / 2), new Vector3(0.12f, 0.02f, L), lineY);
            }
            for (int lane = 0; lane < 2; lane++)
            {
                float x = (lane - 0.5f) * GameConfig.LaneWidth;
                for (int d = 0; d < 4; d++)
                    Gfx.Part(t, PrimitiveType.Cube, new Vector3(x, 0.005f, d * 5 + 1.5f), new Vector3(0.12f, 0.02f, 2.2f), line);
            }
            // Street furniture
            var side2 = variant % 2 == 0 ? -1 : 1;
            Palm(t, new Vector3(side2 * (half + 2.6f), 0.15f, 6f), variant);
            Palm(t, new Vector3(-side2 * (half + 3.2f), 0.15f, 15f), variant + 3);
            StreetLamp(t, new Vector3(side2 * (half + 0.9f), 0.15f, 14f), side2);
            Gfx.Bake(go, true);
            return go;
        }

        static void Palm(Transform parent, Vector3 pos, int seed)
        {
            var trunk = Gfx.Lit(Gfx.Hex("#7B5A3A"));
            var leaf = Gfx.Lit(Gfx.Hex("#2F7A3B"));
            var leaf2 = Gfx.Lit(Gfx.Hex("#3E9447"));
            var p = new GameObject("Palm").transform;
            p.SetParent(parent, false);
            p.localPosition = pos;
            float h = 5.5f + (seed % 3) * 0.8f;
            for (int i = 0; i < 5; i++)
                Gfx.Part(p, PrimitiveType.Cylinder, new Vector3(Mathf.Sin(i * 0.4f) * 0.15f, h / 10f + i * h / 5f, 0),
                    new Vector3(0.32f - i * 0.025f, h / 10f, 0.32f - i * 0.025f), trunk);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 360f / 7 + seed * 23;
                var leafT = new GameObject("Leaf").transform;
                leafT.SetParent(p, false);
                leafT.localPosition = new Vector3(0, h, 0);
                leafT.localEulerAngles = new Vector3(0, a, 0);
                Gfx.Part(leafT, PrimitiveType.Cube, new Vector3(0, -0.35f, 1.3f), new Vector3(0.55f, 0.05f, 2.6f), i % 2 == 0 ? leaf : leaf2, new Vector3(28, 0, 0));
            }
            Gfx.Part(p, PrimitiveType.Sphere, new Vector3(0, h - 0.1f, 0), Vector3.one * 0.5f, Gfx.Lit(Gfx.Hex("#6B4A2B")));
        }

        static void StreetLamp(Transform parent, Vector3 pos, int side)
        {
            var metal = Gfx.Lit(Gfx.Hex("#4A4D55"), 0.6f);
            var p = new GameObject("Lamp").transform;
            p.SetParent(parent, false);
            p.localPosition = pos;
            Gfx.Part(p, PrimitiveType.Cylinder, new Vector3(0, 3f, 0), new Vector3(0.14f, 3f, 0.14f), metal);
            Gfx.Part(p, PrimitiveType.Cube, new Vector3(-side * 0.7f, 5.95f, 0), new Vector3(1.5f, 0.1f, 0.1f), metal);
            Gfx.Part(p, PrimitiveType.Cube, new Vector3(-side * 1.35f, 5.85f, 0), new Vector3(0.5f, 0.12f, 0.25f), Gfx.Unlit(Gfx.Hex("#FFD88A")));
        }

        static readonly Color[] BuildingTints =
        {
            Gfx.Hex("#E8D2B0"), Gfx.Hex("#D9B68C"), Gfx.Hex("#C9D3DA"), Gfx.Hex("#F0E2C8"),
            Gfx.Hex("#B9C6CF"), Gfx.Hex("#DCC3A2"), Gfx.Hex("#A8B8C8")
        };

        static Material[] _buildingMats;
        static Material BuildingMat(int i)
        {
            if (_buildingMats == null)
            {
                _buildingMats = new Material[BuildingTints.Length];
                for (int k = 0; k < BuildingTints.Length; k++) _buildingMats[k] = Gfx.LitTextured(Gfx.WindowTexture, BuildingTints[k], 0.2f);
            }
            return _buildingMats[Mathf.Abs(i) % _buildingMats.Length];
        }

        /// <summary>A Kuwaiti-style tower block: tiled windows, roof details, sometimes a crown.</summary>
        public static GameObject Building(Transform parent, System.Random rng)
        {
            var go = new GameObject("Building");
            go.transform.SetParent(parent, false);
            float w = 7f + (float)rng.NextDouble() * 6f;
            float d = 8f + (float)rng.NextDouble() * 8f;
            float h = 8f + (float)rng.NextDouble() * (rng.Next(4) == 0 ? 40f : 18f);
            var mat = BuildingMat(rng.Next(100));
            Gfx.MeshPart(go.transform, Gfx.TiledBox(new Vector3(w, h, d), new Vector2(3.2f, 3.4f)), new Vector3(0, h / 2, 0), Vector3.one, mat);
            var roof = Gfx.Lit(Gfx.Hex("#8E8A84"));
            Gfx.Part(go.transform, PrimitiveType.Cube, new Vector3(0, h + 0.4f, 0), new Vector3(w + 0.3f, 0.8f, d + 0.3f), roof);
            if (rng.Next(3) == 0)
                Gfx.Part(go.transform, PrimitiveType.Cube, new Vector3(w * 0.2f, h + 1.4f, -d * 0.2f), new Vector3(2, 2, 2), roof);
            if (h > 30 && rng.Next(2) == 0)
                Gfx.MeshPart(go.transform, Gfx.Cone, new Vector3(0, h + 0.8f, 0), new Vector3(w * 0.7f, 6f, d * 0.7f), mat);
            Gfx.Bake(go);
            return go;
        }

        /// <summary>Flat dusky silhouette block for the middle parallax layer.</summary>
        public static GameObject Silhouette(Transform parent, System.Random rng, Color c)
        {
            var go = new GameObject("Silhouette");
            go.transform.SetParent(parent, false);
            float w = 10 + (float)rng.NextDouble() * 18, h = 20 + (float)rng.NextDouble() * 55, d = 10 + (float)rng.NextDouble() * 10;
            Gfx.MeshPart(go.transform, Gfx.TiledBox(new Vector3(w, h, d), new Vector2(4, 4)), new Vector3(0, h / 2, 0), Vector3.one,
                Gfx.LitTextured(Gfx.WindowTexture, c, 0.1f));
            if (rng.Next(3) == 0) Gfx.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0, h + 6, 0), new Vector3(0.6f, 6, 0.6f), Gfx.Lit(c));
            Gfx.Bake(go);
            return go;
        }

        /// <summary>
        /// Kuwait City skyline: the Kuwait Towers (3 needles, 2 tiled spheres), a Liberation-Tower-like spire,
        /// and several skyscrapers. Built at landmark scale for the far parallax layer.
        /// </summary>
        public static GameObject KuwaitSkyline(Transform parent)
        {
            var custom = TryCustom("environment/Skyline", parent);
            if (custom) return custom;
            var go = new GameObject("KuwaitSkyline");
            go.transform.SetParent(parent, false);
            var t = go.transform;
            var concrete = Gfx.Lit(Gfx.Hex("#E6E1DA"), 0.3f);
            var tiles = Gfx.LitTextured(Gfx.TileDotsTexture, Color.white, 0.75f);
            tiles.mainTextureScale = new Vector2(6, 3);
            var steel = Gfx.Lit(Gfx.Hex("#B5BCC6"), 0.6f);

            // ---- Kuwait Towers (approx. real proportions: 187 m main, 147 m second, 113 m third)
            var towers = new GameObject("KuwaitTowers").transform;
            towers.SetParent(t, false);
            towers.localPosition = new Vector3(-70, 0, 0);
            towers.localScale = Vector3.one * 0.55f;
            Gfx.MeshPart(towers, Gfx.Cone, Vector3.zero, new Vector3(9, 187, 9), concrete);
            Gfx.Part(towers, PrimitiveType.Sphere, new Vector3(0, 82, 0), Vector3.one * 32, tiles);
            Gfx.Part(towers, PrimitiveType.Sphere, new Vector3(0, 123, 0), Vector3.one * 19, tiles);
            Gfx.Part(towers, PrimitiveType.Cylinder, new Vector3(0, 82, 0), new Vector3(33, 0.8f, 33), steel);
            Gfx.MeshPart(towers, Gfx.Cone, new Vector3(28, 0, 6), new Vector3(7, 147, 7), concrete);
            Gfx.Part(towers, PrimitiveType.Sphere, new Vector3(28, 98, 6), Vector3.one * 25, tiles);
            Gfx.MeshPart(towers, Gfx.Cone, new Vector3(16, 0, -14), new Vector3(4, 113, 4), concrete);
            for (int i = 0; i < 6; i++)
                Gfx.Part(towers, PrimitiveType.Sphere, new Vector3(16, 30 + i * 12, -14), Vector3.one * 2.2f, Gfx.Unlit(Gfx.Hex("#FFE9B0")));

            // ---- Liberation-style tower
            var lib = new GameObject("LiberationTower").transform;
            lib.SetParent(t, false);
            lib.localPosition = new Vector3(40, 0, 40);
            Gfx.Part(lib, PrimitiveType.Cylinder, new Vector3(0, 55, 0), new Vector3(9, 55, 9), Gfx.Lit(Gfx.Hex("#CFC7BB")));
            Gfx.Part(lib, PrimitiveType.Cylinder, new Vector3(0, 112, 0), new Vector3(18, 6, 18), Gfx.Lit(Gfx.Hex("#A9A39A")));
            Gfx.MeshPart(lib, Gfx.Cone, new Vector3(0, 118, 0), new Vector3(4, 40, 4), steel);

            // ---- Skyscrapers (incl. a tall carved tower)
            var rng = new System.Random(42);
            var glassTints = new[] { Gfx.Hex("#6F8BA8"), Gfx.Hex("#8EA4B8"), Gfx.Hex("#B8A68F"), Gfx.Hex("#7D97A0") };
            for (int i = 0; i < 14; i++)
            {
                float x = -40 + i * 13 + (float)rng.NextDouble() * 6;
                if (Mathf.Abs(x + 70) < 25) x += 30;
                float h = 50 + (float)rng.NextDouble() * 110;
                float w = 12 + (float)rng.NextDouble() * 10;
                var mat = Gfx.LitTextured(Gfx.WindowTexture, glassTints[rng.Next(glassTints.Length)], 0.5f);
                Gfx.MeshPart(t, Gfx.TiledBox(new Vector3(w, h, w), new Vector2(4, 4)), new Vector3(x, h / 2, 20 + (float)rng.NextDouble() * 50), Vector3.one, mat);
            }
            // Tall carved tower
            var carved = Gfx.LitTextured(Gfx.WindowTexture, Gfx.Hex("#D9D2C5"), 0.4f);
            for (int i = 0; i < 8; i++)
                Gfx.MeshPart(t, Gfx.TiledBox(new Vector3(22 - i * 1.6f, 26, 22 - i * 1.2f), new Vector2(4, 4)),
                    new Vector3(80, 13 + i * 26, 70), Vector3.one, carved, new Vector3(0, i * 7, 0));

            // ---- Gulf water beside the towers
            Gfx.Part(t, PrimitiveType.Cube, new Vector3(-120, -0.5f, -40), new Vector3(220, 1, 500), Gfx.Lit(Gfx.Hex("#3C5B7A"), 0.95f));
            return go;
        }
    }
}

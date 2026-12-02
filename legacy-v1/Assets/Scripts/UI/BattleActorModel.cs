// Runtime-built, faceted miniatures rendered into a transparent UGUI surface.
// Layer 31 is reserved for these isolated portrait stages; no scene assets required.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ElementCorridor
{
    [DisallowMultipleComponent]
    public sealed class BattleActorModel : MonoBehaviour
    {
        const int ModelLayer = 31;
        static int nextStage;
        static int liveStages;
        static readonly Dictionary<Camera, bool> cameraMasks = new Dictionary<Camera, bool>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Material> materials = new List<Material>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Motion> motions = new List<Motion>();
        GameObject stage;
        Transform actor;
        Transform selection;
        Camera portraitCamera;
        RawImage surface;
        RenderTexture texture;
        Material body, shade, light, trim, glow, dark;
        float clock, hit, cast;
        bool frozen, selected, initialized;
        float bodyScale = 1f;
        struct Motion
        {
            public Transform transform;
            public Vector3 position, euler;
            public float bob, sway, phase;
        }

        public static BattleActorModel Create(RectTransform parent, bool player, EnemyFaction faction = EnemyFaction.Dark,
            EnemyRole role = EnemyRole.Minion)
        {
            var go = new GameObject("actor-model", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(BattleActorModel));
            go.transform.SetParent(parent, false);
            var view = go.GetComponent<BattleActorModel>();
            view.surface = go.GetComponent<RawImage>();
            view.surface.raycastTarget = false;
            view.Build(player, faction, role);
            return view;
        }

        void Build(bool player, EnemyFaction faction, EnemyRole role)
        {
            initialized = true;
            liveStages++;
            stage = new GameObject("Battle portrait stage (isolated)");
            stage.layer = ModelLayer;
            // Separation is larger than the cameras' far planes, so portraits cannot see each other.
            stage.transform.position = new Vector3(12000f + (nextStage++ % 512) * 40f, -12000f, 0f);
            actor = new GameObject("miniature").transform;
            actor.SetParent(stage.transform, false);
            actor.localRotation = Quaternion.Euler(0f, -12f, 0f);
            bodyScale = player ? 1f : role == EnemyRole.Boss ? 1.13f : role == EnemyRole.Elite ? 1f : 0.84f;
            actor.localScale = Vector3.one * bodyScale;
            Color color = player ? new Color(0.19f, 0.37f, 0.53f) : EnemyMeta.FactionColor(faction);
            body = Mat(Color.Lerp(color, new Color(0.19f, 0.22f, 0.29f), 0.25f));
            shade = Mat(Color.Lerp(color, new Color(0.055f, 0.07f, 0.12f), 0.60f));
            light = Mat(Color.Lerp(color, Color.white, 0.36f));
            trim = Mat(new Color(0.78f, 0.59f, 0.30f));
            glow = Mat(player ? new Color(0.46f, 0.93f, 1f) : Color.Lerp(color, Color.white, 0.58f));
            dark = Mat(new Color(0.065f, 0.08f, 0.13f));
            if (player) BuildMage();
            else
            {
                switch (faction)
                {
                    case EnemyFaction.Fire: BuildFire(); break;
                    case EnemyFaction.Water: BuildWater(); break;
                    case EnemyFaction.Thunder: BuildThunder(); break;
                    case EnemyFaction.Wind: BuildWind(); break;
                    case EnemyFaction.Rock: BuildRock(); break;
                    default: BuildDark(); break;
                }
                if (role != EnemyRole.Minion) BuildRegalia(role == EnemyRole.Boss);
            }
            selection = Part("target rune", Ring(0.66f, 0.60f, 36), glow, new Vector3(0, 0.045f, 0), Vector3.one);
            selection.gameObject.SetActive(false);
            var cameraObject = new GameObject("portrait camera", typeof(Camera));
            cameraObject.transform.SetParent(stage.transform, false);
            cameraObject.layer = ModelLayer;
            portraitCamera = cameraObject.GetComponent<Camera>();
            cameraObject.transform.localPosition = new Vector3(0, 1.5f, -6f);
            cameraObject.transform.LookAt(stage.transform.position + new Vector3(0, 1.1f, 0));
            portraitCamera.orthographic = true;
            portraitCamera.orthographicSize = 1.44f;
            portraitCamera.nearClipPlane = 0.1f;
            portraitCamera.farClipPlane = 12f;
            portraitCamera.clearFlags = CameraClearFlags.SolidColor;
            portraitCamera.backgroundColor = Color.clear;
            portraitCamera.cullingMask = 1 << ModelLayer;
            portraitCamera.allowHDR = false;
            portraitCamera.allowMSAA = false;
            portraitCamera.useOcclusionCulling = false;
            portraitCamera.depth = -100f;
            portraitCamera.depthTextureMode = DepthTextureMode.None;
            texture = new RenderTexture(384, 384, 16, RenderTextureFormat.ARGB32)
            {
                name = "Battle actor transparent portrait", antiAliasing = 1,
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            texture.Create();
            portraitCamera.targetTexture = texture;
            surface.texture = texture;
            ExcludeWorldCameras();
        }

        static void ExcludeWorldCameras()
        {
            foreach (var cam in Camera.allCameras)
            {
                if (cam == null || cam.gameObject.layer == ModelLayer) continue;
                if (!cameraMasks.ContainsKey(cam)) cameraMasks.Add(cam, (cam.cullingMask & (1 << ModelLayer)) != 0);
                cam.cullingMask &= ~(1 << ModelLayer);
            }
        }

        Material Mat(Color color)
        {
            // Prefer pipeline-native unlit: lighting is baked into the flat face palette.
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Unlit/Color");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Sprites/Default");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Hidden/Internal-Colored");
            var material = new Material(shader) { name = "Miniature facet", hideFlags = HideFlags.DontSave };
            SetColor(material, color);
            materials.Add(material); colors.Add(color);
            return material;
        }

        static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        Transform Part(string name, Mesh mesh, Material material, Vector3 pos, Vector3 scale, Vector3 angles = default(Vector3))
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = ModelLayer;
            go.transform.SetParent(actor, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(angles);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            // Slightly lighter/darker adjacent faces give genuinely faceted geometry depth without scene lights.
            renderer.sharedMaterials = new[] { material, material == body ? shade : material, material == body ? light : material };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        Transform Solid(string name, Vector3 pos, Vector3 scale, Material material, int sides = 6, float top = 0.65f, Vector3 angles = default(Vector3))
        {
            return Part(name, Form(sides, top, false), material, pos, scale, angles);
        }
        Transform Gem(string name, Vector3 pos, Vector3 scale, Material material, Vector3 angles = default(Vector3))
        {
            return Part(name, Form(5, 0, true), material, pos, scale, angles);
        }
        void Animate(Transform t, float bob, float sway, float phase)
        {
            motions.Add(new Motion { transform = t, position = t.localPosition, euler = t.localEulerAngles, bob = bob, sway = sway, phase = phase });
        }
        void Eyes(float y, float width = 0.15f, float z = -0.27f)
        {
            for (int s = -1; s <= 1; s += 2)
                Gem("eye", new Vector3(s * width, y, z), new Vector3(0.075f, 0.10f, 0.035f), glow, new Vector3(0, 0, s * 18));
        }
        void Arms(float y, float spread = 0.48f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Solid("arm", new Vector3(s * spread, y, 0), new Vector3(0.24f, 0.57f, 0.29f), shade, 5, 0.8f, new Vector3(0, 0, s * 16));
                Animate(Gem("floating gauntlet", new Vector3(s * (spread + 0.09f), y - 0.32f, -0.12f), new Vector3(0.26f, 0.31f, 0.28f), light), 0.04f, 7, s * 1.7f);
            }
        }
        void Feet(float spread = 0.23f)
        {
            for (int s = -1; s <= 1; s += 2)
                Solid("boot", new Vector3(s * spread, 0.18f, -0.08f), new Vector3(0.33f, 0.34f, 0.48f), shade, 5, 0.85f);
        }

        void BuildMage()
        {
            Feet();
            Solid("long layered cloak", new Vector3(0, 0.76f, 0.13f), new Vector3(0.99f, 1.18f, 0.72f), body, 7, 0.45f);
            Solid("cloak hem", new Vector3(0, 0.22f, 0.13f), new Vector3(1.01f, 0.10f, 0.73f), trim, 7, 0.98f);
            Solid("fitted tunic", new Vector3(0, 1.15f, -0.13f), new Vector3(0.51f, 0.67f, 0.39f), dark, 6, 1.15f);
            Solid("belt", new Vector3(0, 0.90f, -0.14f), new Vector3(0.56f, 0.10f, 0.44f), trim, 6, 1f);
            var head = Solid("hood", new Vector3(0, 1.67f, 0), new Vector3(0.67f, 0.64f, 0.59f), body, 7, 0.62f);
            Animate(head, 0.018f, 2f, 0);
            Solid("shadow inside hood", new Vector3(0, 1.65f, -0.28f), new Vector3(0.43f, 0.34f, 0.08f), dark, 6, 0.8f);
            Eyes(1.66f, 0.10f, -0.34f);
            Arms(1.16f, 0.37f);
            Solid("staff shaft", new Vector3(0.72f, 1.03f, -0.14f), new Vector3(0.065f, 1.95f, 0.065f), trim, 6, 1f, new Vector3(0, 0, -6));
            Solid("staff crown", new Vector3(0.81f, 1.93f, -0.14f), new Vector3(0.30f, 0.13f, 0.28f), trim, 5, 1.2f);
            Animate(Gem("staff crystal", new Vector3(0.82f, 2.15f, -0.14f), new Vector3(0.27f, 0.45f, 0.27f), glow), 0.045f, 12, 0.6f);
            Gem("cloak brooch", new Vector3(0, 1.36f, -0.39f), new Vector3(0.15f, 0.22f, 0.10f), glow);
        }
        void BuildFire()
        {
            Feet(0.25f);
            Solid("obsidian cuirass", new Vector3(0, 0.91f, 0), new Vector3(0.90f, 1.02f, 0.60f), body, 5, 0.72f);
            Gem("furnace heart", new Vector3(0, 1.02f, -0.34f), new Vector3(0.30f, 0.52f, 0.15f), glow);
            Arms(1.02f);
            Animate(Solid("ember mask", new Vector3(0, 1.65f, 0), new Vector3(0.56f, 0.55f, 0.50f), shade, 5, 0.82f), 0.025f, 3, 0);
            Eyes(1.66f);
            for (int s = -1; s <= 1; s += 2)
            {
                Gem("swept flame horn", new Vector3(s * 0.30f, 1.98f, 0.03f), new Vector3(0.24f, 0.69f, 0.22f), light, new Vector3(0, 0, -s * 25));
                Animate(Gem("floating ember", new Vector3(s * 0.60f, 1.50f, 0.03f), new Vector3(0.14f, 0.30f, 0.14f), glow), 0.10f, 18, s * 1.3f);
            }
        }
        void BuildWater()
        {
            Solid("tide robe", new Vector3(0, 0.73f, 0), new Vector3(0.78f, 1.05f, 0.57f), body, 7, 0.58f);
            Solid("pearl collar", new Vector3(0, 1.32f, 0), new Vector3(0.79f, 0.18f, 0.57f), trim, 7, 0.66f);
            Animate(Gem("droplet head", new Vector3(0, 1.70f, 0), new Vector3(0.58f, 0.83f, 0.50f), light), 0.055f, 5, 0);
            Eyes(1.70f, 0.12f);
            for (int s = -1; s <= 1; s += 2)
            {
                Animate(Gem("flowing fin", new Vector3(s * 0.54f, 1.05f, 0.08f), new Vector3(0.30f, 1.18f, 0.26f), body, new Vector3(0, 0, -s * 28)), 0.06f, 8, s);
                Animate(Gem("water pearl", new Vector3(s * 0.68f, 0.66f, -0.14f), new Vector3(0.18f, 0.23f, 0.18f), glow), 0.11f, 10, s * 2);
            }
            Gem("tide crest", new Vector3(0, 2.13f, 0.05f), new Vector3(0.26f, 0.54f, 0.18f), glow, new Vector3(0, 0, -18));
        }
        void BuildThunder()
        {
            Feet(0.27f);
            Solid("storm carapace", new Vector3(0, 0.96f, 0), new Vector3(0.69f, 1.13f, 0.48f), shade, 4, 1.25f);
            Gem("lightning core", new Vector3(0, 1.12f, -0.30f), new Vector3(0.28f, 0.63f, 0.16f), glow, new Vector3(0, 0, -15));
            Solid("pointed helm", new Vector3(0, 1.69f, 0), new Vector3(0.50f, 0.52f, 0.43f), body, 4, 0.65f);
            Eyes(1.72f, 0.12f, -0.25f);
            for (int s = -1; s <= 1; s += 2)
            {
                Animate(Gem("blade pauldron", new Vector3(s * 0.55f, 1.36f, 0), new Vector3(0.31f, 0.88f, 0.30f), light, new Vector3(0, 0, -s * 43)), 0.025f, 4, s);
                Gem("antenna", new Vector3(s * 0.20f, 2.02f, 0), new Vector3(0.12f, 0.62f, 0.13f), glow, new Vector3(0, 0, -s * 20));
                Animate(Gem("charged claw", new Vector3(s * 0.55f, 0.75f, -0.10f), new Vector3(0.23f, 0.51f, 0.24f), body), 0.045f, 8, s);
            }
        }
        void BuildWind()
        {
            Animate(Gem("spiralling body", new Vector3(0, 0.87f, 0), new Vector3(0.58f, 1.20f, 0.43f), body, new Vector3(0, 0, -12)), 0.06f, 6, 0);
            Solid("owl hood", new Vector3(0, 1.66f, -0.02f), new Vector3(0.54f, 0.50f, 0.43f), shade, 5, 1.1f);
            Eyes(1.68f, 0.12f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                    Animate(Gem("feather blade", new Vector3(s * (0.39f + i * 0.16f), 1.30f - i * 0.12f, i * 0.07f), new Vector3(0.23f, 0.89f - i * 0.10f, 0.14f), i == 1 ? light : body, new Vector3(0, 0, -s * (36 + i * 9))), 0.035f, 8, i * 0.6f + s);
                Gem("ear tuft", new Vector3(s * 0.23f, 1.98f, 0), new Vector3(0.19f, 0.46f, 0.15f), light, new Vector3(0, 0, -s * 30));
            }
            Animate(Gem("tail crystal", new Vector3(0, 0.30f, 0), new Vector3(0.19f, 0.48f, 0.18f), glow), 0.08f, 9, 2);
        }
        void BuildRock()
        {
            Feet(0.35f);
            Solid("massive stone trunk", new Vector3(0, 0.83f, 0), new Vector3(1.13f, 1.06f, 0.79f), body, 5, 0.86f);
            Solid("stone brow", new Vector3(0, 1.57f, -0.04f), new Vector3(0.68f, 0.53f, 0.58f), shade, 5, 0.9f);
            Eyes(1.58f, 0.16f, -0.35f);
            Gem("geode heart", new Vector3(0, 1.01f, -0.44f), new Vector3(0.28f, 0.39f, 0.16f), glow);
            for (int s = -1; s <= 1; s += 2)
            {
                Solid("boulder shoulder", new Vector3(s * 0.62f, 1.18f, 0), new Vector3(0.54f, 0.63f, 0.60f), light, 5, 0.7f, new Vector3(0, 0, s * 14));
                Animate(Solid("separate stone fist", new Vector3(s * 0.70f, 0.57f, -0.13f), new Vector3(0.48f, 0.51f, 0.53f), body, 5, 0.82f), 0.025f, 4, s);
                Gem("back crystal", new Vector3(s * 0.33f, 1.77f, 0.18f), new Vector3(0.32f, 0.68f, 0.29f), light, new Vector3(0, 0, -s * 23));
            }
        }
        void BuildDark()
        {
            Solid("floating shroud", new Vector3(0, 0.88f, 0), new Vector3(0.82f, 1.22f, 0.57f), shade, 7, 0.55f);
            Solid("high cowl", new Vector3(0, 1.67f, 0.04f), new Vector3(0.66f, 0.68f, 0.53f), body, 5, 0.45f);
            Solid("void face", new Vector3(0, 1.63f, -0.27f), new Vector3(0.42f, 0.38f, 0.05f), dark, 5, 0.9f);
            Eyes(1.68f, 0.11f, -0.31f);
            Arms(1.18f, 0.39f);
            Gem("soul pendant", new Vector3(0, 1.17f, -0.34f), new Vector3(0.20f, 0.33f, 0.12f), glow);
            for (int s = -1; s <= 1; s += 2)
            {
                Animate(Gem("orbiting void shard", new Vector3(s * 0.65f, 1.67f, 0.05f), new Vector3(0.21f, 0.65f, 0.21f), light, new Vector3(0, 0, -s * 23)), 0.11f, 14, s * 1.6f);
                Gem("torn cloak point", new Vector3(s * 0.25f, 0.25f, 0), new Vector3(0.22f, 0.54f, 0.23f), body, new Vector3(0, 0, s * 10));
            }
        }
        void BuildRegalia(bool boss)
        {
            Solid("rank gorget", new Vector3(0, 1.36f, 0), new Vector3(0.76f, 0.13f, 0.62f), trim, 6, 1f);
            for (int s = -1; s <= 1; s += 2)
                Gem("rank shoulder crest", new Vector3(s * 0.52f, 1.50f, 0.12f), new Vector3(0.19f, boss ? 0.57f : 0.34f, 0.22f), trim, new Vector3(0, 0, -s * 28));
            if (!boss) return;
            for (int i = -1; i <= 1; i++)
                Animate(Gem("sovereign crown shard", new Vector3(i * 0.25f, 2.13f + (i == 0 ? 0.08f : 0), 0.13f), new Vector3(0.14f, 0.36f, 0.16f), trim), 0.022f, 3f, i);
        }

        // All triangle vertices are distinct: recalculated normals retain hard low-poly edges.
        Mesh Form(int sides, float top, bool crystal)
        {
            var vertices = new List<Vector3>();
            var groups = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p = new Vector3(Mathf.Cos(a) * .5f, crystal ? 0 : -.5f, Mathf.Sin(a) * .5f);
                Vector3 q = new Vector3(Mathf.Cos(b) * .5f, crystal ? 0 : -.5f, Mathf.Sin(b) * .5f);
                Vector3 r = crystal ? new Vector3(0, .5f, 0) : new Vector3(p.x * top, .5f, p.z * top);
                Vector3 s = crystal ? r : new Vector3(q.x * top, .5f, q.z * top);
                if (crystal) Triangle(vertices, groups[i % 3], p, r, q);
                else
                {
                    Triangle(vertices, groups[i % 3], p, r, q);
                    Triangle(vertices, groups[i % 3], q, r, s);
                }
                Triangle(vertices, groups[(i + 1) % 3], crystal ? new Vector3(0, -.5f, 0) : new Vector3(0, -.5f, 0), p, q);
                if (!crystal) Triangle(vertices, groups[2], new Vector3(0, .5f, 0), s, r);
            }
            var mesh = new Mesh { name = "Flat miniature geometry", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices); mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(groups[i], i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
            return mesh;
        }
        static void Triangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c);
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }
        Mesh Ring(float outer, float inner, int segments)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments, b = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                Triangle(vertices, triangles, p * outer, p * inner, q * outer);
                Triangle(vertices, triangles, q * outer, p * inner, q * inner);
            }
            var mesh = new Mesh { name = "Selection ground rune", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
            return mesh;
        }

        public void PlayHit() { hit = 1f; }
        public void PlayCast() { cast = 1f; }
        public void SetFrozen(bool value) { frozen = value; }
        public void SetSelected(bool value)
        {
            selected = value;
            if (selection != null) selection.gameObject.SetActive(value);
        }
        public void SetVisible(bool value)
        {
            if (stage != null) stage.SetActive(value && isActiveAndEnabled);
            if (surface != null) surface.enabled = value;
        }
        void Update()
        {
            if (actor == null) return;
            clock += Time.deltaTime * (frozen ? 0f : 1f);
            hit = Mathf.MoveTowards(hit, 0, Time.deltaTime * 5.5f);
            cast = Mathf.MoveTowards(cast, 0, Time.deltaTime * 3.8f);
            float recoil = Mathf.Sin(hit * Mathf.PI) * hit;
            actor.localPosition = new Vector3(Mathf.Sin(hit * 31f) * hit * .07f, Mathf.Sin(clock * 1.8f) * .017f, recoil * .08f - Mathf.Sin(cast * Mathf.PI) * .13f);
            actor.localRotation = Quaternion.Euler(-recoil * 8f, -12f + Mathf.Sin(clock * .8f) * 3f, -recoil * 5f);
            actor.localScale = Vector3.one * bodyScale * (1f + Mathf.Sin(cast * Mathf.PI) * .035f);
            foreach (var motion in motions)
            {
                motion.transform.localPosition = motion.position + Vector3.up * (Mathf.Sin(clock * 2.1f + motion.phase) * motion.bob + Mathf.Sin(cast * Mathf.PI) * motion.bob * 2f);
                motion.transform.localRotation = Quaternion.Euler(motion.euler + new Vector3(0, Mathf.Sin(clock * 1.5f + motion.phase) * motion.sway, Mathf.Sin(clock * 1.8f + motion.phase) * motion.sway * .35f));
            }
            for (int i = 0; i < materials.Count; i++)
            {
                Color color = frozen ? Color.Lerp(colors[i], new Color(.46f, .79f, 1f), .52f) : colors[i];
                SetColor(materials[i], Color.Lerp(color, Color.white, hit * .78f));
            }
            if (selected && selection != null)
                selection.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * .045f);
        }
        void OnEnable() { if (stage != null) stage.SetActive(true); }
        void OnDisable() { if (stage != null) stage.SetActive(false); }
        void OnDestroy()
        {
            if (portraitCamera != null) portraitCamera.targetTexture = null;
            if (surface != null) surface.texture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (stage != null) Destroy(stage);
            foreach (var mesh in meshes) if (mesh != null) Destroy(mesh);
            foreach (var material in materials) if (material != null) Destroy(material);
            if (!initialized || --liveStages > 0) return;
            foreach (var pair in cameraMasks)
                if (pair.Key != null && pair.Value) pair.Key.cullingMask |= 1 << ModelLayer;
            cameraMasks.Clear();
        }
    }
}

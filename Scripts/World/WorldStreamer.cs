using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace OpenWorld
{
    /// <summary>
    /// Бесконечный мир. Следит за игроком, создаёт чанки вокруг него
    /// и удаляет те, что остались далеко позади.
    /// </summary>
    public class WorldStreamer : MonoBehaviour
    {
        public const int PaletteSize = 16;
        public static WorldStreamer Instance { get; private set; }

        [Header("Что отслеживать")]
        public Transform target;

        [Header("Мир")]
        public int seed = 12345;
        public bool randomSeed = false;

        [Header("Дальность видимости (в чанках по 64 м)")]
        [Range(2, 12)] public int viewRadius = 6;
        [Tooltip("Сколько миллисекунд за кадр можно тратить на создание чанков")]
        public float frameBudgetMs = 6f;

        [Header("Объекты")]
        [Range(0f, 1f)] public float treeDensity = 1f;
        public bool treeColliders = true;
        public bool buildingColliders = true;

        [Header("Материалы (создаются меню Tools > Open World)")]
        public Material terrainMaterial;
        public Material propsMaterial;
        public Material waterMaterial;

        [Header("Атмосфера")]
        public bool applyFogAndCamera = true;
        public Color fogColor = new Color(0.72f, 0.8f, 0.88f);

        readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        readonly List<Vector2Int> queue = new List<Vector2Int>();
        Vector2Int lastCenter = new Vector2Int(int.MinValue, int.MinValue);
        Texture2D palette;
        Material propsInstance;
        Transform water;
        CharacterController targetController;

        public Material PropsMaterialInstance => propsInstance;
        public int LoadedChunks => chunks.Count;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            if (randomSeed) seed = Random.Range(0, int.MaxValue);
            WorldNoise.Init(seed);
            Debug.Log("[OpenWorld] seed = " + seed);

            BuildPalette();
            CreateWater();

            if (target == null)
            {
                Debug.LogError("[OpenWorld] WorldStreamer: не указан Target (игрок).");
                enabled = false;
                return;
            }
            targetController = target.GetComponent<CharacterController>();

            // Ставим игрока на сушу и сразу строим ближние чанки, чтобы он не падал.
            Vector3 spawn = FindSpawn();
            Teleport(spawn + Vector3.up * 1.5f);

            Vector2Int c = ChunkOf(target.position);
            for (int dx = -2; dx <= 2; dx++)
                for (int dz = -2; dz <= 2; dz++)
                    EnsureChunk(new Vector2Int(c.x + dx, c.y + dz));

            if (applyFogAndCamera)
            {
                float far = (viewRadius + 0.5f) * ChunkBuilder.Size;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogStartDistance = far * 0.45f;
                RenderSettings.fogEndDistance = far * 0.95f;
                if (Camera.main != null) Camera.main.farClipPlane = far * 1.1f;
            }
        }

        void Update()
        {
            if (target == null) return;

            Vector2Int center = ChunkOf(target.position);
            if (center != lastCenter)
            {
                lastCenter = center;
                RefreshChunks(center);
            }

            // Строим очередь чанков, не превышая бюджет времени кадра.
            var sw = Stopwatch.StartNew();
            while (queue.Count > 0)
            {
                Vector2Int next = queue[0];
                queue.RemoveAt(0);
                EnsureChunk(next);
                if (sw.Elapsed.TotalMilliseconds > frameBudgetMs) break;
            }

            // Чанк под игроком должен быть всегда.
            EnsureChunk(center);
            KeepAboveGround();

            if (water != null)
            {
                float snap = ChunkBuilder.Size;
                Vector3 p = target.position;
                water.position = new Vector3(Mathf.Round(p.x / snap) * snap, WorldNoise.WaterLevel, Mathf.Round(p.z / snap) * snap);
            }
        }

        // ---------- Чанки ----------

        public static Vector2Int ChunkOf(Vector3 p)
        {
            return new Vector2Int(Mathf.FloorToInt(p.x / ChunkBuilder.Size), Mathf.FloorToInt(p.z / ChunkBuilder.Size));
        }

        void EnsureChunk(Vector2Int c)
        {
            if (chunks.ContainsKey(c)) return;
            chunks[c] = ChunkBuilder.Build(c, this, transform);
        }

        void RefreshChunks(Vector2Int center)
        {
            queue.Clear();
            int r = viewRadius;
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    if (dx * dx + dz * dz > r * r + r) continue;
                    var c = new Vector2Int(center.x + dx, center.y + dz);
                    if (!chunks.ContainsKey(c)) queue.Add(c);
                }
            }
            queue.Sort((a, b) => SqrDist(a, center).CompareTo(SqrDist(b, center)));

            // Удаляем далёкие чанки.
            var toRemove = new List<Vector2Int>();
            float maxD = (r + 1.5f) * (r + 1.5f);
            foreach (var kv in chunks)
                if (SqrDist(kv.Key, center) > maxD) toRemove.Add(kv.Key);
            foreach (var key in toRemove)
            {
                chunks[key].Destroy();
                chunks.Remove(key);
            }
        }

        static int SqrDist(Vector2Int a, Vector2Int b)
        {
            int dx = a.x - b.x, dz = a.y - b.y;
            return dx * dx + dz * dz;
        }

        // ---------- Материалы ----------

        public Material CreateTerrainMaterial(Texture2D tex)
        {
            Material m = terrainMaterial != null ? new Material(terrainMaterial) : new Material(FallbackShader());
            SetMainTexture(m, tex);
            return m;
        }

        static Shader FallbackShader()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            return sh;
        }

        static void SetMainTexture(Material m, Texture tex)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        static Color32 P(int r, int g, int b)
        {
            return new Color32((byte)r, (byte)g, (byte)b, 255);
        }

        void BuildPalette()
        {
            Color32[] colors =
            {
                P(95, 68, 45),     // 0 ствол
                P(52, 110, 52),    // 1 листва
                P(40, 92, 60),     // 2 листва тёмная
                P(190, 188, 180),  // 3 бетон
                P(214, 196, 160),  // 4 бежевый
                P(156, 84, 68),    // 5 кирпич
                P(235, 235, 232),  // 6 белый
                P(120, 135, 150),  // 7 серо-синий
                P(222, 200, 120),  // 8 песочный
                P(95, 98, 104),    // 9 тёмно-серый
                P(150, 185, 185),  // 10 бирюзовый
                P(70, 70, 74),     // 11 крыша
                P(40, 58, 80),     // 12 окна тёмные
                P(110, 150, 185),  // 13 окна светлые
                P(115, 112, 108),  // 14 камень
                P(170, 200, 120),  // 15 светло-зелёный
            };
            palette = new Texture2D(PaletteSize, 1, TextureFormat.RGBA32, false);
            palette.filterMode = FilterMode.Point;
            palette.wrapMode = TextureWrapMode.Clamp;
            palette.SetPixels32(colors);
            palette.Apply(false, true);

            propsInstance = propsMaterial != null ? new Material(propsMaterial) : new Material(FallbackShader());
            SetMainTexture(propsInstance, palette);
        }

        void CreateWater()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Water";
            go.transform.SetParent(transform, false);
            Destroy(go.GetComponent<Collider>());
            float size = (viewRadius + 3) * ChunkBuilder.Size * 2f;
            go.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
            var r = go.GetComponent<MeshRenderer>();
            if (waterMaterial != null)
            {
                r.sharedMaterial = waterMaterial;
            }
            else
            {
                var m = new Material(FallbackShader());
                m.color = new Color(0.12f, 0.38f, 0.5f);
                r.sharedMaterial = m;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            water = go.transform;
        }

        // ---------- Игрок ----------

        Vector3 FindSpawn()
        {
            for (int i = 0; i < 600; i++)
            {
                float radius = i * 12f;
                float angle = i * 2.39996f; // золотой угол: точки расходятся спиралью
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;
                float h = WorldNoise.Height(x, z);
                if (h < 3f || h > 40f) continue;
                // Ровное место.
                float dx = WorldNoise.Height(x + 3f, z) - WorldNoise.Height(x - 3f, z);
                float dz = WorldNoise.Height(x, z + 3f) - WorldNoise.Height(x, z - 3f);
                if (Mathf.Abs(dx) + Mathf.Abs(dz) > 2f) continue;
                return new Vector3(x, h, z);
            }
            return new Vector3(0f, 10f, 0f);
        }

        void Teleport(Vector3 pos)
        {
            if (targetController != null) targetController.enabled = false;
            target.position = pos;
            if (targetController != null) targetController.enabled = true;
        }

        // Страховка: если игрок вдруг провалился под землю, поднимаем его обратно.
        void KeepAboveGround()
        {
            Vector3 p = target.position;
            float ground = WorldNoise.Height(p.x, p.z);
            if (p.y < ground - 10f) Teleport(new Vector3(p.x, ground + 2f, p.z));
        }

        void OnDestroy()
        {
            foreach (var kv in chunks) kv.Value.Destroy();
            chunks.Clear();
            if (palette != null) Destroy(palette);
            if (propsInstance != null) Destroy(propsInstance);
        }
    }
}

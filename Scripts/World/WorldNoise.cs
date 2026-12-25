using System.Collections.Generic;
using UnityEngine;

namespace OpenWorld
{
    /// <summary>Информация об одном городе.</summary>
    public struct City
    {
        public bool exists;
        public float x, z;     // центр города в мировых координатах
        public float radius;   // радиус города
        public float height;   // высота плоской площадки под городом
    }

    /// <summary>
    /// Вся математика мира: высота рельефа, моря, озёра, реки, горы, города, биомы.
    /// Всё считается ТОЛЬКО из мировых координат и seed, поэтому мир бесконечный и
    /// всегда одинаковый для одного и того же seed.
    /// </summary>
    public static class WorldNoise
    {
        public const float WaterLevel = 0f;

        // Сетка городов: в каждой ячейке 700x700 м может быть один город.
        public const float CityCell = 700f;
        // Размер квартала и дорог (метры).
        public const float Block = 48f;
        public const float Road = 10f;
        public const float LotSize = 17f;

        public static int Seed { get; private set; }

        static float ox, oz;
        static readonly Dictionary<long, City> cityCache = new Dictionary<long, City>();

        public static void Init(int seed)
        {
            Seed = seed;
            var r = new System.Random(seed);
            ox = (float)(r.NextDouble() * 20000.0 - 10000.0);
            oz = (float)(r.NextDouble() * 20000.0 - 10000.0);
            cityCache.Clear();
        }

        // ---------- Вспомогательные функции ----------

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static uint Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177 + Seed * 362437);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                h *= 2246822519u;
                return h ^ (h >> 15);
            }
        }

        /// <summary>Псевдослучайное число 0..1, одинаковое для одинаковых аргументов.</summary>
        public static float Hash01(int x, int y, int salt)
        {
            return (Hash(x, y, salt) & 0xFFFFFF) / 16777216f;
        }

        // Симплекс-шум из пакета Unity.Mathematics, значения -1..1.
        static float N(float x, float z, float freq, float off)
        {
            return Unity.Mathematics.noise.snoise(
                new Unity.Mathematics.float2((x + ox) * freq + off, (z + oz) * freq + off));
        }

        static float Fbm(float x, float z, float freq, int octaves)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += N(x, z, freq, i * 37.7f) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / norm;
        }

        // ---------- Рельеф ----------

        /// <summary>Высота рельефа без городов: море, берега, равнины, озёра, реки, горы.</summary>
        public static float RawHeight(float x, float z)
        {
            // Материки: большие области суши и моря.
            float continent = Fbm(x, z, 0.0009f, 2);
            float h = continent * 45f + 12f;

            // Холмы: чем дальше от моря, тем холмистее.
            float hills = Fbm(x, z, 0.006f, 3);
            h += hills * (4f + 14f * Smooth(5f, 40f, h));

            // Горы: хребты там, где маска гор высокая и это суша.
            float mountainMask = Smooth(0.3f, 0.75f, N(x, z, 0.0005f, 300f));
            if (mountainMask > 0f && h > 0f)
            {
                float ridged = 1f - Mathf.Abs(N(x, z, 0.003f, 500f));
                h += mountainMask * ridged * ridged * 110f * Smooth(0f, 15f, h);
            }

            // Низменности: тут появляются озёра и реки.
            float low = 1f - Smooth(6f, 28f, h);
            if (low > 0f)
            {
                // Озёра: впадины в низинах, заполняются водой (вода на уровне 0).
                float lake = Smooth(0.55f, 0.72f, N(x, z, 0.004f, 700f)) * low;
                if (lake > 0f) h = Mathf.Lerp(h, WaterLevel - 6f, lake);

                // Реки: линии вдоль нулевой изолинии шума, не везде.
                float riverZone = Smooth(-0.15f, 0.1f, N(x, z, 0.0017f, 800f));
                if (riverZone > 0f)
                {
                    float r = Mathf.Abs(N(x, z, 0.0010f, 900f));
                    float river = (1f - Smooth(0.006f, 0.035f, r)) * low * riverZone;
                    if (river > 0f) h = Mathf.Lerp(h, WaterLevel - 4f, river);
                }
            }

            return h;
        }

        // ---------- Города ----------

        static long Key(int ix, int iz)
        {
            return ((long)ix << 32) ^ (uint)iz;
        }

        public static City GetCity(int ix, int iz)
        {
            long key = Key(ix, iz);
            if (cityCache.TryGetValue(key, out City cached)) return cached;

            City c = default;
            if (Hash01(ix, iz, 1) < 0.6f)
            {
                float cx = (ix + 0.2f + 0.6f * Hash01(ix, iz, 2)) * CityCell;
                float cz = (iz + 0.2f + 0.6f * Hash01(ix, iz, 3)) * CityCell;
                float h = RawHeight(cx, cz);
                // Город строим только на нормальной суше, не в воде и не в горах.
                if (h > 4f && h < 30f)
                {
                    c.exists = true;
                    c.x = cx;
                    c.z = cz;
                    c.radius = 150f + 100f * Hash01(ix, iz, 4);
                    c.height = h;
                }
            }
            cityCache[key] = c;
            return c;
        }

        /// <summary>Насколько точка находится под влиянием города: 1 - внутри плоской площадки, 0 - вне города.</summary>
        public static float CityBlend(float x, float z, out City best)
        {
            int cx = Mathf.FloorToInt(x / CityCell);
            int cz = Mathf.FloorToInt(z / CityCell);
            float bb = 0f;
            best = default;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    City c = GetCity(cx + dx, cz + dz);
                    if (!c.exists) continue;
                    float ddx = x - c.x, ddz = z - c.z;
                    float d = Mathf.Sqrt(ddx * ddx + ddz * ddz);
                    if (d > c.radius * 1.15f) continue;
                    float b = 1f - Smooth(c.radius * 0.85f, c.radius * 1.15f, d);
                    if (b > bb) { bb = b; best = c; }
                }
            }
            return bb;
        }

        /// <summary>Итоговая высота рельефа с учётом городов.</summary>
        public static float Height(float x, float z)
        {
            float h = RawHeight(x, z);
            float b = CityBlend(x, z, out City c);
            if (b > 0f) h = Mathf.Lerp(h, c.height, b);
            return h;
        }

        /// <summary>Города, которые пересекают прямоугольник (нужно для постройки чанка).</summary>
        public static List<City> CitiesNear(float minX, float minZ, float maxX, float maxZ)
        {
            var list = new List<City>();
            int x0 = Mathf.FloorToInt((minX - 300f) / CityCell);
            int x1 = Mathf.FloorToInt((maxX + 300f) / CityCell);
            int z0 = Mathf.FloorToInt((minZ - 300f) / CityCell);
            int z1 = Mathf.FloorToInt((maxZ + 300f) / CityCell);
            for (int ix = x0; ix <= x1; ix++)
            {
                for (int iz = z0; iz <= z1; iz++)
                {
                    City c = GetCity(ix, iz);
                    if (!c.exists) continue;
                    if (c.x + c.radius * 1.2f < minX || c.x - c.radius * 1.2f > maxX) continue;
                    if (c.z + c.radius * 1.2f < minZ || c.z - c.radius * 1.2f > maxZ) continue;
                    list.Add(c);
                }
            }
            return list;
        }

        // ---------- Биомы ----------

        public static void Biome(float x, float z, out float forest, out float farm, out float dry)
        {
            forest = N(x, z, 0.0038f, 1500f) + 0.25f * N(x, z, 0.02f, 1600f);
            farm = N(x, z, 0.0021f, 1700f);
            dry = N(x, z, 0.0013f, 1900f);
        }

        // ---------- Цвета поверхности ----------

        static Color C(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }

        static readonly Color seabed = new Color(0.62f, 0.58f, 0.42f);
        static readonly Color sand = new Color(0.84f, 0.77f, 0.55f);
        static readonly Color grass = new Color(0.37f, 0.55f, 0.25f);
        static readonly Color forestFloor = new Color(0.24f, 0.39f, 0.2f);
        static readonly Color rock = new Color(0.46f, 0.45f, 0.43f);
        static readonly Color snow = new Color(0.95f, 0.96f, 0.98f);
        static readonly Color desert = new Color(0.9f, 0.8f, 0.55f);
        static readonly Color asphalt = new Color(0.17f, 0.17f, 0.18f);
        static readonly Color sidewalk = new Color(0.65f, 0.65f, 0.63f);
        static readonly Color lotGround = new Color(0.45f, 0.45f, 0.44f);
        static readonly Color parkGreen = new Color(0.3f, 0.55f, 0.28f);
        static readonly Color roadLine = new Color(0.9f, 0.82f, 0.3f);

        static readonly Color[] fieldColors =
        {
            new Color(0.82f, 0.7f, 0.3f),   // пшеница
            new Color(0.45f, 0.62f, 0.25f), // зелёная культура
            new Color(0.48f, 0.34f, 0.22f), // вспаханное поле
            new Color(0.62f, 0.72f, 0.3f),  // молодые посевы
            new Color(0.7f, 0.55f, 0.28f),  // сухая трава
        };

        public static bool LotIsPark(int lotX, int lotZ)
        {
            return Hash01(lotX, lotZ, 21) < 0.15f;
        }

        /// <summary>Цвет земли внутри города: асфальт, разметка, тротуары, кварталы.</summary>
        static Color UrbanColor(float x, float z)
        {
            float lx = Mathf.Repeat(x, Block);
            float lz = Mathf.Repeat(z, Block);
            bool roadX = lx < Road;
            bool roadZ = lz < Road;
            if (roadX || roadZ)
            {
                // Пунктирная осевая линия.
                if (roadX && !roadZ && Mathf.Abs(lx - Road * 0.5f) < 0.18f && Mathf.Repeat(z, 6f) < 3.5f) return roadLine;
                if (roadZ && !roadX && Mathf.Abs(lz - Road * 0.5f) < 0.18f && Mathf.Repeat(x, 6f) < 3.5f) return roadLine;
                return asphalt;
            }
            bool walkX = lx < Road + 2f || lx >= Block - 2f;
            bool walkZ = lz < Road + 2f || lz >= Block - 2f;
            if (walkX || walkZ) return sidewalk;

            int bx = Mathf.FloorToInt(x / Block);
            int bz = Mathf.FloorToInt(z / Block);
            int li = lx - (Road + 2f) < LotSize ? 0 : 1;
            int lj = lz - (Road + 2f) < LotSize ? 0 : 1;
            return LotIsPark(bx * 2 + li, bz * 2 + lj) ? parkGreen : lotGround;
        }

        static Color FieldColor(float x, float z)
        {
            int cx = Mathf.FloorToInt(x / 80f);
            int cz = Mathf.FloorToInt(z / 55f);
            float hh = Hash01(cx, cz, 31);
            Color c = fieldColors[Mathf.Min(fieldColors.Length - 1, (int)(hh * fieldColors.Length))];
            bool horizontal = Hash01(cx, cz, 32) < 0.5f;
            float coord = horizontal ? x : z;
            float rows = (Mathf.FloorToInt(coord / 1.2f) & 1) * 0.07f;
            return new Color(c.r - rows, c.g - rows, c.b - rows, 1f);
        }

        /// <summary>Цвет одной точки земли по высоте, уклону и биому.</summary>
        public static Color32 Surface(float wx, float wz, float h, float slope,
            float forest, float farm, float dry, List<City> cities)
        {
            Color col;
            bool urban = false;
            col = grass;

            for (int i = 0; i < cities.Count; i++)
            {
                City c = cities[i];
                float dx = wx - c.x, dz = wz - c.z;
                if (dx * dx + dz * dz < c.radius * c.radius * 0.81f)
                {
                    col = UrbanColor(wx, wz);
                    urban = true;
                    break;
                }
            }

            if (!urban)
            {
                if (h < WaterLevel + 0.1f) col = seabed;
                else if (slope > 0.8f || h > 85f)
                {
                    col = rock;
                    if (h > 110f && slope < 1.3f) col = Color.Lerp(rock, snow, Smooth(110f, 125f, h));
                }
                else if (dry > 0.35f && h < 30f) col = desert;
                else if (farm > 0.1f && forest < 0.2f && slope < 0.25f && h < 45f) col = FieldColor(wx, wz);
                else if (forest > 0.15f) col = forestFloor;
                else col = grass;

                // Песчаные пляжи вдоль воды.
                if (h >= WaterLevel + 0.1f && h < WaterLevel + 2.6f && slope < 0.6f)
                {
                    float t = Smooth(WaterLevel + 1.2f, WaterLevel + 2.6f, h);
                    col = Color.Lerp(sand, col, t);
                }
            }

            // Мелкая зернистость, чтобы поверхность не была плоской.
            float speck = (Hash01(Mathf.FloorToInt(wx * 2f), Mathf.FloorToInt(wz * 2f), 9) - 0.5f) * 0.08f;
            col.r = Mathf.Clamp01(col.r + speck);
            col.g = Mathf.Clamp01(col.g + speck);
            col.b = Mathf.Clamp01(col.b + speck);
            return col;
        }
    }
}

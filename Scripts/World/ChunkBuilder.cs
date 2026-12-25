using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld
{
    /// <summary>Один кусок мира (чанк) 64x64 м: рельеф + здания и деревья.</summary>
    public class Chunk
    {
        public Vector2Int coord;
        public GameObject root;
        public Mesh terrainMesh;
        public Mesh propsMesh;
        public Texture2D texture;
        public Material terrainMat;

        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
            if (terrainMesh != null) Object.Destroy(terrainMesh);
            if (propsMesh != null) Object.Destroy(propsMesh);
            if (texture != null) Object.Destroy(texture);
            if (terrainMat != null) Object.Destroy(terrainMat);
        }
    }

    /// <summary>Накопитель простых мешей: квадраты, коробки, пирамиды с плоским затенением.</summary>
    class MeshBuilder
    {
        public readonly List<Vector3> verts = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<int> tris = new List<int>();

        static Vector2 PaletteUV(int idx)
        {
            return new Vector2((idx + 0.5f) / WorldStreamer.PaletteSize, 0.5f);
        }

        // Вершины a,b,c,d идут по часовой стрелке, если смотреть снаружи.
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int idx)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int s = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int i = 0; i < 4; i++) { normals.Add(n); uvs.Add(PaletteUV(idx)); }
            tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
        }

        public void AddTri(Vector3 a, Vector3 b, Vector3 c, int idx)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int s = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            for (int i = 0; i < 3; i++) { normals.Add(n); uvs.Add(PaletteUV(idx)); }
            tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
        }

        /// <summary>Простая коробка без днища, повёрнутая вокруг оси Y.</summary>
        public void AddBox(Vector3 bottomCenter, float sx, float sz, float height, float yawDeg, int wallIdx, int roofIdx)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            float hx = sx * 0.5f, hz = sz * 0.5f;
            Vector3[] b = new Vector3[4];
            b[0] = bottomCenter + q * new Vector3(-hx, 0f, -hz);
            b[1] = bottomCenter + q * new Vector3(-hx, 0f, hz);
            b[2] = bottomCenter + q * new Vector3(hx, 0f, hz);
            b[3] = bottomCenter + q * new Vector3(hx, 0f, -hz);
            Vector3 up = Vector3.up * height;
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                AddQuad(b[i], b[j], b[j] + up, b[i] + up, wallIdx);
            }
            AddQuad(b[0] + up, b[1] + up, b[2] + up, b[3] + up, roofIdx);
        }

        /// <summary>Здание: этажи с полосами окон.</summary>
        public void AddBuilding(Vector3 bottomCenter, float sx, float sz, int floors, int wallIdx, int windowIdx, int roofIdx)
        {
            const float floorH = 3.5f;
            const float wallPart = 0.9f;
            float hx = sx * 0.5f, hz = sz * 0.5f;
            Vector3[] b =
            {
                bottomCenter + new Vector3(-hx, 0f, -hz),
                bottomCenter + new Vector3(-hx, 0f, hz),
                bottomCenter + new Vector3(hx, 0f, hz),
                bottomCenter + new Vector3(hx, 0f, -hz),
            };
            for (int f = 0; f < floors; f++)
            {
                float y0 = f * floorH;
                bool ground = f == 0;
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Vector3 a0 = b[i] + Vector3.up * y0;
                    Vector3 b0 = b[j] + Vector3.up * y0;
                    if (ground)
                    {
                        AddQuad(a0, b0, b0 + Vector3.up * floorH, a0 + Vector3.up * floorH, wallIdx);
                    }
                    else
                    {
                        AddQuad(a0, b0, b0 + Vector3.up * wallPart, a0 + Vector3.up * wallPart, wallIdx);
                        AddQuad(a0 + Vector3.up * wallPart, b0 + Vector3.up * wallPart,
                                b0 + Vector3.up * floorH, a0 + Vector3.up * floorH, windowIdx);
                    }
                }
            }
            Vector3 top = Vector3.up * (floors * floorH);
            AddQuad(b[0] + top, b[1] + top, b[2] + top, b[3] + top, roofIdx);
        }

        /// <summary>Пирамида (4 грани) для кроны дерева.</summary>
        public void AddPyramid(Vector3 baseCenter, float radius, float height, float yawDeg, int idx)
        {
            Vector3[] p = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float a = (yawDeg + i * 90f) * Mathf.Deg2Rad;
                p[i] = baseCenter + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            Vector3 apex = baseCenter + Vector3.up * height;
            for (int i = 0; i < 4; i++) AddTri(p[i], apex, p[(i + 1) % 4], idx);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>Строит чанк целиком по его координате.</summary>
    public static class ChunkBuilder
    {
        public const int Size = 64;          // размер чанка, метры
        public const int Quads = 32;         // клеток по стороне -> вершина каждые 2 м
        public const int Verts = Quads + 1;
        public const int TexRes = 128;       // пикселей текстуры на чанк (0,5 м на пиксель)
        const float Step = (float)Size / Quads;

        // Индексы цветов палитры (см. WorldStreamer.BuildPalette)
        const int PalTrunk = 0, PalLeafA = 1, PalLeafB = 2, PalWallFirst = 3, PalWallCount = 8;
        const int PalRoof = 11, PalWindowA = 12, PalWindowB = 13;

        public static Chunk Build(Vector2Int coord, WorldStreamer s, Transform parent)
        {
            float ox = coord.x * Size;
            float oz = coord.y * Size;
            int G = Verts + 2; // сетка высот с рамкой в 1 вершину для нормалей

            float[,] H = new float[G, G];
            for (int iz = 0; iz < G; iz++)
                for (int ix = 0; ix < G; ix++)
                    H[ix, iz] = WorldNoise.Height(ox + (ix - 1) * Step, oz + (iz - 1) * Step);

            var vertices = new Vector3[Verts * Verts];
            var normals = new Vector3[Verts * Verts];
            var uvs = new Vector2[Verts * Verts];
            float[,] slope = new float[Verts, Verts];
            float[,] forest = new float[Verts, Verts];
            float[,] farm = new float[Verts, Verts];
            float[,] dry = new float[Verts, Verts];

            for (int iz = 0; iz < Verts; iz++)
            {
                for (int ix = 0; ix < Verts; ix++)
                {
                    int i = iz * Verts + ix;
                    float dx = (H[ix + 2, iz + 1] - H[ix, iz + 1]) / (2f * Step);
                    float dz = (H[ix + 1, iz + 2] - H[ix + 1, iz]) / (2f * Step);
                    vertices[i] = new Vector3(ix * Step, H[ix + 1, iz + 1], iz * Step);
                    normals[i] = new Vector3(-dx, 1f, -dz).normalized;
                    uvs[i] = new Vector2(ix * Step / Size, iz * Step / Size);
                    slope[ix, iz] = Mathf.Sqrt(dx * dx + dz * dz);
                    WorldNoise.Biome(ox + ix * Step, oz + iz * Step,
                        out forest[ix, iz], out farm[ix, iz], out dry[ix, iz]);
                }
            }

            var triangles = new int[Quads * Quads * 6];
            int t = 0;
            for (int iz = 0; iz < Quads; iz++)
            {
                for (int ix = 0; ix < Quads; ix++)
                {
                    int v = iz * Verts + ix;
                    triangles[t++] = v; triangles[t++] = v + Verts; triangles[t++] = v + 1;
                    triangles[t++] = v + 1; triangles[t++] = v + Verts; triangles[t++] = v + Verts + 1;
                }
            }

            var terrainMesh = new Mesh { name = "TerrainChunk" };
            terrainMesh.vertices = vertices;
            terrainMesh.normals = normals;
            terrainMesh.uv = uvs;
            terrainMesh.triangles = triangles;
            terrainMesh.RecalculateBounds();

            // ---- Текстура поверхности ----
            List<City> cities = WorldNoise.CitiesNear(ox - 50f, oz - 50f, ox + Size + 50f, oz + Size + 50f);
            var tex = new Texture2D(TexRes, TexRes, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            var pixels = new Color32[TexRes * TexRes];
            float px2world = (float)Size / TexRes;
            for (int py = 0; py < TexRes; py++)
            {
                float gz = (py + 0.5f) / TexRes * Quads;
                int z0 = Mathf.Min((int)gz, Quads - 1);
                float fz = gz - z0;
                for (int px = 0; px < TexRes; px++)
                {
                    float gx = (px + 0.5f) / TexRes * Quads;
                    int x0 = Mathf.Min((int)gx, Quads - 1);
                    float fx = gx - x0;

                    float h = Bilerp(H, x0 + 1, z0 + 1, fx, fz);
                    float sl = Bilerp(slope, x0, z0, fx, fz);
                    float fo = Bilerp(forest, x0, z0, fx, fz);
                    float fa = Bilerp(farm, x0, z0, fx, fz);
                    float dr = Bilerp(dry, x0, z0, fx, fz);

                    pixels[py * TexRes + px] = WorldNoise.Surface(
                        ox + (px + 0.5f) * px2world, oz + (py + 0.5f) * px2world,
                        h, sl, fo, fa, dr, cities);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);

            // ---- Объекты ----
            var root = new GameObject("Chunk " + coord.x + "," + coord.y);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(ox, 0f, oz);

            var terrainGO = new GameObject("Terrain");
            terrainGO.transform.SetParent(root.transform, false);
            terrainGO.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
            var mat = s.CreateTerrainMaterial(tex);
            terrainGO.AddComponent<MeshRenderer>().sharedMaterial = mat;
            terrainGO.AddComponent<MeshCollider>().sharedMesh = terrainMesh;

            var chunk = new Chunk
            {
                coord = coord,
                root = root,
                terrainMesh = terrainMesh,
                texture = tex,
                terrainMat = mat
            };

            // ---- Здания и деревья ----
            var mb = new MeshBuilder();
            var propsGO = new GameObject("Props");
            propsGO.transform.SetParent(root.transform, false);

            AddBuildings(mb, propsGO, ox, oz, cities, s.buildingColliders);
            if (s.treeDensity > 0.001f) AddTrees(mb, propsGO, ox, oz, H, cities, s);

            if (mb.verts.Count > 0)
            {
                chunk.propsMesh = mb.ToMesh("PropsChunk");
                propsGO.AddComponent<MeshFilter>().sharedMesh = chunk.propsMesh;
                propsGO.AddComponent<MeshRenderer>().sharedMaterial = s.PropsMaterialInstance;
            }
            return chunk;
        }

        static float Bilerp(float[,] a, int x, int z, float fx, float fz)
        {
            float v00 = a[x, z];
            float v10 = a[x + 1, z];
            float v01 = a[x, z + 1];
            float v11 = a[x + 1, z + 1];
            return Mathf.Lerp(Mathf.Lerp(v00, v10, fx), Mathf.Lerp(v01, v11, fx), fz);
        }

        // Высота в точке (локальные метры внутри чанка) по сетке высот.
        static float HeightAt(float[,] H, float lx, float lz)
        {
            float gx = Mathf.Clamp(lx / Step, 0f, Quads - 0.001f);
            float gz = Mathf.Clamp(lz / Step, 0f, Quads - 0.001f);
            int x0 = (int)gx, z0 = (int)gz;
            return Bilerp(H, x0 + 1, z0 + 1, gx - x0, gz - z0);
        }

        static void AddBuildings(MeshBuilder mb, GameObject propsGO, float ox, float oz, List<City> cities, bool colliders)
        {
            if (cities.Count == 0) return;
            float b0 = WorldNoise.Block;
            int bx0 = Mathf.FloorToInt(ox / b0) - 1;
            int bx1 = Mathf.FloorToInt((ox + Size) / b0) + 1;
            int bz0 = Mathf.FloorToInt(oz / b0) - 1;
            int bz1 = Mathf.FloorToInt((oz + Size) / b0) + 1;
            float firstLot = WorldNoise.Road + 2f;

            for (int bx = bx0; bx <= bx1; bx++)
            {
                for (int bz = bz0; bz <= bz1; bz++)
                {
                    for (int li = 0; li < 2; li++)
                    {
                        for (int lj = 0; lj < 2; lj++)
                        {
                            float cx = bx * b0 + firstLot + (li + 0.5f) * WorldNoise.LotSize;
                            float cz = bz * b0 + firstLot + (lj + 0.5f) * WorldNoise.LotSize;
                            // Здание принадлежит тому чанку, в котором лежит центр участка.
                            if (cx < ox || cx >= ox + Size || cz < oz || cz >= oz + Size) continue;

                            int lotX = bx * 2 + li;
                            int lotZ = bz * 2 + lj;
                            if (WorldNoise.LotIsPark(lotX, lotZ)) continue;

                            City city = default;
                            float d = 0f;
                            bool found = false;
                            for (int k = 0; k < cities.Count; k++)
                            {
                                float dx = cx - cities[k].x, dz = cz - cities[k].z;
                                d = Mathf.Sqrt(dx * dx + dz * dz);
                                if (d < cities[k].radius * 0.72f) { city = cities[k]; found = true; break; }
                            }
                            if (!found) continue;

                            float tc = d / (city.radius * 0.72f);          // 0 в центре, 1 на окраине
                            float maxH = Mathf.Lerp(75f, 10f, tc);
                            float r1 = WorldNoise.Hash01(lotX, lotZ, 41);
                            float r2 = WorldNoise.Hash01(lotX, lotZ, 42);
                            float r3 = WorldNoise.Hash01(lotX, lotZ, 43);
                            float hgt = Mathf.Lerp(6f, maxH, r1 * r1);
                            int floors = Mathf.Max(2, Mathf.RoundToInt(hgt / 3.5f));

                            float sx = 11f + r2 * 3f;
                            float sz = 11f + r3 * 3f;
                            int wall = PalWallFirst + (int)(WorldNoise.Hash01(lotX, lotZ, 44) * PalWallCount) % PalWallCount;
                            int win = WorldNoise.Hash01(lotX, lotZ, 45) < 0.5f ? PalWindowA : PalWindowB;

                            Vector3 center = new Vector3(cx - ox, city.height, cz - oz);
                            mb.AddBuilding(center, sx, sz, floors, wall, win, PalRoof);

                            if (colliders)
                            {
                                var bc = propsGO.AddComponent<BoxCollider>();
                                float total = floors * 3.5f;
                                bc.center = center + new Vector3(0f, total * 0.5f, 0f);
                                bc.size = new Vector3(sx, total, sz);
                            }
                        }
                    }
                }
            }
        }

        static void AddTrees(MeshBuilder mb, GameObject propsGO, float ox, float oz, float[,] H,
            List<City> cities, WorldStreamer s)
        {
            const float cell = 4f;
            int n = (int)(Size / cell);
            int cellX0 = Mathf.RoundToInt(ox / cell);
            int cellZ0 = Mathf.RoundToInt(oz / cell);

            for (int gz = 0; gz < n; gz++)
            {
                for (int gx = 0; gx < n; gx++)
                {
                    int cx = cellX0 + gx;
                    int cz = cellZ0 + gz;
                    float lx = (gx + 0.15f + 0.7f * WorldNoise.Hash01(cx, cz, 51)) * cell;
                    float lz = (gz + 0.15f + 0.7f * WorldNoise.Hash01(cx, cz, 52)) * cell;
                    float wx = ox + lx, wz = oz + lz;

                    WorldNoise.Biome(wx, wz, out float forest, out float farm, out float dry);
                    if (dry > 0.35f) continue;
                    float density;
                    if (forest > 0.12f) density = 0.12f + 0.38f * WorldNoise.Smooth(0.12f, 0.6f, forest);
                    else if (farm > 0.1f) continue;
                    else density = 0.015f;
                    density *= s.treeDensity;
                    if (WorldNoise.Hash01(cx, cz, 53) > density) continue;

                    float h = HeightAt(H, lx, lz);
                    if (h < WorldNoise.WaterLevel + 1.8f || h > 90f) continue;

                    // Не сажаем деревья в городе и на его окраине.
                    bool nearCity = false;
                    for (int k = 0; k < cities.Count; k++)
                    {
                        float dx = wx - cities[k].x, dz = wz - cities[k].z;
                        float rr = cities[k].radius * 1.1f;
                        if (dx * dx + dz * dz < rr * rr) { nearCity = true; break; }
                    }
                    if (nearCity) continue;

                    // Не сажаем на крутых склонах.
                    float hx = HeightAt(H, lx + 2f, lz) - HeightAt(H, lx - 2f, lz);
                    float hz = HeightAt(H, lx, lz + 2f) - HeightAt(H, lx, lz - 2f);
                    if (Mathf.Sqrt(hx * hx + hz * hz) / 4f > 0.7f) continue;

                    float scale = 0.8f + 0.7f * WorldNoise.Hash01(cx, cz, 54);
                    float yaw = 360f * WorldNoise.Hash01(cx, cz, 55);
                    int leaf = WorldNoise.Hash01(cx, cz, 56) < 0.5f ? PalLeafA : PalLeafB;
                    Vector3 basePos = new Vector3(lx, h - 0.3f, lz);

                    mb.AddBox(basePos, 0.5f * scale, 0.5f * scale, 2.6f * scale, yaw, PalTrunk, PalTrunk);
                    mb.AddPyramid(basePos + Vector3.up * 1.7f * scale, 2.1f * scale, 3.4f * scale, yaw, leaf);
                    mb.AddPyramid(basePos + Vector3.up * 3.7f * scale, 1.5f * scale, 2.8f * scale, yaw + 45f, leaf);

                    if (s.treeColliders)
                    {
                        var bc = propsGO.AddComponent<BoxCollider>();
                        bc.center = basePos + new Vector3(0f, 1.5f * scale, 0f);
                        bc.size = new Vector3(0.6f * scale, 3f * scale, 0.6f * scale);
                    }
                }
            }
        }
    }
}

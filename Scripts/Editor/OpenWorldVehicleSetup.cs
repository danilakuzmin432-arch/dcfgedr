#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OpenWorld.EditorTools
{
    /// <summary>
    /// Tools > Open World > 2. Create Vehicles In Current Scene.
    /// Создаёт ассеты характеристик (Assets/Data/Vehicles), префабы-заготовки из простых форм
    /// (Assets/Prefabs/Vehicles), добавляет игроку посадку в машину и ставит в сцену спавнер.
    /// Если ассет или префаб уже существует, он НЕ перезаписывается: можно спокойно
    /// заменить кузов на скачанную модель и менять цифры в ассетах.
    /// </summary>
    public static class OpenWorldVehicleSetup
    {
        const string SpecsDir = "Assets/Data/Vehicles";
        const string PrefabDir = "Assets/Prefabs/Vehicles";
        const string MatDir = "Assets/Materials/Vehicles";

        class Box
        {
            public string name;
            public Vector3 pos;
            public Vector3 size;
            public Color color;
            public bool collide;

            public Box(string name, float x, float y, float z, float w, float h, float l, Color color, bool collide)
            {
                this.name = name;
                pos = new Vector3(x, y, z);
                size = new Vector3(w, h, l);
                this.color = color;
                this.collide = collide;
            }
        }

        class Def
        {
            public string file;
            public float wheelRadius, wheelWidth, track, wheelbase, width;
            public Vector3 seat;
            public float camDist, camHeight, enterRadius;
            public List<Box> boxes;
            public System.Action<VehicleSpecs> fill;
        }

        static readonly Color Tire = new Color(0.08f, 0.08f, 0.09f);
        static readonly Color Rim = new Color(0.7f, 0.7f, 0.72f);
        static readonly Color Glass = new Color(0.12f, 0.18f, 0.25f);

        [MenuItem("Tools/Open World/2. Create Vehicles In Current Scene")]
        public static void CreateVehicles()
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc == null)
            {
                EditorUtility.DisplayDialog("Open World",
                    "В сцене нет игрока. Сначала выберите Tools > Open World > 1. Create Player And World.", "OK");
                return;
            }

            EnsureFolder(SpecsDir);
            EnsureFolder(PrefabDir);
            EnsureFolder(MatDir);

            var defs = new[] { Sports(), Suv(), Truck(), Motorcycle(), Bus() };
            var prefabs = new List<GameObject>();
            foreach (var d in defs) prefabs.Add(GetOrCreatePrefab(d));

            if (pc.GetComponent<VehicleInteraction>() == null)
                Undo.AddComponent<VehicleInteraction>(pc.gameObject);

            var spawner = Object.FindFirstObjectByType<VehicleSpawner>();
            if (spawner == null)
            {
                var go = new GameObject("Vehicle Spawner");
                Undo.RegisterCreatedObjectUndo(go, "Create Vehicle Spawner");
                spawner = go.AddComponent<VehicleSpawner>();
            }
            spawner.player = pc.transform;
            spawner.prefabs = prefabs.ToArray();
            EditorUtility.SetDirty(spawner);

            EditorSceneManager.MarkSceneDirty(pc.gameObject.scene);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Open World",
                "Готово! Нажмите Play: 5 машин стоят рядком перед игроком.\n\n" +
                "E - сесть/выйти, W/S - газ/тормоз, A/D - руль, Пробел - ручник.",
                "OK");
        }

        // ---------- Описания машин ----------

        static Def Sports() => new Def
        {
            file = "SportsCar", wheelRadius = 0.34f, wheelWidth = 0.26f, track = 1.62f, wheelbase = 2.6f, width = 1.9f,
            seat = new Vector3(-0.4f, 0.45f, 0f), camDist = 6f, camHeight = 2.2f, enterRadius = 4f,
            boxes = new List<Box>
            {
                new Box("Body", 0f, 0.13f, 0f, 1.9f, 0.5f, 4.3f, new Color(0.85f, 0.1f, 0.1f), true),
                new Box("Cabin", 0f, 0.6f, -0.2f, 1.5f, 0.45f, 1.9f, Glass, true),
                new Box("Spoiler", 0f, 0.62f, -1.95f, 1.7f, 0.06f, 0.4f, new Color(0.15f, 0.15f, 0.15f), false),
            },
            fill = s =>
            {
                s.displayName = "Спорткар"; s.type = VehicleType.SportsCar; s.drive = DriveLayout.Rear;
                s.mass = 1300f; s.maxSpeedKmh = 250f; s.acceleration = 8.5f; s.brakeDeceleration = 12f;
                s.maxSteerAngle = 30f; s.highSpeedSteerFactor = 0.12f; s.steerResponse = 7f;
                s.grip = 2.0f; s.suspensionFrequency = 2.2f; s.suspensionDamping = 0.65f; s.suspensionTravel = 0.25f;
                s.antiRoll = 7000f; s.downforce = 1.5f; s.centerOfMassY = -0.05f;
            }
        };

        static Def Suv() => new Def
        {
            file = "Suv", wheelRadius = 0.42f, wheelWidth = 0.3f, track = 1.75f, wheelbase = 2.9f, width = 2.0f,
            seat = new Vector3(-0.45f, 0.9f, 0.3f), camDist = 7f, camHeight = 2.6f, enterRadius = 4.5f,
            boxes = new List<Box>
            {
                new Box("Body", 0f, 0.355f, 0f, 2.0f, 0.85f, 4.7f, new Color(0.18f, 0.35f, 0.2f), true),
                new Box("Cabin", 0f, 1.13f, -0.3f, 1.85f, 0.7f, 2.9f, Glass, true),
            },
            fill = s =>
            {
                s.displayName = "Внедорожник"; s.type = VehicleType.Suv; s.drive = DriveLayout.All;
                s.mass = 2100f; s.maxSpeedKmh = 160f; s.acceleration = 5f; s.brakeDeceleration = 9f;
                s.maxSteerAngle = 34f; s.highSpeedSteerFactor = 0.25f; s.steerResponse = 5f;
                s.grip = 1.7f; s.suspensionFrequency = 1.6f; s.suspensionDamping = 0.6f; s.suspensionTravel = 0.5f;
                s.antiRoll = 9000f; s.downforce = 0.2f; s.centerOfMassY = 0.1f;
            }
        };

        static Def Truck() => new Def
        {
            file = "Truck", wheelRadius = 0.55f, wheelWidth = 0.4f, track = 2.0f, wheelbase = 4.2f, width = 2.5f,
            seat = new Vector3(-0.55f, 1.5f, 2.8f), camDist = 10f, camHeight = 3.5f, enterRadius = 6f,
            boxes = new List<Box>
            {
                new Box("Chassis", 0f, 0.3f, 0f, 2.3f, 0.5f, 7.4f, new Color(0.15f, 0.15f, 0.17f), true),
                new Box("Cab", 0f, 1.45f, 2.75f, 2.3f, 1.8f, 1.9f, new Color(0.15f, 0.3f, 0.7f), true),
                new Box("Windshield", 0f, 1.85f, 3.72f, 2.0f, 0.8f, 0.05f, Glass, false),
                new Box("Cargo", 0f, 1.75f, -1.1f, 2.5f, 2.4f, 5.2f, new Color(0.9f, 0.9f, 0.9f), true),
            },
            fill = s =>
            {
                s.displayName = "Грузовик"; s.type = VehicleType.Truck; s.drive = DriveLayout.Rear;
                s.mass = 7500f; s.maxSpeedKmh = 110f; s.acceleration = 1.9f; s.brakeDeceleration = 5f;
                s.maxSteerAngle = 28f; s.highSpeedSteerFactor = 0.35f; s.steerResponse = 3.5f;
                s.grip = 1.3f; s.suspensionFrequency = 1.3f; s.suspensionDamping = 0.7f; s.suspensionTravel = 0.45f;
                s.antiRoll = 25000f; s.downforce = 0f; s.centerOfMassY = 0.3f;
            }
        };

        static Def Motorcycle() => new Def
        {
            file = "Motorcycle", wheelRadius = 0.32f, wheelWidth = 0.14f, track = 0f, wheelbase = 1.4f, width = 0.7f,
            seat = new Vector3(0f, 0.55f, -0.25f), camDist = 4.5f, camHeight = 1.8f, enterRadius = 3.5f,
            boxes = new List<Box>
            {
                new Box("Frame", 0f, 0.105f, 0f, 0.3f, 0.35f, 1.2f, new Color(0.9f, 0.55f, 0.05f), true),
                new Box("Tank", 0f, 0.33f, 0.15f, 0.3f, 0.25f, 0.5f, new Color(0.9f, 0.55f, 0.05f), false),
                new Box("Seat", 0f, 0.32f, -0.3f, 0.28f, 0.1f, 0.5f, new Color(0.1f, 0.1f, 0.1f), false),
                new Box("Handlebar", 0f, 0.62f, 0.55f, 0.7f, 0.06f, 0.06f, new Color(0.2f, 0.2f, 0.2f), false),
            },
            fill = s =>
            {
                s.displayName = "Мотоцикл"; s.type = VehicleType.Motorcycle; s.drive = DriveLayout.Rear;
                s.mass = 230f; s.maxSpeedKmh = 200f; s.acceleration = 7f; s.brakeDeceleration = 8f;
                s.maxSteerAngle = 35f; s.highSpeedSteerFactor = 0.08f; s.steerResponse = 8f;
                s.grip = 2.0f; s.suspensionFrequency = 2.5f; s.suspensionDamping = 0.5f; s.suspensionTravel = 0.25f;
                s.antiRoll = 0f; s.downforce = 0f; s.centerOfMassY = 0.1f;
                s.maxLeanAngle = 35f; s.bikeStability = 60f; s.bikeDamping = 12f;
            }
        };

        static Def Bus() => new Def
        {
            file = "Bus", wheelRadius = 0.5f, wheelWidth = 0.35f, track = 2.0f, wheelbase = 6f, width = 2.5f,
            seat = new Vector3(-0.8f, 1.3f, 4.2f), camDist = 13f, camHeight = 4.2f, enterRadius = 8f,
            boxes = new List<Box>
            {
                new Box("Body", 0f, 1.4f, 0f, 2.5f, 2.8f, 11f, new Color(0.95f, 0.75f, 0.1f), true),
                new Box("Windows", 0f, 1.95f, 0f, 2.52f, 0.8f, 9.4f, Glass, false),
                new Box("Windshield", 0f, 1.95f, 5.52f, 2.2f, 1.0f, 0.05f, Glass, false),
            },
            fill = s =>
            {
                s.displayName = "Автобус"; s.type = VehicleType.Bus; s.drive = DriveLayout.Rear;
                s.mass = 11000f; s.maxSpeedKmh = 90f; s.acceleration = 1.3f; s.brakeDeceleration = 4.5f;
                s.maxSteerAngle = 26f; s.highSpeedSteerFactor = 0.4f; s.steerResponse = 3f;
                s.grip = 1.2f; s.suspensionFrequency = 1.2f; s.suspensionDamping = 0.75f; s.suspensionTravel = 0.45f;
                s.antiRoll = 35000f; s.downforce = 0f; s.centerOfMassY = 0.4f;
            }
        };

        // ---------- Сборка ----------

        static GameObject GetOrCreatePrefab(Def d)
        {
            string prefabPath = PrefabDir + "/" + d.file + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null) return existing;

            string specsPath = SpecsDir + "/" + d.file + "Specs.asset";
            var specs = AssetDatabase.LoadAssetAtPath<VehicleSpecs>(specsPath);
            if (specs == null)
            {
                specs = ScriptableObject.CreateInstance<VehicleSpecs>();
                d.fill(specs);
                AssetDatabase.CreateAsset(specs, specsPath);
            }

            GameObject root = Build(d, specs);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject Build(Def d, VehicleSpecs specs)
        {
            var root = new GameObject(d.file);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = specs.mass;

            var vc = root.AddComponent<VehicleController>();
            vc.specs = specs;
            vc.enterRadius = d.enterRadius;
            vc.cameraDistance = d.camDist;
            vc.cameraHeight = d.camHeight;
            vc.exitOffset = new Vector3(-(d.width * 0.5f + 1.2f), 0.2f, d.seat.z);

            // Кузов. Для своей модели удалите Visuals и положите модель, колёса и коллайдеры оставьте.
            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(root.transform, false);

            foreach (var b in d.boxes)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = b.name;
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.SetParent(visuals.transform, false);
                cube.transform.localPosition = b.pos;
                cube.transform.localScale = b.size;
                cube.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(b.color);

                if (b.collide)
                {
                    var bc = colliders.AddComponent<BoxCollider>();
                    bc.center = b.pos;
                    bc.size = b.size;
                }
            }

            var seat = new GameObject("Seat");
            seat.transform.SetParent(root.transform, false);
            seat.transform.localPosition = d.seat;
            vc.seat = seat.transform;

            // Колёса
            var wheelsRoot = new GameObject("Wheels");
            wheelsRoot.transform.SetParent(root.transform, false);
            float zf = d.wheelbase * 0.5f;
            float zr = -d.wheelbase * 0.5f;
            bool two = specs.IsTwoWheeler;
            float half = d.track * 0.5f;

            var front = new VehicleController.Axle { isFront = true };
            var rear = new VehicleController.Axle { isFront = false };
            MakeWheel(wheelsRoot.transform, "FL", new Vector3(two ? 0f : -half, 0f, zf), d, specs, out front.left, out front.leftVisual);
            MakeWheel(wheelsRoot.transform, "RL", new Vector3(two ? 0f : -half, 0f, zr), d, specs, out rear.left, out rear.leftVisual);
            if (!two)
            {
                MakeWheel(wheelsRoot.transform, "FR", new Vector3(half, 0f, zf), d, specs, out front.right, out front.rightVisual);
                MakeWheel(wheelsRoot.transform, "RR", new Vector3(half, 0f, zr), d, specs, out rear.right, out rear.rightVisual);
            }
            vc.axles = new[] { front, rear };
            return root;
        }

        static void MakeWheel(Transform parent, string id, Vector3 pos, Def d, VehicleSpecs specs,
            out WheelCollider wc, out Transform visual)
        {
            var colGO = new GameObject("WheelCollider_" + id);
            colGO.transform.SetParent(parent, false);
            colGO.transform.localPosition = pos + new Vector3(0f, specs.suspensionTravel * 0.5f, 0f);
            wc = colGO.AddComponent<WheelCollider>();
            wc.radius = d.wheelRadius;
            wc.suspensionDistance = specs.suspensionTravel;

            var holder = new GameObject("Wheel_" + id);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = pos;
            visual = holder.transform;

            float dia = d.wheelRadius * 2f;
            var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tire.name = "Tire";
            Object.DestroyImmediate(tire.GetComponent<Collider>());
            tire.transform.SetParent(holder.transform, false);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            tire.transform.localScale = new Vector3(dia, d.wheelWidth * 0.5f, dia);
            tire.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(Tire);

            // Светлая полоса на боку колеса, чтобы было видно вращение.
            var spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spoke.name = "Spoke";
            Object.DestroyImmediate(spoke.GetComponent<Collider>());
            spoke.transform.SetParent(holder.transform, false);
            spoke.transform.localScale = new Vector3(d.wheelWidth * 1.05f, dia * 0.8f, d.wheelRadius * 0.25f);
            spoke.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(Rim);
        }

        // ---------- Вспомогательное ----------

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static Material GetMaterial(Color color)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color);
            string path = MatDir + "/Veh_" + hex + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.4f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
#endif

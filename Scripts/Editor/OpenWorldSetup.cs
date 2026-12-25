#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OpenWorld.EditorTools
{
    /// <summary>
    /// Меню Tools > Open World. Создаёт в открытой сцене всё необходимое
    /// одним нажатием: игрока, камеру, свет, материалы и бесконечный мир.
    /// </summary>
    public static class OpenWorldSetup
    {
        [MenuItem("Tools/Open World/1. Create Player And World In Current Scene")]
        public static void CreatePlayerAndWorld()
        {
            if (Object.FindFirstObjectByType<WorldStreamer>() != null)
            {
                EditorUtility.DisplayDialog("Open World",
                    "В этой сцене уже есть объект World. Удалите его или откройте новую сцену.", "OK");
                return;
            }

            EnsureFolder("Assets/Materials");
            Material terrainMat = GetOrCreateMaterial("Assets/Materials/Terrain.mat", Color.white, 0.05f);
            Material propsMat = GetOrCreateMaterial("Assets/Materials/Props.mat", Color.white, 0.1f);
            Material waterMat = GetOrCreateMaterial("Assets/Materials/Water.mat", new Color(0.12f, 0.38f, 0.5f), 0.9f);

            // --- Игрок ---
            var player = new GameObject("Player");
            Undo.RegisterCreatedObjectUndo(player, "Create Player");
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);

            // "Нос", чтобы было видно, куда смотрит персонаж.
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Nose";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(body.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0.55f, 0.45f);
            nose.transform.localScale = new Vector3(0.4f, 0.2f, 0.5f);

            // --- Камера ---
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGO = new GameObject("Main Camera");
                camGO.tag = "MainCamera";
                cam = camGO.AddComponent<Camera>();
                camGO.AddComponent<AudioListener>();
                Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");
            }

            var pc = player.AddComponent<PlayerController>();
            pc.bodyModel = body.transform;
            pc.cameraTransform = cam.transform;

            // --- Свет ---
            if (Object.FindFirstObjectByType<Light>() == null)
            {
                var lightGO = new GameObject("Directional Light");
                var light = lightGO.AddComponent<Light>();
                light.type = LightType.Directional;
                light.shadows = LightShadows.Soft;
                lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                Undo.RegisterCreatedObjectUndo(lightGO, "Create Light");
            }

            // --- Мир ---
            var world = new GameObject("World");
            Undo.RegisterCreatedObjectUndo(world, "Create World");
            var ws = world.AddComponent<WorldStreamer>();
            ws.target = player.transform;
            ws.terrainMaterial = terrainMat;
            ws.propsMaterial = propsMat;
            ws.waterMaterial = waterMat;

            player.transform.position = new Vector3(0f, 5f, 0f);

            Selection.activeGameObject = player;
            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorUtility.DisplayDialog("Open World",
                "Готово! Нажмите Play.\n\nWASD - ходьба, мышь - камера, V - вид 1/3 лица, Shift - бег, Пробел - прыжок, Esc - освободить курсор.",
                "OK");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }

        static Material GetOrCreateMaterial(string path, Color color, float smoothness)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
#endif

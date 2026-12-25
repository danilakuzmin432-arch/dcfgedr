#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace OpenWorld.EditorTools
{
    /// <summary>
    /// Tools > Open World > 3. Create Weapon And Clothing Assets.
    /// Сохраняет встроенный набор оружия и одежды ассетами в Assets/Resources/Weapons и Assets/Resources/Clothing.
    /// Существующие ассеты не перезаписываются: можно менять цифры. Новое оружие или вещь = новый ассет
    /// (ПКМ > Create > Open World > Weapon / Clothing) в той же папке, без нового кода.
    /// </summary>
    public static class OpenWorldContentSetup
    {
        [MenuItem("Tools/Open World/3. Create Weapon And Clothing Assets")]
        public static void CreateAssets()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Weapons");
            EnsureFolder("Assets/Resources/Clothing");

            int created = 0;
            foreach (var w in DefaultContent.CreateWeapons())
                created += Save(w, "Assets/Resources/Weapons/" + w.name + ".asset");
            foreach (var c in DefaultContent.CreateClothing())
                created += Save(c, "Assets/Resources/Clothing/" + c.name + ".asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Open World",
                "Создано новых ассетов: " + created + ".\n\n" +
                "Оружие: Assets/Resources/Weapons\nОдежда: Assets/Resources/Clothing\n\n" +
                "Новое оружие: ПКМ > Create > Open World > Weapon, положить в Resources/Weapons.\n" +
                "Новая вещь: ПКМ > Create > Open World > Clothing, выбрать слот, положить в Resources/Clothing.\n\n" +
                "Меню, оружие и одежда подключаются к игроку сами при нажатии Play.",
                "OK");
        }

        static int Save(Object asset, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
            {
                Object.DestroyImmediate(asset);
                return 0;
            }
            AssetDatabase.CreateAsset(asset, path);
            return 1;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif

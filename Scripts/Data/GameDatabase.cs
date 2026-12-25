using System.Collections.Generic;
using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Список всего оружия и одежды. Берётся из ассетов в папках Resources/Weapons и Resources/Clothing:
    /// положили новый ассет - он появился в меню. Если папки пусты, используется встроенный набор
    /// (его же создаёт меню Tools > Open World > 3. Create Weapon And Clothing Assets).
    /// </summary>
    public static class GameDatabase
    {
        static List<WeaponData> weapons;
        static List<ClothingItem>[] clothing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            weapons = null;
            clothing = null;
        }

        public static IReadOnlyList<WeaponData> Weapons
        {
            get { Load(); return weapons; }
        }

        public static IReadOnlyList<ClothingItem> ClothingFor(ClothingSlot slot)
        {
            Load();
            return clothing[(int)slot];
        }

        static void Load()
        {
            if (weapons != null) return;

            weapons = new List<WeaponData>(Resources.LoadAll<WeaponData>("Weapons"));
            if (weapons.Count == 0) weapons = DefaultContent.CreateWeapons();
            weapons.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            var all = new List<ClothingItem>(Resources.LoadAll<ClothingItem>("Clothing"));
            if (all.Count == 0) all = DefaultContent.CreateClothing();
            clothing = new List<ClothingItem>[4];
            for (int i = 0; i < clothing.Length; i++) clothing[i] = new List<ClothingItem>();
            foreach (var c in all) clothing[(int)c.slot].Add(c);
            foreach (var list in clothing) list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }
    }

    /// <summary>Встроенный набор оружия и одежды (создаётся в памяти или сохраняется ассетами из редактора).</summary>
    public static class DefaultContent
    {
        static WeaponData W(string file, string title, float dmg, float rate, bool auto, int pellets, float spread,
            float range, int mag, int reserve, float reload, Color color, Vector3 size)
        {
            var w = ScriptableObject.CreateInstance<WeaponData>();
            w.name = file;
            w.displayName = title;
            w.damage = dmg; w.fireRate = rate; w.automatic = auto; w.pellets = pellets; w.spread = spread;
            w.range = range; w.magazineSize = mag; w.reserveAmmo = reserve; w.reloadTime = reload;
            w.color = color; w.modelSize = size;
            return w;
        }

        public static List<WeaponData> CreateWeapons()
        {
            return new List<WeaponData>
            {
                W("1_Pistol",  "Пистолет",       25f, 4f,   false, 1, 0.4f, 120f, 12, 60,  1.4f, new Color(0.15f, 0.15f, 0.17f), new Vector3(0.06f, 0.14f, 0.28f)),
                W("2_SMG",     "Пистолет-пулемёт", 13f, 13f, true,  1, 2.0f, 90f,  30, 120, 1.8f, new Color(0.2f, 0.2f, 0.22f),   new Vector3(0.07f, 0.16f, 0.42f)),
                W("3_Rifle",   "Автомат",        22f, 9f,   true,  1, 1.0f, 220f, 30, 150, 2.2f, new Color(0.28f, 0.24f, 0.16f), new Vector3(0.07f, 0.15f, 0.7f)),
                W("4_Shotgun", "Дробовик",       9f,  1.3f, false, 9, 4.5f, 60f,  6,  30,  2.6f, new Color(0.35f, 0.22f, 0.12f), new Vector3(0.07f, 0.12f, 0.75f)),
                W("5_Sniper",  "Снайперская винтовка", 110f, 0.8f, false, 1, 0.05f, 500f, 5, 25, 2.8f, new Color(0.12f, 0.2f, 0.14f), new Vector3(0.06f, 0.14f, 0.95f)),
            };
        }

        static ClothingItem C(string file, string title, ClothingSlot slot, Color color)
        {
            var c = ScriptableObject.CreateInstance<ClothingItem>();
            c.name = file;
            c.displayName = title;
            c.slot = slot;
            c.color = color;
            return c;
        }

        static Color Rgb(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f); }

        public static List<ClothingItem> CreateClothing()
        {
            return new List<ClothingItem>
            {
                C("Head_RedCap",   "Красная кепка",   ClothingSlot.Head, Rgb(200, 40, 40)),
                C("Head_BlackCap", "Чёрная шапка",    ClothingSlot.Head, Rgb(30, 30, 34)),
                C("Head_Helmet",   "Военный шлем",    ClothingSlot.Head, Rgb(80, 96, 64)),
                C("Torso_White",   "Белая футболка",  ClothingSlot.Torso, Rgb(235, 235, 235)),
                C("Torso_Blue",    "Синяя толстовка", ClothingSlot.Torso, Rgb(50, 90, 190)),
                C("Torso_Leather", "Кожаная куртка",  ClothingSlot.Torso, Rgb(60, 40, 30)),
                C("Torso_Camo",    "Камуфляж",        ClothingSlot.Torso, Rgb(90, 110, 70)),
                C("Legs_Jeans",    "Синие джинсы",    ClothingSlot.Legs, Rgb(40, 60, 110)),
                C("Legs_Black",    "Чёрные брюки",    ClothingSlot.Legs, Rgb(35, 35, 38)),
                C("Legs_Camo",     "Камуфляжные штаны", ClothingSlot.Legs, Rgb(80, 100, 62)),
                C("Feet_Sneakers", "Белые кроссовки", ClothingSlot.Feet, Rgb(240, 240, 240)),
                C("Feet_Boots",    "Коричневые ботинки", ClothingSlot.Feet, Rgb(96, 62, 38)),
                C("Feet_Red",      "Красные кеды",    ClothingSlot.Feet, Rgb(190, 30, 40)),
            };
        }
    }
}

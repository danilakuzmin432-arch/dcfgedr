using System;
using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Что выбрал игрок: оружие и по предмету одежды на каждый слот.
    /// Запоминается между запусками (PlayerPrefs). Изменение сразу видно в игре.
    /// </summary>
    public static class PlayerLoadout
    {
        const string WeaponKey = "ow.weapon";
        const string ClothKey = "ow.cloth.";
        const string None = "-";

        public static event Action Changed;

        static string weaponId;                       // null - ещё не выбирали, "-" - без оружия
        static readonly string[] clothingIds = new string[4];
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded = false;
            Changed = null;
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            weaponId = PlayerPrefs.HasKey(WeaponKey) ? PlayerPrefs.GetString(WeaponKey) : null;
            for (int i = 0; i < clothingIds.Length; i++)
                clothingIds[i] = PlayerPrefs.HasKey(ClothKey + i) ? PlayerPrefs.GetString(ClothKey + i) : null;
        }

        /// <summary>Выбранное оружие. Пока игрок ничего не выбирал, это первое оружие из списка.</summary>
        public static WeaponData GetWeapon()
        {
            Load();
            if (weaponId == None) return null;
            var all = GameDatabase.Weapons;
            if (weaponId == null) return all.Count > 0 ? all[0] : null;
            foreach (var w in all) if (w.Id == weaponId) return w;
            return all.Count > 0 ? all[0] : null;
        }

        public static void SetWeapon(WeaponData w)
        {
            Load();
            weaponId = w != null ? w.Id : None;
            PlayerPrefs.SetString(WeaponKey, weaponId);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Выбранная вещь в слоте или null (ничего не надето). По умолчанию - первая вещь в слоте.</summary>
        public static ClothingItem GetClothing(ClothingSlot slot)
        {
            Load();
            string id = clothingIds[(int)slot];
            if (id == None) return null;
            var list = GameDatabase.ClothingFor(slot);
            if (id == null) return null;                // по умолчанию персонаж без одежды
            foreach (var c in list) if (c.Id == id) return c;
            return null;
        }

        public static void SetClothing(ClothingSlot slot, ClothingItem item)
        {
            Load();
            clothingIds[(int)slot] = item != null ? item.Id : None;
            PlayerPrefs.SetString(ClothKey + (int)slot, clothingIds[(int)slot]);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}

using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Оружие в виде данных. Новое оружие = новый ассет, без нового кода:
    /// ПКМ в Project > Create > Open World > Weapon, положить в Assets/Resources/Weapons.
    /// Оно само появится в меню снаряжения.
    /// </summary>
    [CreateAssetMenu(menuName = "Open World/Weapon", fileName = "NewWeapon")]
    public class WeaponData : ScriptableObject
    {
        public string displayName = "Оружие";

        [Header("Стрельба")]
        [Tooltip("Урон одной пули (у дробовика - одной дробинки)")]
        public float damage = 20f;
        [Tooltip("Выстрелов в секунду")]
        public float fireRate = 5f;
        [Tooltip("Зажатая кнопка стреляет очередью")]
        public bool automatic = false;
        [Tooltip("Дробинок за выстрел (1 - обычное оружие)")]
        public int pellets = 1;
        [Tooltip("Разброс, градусов")]
        public float spread = 0.4f;
        public float range = 150f;

        [Header("Боезапас")]
        public int magazineSize = 12;
        [Tooltip("Патронов в запасе (вне магазина)")]
        public int reserveAmmo = 60;
        public float reloadTime = 1.5f;

        [Header("Вид")]
        public Color color = new Color(0.18f, 0.18f, 0.2f);
        [Tooltip("Размер заготовки-модели (ширина, высота, длина)")]
        public Vector3 modelSize = new Vector3(0.07f, 0.12f, 0.4f);
        [Tooltip("Необязательно: своя модель. Если пусто, рисуется заготовка из кубиков")]
        public GameObject modelPrefab;

        public string Id => name;
        public float DamagePerSecond => damage * pellets * fireRate;
    }
}

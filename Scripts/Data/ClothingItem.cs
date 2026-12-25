using UnityEngine;

namespace OpenWorld
{
    public enum ClothingSlot { Head = 0, Torso = 1, Legs = 2, Feet = 3 }

    /// <summary>
    /// Предмет одежды. Новая вещь = новый ассет (Create > Open World > Clothing),
    /// положить в Assets/Resources/Clothing. Слот выбирается в самом ассете.
    /// </summary>
    [CreateAssetMenu(menuName = "Open World/Clothing", fileName = "NewClothing")]
    public class ClothingItem : ScriptableObject
    {
        public string displayName = "Одежда";
        public ClothingSlot slot = ClothingSlot.Torso;
        public Color color = Color.white;
        [Tooltip("Необязательно: своя модель. Если пусто, рисуется цветная заготовка")]
        public GameObject modelPrefab;

        public string Id => name;

        public static string SlotName(ClothingSlot s)
        {
            switch (s)
            {
                case ClothingSlot.Head: return "Голова";
                case ClothingSlot.Torso: return "Торс";
                case ClothingSlot.Legs: return "Ноги";
                default: return "Обувь";
            }
        }
    }
}

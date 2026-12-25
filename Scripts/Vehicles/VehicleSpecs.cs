using UnityEngine;

namespace OpenWorld
{
    public enum VehicleType { SportsCar, Suv, Truck, Motorcycle, Bus }

    public enum DriveLayout { Front, Rear, All }

    /// <summary>
    /// Характеристики машины в виде данных. Новая машина = новый ассет
    /// (ПКМ в Project > Create > Open World > Vehicle Specs), без нового кода.
    /// </summary>
    [CreateAssetMenu(menuName = "Open World/Vehicle Specs", fileName = "NewVehicleSpecs")]
    public class VehicleSpecs : ScriptableObject
    {
        public string displayName = "Машина";
        public VehicleType type = VehicleType.SportsCar;
        public DriveLayout drive = DriveLayout.Rear;

        [Header("Масса и скорость")]
        public float mass = 1400f;
        public float maxSpeedKmh = 180f;
        [Tooltip("Разгон с места, м/с²")]
        public float acceleration = 7f;
        [Tooltip("Торможение, м/с²")]
        public float brakeDeceleration = 10f;

        [Header("Руль")]
        public float maxSteerAngle = 30f;
        [Tooltip("Во сколько раз уменьшается угол руля на максимальной скорости")]
        [Range(0.05f, 1f)] public float highSpeedSteerFactor = 0.3f;
        public float steerResponse = 6f;

        [Header("Подвеска и сцепление")]
        [Tooltip("Жёсткость бокового и продольного сцепления шин")]
        public float grip = 1.6f;
        [Tooltip("Частота подвески, Гц. Меньше - мягче")]
        public float suspensionFrequency = 2f;
        [Range(0.2f, 1f)] public float suspensionDamping = 0.6f;
        public float suspensionTravel = 0.3f;
        [Tooltip("Стабилизатор поперечной устойчивости (меньше кренов)")]
        public float antiRoll = 6000f;
        [Tooltip("Прижимная сила, Н на (м/с)²")]
        public float downforce = 0.5f;
        public float centerOfMassY = -0.1f;

        [Header("Только для мотоцикла")]
        public float maxLeanAngle = 35f;
        public float bikeStability = 60f;
        public float bikeDamping = 12f;

        public bool IsTwoWheeler => type == VehicleType.Motorcycle;
    }
}

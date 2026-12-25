using System.Collections.Generic;
using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Физика машины на WheelCollider. Все различия между машинами берутся из VehicleSpecs.
    /// Ввод (газ, руль, ручник) подаёт VehicleInteraction, пока в машине сидит игрок.
    /// Ось Z машины - вперёд. Начало координат - на высоте осей колёс.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        public static readonly List<VehicleController> All = new List<VehicleController>();

        [System.Serializable]
        public class Axle
        {
            public WheelCollider left;
            public WheelCollider right;   // у мотоцикла пустое
            public Transform leftVisual;
            public Transform rightVisual;
            public bool isFront;
        }

        public VehicleSpecs specs;
        public Axle[] axles;
        public Transform seat;
        [Tooltip("Куда ставить игрока при выходе (в локальных координатах машины)")]
        public Vector3 exitOffset = new Vector3(-2.3f, 0.2f, 0f);
        public float enterRadius = 4f;
        public float cameraDistance = 6f;
        public float cameraHeight = 2.2f;

        [HideInInspector] public float throttle;   // -1..1
        [HideInInspector] public float steer;      // -1..1
        [HideInInspector] public bool handbrake;
        [HideInInspector] public bool HasDriver;

        Rigidbody rb;
        Bounds localBounds;
        readonly List<WheelCollider> wheels = new List<WheelCollider>();
        float currentSteer;
        float wheelRadius = 0.35f;

        public string DisplayName => specs != null ? specs.displayName : name;
        public float SpeedKmh => rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;
        public Vector3 SeatPosition => seat != null ? seat.position : transform.position;

        /// <summary>Высота начала координат над землёй, когда машина стоит на колёсах.</summary>
        public float RideHeight
        {
            get
            {
                float r = 0.35f;
                if (axles != null && axles.Length > 0 && axles[0].left != null) r = axles[0].left.radius;
                float travel = specs != null ? specs.suspensionTravel : 0.3f;
                return r + travel * 0.5f;
            }
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            ComputeLocalBounds();
            if (specs == null)
            {
                Debug.LogError("[OpenWorld] У машины " + name + " не назначен Specs.");
                enabled = false;
                return;
            }
            ApplySpecs();
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void ApplySpecs()
        {
            rb.mass = specs.mass;
            rb.centerOfMass = new Vector3(0f, specs.centerOfMassY, 0f);
            rb.linearDamping = 0.02f;
            rb.angularDamping = 0.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            wheels.Clear();
            foreach (var a in axles)
            {
                if (a.left != null) wheels.Add(a.left);
                if (a.right != null) wheels.Add(a.right);
            }
            if (wheels.Count == 0)
            {
                Debug.LogError("[OpenWorld] У машины " + name + " нет WheelCollider.");
                enabled = false;
                return;
            }
            wheelRadius = wheels[0].radius;

            // Подвеска считается из массы: пружина держит свою долю массы с заданной частотой.
            float sprung = specs.mass / wheels.Count;
            float omega = 2f * Mathf.PI * specs.suspensionFrequency;
            float spring = sprung * omega * omega;
            float damper = 2f * specs.suspensionDamping * Mathf.Sqrt(spring * sprung);

            foreach (var w in wheels)
            {
                w.mass = 20f + specs.mass * 0.004f;
                w.suspensionDistance = specs.suspensionTravel;
                w.suspensionSpring = new JointSpring { spring = spring, damper = damper, targetPosition = 0.5f };

                WheelFrictionCurve f = w.forwardFriction;
                f.stiffness = specs.grip;
                w.forwardFriction = f;

                WheelFrictionCurve s = w.sidewaysFriction;
                s.stiffness = specs.grip;
                w.sidewaysFriction = s;
            }
        }

        bool IsDriven(Axle a)
        {
            switch (specs.drive)
            {
                case DriveLayout.All: return true;
                case DriveLayout.Front: return a.isFront;
                default: return !a.isFront;
            }
        }

        static float ForwardFactor(float speed, float maxSpeed)
        {
            float t = Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed);
            return Mathf.Clamp01(1f - t * t * t);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 vel = rb.linearVelocity;
            float fwdSpeed = Vector3.Dot(vel, transform.forward);
            float speed = vel.magnitude;
            float maxSpeed = specs.maxSpeedKmh / 3.6f;

            float thr = HasDriver ? Mathf.Clamp(throttle, -1f, 1f) : 0f;
            bool hb = HasDriver && handbrake;
            if (HasDriver && (Mathf.Abs(thr) > 0.01f || hb)) rb.WakeUp();

            // ---- Газ / тормоз / задний ход ----
            float motor = 0f;
            float brake = 0f;
            if (!HasDriver) brake = 1f;                                  // припаркована
            else if (thr > 0.01f)
            {
                if (fwdSpeed < -1f) brake = thr;                         // едем назад - сначала тормозим
                else motor = thr * ForwardFactor(fwdSpeed, maxSpeed);
            }
            else if (thr < -0.01f)
            {
                if (fwdSpeed > 1f) brake = -thr;                         // едем вперёд - тормозим
                else motor = (-fwdSpeed < maxSpeed * 0.25f) ? thr * 0.6f : 0f; // задний ход медленный
            }
            else brake = speed > 0.5f ? 0.06f : 0.5f;                    // торможение двигателем / стоим на месте

            float totalDrive = specs.acceleration * rb.mass * wheelRadius;
            float totalBrake = specs.brakeDeceleration * rb.mass * wheelRadius;

            int driven = 0;
            foreach (var a in axles)
                if (IsDriven(a)) driven += (a.left != null ? 1 : 0) + (a.right != null ? 1 : 0);
            float motorPerWheel = driven > 0 ? motor * totalDrive / driven : 0f;
            float brakePerWheel = brake * totalBrake / wheels.Count;
            float handbrakePerWheel = totalBrake / wheels.Count * 2f;

            // ---- Руль ----
            float speedT = Mathf.Clamp01(speed / maxSpeed);
            float maxAngle = Mathf.Lerp(specs.maxSteerAngle, specs.maxSteerAngle * specs.highSpeedSteerFactor, speedT);
            float target = HasDriver ? Mathf.Clamp(steer, -1f, 1f) : 0f;
            currentSteer = Mathf.Lerp(currentSteer, target, 1f - Mathf.Exp(-specs.steerResponse * dt));
            float angle = currentSteer * maxAngle;

            foreach (var a in axles)
            {
                float m = IsDriven(a) ? motorPerWheel : 0f;
                float b = brakePerWheel + (!a.isFront && hb ? handbrakePerWheel : 0f);
                float st = a.isFront ? angle : 0f;
                Apply(a.left, m, b, st);
                Apply(a.right, m, b, st);
                if (a.left != null && a.right != null) AntiRoll(a.left, a.right);
            }

            // ---- Прижимная сила ----
            if (specs.downforce > 0f)
                rb.AddForce(-transform.up * specs.downforce * speed * speed);

            if (specs.IsTwoWheeler) StabilizeBike(fwdSpeed);
        }

        static void Apply(WheelCollider w, float motor, float brake, float steerAngle)
        {
            if (w == null) return;
            w.motorTorque = motor;
            w.brakeTorque = brake;
            w.steerAngle = steerAngle;
        }

        void AntiRoll(WheelCollider l, WheelCollider r)
        {
            float travelL = 1f, travelR = 1f;
            bool gl = l.GetGroundHit(out WheelHit hl);
            bool gr = r.GetGroundHit(out WheelHit hr);
            if (gl) travelL = (-l.transform.InverseTransformPoint(hl.point).y - l.radius) / l.suspensionDistance;
            if (gr) travelR = (-r.transform.InverseTransformPoint(hr.point).y - r.radius) / r.suspensionDistance;
            float force = (travelL - travelR) * specs.antiRoll;
            if (gl) rb.AddForceAtPosition(l.transform.up * -force, l.transform.position);
            if (gr) rb.AddForceAtPosition(r.transform.up * force, r.transform.position);
        }

        /// <summary>Мотоцикл сам не стоит на двух колёсах: держим его вертикально и наклоняем в повороте.</summary>
        void StabilizeBike(float fwdSpeed)
        {
            Vector3 flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (flatFwd.sqrMagnitude < 0.01f) return;
            flatFwd.Normalize();
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);

            float leanT = Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 10f);
            float leanRad = currentSteer * specs.maxLeanAngle * leanT * Mathf.Deg2Rad;
            Vector3 targetUp = (Vector3.up + flatRight * Mathf.Tan(leanRad)).normalized;

            Vector3 axis = Vector3.Cross(transform.up, targetUp);
            float roll = Vector3.Dot(axis, transform.forward);
            float rollRate = Vector3.Dot(rb.angularVelocity, transform.forward);
            rb.AddTorque(transform.forward * (roll * specs.bikeStability - rollRate * specs.bikeDamping),
                ForceMode.Acceleration);
        }

        void LateUpdate()
        {
            foreach (var a in axles)
            {
                UpdateVisual(a.left, a.leftVisual);
                UpdateVisual(a.right, a.rightVisual);
            }
        }

        static void UpdateVisual(WheelCollider w, Transform visual)
        {
            if (w == null || visual == null) return;
            w.GetWorldPose(out Vector3 p, out Quaternion q);
            visual.SetPositionAndRotation(p, q);
        }

        // ---------- Посадка и высадка ----------

        /// <summary>Габариты кузова в локальных координатах машины (без колёсных коллайдеров).</summary>
        void ComputeLocalBounds()
        {
            bool has = false;
            Bounds b = new Bounds();

            void Add(Vector3 worldPoint)
            {
                Vector3 l = transform.InverseTransformPoint(worldPoint);
                if (!has) { b = new Bounds(l, Vector3.zero); has = true; }
                else b.Encapsulate(l);
            }

            void AddBox(Transform t, Vector3 center, Vector3 size)
            {
                Vector3 h = size * 0.5f;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            Add(t.TransformPoint(center + new Vector3(h.x * sx, h.y * sy, h.z * sz)));
            }

            foreach (var c in GetComponentsInChildren<Collider>())
            {
                if (c is WheelCollider || c.isTrigger) continue;
                if (c is BoxCollider bc) AddBox(c.transform, bc.center, bc.size);
                else if (c is MeshCollider mc && mc.sharedMesh != null)
                    AddBox(c.transform, mc.sharedMesh.bounds.center, mc.sharedMesh.bounds.size);
                else
                {
                    Bounds wb = c.bounds;
                    AddBox(transform, transform.InverseTransformPoint(wb.center), wb.size);
                }
            }

            if (!has) b = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1.5f, 4.5f));
            localBounds = b;
        }

        /// <summary>
        /// Расстояние от точки до ближайшей точки кузова (а не до центра машины),
        /// поэтому сесть можно у любого борта: хоть у капота автобуса, хоть у кузова грузовика.
        /// </summary>
        public float DistanceTo(Vector3 worldPoint)
        {
            Vector3 l = transform.InverseTransformPoint(worldPoint);
            Vector3 closest = localBounds.ClosestPoint(l);
            float scale = Mathf.Abs(transform.lossyScale.x);
            return (l - closest).magnitude * scale;
        }

        /// <summary>
        /// Безопасное место, куда встаёт игрок при выходе. Пробуем левый борт, правый, зад и перед;
        /// пропускаем места в воде, внутри деревьев и зданий. Если всё занято, ставим на крышу.
        /// </summary>
        public Vector3 GetExitPosition()
        {
            Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 ext = localBounds.extents;
            Vector3 ctr = localBounds.center;
            float ex = ext.x + 1.1f;
            float ez = ext.z + 1.3f;

            Vector3[] candidates =
            {
                exitOffset,
                new Vector3(-ex, 0f, ctr.z),
                new Vector3(ex, 0f, ctr.z),
                new Vector3(0f, 0f, ctr.z - ez),
                new Vector3(0f, 0f, ctr.z + ez),
                new Vector3(-ex, 0f, ctr.z - ez * 0.5f),
                new Vector3(ex, 0f, ctr.z - ez * 0.5f),
            };

            Vector3 firstGround = Vector3.zero;
            bool haveFirst = false;
            foreach (var local in candidates)
            {
                Vector3 p = transform.position + yaw * new Vector3(local.x, 0f, local.z);
                if (!TryFindGround(p, out Vector3 ground)) continue;
                if (!haveFirst) { firstGround = ground; haveFirst = true; }
                if (ground.y < WorldNoise.WaterLevel - 0.6f) continue;   // не высаживаем в воду
                if (Physics.CheckCapsule(ground + Vector3.up * 0.45f, ground + Vector3.up * 1.5f, 0.3f,
                        ~0, QueryTriggerInteraction.Ignore)) continue;   // занято
                return ground;
            }

            // Все места заняты: на крышу (не теряем игрока внутри машины).
            Vector3 roof = transform.TransformPoint(new Vector3(ctr.x, ctr.y + ext.y + 0.3f, ctr.z));
            return haveFirst ? firstGround + Vector3.up * 0.2f : roof;
        }

        /// <summary>Ищет землю под точкой, игнорируя саму машину.</summary>
        bool TryFindGround(Vector3 p, out Vector3 ground)
        {
            ground = p;
            Vector3 origin = new Vector3(p.x, transform.position.y + 4f, p.z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < best) { best = h.distance; ground = h.point + Vector3.up * 0.1f; found = true; }
            }
            return found;
        }
    }
}

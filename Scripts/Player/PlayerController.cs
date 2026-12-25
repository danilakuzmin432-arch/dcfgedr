using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenWorld
{
    /// <summary>
    /// Управление персонажем:
    ///  W A S D  - ходьба в разные стороны, Shift - бег, Пробел - прыжок (в воде - всплыть)
    ///  Мышь     - поворот камеры во все стороны
    ///  V        - переключение вида от 1-го и 3-го лица
    ///  Колесо   - приближение камеры в виде от 3-го лица
    ///  Esc      - освободить курсор, клик мышью - снова захватить
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Движение")]
        public float walkSpeed = 4.5f;
        public float runSpeed = 8f;
        public float acceleration = 25f;
        public float jumpHeight = 1.2f;
        public float gravity = -20f;

        [Header("Мышь")]
        [Tooltip("Градусов на один пиксель движения мыши")]
        public float mouseSensitivity = 0.1f;
        public float minPitch = -80f;
        public float maxPitch = 80f;
        public bool invertY = false;

        [Header("Камера")]
        public Transform cameraTransform;
        [Tooltip("Модель персонажа (поворачивается в сторону движения)")]
        public Transform bodyModel;
        public float eyeHeight = 1.65f;
        public float thirdPersonDistance = 3.5f;
        public float minDistance = 1.5f;
        public float maxDistance = 8f;
        public float shoulderOffset = 0.45f;
        public float cameraCollisionRadius = 0.25f;

        [Header("Вода")]
        public float waterLevel = 0f;

        /// <summary>true - вид от первого лица.</summary>
        public bool FirstPerson { get; private set; }
        /// <summary>Выключается, когда игрок сидит в машине и т.п.</summary>
        public bool ControlEnabled = true;

        CharacterController controller;
        Renderer[] bodyRenderers;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float yaw;
        float pitch = 10f;
        bool cursorLocked;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            bodyRenderers = GetComponentsInChildren<Renderer>();
            yaw = transform.eulerAngles.y;
        }

        void Start()
        {
            SetFirstPerson(false);
            LockCursor(true);
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            // Пока открыто меню, персонаж стоит (Esc и курсор ведёт MenuManager).
            if (GameState.MenuActive) return;
            if (GameState.HasMenus) cursorLocked = Cursor.lockState == CursorLockMode.Locked;

            HandleCursor(kb, mouse);
            if (!ControlEnabled) return;

            if (kb.vKey.wasPressedThisFrame) SetFirstPerson(!FirstPerson);

            if (cursorLocked)
            {
                Look(mouse);
                float scroll = mouse.scroll.ReadValue().y;
                if (!FirstPerson && Mathf.Abs(scroll) > 0.01f)
                    thirdPersonDistance = Mathf.Clamp(thirdPersonDistance - Mathf.Sign(scroll) * 0.5f, minDistance, maxDistance);
            }
            Move(kb);
        }

        void LateUpdate()
        {
            UpdateCamera();
        }

        // ---------- Курсор ----------

        void HandleCursor(Keyboard kb, Mouse mouse)
        {
            if (GameState.HasMenus) return;   // с меню Esc открывает паузу
            if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            else if (!cursorLocked && mouse.leftButton.wasPressedThisFrame) LockCursor(true);
        }

        void LockCursor(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ---------- Мышь ----------

        void Look(Mouse mouse)
        {
            Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
            yaw += d.x;
            pitch += invertY ? d.y : -d.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        // ---------- Ходьба ----------

        void Move(Keyboard kb)
        {
            float dt = Time.deltaTime;

            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);

            // Направление ходьбы считается от направления камеры.
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);

            bool inWater = transform.position.y < waterLevel - 0.7f;
            float speed = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
            if (inWater) speed *= 0.55f;

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, dir * speed, acceleration * dt);

            if (inWater)
            {
                // Плывём: тянет к поверхности, Пробел - всплыть.
                float desired = (waterLevel - 1.1f - transform.position.y) * 3f;
                if (kb.spaceKey.isPressed) desired = 3f;
                verticalVelocity = Mathf.Lerp(verticalVelocity, desired, dt * 5f);
            }
            else
            {
                if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                if (controller.isGrounded && kb.spaceKey.wasPressedThisFrame)
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                verticalVelocity += gravity * dt;
            }

            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);

            RotateBody(dt);
        }

        void RotateBody(float dt)
        {
            if (bodyModel == null) return;
            Vector3 face;
            if (FirstPerson) face = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            else if (horizontalVelocity.sqrMagnitude > 0.2f) face = horizontalVelocity;
            else return;
            face.y = 0f;
            Quaternion target = Quaternion.LookRotation(face);
            bodyModel.rotation = Quaternion.RotateTowards(bodyModel.rotation, target, 720f * dt);
        }

        // ---------- Для других скриптов ----------

        /// <summary>Направление взгляда по горизонтали, градусы.</summary>
        public float Yaw => yaw;

        /// <summary>Вызывается после выхода из машины: берём курс машины, гасим скорость, возвращаем курсор.</summary>
        public void OnExitVehicle(float newYaw)
        {
            yaw = newYaw;
            pitch = 10f;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            if (!GameState.MenuActive) LockCursor(true);
        }

        /// <summary>Пересобрать список частей тела (после того как надета новая одежда).</summary>
        public void RefreshRenderers()
        {
            bodyRenderers = GetComponentsInChildren<Renderer>();
            SetFirstPerson(FirstPerson);
        }

        // ---------- Камера ----------

        public void SetFirstPerson(bool value)
        {
            FirstPerson = value;
            if (bodyRenderers == null) return;
            // В первом лице тело не рисуем, но оставляем тень.
            var mode = value ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                             : UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var r in bodyRenderers) r.shadowCastingMode = mode;
        }

        void UpdateCamera()
        {
            if (cameraTransform == null) return;

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 head = transform.position + Vector3.up * eyeHeight;

            if (FirstPerson)
            {
                cameraTransform.SetPositionAndRotation(head + rot * Vector3.forward * 0.1f, rot);
                return;
            }

            Vector3 pivot = head + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * shoulderOffset;
            Vector3 back = rot * Vector3.back;
            float dist = thirdPersonDistance;
            // Камера не должна уходить в стены и землю.
            if (Physics.SphereCast(pivot, cameraCollisionRadius, back, out RaycastHit hit, dist,
                    ~0, QueryTriggerInteraction.Ignore))
            {
                dist = Mathf.Max(0.3f, hit.distance - 0.05f);
            }
            cameraTransform.SetPositionAndRotation(pivot + back * dist, rot);
        }
    }
}

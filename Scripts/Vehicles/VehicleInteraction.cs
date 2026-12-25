using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenWorld
{
    /// <summary>
    /// Висит на игроке. E (или F) - сесть в ближайшую машину / выйти.
    /// В машине: W/S - газ и тормоз (назад), A/D - руль, Пробел - ручной тормоз,
    /// мышь - осмотреться вокруг машины, колесо - дальность камеры, Esc - освободить курсор.
    /// Пока игрок за рулём, PlayerController выключен, а камеру ведёт этот скрипт.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(CharacterController))]
    public class VehicleInteraction : MonoBehaviour
    {
        public VehicleController Current { get; private set; }

        /// <summary>true, пока игрок сидит за рулём.</summary>
        public bool IsDriving => driving;

        /// <summary>Ближайшая машина, в которую можно сесть (null, если рядом нет).</summary>
        public VehicleController Nearest => nearest;

        PlayerController player;
        CharacterController cc;
        readonly System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();
        Transform cam;
        VehicleController nearest;
        bool driving;
        float camYaw;
        float orbitYaw;
        float zoom = 1f;
        GUIStyle smallStyle, bigStyle, centerStyle;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            cc = GetComponent<CharacterController>();
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null) return;

            // Меню открыто: ввод не принимаем, машина не получает газ.
            if (GameState.MenuActive)
            {
                if (driving && Current != null) { Current.throttle = 0f; Current.steer = 0f; Current.handbrake = true; }
                return;
            }

            // Машину могли удалить, пока мы сидели внутри.
            if (driving && Current == null)
            {
                FinishExit(transform.position);
                return;
            }

            if (!driving)
            {
                nearest = FindNearest();
                if (nearest != null && InteractPressed(kb)) Enter(nearest);
                return;
            }

            float t = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                    - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            float s = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                    - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            Current.throttle = t;
            Current.steer = s;
            Current.handbrake = kb.spaceKey.isPressed;

            if (InteractPressed(kb)) { Exit(); return; }

            if (GameState.HasMenus) { /* курсор и Esc ведёт MenuManager */ }
            else if (kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (mouse != null && Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                float dx = mouse.delta.ReadValue().x;
                if (Mathf.Abs(dx) > 0.5f) orbitYaw += dx * 0.2f;
                else orbitYaw = Mathf.MoveTowards(orbitYaw, 0f, 30f * Time.deltaTime);
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) zoom = Mathf.Clamp(zoom - Mathf.Sign(scroll) * 0.1f, 0.6f, 1.8f);
            }
        }

        void LateUpdate()
        {
            if (!driving || Current == null) return;

            // Игрок едет вместе с машиной, чтобы WorldStreamer грузил мир вокруг неё.
            transform.position = Current.SeatPosition;

            if (cam == null)
                cam = player.cameraTransform != null ? player.cameraTransform
                    : (Camera.main != null ? Camera.main.transform : null);
            if (cam == null) return;

            float vehicleYaw = Current.transform.eulerAngles.y;
            camYaw = Mathf.LerpAngle(camYaw, vehicleYaw, 1f - Mathf.Exp(-5f * Time.deltaTime));

            Quaternion rot = Quaternion.Euler(12f, camYaw + orbitYaw, 0f);
            Vector3 focus = Current.transform.position + Vector3.up * (Current.cameraHeight * 0.5f);
            Vector3 pos = focus + rot * Vector3.back * (Current.cameraDistance * zoom);

            // Камера не уходит под землю.
            if (WorldStreamer.Instance != null)
            {
                float ground = WorldNoise.Height(pos.x, pos.z);
                pos.y = Mathf.Max(pos.y, ground + 0.6f);
            }
            cam.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos));
        }

        static bool InteractPressed(Keyboard kb)
        {
            return kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame;
        }

        /// <summary>Ищем машину по расстоянию до кузова (а не до центра), чтобы сесть можно было у любого борта.</summary>
        VehicleController FindNearest()
        {
            VehicleController best = null;
            float bestDist = float.MaxValue;
            Vector3 chest = transform.position + Vector3.up * 0.9f;
            foreach (var v in VehicleController.All)
            {
                if (v == null || v.HasDriver) continue;
                float d = v.DistanceTo(chest);
                if (d <= v.enterRadius && d < bestDist) { best = v; bestDist = d; }
            }
            return best;
        }

        void Enter(VehicleController v)
        {
            Current = v;
            driving = true;
            v.HasDriver = true;
            v.throttle = 0f;
            v.steer = 0f;
            v.handbrake = false;

            player.enabled = false;
            cc.enabled = false;

            // Прячем персонажа (и надетую одежду): он «сидит» внутри.
            hidden.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }

            camYaw = v.transform.eulerAngles.y;
            orbitYaw = 0f;
            zoom = 1f;
            nearest = null;
        }

        void Exit()
        {
            Vector3 pos = Current.GetExitPosition();
            Current.HasDriver = false;
            Current.throttle = 0f;
            Current.steer = 0f;
            Current.handbrake = false;
            float exitYaw = Current.transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, exitYaw, 0f);
            FinishExit(pos);
            player.OnExitVehicle(exitYaw);
        }

        void FinishExit(Vector3 pos)
        {
            transform.position = pos;
            cc.enabled = true;
            foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            player.enabled = true;
            Current = null;
            driving = false;
        }

        // ---------- Подсказки на экране ----------
        void EnsureStyles()
        {
            if (smallStyle != null) return;
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            smallStyle.normal.textColor = Color.white;
            bigStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.LowerRight, fontStyle = FontStyle.Bold };
            bigStyle.normal.textColor = Color.white;
            centerStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            centerStyle.normal.textColor = Color.white;
        }

        void OnGUI()
        {
            if (GameState.MenuActive) return;
            EnsureStyles();
            if (driving && Current != null)
            {
                string text = Current.DisplayName + "\n" + Mathf.RoundToInt(Current.SpeedKmh) + " км/ч";
                GUI.Label(new Rect(Screen.width - 340, Screen.height - 120, 320, 100), text, bigStyle);
                GUI.Label(new Rect(20, Screen.height - 44, 900, 30),
                    "W/S - газ и тормоз   A/D - руль   Пробел - ручник   E - выйти", smallStyle);
            }
            else if (nearest != null)
            {
                GUI.Label(new Rect(0, Screen.height * 0.72f, Screen.width, 40),
                    "E - сесть: " + nearest.DisplayName, centerStyle);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenWorld
{
    /// <summary>
    /// Оружие игрока. Всё берётся из WeaponData (урон, скорострельность, боезапас), код общий для любого оружия.
    ///  ЛКМ - огонь, R - перезарядка, 1-9 - выбрать оружие из списка, 0 - убрать оружие.
    /// Выстрел - мгновенный луч из центра экрана. Оружие, выбранное в меню (PlayerLoadout), берётся в руки.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    [DefaultExecutionOrder(100)]   // после PlayerController, чтобы оружие не отставало от камеры
    public class WeaponController : MonoBehaviour
    {
        public static WeaponController Instance { get; private set; }

        class Ammo { public int mag; public int reserve; }

        PlayerController pc;
        VehicleInteraction vehicle;
        Material baseMat;

        WeaponData current;
        readonly Dictionary<string, Ammo> ammo = new Dictionary<string, Ammo>();
        Ammo cur;
        float nextFire;
        bool reloading;
        float reloadEnd;

        Transform holder;
        GameObject visual;
        Material visualMat;
        Material flashMat;
        GameObject flash;
        float flashEnd;
        float hitMarkUntil;
        float lastDamage;
        GUIStyle ammoStyle, nameStyle, hintStyle, dmgStyle;
        Texture2D white;

        public WeaponData Current => current;

        void Awake()
        {
            Instance = this;
            pc = GetComponent<PlayerController>();
            vehicle = GetComponent<VehicleInteraction>();
            baseMat = CharacterOutfit.BaseMaterial(pc);
            white = Texture2D.whiteTexture;
        }

        void OnEnable() { PlayerLoadout.Changed += OnLoadoutChanged; }
        void OnDisable() { PlayerLoadout.Changed -= OnLoadoutChanged; }

        void Start()
        {
            holder = new GameObject("Weapon Holder").transform;   // не дочерний игроку, чтобы не прятаться вместе с телом в 1-м лице
            Equip(PlayerLoadout.GetWeapon());
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (holder != null) Destroy(holder.gameObject);
            if (visualMat != null) Destroy(visualMat);
            if (flashMat != null) Destroy(flashMat);
        }

        void OnLoadoutChanged()
        {
            WeaponData w = PlayerLoadout.GetWeapon();
            if (w != current) Equip(w);
        }

        // ---------- Выбор оружия ----------

        void Equip(WeaponData w)
        {
            current = w;
            reloading = false;
            cur = null;
            if (w != null)
            {
                if (!ammo.TryGetValue(w.Id, out cur))
                {
                    cur = new Ammo { mag = w.magazineSize, reserve = w.reserveAmmo };
                    ammo[w.Id] = cur;
                }
            }
            BuildVisual();
        }

        /// <summary>Полный боезапас для всего оружия (кнопка в меню).</summary>
        public void RefillAll()
        {
            foreach (var w in GameDatabase.Weapons)
                ammo[w.Id] = new Ammo { mag = w.magazineSize, reserve = w.reserveAmmo };
            if (current != null) ammo.TryGetValue(current.Id, out cur);
            reloading = false;
        }

        void BuildVisual()
        {
            if (visual != null) Destroy(visual);
            if (visualMat != null) Destroy(visualMat);
            if (flashMat != null) Destroy(flashMat);
            visual = null;
            visualMat = null;
            flash = null;
            if (current == null || holder == null) return;

            visual = new GameObject("Weapon Model");
            visual.transform.SetParent(holder, false);

            if (current.modelPrefab != null)
            {
                var m = Instantiate(current.modelPrefab, visual.transform);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.identity;
                foreach (var c in m.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
            }
            else
            {
                // Заготовка из кубиков: ствол/корпус и рукоять. Длина вдоль оси Z (вперёд).
                visualMat = CharacterOutfit.MakeMaterial(baseMat, current.color);
                Vector3 s = current.modelSize;
                AddCube("Body", new Vector3(0f, 0f, s.z * 0.5f), new Vector3(s.x, s.y * 0.55f, s.z));
                AddCube("Grip", new Vector3(0f, -s.y * 0.5f, s.z * 0.12f), new Vector3(s.x * 0.9f, s.y * 0.8f, s.x * 1.4f));
                if (s.z > 0.5f)
                    AddCube("Barrel", new Vector3(0f, s.y * 0.05f, s.z + s.z * 0.15f), new Vector3(s.x * 0.45f, s.x * 0.45f, s.z * 0.3f));
            }

            // Вспышка выстрела на конце ствола.
            Vector3 sz = current.modelSize;
            var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(f.GetComponent<Collider>());
            f.name = "Muzzle Flash";
            f.transform.SetParent(visual.transform, false);
            f.transform.localPosition = new Vector3(0f, 0f, sz.z * (sz.z > 0.5f ? 1.35f : 1.05f));
            f.transform.localScale = Vector3.one * 0.12f;
            flashMat = CharacterOutfit.MakeMaterial(baseMat, new Color(1f, 0.85f, 0.3f));
            f.GetComponent<Renderer>().sharedMaterial = flashMat;
            flash = f;
            flash.SetActive(false);

            if (IsDriving) visual.SetActive(false);
        }

        void AddCube(string n, Vector3 pos, Vector3 size)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(c.GetComponent<Collider>());
            c.name = n;
            c.transform.SetParent(visual.transform, false);
            c.transform.localPosition = pos;
            c.transform.localScale = size;
            c.GetComponent<Renderer>().sharedMaterial = visualMat;
        }

        bool IsDriving => vehicle != null && vehicle.IsDriving;

        // ---------- Ввод ----------

        void Update()
        {
            if (GameState.MenuActive || IsDriving) return;
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            HandleNumberKeys(kb);

            if (current == null || cur == null) return;

            if (reloading)
            {
                if (Time.time >= reloadEnd) FinishReload();
                return;
            }

            if (kb.rKey.wasPressedThisFrame && cur.mag < current.magazineSize && cur.reserve > 0)
            {
                StartReload();
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked || GameState.JustClosedMenu) return;

            bool wantsFire = current.automatic ? mouse.leftButton.isPressed : mouse.leftButton.wasPressedThisFrame;
            if (wantsFire && Time.time >= nextFire)
            {
                if (cur.mag > 0) Fire();
                else if (cur.reserve > 0) StartReload();
            }
        }

        void HandleNumberKeys(Keyboard kb)
        {
            var list = GameDatabase.Weapons;
            for (int i = 0; i < 9 && i < list.Count; i++)
            {
                if (kb[Key.Digit1 + i].wasPressedThisFrame) { PlayerLoadout.SetWeapon(list[i]); return; }
            }
            if (kb.digit0Key.wasPressedThisFrame) PlayerLoadout.SetWeapon(null);
        }

        void StartReload()
        {
            reloading = true;
            reloadEnd = Time.time + current.reloadTime;
        }

        void FinishReload()
        {
            reloading = false;
            int need = current.magazineSize - cur.mag;
            int take = Mathf.Min(need, cur.reserve);
            cur.mag += take;
            cur.reserve -= take;
        }

        void Fire()
        {
            cur.mag--;
            nextFire = Time.time + 1f / Mathf.Max(0.01f, current.fireRate);

            Transform ct = pc.cameraTransform != null ? pc.cameraTransform : (Camera.main != null ? Camera.main.transform : null);
            if (ct == null) return;

            for (int p = 0; p < Mathf.Max(1, current.pellets); p++)
            {
                Vector3 dir = ct.forward;
                if (current.spread > 0f)
                {
                    Vector2 r = Random.insideUnitCircle * Mathf.Tan(current.spread * Mathf.Deg2Rad);
                    dir = (ct.forward + ct.right * r.x + ct.up * r.y).normalized;
                }
                Shoot(ct.position, dir);
            }

            if (flash != null) { flash.SetActive(true); flashEnd = Time.time + 0.05f; }
        }

        void Shoot(Vector3 origin, Vector3 dir)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, current.range, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            RaycastHit hit = default;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;   // не стреляем в себя
                if (h.distance < best) { best = h.distance; hit = h; found = true; }
            }
            if (!found) return;

            var target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                target.TakeDamage(current.damage, hit.point);
                hitMarkUntil = Time.time + 0.18f;
                lastDamage = current.damage;
            }
            if (hit.rigidbody != null)
                hit.rigidbody.AddForceAtPosition(dir * current.damage * 3f, hit.point, ForceMode.Impulse);

            SpawnSpark(hit.point + hit.normal * 0.02f);
        }

        void SpawnSpark(Vector3 pos)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(s.GetComponent<Collider>());
            s.transform.position = pos;
            s.transform.localScale = Vector3.one * 0.12f;
            s.GetComponent<Renderer>().sharedMaterial = visualMat != null ? visualMat : baseMat;
            s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(s, 0.12f);
        }

        // ---------- Положение оружия ----------

        void LateUpdate()
        {
            if (flash != null && flash.activeSelf && Time.time >= flashEnd) flash.SetActive(false);
            if (holder == null || visual == null) return;

            bool show = !IsDriving;
            if (visual.activeSelf != show) visual.SetActive(show);
            if (!show) return;

            Transform ct = pc.cameraTransform != null ? pc.cameraTransform : (Camera.main != null ? Camera.main.transform : null);
            if (ct == null) return;

            Quaternion rot = ct.rotation;
            Vector3 pos;
            if (pc.FirstPerson)
                pos = ct.position + rot * new Vector3(0.22f, -0.2f, 0.45f);
            else
            {
                Quaternion yaw = Quaternion.Euler(0f, ct.eulerAngles.y, 0f);
                pos = transform.position + Vector3.up * 1.2f + yaw * new Vector3(0.4f, 0f, 0.3f);
            }

            if (reloading)
            {
                float t = Mathf.InverseLerp(reloadEnd - current.reloadTime, reloadEnd, Time.time);
                float dip = Mathf.Sin(t * Mathf.PI);
                pos += rot * new Vector3(0f, -0.18f * dip, 0f);
                rot = rot * Quaternion.Euler(35f * dip, 0f, 0f);
            }
            holder.SetPositionAndRotation(pos, rot);
        }

        // ---------- Интерфейс ----------

        void EnsureStyles()
        {
            if (ammoStyle != null) return;
            ammoStyle = new GUIStyle(GUI.skin.label) { fontSize = 44, alignment = TextAnchor.LowerRight, fontStyle = FontStyle.Bold };
            ammoStyle.normal.textColor = Color.white;
            nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.LowerRight };
            nameStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            dmgStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            dmgStyle.normal.textColor = new Color(1f, 0.35f, 0.3f);
        }

        void DrawRect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (GameState.MenuActive || IsDriving) return;
            EnsureStyles();

            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            if (current != null)
            {
                // Прицел.
                Color cc = Time.time < hitMarkUntil ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 1f, 1f, 0.9f);
                DrawRect(new Rect(cx - 1, cy - 9, 2, 6), cc);
                DrawRect(new Rect(cx - 1, cy + 3, 2, 6), cc);
                DrawRect(new Rect(cx - 9, cy - 1, 6, 2), cc);
                DrawRect(new Rect(cx + 3, cy - 1, 6, 2), cc);
                if (Time.time < hitMarkUntil)
                    GUI.Label(new Rect(cx + 18, cy - 40, 120, 30), "-" + Mathf.RoundToInt(lastDamage), dmgStyle);

                if (cur != null)
                {
                    GUI.Label(new Rect(Screen.width - 420, Screen.height - 110, 400, 60), cur.mag + " / " + cur.reserve, ammoStyle);
                    string status = current.displayName;
                    if (reloading) status += "  -  перезарядка...";
                    else if (cur.mag == 0 && cur.reserve == 0) status += "  -  нет патронов";
                    GUI.Label(new Rect(Screen.width - 620, Screen.height - 52, 600, 30), status, nameStyle);
                }
            }
            GUI.Label(new Rect(20, Screen.height - 36, 1100, 26),
                "ЛКМ - огонь   R - перезарядка   1-9 - оружие   V - вид   E - машина   Esc - меню", hintStyle);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace OpenWorld
{
    /// <summary>
    /// Главное меню, меню паузы (Esc) и экран снаряжения (оружие и одежда по слотам).
    /// Нарисовано через OnGUI, поэтому не нужны ни Canvas, ни EventSystem: достаточно одного объекта в сцене.
    /// Выбор сразу применяется к персонажу (через PlayerLoadout) и сохраняется между запусками.
    /// </summary>
    public class MenuManager : MonoBehaviour
    {
        public static MenuManager Instance { get; private set; }

        enum Screen_ { Main, Pause, Loadout }

        Screen_ screen = Screen_.Main;
        Screen_ loadoutBack = Screen_.Main;
        bool playing;                     // игра идёт (меню закрыто)
        Vector2 weaponScroll;

        GUIStyle title, sub, button, label, small, box, header;
        Texture2D white;

        void Awake()
        {
            Instance = this;
            GameState.HasMenus = true;
            white = Texture2D.whiteTexture;
            Open(Screen_.Main);
        }

        void OnDestroy()
        {
            if (Instance != this) return;      // новая сцена уже создала свой MenuManager
            Instance = null;
            GameState.HasMenus = false;
            GameState.SetMenuActive(false);
        }

        // ---------- Состояния ----------

        void Open(Screen_ s)
        {
            screen = s;
            playing = false;
            GameState.SetMenuActive(true);
        }

        void Resume()
        {
            playing = true;
            GameState.SetMenuActive(false);
        }

        void Update()
        {
            if (GameState.MenuActive)
            {
                // Курсор должен быть свободен, пока открыто меню (другие скрипты могли его захватить).
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible) Cursor.visible = true;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (!GameState.MenuActive) Open(Screen_.Pause);
            else if (screen == Screen_.Pause) Resume();
            else if (screen == Screen_.Loadout) screen = loadoutBack;
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0
                ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        // ---------- Рисование ----------

        void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 96, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            sub = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            sub.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
            label = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleLeft };
            label.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperLeft, wordWrap = true };
            small.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            header = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            header.normal.textColor = new Color(1f, 0.85f, 0.4f);
            box = new GUIStyle(GUI.skin.box) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            box.normal.textColor = Color.white;
        }

        void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (!GameState.MenuActive) return;
            EnsureStyles();

            // Рисуем в «виртуальных» 1080 пикселях по высоте, чтобы меню выглядело одинаково на любом экране.
            float k = UnityEngine.Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            float W = UnityEngine.Screen.width / k;
            const float H = 1080f;

            Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, screen == Screen_.Main ? 0.55f : 0.7f));

            switch (screen)
            {
                case Screen_.Main: DrawMain(W, H); break;
                case Screen_.Pause: DrawPause(W, H); break;
                default: DrawLoadout(W, H); break;
            }
            GUI.matrix = Matrix4x4.identity;
        }

        bool Btn(float cx, float y, string text, float w = 520f, float h = 78f)
        {
            return GUI.Button(new Rect(cx - w * 0.5f, y, w, h), text, button);
        }

        void DrawMain(float W, float H)
        {
            GUI.Label(new Rect(0, 150, W, 120), "OPEN WORLD", title);
            GUI.Label(new Rect(0, 255, W, 40), "Бесконечный мир. Машины. Оружие. Одежда.", sub);

            float cx = W * 0.5f;
            if (Btn(cx, 400, playing ? "Продолжить" : "Играть")) Resume();
            if (Btn(cx, 500, "Снаряжение")) { loadoutBack = Screen_.Main; screen = Screen_.Loadout; }
            if (Btn(cx, 600, "Выход")) Quit();

            GUI.Label(new Rect(0, H - 110, W, 80),
                "WASD - ходьба   Shift - бег   Пробел - прыжок   V - вид 1/3 лица   E - машина\nЛКМ - огонь   R - перезарядка   1-9 - оружие   Esc - пауза",
                sub);
        }

        void DrawPause(float W, float H)
        {
            GUI.Label(new Rect(0, 200, W, 110), "ПАУЗА", title);
            float cx = W * 0.5f;
            if (Btn(cx, 380, "Продолжить")) Resume();
            if (Btn(cx, 480, "Снаряжение")) { loadoutBack = Screen_.Pause; screen = Screen_.Loadout; }
            if (Btn(cx, 580, "В главное меню")) ToMainMenu();
            if (Btn(cx, 680, "Выход")) Quit();
        }

        // ---------- Экран снаряжения ----------

        void DrawLoadout(float W, float H)
        {
            Rect panel = new Rect(W * 0.5f - 800f, 70f, 1600f, 940f);
            Fill(panel, new Color(0.08f, 0.09f, 0.11f, 0.95f));
            GUI.Label(new Rect(panel.x + 40, panel.y + 15, 800, 70), "СНАРЯЖЕНИЕ", header);

            DrawWeapons(panel);
            DrawClothing(panel);

            if (GUI.Button(new Rect(panel.x + 40, panel.yMax - 100, 420, 70), "Пополнить патроны", button))
            {
                if (WeaponController.Instance != null) WeaponController.Instance.RefillAll();
            }
            if (GUI.Button(new Rect(panel.xMax - 460, panel.yMax - 100, 420, 70), "Назад", button))
                screen = loadoutBack;
        }

        void DrawWeapons(Rect panel)
        {
            float x = panel.x + 40, y = panel.y + 100;
            GUI.Label(new Rect(x, y, 600, 44), "Оружие", header);
            y += 56;

            var list = GameDatabase.Weapons;
            WeaponData selected = PlayerLoadout.GetWeapon();

            const float rowH = 58f;
            Rect view = new Rect(x, y, 680, 330);
            Rect content = new Rect(0, 0, 660, (list.Count + 1) * rowH);
            weaponScroll = GUI.BeginScrollView(view, weaponScroll, content);

            Color old = GUI.backgroundColor;
            GUI.backgroundColor = selected == null ? new Color(0.4f, 1f, 0.5f) : old;
            if (GUI.Button(new Rect(0, 0, 650, rowH - 6), "Без оружия", button)) PlayerLoadout.SetWeapon(null);
            for (int i = 0; i < list.Count; i++)
            {
                GUI.backgroundColor = list[i] == selected ? new Color(0.4f, 1f, 0.5f) : old;
                if (GUI.Button(new Rect(0, (i + 1) * rowH, 650, rowH - 6), list[i].displayName, button))
                    PlayerLoadout.SetWeapon(list[i]);
            }
            GUI.backgroundColor = old;
            GUI.EndScrollView();

            // Характеристики выбранного оружия.
            Rect stats = new Rect(x, y + 345, 680, 270);
            Fill(stats, new Color(1f, 1f, 1f, 0.06f));
            if (selected == null)
            {
                GUI.Label(new Rect(stats.x + 16, stats.y + 12, stats.width - 32, 200), "Без оружия: руки свободны.", small);
                return;
            }
            string pellets = selected.pellets > 1 ? " x " + selected.pellets : "";
            string txt =
                selected.displayName + "\n" +
                "Урон: " + selected.damage.ToString("0.#") + pellets + "\n" +
                "Скорострельность: " + selected.fireRate.ToString("0.#") + " выстр./с (" + (selected.automatic ? "очередь" : "одиночные") + ")\n" +
                "Магазин: " + selected.magazineSize + "   Запас: " + selected.reserveAmmo + "\n" +
                "Перезарядка: " + selected.reloadTime.ToString("0.#") + " с   Дальность: " + selected.range.ToString("0") + " м\n" +
                "Урон в секунду: " + selected.DamagePerSecond.ToString("0");
            GUI.Label(new Rect(stats.x + 16, stats.y + 12, stats.width - 32, stats.height - 24), txt, small);
        }

        void DrawClothing(Rect panel)
        {
            float x = panel.x + 800, y = panel.y + 100;
            GUI.Label(new Rect(x, y, 600, 44), "Одежда", header);
            y += 70;

            for (int s = 0; s < 4; s++)
            {
                var slot = (ClothingSlot)s;
                GUI.Label(new Rect(x, y, 300, 40), ClothingItem.SlotName(slot), label);

                var list = GameDatabase.ClothingFor(slot);
                ClothingItem cur = PlayerLoadout.GetClothing(slot);
                int index = -1;                           // -1 - ничего не надето
                for (int i = 0; i < list.Count; i++) if (list[i] == cur) index = i;

                if (GUI.Button(new Rect(x, y + 44, 72, 72), "<", button)) Step(slot, list, index, -1);

                Rect nameRect = new Rect(x + 84, y + 44, 560, 72);
                Fill(nameRect, new Color(1f, 1f, 1f, 0.08f));
                if (cur != null) Fill(new Rect(nameRect.x + 12, nameRect.y + 16, 40, 40), cur.color);
                GUI.Label(new Rect(nameRect.x + (cur != null ? 66 : 16), nameRect.y, 480, 72),
                    cur != null ? cur.displayName : "- ничего -", label);

                if (GUI.Button(new Rect(x + 656, y + 44, 72, 72), ">", button)) Step(slot, list, index, +1);
                y += 150;
            }
        }

        static void Step(ClothingSlot slot, System.Collections.Generic.IReadOnlyList<ClothingItem> list, int index, int dir)
        {
            // Круг: ничего -> вещь 1 -> вещь 2 -> ... -> ничего.
            int count = list.Count + 1;
            int pos = index + 1;                         // 0 - ничего
            pos = ((pos + dir) % count + count) % count;
            PlayerLoadout.SetClothing(slot, pos == 0 ? null : list[pos - 1]);
        }
    }
}

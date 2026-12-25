using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Общее состояние игры: открыто ли меню. Пока меню открыто, игрок, машина и оружие
    /// не реагируют на ввод, время стоит (Time.timeScale = 0), курсор свободен.
    /// </summary>
    public static class GameState
    {
        /// <summary>true, если в сцене есть MenuManager (тогда Esc открывает паузу).</summary>
        public static bool HasMenus { get; set; }

        /// <summary>true, пока открыто главное меню, пауза или экран снаряжения.</summary>
        public static bool MenuActive { get; private set; }

        /// <summary>Когда меню закрылось в последний раз (Time.unscaledTime).</summary>
        public static float MenuClosedAt { get; private set; } = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            HasMenus = false;
            MenuActive = false;
            MenuClosedAt = -10f;
        }

        public static void SetMenuActive(bool active)
        {
            if (MenuActive && !active) MenuClosedAt = Time.unscaledTime;
            MenuActive = active;
            Time.timeScale = active ? 0f : 1f;
            Cursor.lockState = active ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = active;
        }

        /// <summary>Прошло ли достаточно времени после закрытия меню (чтобы клик по кнопке не стал выстрелом).</summary>
        public static bool JustClosedMenu => Time.unscaledTime - MenuClosedAt < 0.25f;
    }
}

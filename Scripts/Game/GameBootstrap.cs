using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenWorld
{
    /// <summary>
    /// Сам подключает меню, оружие, одежду и мишени к игроку при запуске любой сцены, где есть PlayerController.
    /// Поэтому ничего вручную в сцену добавлять не нужно: достаточно скриптов в проекте.
    /// (Если нужно убрать часть - просто удалите нужный компонент из сцены и отключите его здесь.)
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Ensure(scene);
        }

        static T FindIn<T>(Scene scene) where T : Object
        {
            foreach (var o in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                var c = o as Component;
                if (c != null && c.gameObject.scene == scene) return o;
            }
            return null;
        }

        static void Ensure(Scene scene)
        {
            var pc = FindIn<PlayerController>(scene);
            if (pc == null) return;

            GameObject p = pc.gameObject;
            if (p.GetComponent<CharacterOutfit>() == null) p.AddComponent<CharacterOutfit>();
            if (p.GetComponent<WeaponController>() == null) p.AddComponent<WeaponController>();

            if (FindIn<MenuManager>(scene) == null)
            {
                var go = new GameObject("Game Menu");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<MenuManager>();
            }

            if (FindIn<TargetRange>(scene) == null)
            {
                var go = new GameObject("Target Range");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<TargetRange>().player = p.transform;
            }
        }
    }
}

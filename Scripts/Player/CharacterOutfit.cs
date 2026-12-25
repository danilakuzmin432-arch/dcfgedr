using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Одежда персонажа по слотам: голова, торс, ноги, обувь.
    /// Читает PlayerLoadout и надевает выбранные вещи. Для каждой вещи берётся её модель (если задана)
    /// или цветная заготовка по форме слота. Пока модели персонажа нет, это видно на капсуле-игроке.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class CharacterOutfit : MonoBehaviour
    {
        PlayerController pc;
        VehicleInteraction vehicle;
        Transform body;
        Material baseMat;
        readonly GameObject[] pieces = new GameObject[4];
        readonly Material[] mats = new Material[4];

        void Awake()
        {
            pc = GetComponent<PlayerController>();
            vehicle = GetComponent<VehicleInteraction>();
            body = pc.bodyModel != null ? pc.bodyModel : transform;
            baseMat = BaseMaterial(pc);
        }

        void OnEnable() { PlayerLoadout.Changed += Apply; }
        void OnDisable() { PlayerLoadout.Changed -= Apply; }
        void Start() { Apply(); }

        /// <summary>Материал тела игрока: с него делаются материалы одежды и оружия (так подходит любой шейдер/URP).</summary>
        public static Material BaseMaterial(PlayerController pc)
        {
            Renderer r = pc.bodyModel != null ? pc.bodyModel.GetComponent<Renderer>() : null;
            if (r == null) r = pc.GetComponentInChildren<Renderer>();
            return r != null ? r.sharedMaterial : null;
        }

        public static Material MakeMaterial(Material source, Color color)
        {
            Material m;
            if (source != null) m = new Material(source);
            else
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
            }
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", null);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }

        public void Apply()
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] != null) Destroy(pieces[i]);
                if (mats[i] != null) Destroy(mats[i]);
                pieces[i] = null;
                mats[i] = null;

                var slot = (ClothingSlot)i;
                ClothingItem item = PlayerLoadout.GetClothing(slot);
                if (item == null) continue;
                pieces[i] = Build(item, i);
            }

            pc.RefreshRenderers();
            // Если игрок сейчас в машине, новая одежда тоже не должна торчать из кабины.
            if (vehicle != null && vehicle.IsDriving)
                foreach (var go in pieces)
                    if (go != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.enabled = false;
        }

        GameObject Build(ClothingItem item, int index)
        {
            GameObject go;
            if (item.modelPrefab != null)
            {
                go = Instantiate(item.modelPrefab, body);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                foreach (var c in go.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
                go.name = "Outfit_" + item.slot;
                return go;
            }

            // Заготовка. Размеры заданы в координатах капсулы тела (радиус 0.5, высота 2).
            PrimitiveType shape = PrimitiveType.Cylinder;
            Vector3 pos, scale;
            switch (item.slot)
            {
                case ClothingSlot.Head:
                    shape = PrimitiveType.Sphere;
                    pos = new Vector3(0f, 0.78f, 0f); scale = new Vector3(1.08f, 0.45f, 1.08f); break;
                case ClothingSlot.Torso:
                    pos = new Vector3(0f, 0.25f, 0f); scale = new Vector3(1.12f, 0.25f, 1.12f); break;
                case ClothingSlot.Legs:
                    pos = new Vector3(0f, -0.27f, 0f); scale = new Vector3(1.07f, 0.27f, 1.07f); break;
                default:
                    pos = new Vector3(0f, -0.77f, 0f); scale = new Vector3(0.98f, 0.23f, 0.98f); break;
            }

            go = GameObject.CreatePrimitive(shape);
            go.name = "Outfit_" + item.slot;
            DestroyImmediate(go.GetComponent<Collider>());   // иначе CharacterController будет упираться в одежду
            go.transform.SetParent(body, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;

            mats[index] = MakeMaterial(baseMat, item.color);
            go.GetComponent<Renderer>().sharedMaterial = mats[index];
            return go;
        }

        void OnDestroy()
        {
            foreach (var m in mats) if (m != null) Destroy(m);
        }
    }
}

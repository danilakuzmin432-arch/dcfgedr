using System.Collections;
using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Ставит мишени сбоку от точки появления игрока (мир строится во время игры,
    /// поэтому высоту земли берём из шума, как у VehicleSpawner).
    /// </summary>
    public class TargetRange : MonoBehaviour
    {
        public Transform player;
        public int count = 7;
        public float distance = 26f;

        IEnumerator Start()
        {
            yield return null;
            yield return null;
            yield return null;

            if (player == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc == null) yield break;
                player = pc.transform;
            }

            Material baseMat = null;
            var prc = player.GetComponentInChildren<Renderer>();
            if (prc != null) baseMat = prc.sharedMaterial;

            float yaw = player.eulerAngles.y;
            for (int i = 0; i < count; i++)
            {
                // Дуга справа от игрока, часть мишеней дальше.
                float angle = yaw + 55f + i * (60f / Mathf.Max(1, count - 1));
                float d = distance + (i % 2) * 14f;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 p = player.position + dir * d;
                float ground = GroundHeight(p);

                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Target Dummy";
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(p.x, ground + 1f, p.z);
                go.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
                if (baseMat != null) go.GetComponent<Renderer>().sharedMaterial = new Material(baseMat);
                go.AddComponent<TargetDummy>();
            }
        }

        float GroundHeight(Vector3 p)
        {
            if (WorldStreamer.Instance != null) return WorldNoise.Height(p.x, p.z);
            if (Physics.Raycast(new Vector3(p.x, p.y + 50f, p.z), Vector3.down, out RaycastHit hit, 200f,
                    ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return p.y;
        }
    }
}

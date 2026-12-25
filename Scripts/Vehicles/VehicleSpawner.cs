using System.Collections;
using UnityEngine;

namespace OpenWorld
{
    /// <summary>
    /// Ставит машины рядком перед игроком при старте. Мир создаётся во время игры,
    /// поэтому машины нельзя положить в сцену заранее - их высота зависит от рельефа.
    /// </summary>
    public class VehicleSpawner : MonoBehaviour
    {
        public Transform player;
        public GameObject[] prefabs;
        public float distanceAhead = 14f;
        public float spacing = 9f;

        IEnumerator Start()
        {
            // Ждём пару кадров, пока WorldStreamer поставит игрока и построит землю.
            yield return null;
            yield return null;

            if (player == null || prefabs == null || prefabs.Length == 0) yield break;

            Quaternion rot = Quaternion.Euler(0f, player.eulerAngles.y, 0f);
            Vector3 fwd = rot * Vector3.forward;
            Vector3 right = rot * Vector3.right;
            float start = -(prefabs.Length - 1) * 0.5f * spacing;

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] == null) continue;
                Vector3 p = player.position + fwd * distanceAhead + right * (start + i * spacing);
                float ground = GroundHeight(p);
                var vc = prefabs[i].GetComponent<VehicleController>();
                float lift = (vc != null ? vc.RideHeight : 1f) + 0.4f;
                Instantiate(prefabs[i], new Vector3(p.x, ground + lift, p.z), rot);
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

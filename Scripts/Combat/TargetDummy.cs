using System.Collections;
using UnityEngine;

namespace OpenWorld
{
    /// <summary>Мишень для проверки оружия: краснеет от попаданий, падает и через пару секунд встаёт снова.</summary>
    public class TargetDummy : MonoBehaviour, IDamageable
    {
        public float maxHealth = 100f;
        public float respawnTime = 3f;

        float health;
        Renderer rend;
        Collider col;
        Material mat;
        float flash;

        void Awake()
        {
            health = maxHealth;
            rend = GetComponent<Renderer>();
            col = GetComponent<Collider>();
            if (rend != null) mat = rend.material;
            UpdateColor();
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }

        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (health <= 0f) return;
            health -= amount;
            flash = 1f;
            UpdateColor();
            if (health <= 0f) StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            if (rend != null) rend.enabled = false;
            if (col != null) col.enabled = false;
            yield return new WaitForSeconds(respawnTime);
            health = maxHealth;
            if (rend != null) rend.enabled = true;
            if (col != null) col.enabled = true;
            UpdateColor();
        }

        void Update()
        {
            if (flash <= 0f) return;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
            UpdateColor();
        }

        void UpdateColor()
        {
            if (mat == null) return;
            Color baseCol = Color.Lerp(new Color(0.85f, 0.15f, 0.12f), new Color(0.95f, 0.8f, 0.2f), Mathf.Clamp01(health / maxHealth));
            Color c = Color.Lerp(baseCol, Color.white, flash);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        }
    }
}

using UnityEngine;

namespace OpenWorld
{
    /// <summary>Всё, что можно ранить: мишени, враги (этап 5), позже и машины.</summary>
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}

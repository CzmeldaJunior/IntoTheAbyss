using System.Collections.Generic;
using UnityEngine;

// GDD 4.7: damages everything with IDamageable inside a radius.
// Hits players too (friendly fire) and enemies alike.
public static class AreaDamage
{
    public static void DealDamage(Vector3 center, float radius, float damage)
    {
        Collider[] hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);

        // One object can have several colliders: damage each target only once.
        HashSet<IDamageable> damaged = new HashSet<IDamageable>();

        foreach (Collider hit in hits)
        {
            IDamageable target = hit.GetComponentInParent<IDamageable>();

            if (target == null) continue;
            if (damaged.Contains(target)) continue;

            damaged.Add(target);

            target.TakeDamage(damage);
        }
    }
}

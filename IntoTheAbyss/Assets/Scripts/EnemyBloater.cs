using UnityEngine;

// GDD 5.4 Bloater: bursts when it dies, however it dies. The burst hurts players and other enemies,
// so one Bloater can set off another.
public class EnemyBloater : EnemyBase
{
    // Placeholder burst flash when no effect visuals exist yet.
    private const float FlashTime = 0.2f;

    private BloaterData _bloaterData;
    private bool _hasBurst;

    protected override void Awake()
    {
        base.Awake();
        _bloaterData = (BloaterData)_enemyData;
    }

    // Called by BloaterAI when it has finished swelling.
    public void Burst()
    {
        Die();
    }

    protected override void Die()
    {
        // The burst also hits this Bloater, and two Bloaters can hit each other.
        if (_hasBurst) return;

        _hasBurst = true;

        Vector3 position = transform.position;

        AreaDamage.DealDamage(position, _bloaterData.burstRadius, _attackDamage);

        NoiseSystem.EmitSound(position, _bloaterData.burstLoudness);

        SpawnFlash(position);

        base.Die();
    }

    // Placeholder visual: a green sphere the size of the burst for a moment.
    private void SpawnFlash(Vector3 position)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "BloaterBurstFlash";

        Destroy(flash.GetComponent<Collider>());

        flash.transform.position = position;
        flash.transform.localScale = Vector3.one * _bloaterData.burstRadius * 2f;
        flash.GetComponent<Renderer>().material.color = new Color(0.55f, 0.8f, 0.2f);

        Destroy(flash, FlashTime);
    }
}

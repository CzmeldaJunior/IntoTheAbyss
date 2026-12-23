using System;
using UnityEngine;

// GDD 5.4 Bloater: bursts when it dies, however it dies. The burst hurts players and other enemies,
// so one Bloater can set off another.
public class EnemyBloater : EnemyBase
{
    // The gas cloud of the burst. It removes itself when it has faded out.
    [SerializeField]
    private GameObject _burstEffect;
    [SerializeField]
    private PoisonCloud _poisonCloud;

    private BloaterData _bloaterData;
    private bool _hasBurst;

    public event Action OnBurst;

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

        Instantiate(_burstEffect, position, Quaternion.identity);

        PoisonCloud cloud = Instantiate(_poisonCloud, position, Quaternion.identity);
        cloud.StartCloud(_bloaterData);

        OnBurst?.Invoke();

        base.Die();
    }
}

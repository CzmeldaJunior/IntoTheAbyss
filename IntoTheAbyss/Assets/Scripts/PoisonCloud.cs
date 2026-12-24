using System.Collections;
using UnityEngine;

// GDD 5.4 Bloater: the gas that stays behind after the burst. It poisons every player inside it, enemies are not hurt.
public class PoisonCloud : MonoBehaviour
{
    private const float TickInterval = 0.5f;
    // The gas gets thinner this long before the cloud ends.
    private const float FadeTime = 1f;

    [SerializeField]
    private ParticleSystem _gas;

    private BloaterData _data;

    public void StartCloud(BloaterData data)
    {
        _data = data;

        StartCoroutine(CloudRoutine());
    }

    private IEnumerator CloudRoutine()
    {
        _gas.Play();

        float elapsed = 0f;

        while (elapsed < _data.cloudDuration)
        {
            PoisonPlayers();

            yield return new WaitForSeconds(TickInterval);

            elapsed += TickInterval;

            if (elapsed >= _data.cloudDuration - FadeTime)
            {
                _gas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // The last puffs may fade out, but they no longer poison.
        Destroy(gameObject, FadeTime);
    }

    private void PoisonPlayers()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, _data.burstRadius, ~0, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            if (hit.TryGetComponent<PlayerPoison>(out var poison))
            {
                poison.Apply(_data.poisonEffect, _data.poisonDamagePerSecond, _data.poisonDuration);
            }
        }
    }
}

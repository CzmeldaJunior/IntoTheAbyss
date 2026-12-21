using System.Collections;
using UnityEngine;

// GDD 4.7: a thrown throwable flying through the world.
// The fuse starts when it is thrown; with triggerOnImpact it goes off on the first hit instead.
// Effects: Explosion (frag grenade), Noise (noise-maker), Fire (molotov).
[RequireComponent(typeof(Rigidbody))]
public class Throwable : MonoBehaviour
{
    // Placeholder explosion flash when no effect visuals exist yet.
    private const float FlashTime = 0.2f;

    // How far below an impact the molotov looks for the ground.
    private const float GroundSearchDistance = 5f;

    private ThrowableData _data;
    private bool _triggered;
    private bool _landed;

    // Slows rolling after landing so the throwable stays close to the impact marker.
    private const float LandedLinearDamping = 2f;
    private const float LandedAngularDamping = 4f;

    // Surfaces at least this level count as ground, steeper ones as walls.
    private const float GroundNormalY = 0.5f;

    // Each throw spins a little faster or slower so it does not look mechanical.
    private const float SpinVariation = 0.2f;

    public void Launch(ThrowableData data, Vector3 velocity, Vector3 spinAxis)
    {
        _data = data;

        Rigidbody body = GetComponent<Rigidbody>();
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.linearVelocity = velocity;

        // GDD 4.7: gentle spin, as if really thrown by hand.
        float spin = _data.spin * Mathf.Deg2Rad * Random.Range(1f - SpinVariation, 1f + SpinVariation);
        body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, spin);
        body.angularVelocity = spinAxis.normalized * spin;

        if (!_data.triggerOnImpact)
        {
            StartCoroutine(FuseRoutine());
        }
    }

    private IEnumerator FuseRoutine()
    {
        yield return new WaitForSeconds(_data.fuseTime);

        Trigger();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_data == null) return;

        if (_data.triggerOnImpact)
        {
            Trigger();
        }
        else if (!_landed && collision.GetContact(0).normal.y > GroundNormalY)
        {
            Land();
        }
    }

    // GDD 4.7: loses most of its speed at the first ground hit.
    private void Land()
    {
        _landed = true;

        Rigidbody body = GetComponent<Rigidbody>();
        body.linearVelocity *= _data.landingSpeedKept;
        body.angularVelocity *= _data.landingSpeedKept;
        body.linearDamping = LandedLinearDamping;
        body.angularDamping = LandedAngularDamping;
    }

    private void Trigger()
    {
        if (_triggered) return;

        _triggered = true;

        if (_data.effect == ThrowableEffect.Explosion)
        {
            Explode();
        }
        else if (_data.effect == ThrowableEffect.Noise)
        {
            StartCoroutine(NoiseRoutine());
        }
        else if (_data.effect == ThrowableEffect.Fire)
        {
            StartFire();
        }
    }

    // GDD 4.7 Noise-maker: makes a noise every effectInterval seconds for effectDuration seconds,
    // from wherever it is lying, then disappears.
    private IEnumerator NoiseRoutine()
    {
        float elapsed = 0f;
        float interval = Mathf.Max(_data.effectInterval, 0.1f);

        while (elapsed < _data.effectDuration)
        {
            NoiseSystem.EmitSound(transform.position, _data.noiseLoudness);

            yield return new WaitForSeconds(interval);

            elapsed += interval;
        }

        Destroy(gameObject);
    }

    // GDD 4.7 Molotov: breaks and leaves a fire on the ground below where it hit.
    private void StartFire()
    {
        Vector3 position = transform.position;

        // So the ground check does not hit the molotov itself.
        foreach (Collider ownCollider in GetComponentsInChildren<Collider>())
        {
            ownCollider.enabled = false;
        }

        if (Physics.Raycast(position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, GroundSearchDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            position = hit.point;
        }

        FireArea.Create(position, _data.radius, _data.damage, _data.effectDuration, _data.effectInterval);

        // GDD 4.7, 5.3: the bottle breaking makes one noise (molotov: loudness 1, half of the frag grenade).
        NoiseSystem.EmitSound(position, _data.noiseLoudness);

        Destroy(gameObject);
    }

    private void Explode()
    {
        Vector3 position = transform.position;

        AreaDamage.DealDamage(position, _data.radius, _data.damage);

        NoiseSystem.EmitSound(position, _data.noiseLoudness);

        SpawnFlash(position, _data.radius);

        Destroy(gameObject);
    }

    // Placeholder visual: an orange sphere the size of the blast radius for a moment.
    private static void SpawnFlash(Vector3 position, float radius)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "ExplosionFlash";

        Destroy(flash.GetComponent<Collider>());

        flash.transform.position = position;
        flash.transform.localScale = Vector3.one * radius * 2f;
        flash.GetComponent<Renderer>().material.color = new Color(1f, 0.5f, 0.1f);

        Destroy(flash, FlashTime);
    }
}

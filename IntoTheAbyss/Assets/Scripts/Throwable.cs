using System.Collections;
using UnityEngine;

// GDD 4.7: a thrown throwable flying through the world.
// The fuse starts when it is thrown; with triggerOnImpact it goes off on the first hit instead.
[RequireComponent(typeof(Rigidbody))]
public class Throwable : MonoBehaviour
{
    // Placeholder explosion flash when no effect visuals exist yet.
    private const float FlashTime = 0.2f;

    private ThrowableData _data;
    private bool _triggered;

    public void Launch(ThrowableData data, Vector3 velocity)
    {
        _data = data;

        Rigidbody body = GetComponent<Rigidbody>();
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.linearVelocity = velocity;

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
    }

    private void Trigger()
    {
        if (_triggered) return;

        _triggered = true;

        if (_data.effect == ThrowableEffect.Explosion)
        {
            Explode();
        }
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

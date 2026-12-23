using System.Collections;
using UnityEngine;

// GDD 4.7 Molotov: a burning area that damages everything with health inside it
// (players and enemies) every tick, then goes out.
public class FireArea : MonoBehaviour
{
    private const float VisualHeight = 0.05f;

    private float _radius;
    private float _damagePerSecond;
    private float _duration;
    private float _tickInterval;

    public static FireArea Create(Vector3 position, float radius, float damagePerSecond, float duration, float tickInterval)
    {
        // Placeholder visual: a flat orange disc the size of the fire.
        GameObject fireObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        fireObject.name = "FireArea";

        Destroy(fireObject.GetComponent<Collider>());

        fireObject.transform.position = position;
        fireObject.transform.localScale = new Vector3(radius * 2f, VisualHeight, radius * 2f);
        fireObject.GetComponent<Renderer>().material.color = new Color(1f, 0.35f, 0f);

        FireArea fire = fireObject.AddComponent<FireArea>();
        fire._radius = radius;
        fire._damagePerSecond = damagePerSecond;
        fire._duration = duration;
        fire._tickInterval = Mathf.Max(tickInterval, 0.1f);

        return fire;
    }

    private void Start()
    {
        StartCoroutine(BurnRoutine());
    }

    private IEnumerator BurnRoutine()
    {
        float elapsed = 0f;

        while (elapsed < _duration)
        {
            AreaDamage.DealDamage(transform.position, _radius, _damagePerSecond * _tickInterval, false);

            yield return new WaitForSeconds(_tickInterval);

            elapsed += _tickInterval;
        }

        Destroy(gameObject);
    }
}

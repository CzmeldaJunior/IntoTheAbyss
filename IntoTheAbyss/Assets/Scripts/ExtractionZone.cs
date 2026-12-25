using UnityEngine;

// GDD 1.1: one place where a zone can be. RunManager turns on one of them for each run.
// The picture on the floor is made for a radius of 1 m and is scaled to the real size.
public class ExtractionZone : MonoBehaviour
{
    [SerializeField]
    private Transform _visual;

    private float _radius;

    public void Open(float radius)
    {
        _radius = radius;
        _visual.localScale = Vector3.one * radius;

        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    // Height does not matter.
    public bool Contains(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        offset.y = 0f;

        return offset.sqrMagnitude <= _radius * _radius;
    }
}

using System.Collections.Generic;
using UnityEngine;

// GDD 4.7: the orange-red marker on the ground that shows where an aimed throwable lands.
// The outer ring is the real effect radius; the dot and the rays point at the center.
public class ImpactMarker : MonoBehaviour
{
    private const int CircleSegments = 64;
    private const int RayCount = 12;

    // Height above the ground so the marker does not flicker into it.
    private const float GroundOffset = 0.05f;

    private static readonly Color FillColor = new Color(1f, 0.27f, 0.05f, 0.2f);
    private static readonly Color SolidColor = new Color(1f, 0.27f, 0.05f, 0.9f);

    private Mesh _mesh;
    private Material _material;

    private List<Vector3> _vertices = new List<Vector3>();
    private List<Color> _colors = new List<Color>();
    private List<int> _triangles = new List<int>();

    public static ImpactMarker Create()
    {
        GameObject markerObject = new GameObject("ImpactMarker");
        ImpactMarker marker = markerObject.AddComponent<ImpactMarker>();
        marker.Build();
        marker.Hide();

        return marker;
    }

    public void Show(Vector3 groundPoint, float radius)
    {
        transform.position = groundPoint + Vector3.up * GroundOffset;
        transform.localScale = new Vector3(radius, 1f, radius);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        Destroy(_mesh);
        Destroy(_material);
    }

    // A flat mesh with radius 1, scaled to the effect radius in Show.
    private void Build()
    {
        AddRing(0f, 0.96f, FillColor);
        AddRing(0.96f, 1f, SolidColor);
        AddRing(0f, 0.16f, SolidColor);

        for (int i = 0; i < RayCount; i++)
        {
            AddRay(i * Mathf.PI * 2f / RayCount);
        }

        _mesh = new Mesh();
        _mesh.name = "ImpactMarker";
        _mesh.SetVertices(_vertices);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_triangles, 0);
        _mesh.RecalculateBounds();

        // Uses vertex colors, transparent and visible from both sides.
        _material = new Material(Shader.Find("Sprites/Default"));

        gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;

        MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = _material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    private void AddRing(float innerRadius, float outerRadius, Color color)
    {
        for (int i = 0; i < CircleSegments; i++)
        {
            Vector3 from = GetDirection(i * Mathf.PI * 2f / CircleSegments);
            Vector3 to = GetDirection((i + 1) * Mathf.PI * 2f / CircleSegments);

            AddQuad(from * innerRadius, from * outerRadius, to * outerRadius, to * innerRadius, color);
        }
    }

    // A ray that gets wider away from the center.
    private void AddRay(float angle)
    {
        Vector3 direction = GetDirection(angle);
        Vector3 side = new Vector3(-direction.z, 0f, direction.x);

        Vector3 inner = direction * 0.45f;
        Vector3 outer = direction * 0.8f;

        AddQuad(inner - side * 0.01f, outer - side * 0.035f, outer + side * 0.035f, inner + side * 0.01f, SolidColor);
    }

    private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        int start = _vertices.Count;

        _vertices.Add(a);
        _vertices.Add(b);
        _vertices.Add(c);
        _vertices.Add(d);

        for (int i = 0; i < 4; i++)
        {
            // Mesh colors are not converted to the linear color space on their own.
            _colors.Add(color.linear);
        }

        _triangles.Add(start);
        _triangles.Add(start + 1);
        _triangles.Add(start + 2);
        _triangles.Add(start);
        _triangles.Add(start + 2);
        _triangles.Add(start + 3);
    }

    private static Vector3 GetDirection(float angle)
    {
        return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
    }
}

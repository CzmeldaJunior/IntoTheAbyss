using UnityEngine;
using UnityEngine.UI;

// GDD 6.4: a few white sparks that rise slowly from the bottom of the main menu.
// Drawn as one UI graphic, so they sit between the background picture and the text.
[RequireComponent(typeof(CanvasRenderer))]
public class MenuSparks : MaskableGraphic
{
    private struct Spark
    {
        public float age;
        public float lifetime;
        public float startX;
        public float drift;
        public float height;
        public float size;
        public float sway;
        public float phase;
        public float brightness;
    }

    [SerializeField]
    private Texture2D _glowTexture;

    [Header("Amount and speed")]
    [SerializeField, Min(0)]
    private int _sparkCount = 42;
    [SerializeField, Tooltip("Seconds from the bottom edge until the spark is gone (min, max)")]
    private Vector2 _lifetime = new Vector2(6.5f, 9.5f);

    [Header("Path (1 = whole screen)")]
    [SerializeField, Tooltip("How high a spark rises, part of the screen height (min, max)")]
    private Vector2 _riseHeight = new Vector2(0.2f, 0.9f);
    [SerializeField, Tooltip("Sideways movement over the whole life, part of the screen width")]
    private float _drift = 0.08f;
    [SerializeField, Tooltip("Swaying from side to side, part of the screen width")]
    private float _sway = 0.014f;

    [Header("Look")]
    [SerializeField, Tooltip("Size of the bright dot in canvas units (min, max)")]
    private Vector2 _size = new Vector2(1.3f, 6.5f);
    [SerializeField, Range(0f, 1f)]
    private float _brightness = 1f;
    [SerializeField, Range(0f, 1f)]
    private float _glowStrength = 0.09f;
    [SerializeField, Tooltip("Length of the trail, part of the spark's life")]
    private float _trailLength = 0.016f;

    private Spark[] _sparks;

    public override Texture mainTexture
    {
        get
        {
            if (_glowTexture == null)
            {
                return s_WhiteTexture;
            }

            return _glowTexture;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        CreateSparks();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (_sparks.Length != _sparkCount)
        {
            CreateSparks();
        }

        for (int i = 0; i < _sparks.Length; i++)
        {
            _sparks[i].age += Time.unscaledDeltaTime;

            if (_sparks[i].age >= _sparks[i].lifetime)
            {
                _sparks[i] = CreateSpark();
            }
        }

        SetVerticesDirty();
    }

    // The sparks start at random ages, so the menu does not open empty.
    private void CreateSparks()
    {
        _sparks = new Spark[_sparkCount];

        for (int i = 0; i < _sparks.Length; i++)
        {
            _sparks[i] = CreateSpark();
            _sparks[i].age = Random.Range(0f, _sparks[i].lifetime);
        }
    }

    private Spark CreateSpark()
    {
        Spark spark = new Spark();
        spark.lifetime = Mathf.Max(0.1f, Random.Range(_lifetime.x, _lifetime.y));
        spark.startX = Random.Range(-0.03f, 1.03f);
        spark.drift = Random.Range(-_drift, _drift);
        spark.sway = Random.Range(0.4f, 1f) * _sway;
        spark.phase = Random.Range(0f, 2f * Mathf.PI);
        spark.brightness = Random.Range(0.55f, 1f);

        // Low and small sparks are more common than high and big ones.
        spark.height = Mathf.Lerp(_riseHeight.x, _riseHeight.y, Mathf.Pow(Random.value, 1.5f));
        spark.size = Mathf.Lerp(_size.x, _size.y, Mathf.Pow(Random.value, 2f));

        return spark;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (_sparks == null)
        {
            return;
        }

        Rect rect = rectTransform.rect;

        foreach (Spark spark in _sparks)
        {
            DrawSpark(vh, spark, rect);
        }
    }

    private void DrawSpark(VertexHelper vh, Spark spark, Rect rect)
    {
        float progress = Mathf.Clamp01(spark.age / spark.lifetime);
        float fadeIn = Mathf.Clamp01(progress * 14f);
        float fadeOut = Mathf.Pow(1f - progress, 0.8f);
        float flicker = 0.75f + 0.25f * Mathf.Sin(spark.phase + progress * 60f);
        float alpha = fadeIn * fadeOut * flicker * spark.brightness * _brightness;

        Vector2 head = GetPosition(spark, progress, rect);
        Vector2 tail = GetPosition(spark, Mathf.Max(0f, progress - _trailLength), rect);

        AddTrail(vh, tail, head, spark.size, alpha);
        AddDot(vh, head, 12f + 6f * spark.size, alpha * _glowStrength);
        AddDot(vh, head, spark.size * 2.2f, alpha);
    }

    private Vector2 GetPosition(Spark spark, float progress, Rect rect)
    {
        float sway = Mathf.Sin(spark.phase + progress * 7f) * spark.sway * progress;
        float x = spark.startX + spark.drift * progress + sway;

        // Fast at the bottom, slower near the end. Starts just below the screen.
        float y = spark.height * (1f - Mathf.Pow(1f - progress, 1.7f)) - 0.02f;

        return new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
    }

    // A square with the soft dot texture. Radius in canvas units.
    private void AddDot(VertexHelper vh, Vector2 center, float radius, float alpha)
    {
        Color32 dotColor = GetColor(alpha);
        int first = vh.currentVertCount;

        vh.AddVert(center + new Vector2(-radius, -radius), dotColor, new Vector2(0f, 0f));
        vh.AddVert(center + new Vector2(-radius, radius), dotColor, new Vector2(0f, 1f));
        vh.AddVert(center + new Vector2(radius, radius), dotColor, new Vector2(1f, 1f));
        vh.AddVert(center + new Vector2(radius, -radius), dotColor, new Vector2(1f, 0f));
        AddQuad(vh, first);
    }

    // A thin strip that is see-through at the tail. It uses the middle row of the texture, so its sides are soft.
    private void AddTrail(VertexHelper vh, Vector2 tail, Vector2 head, float width, float alpha)
    {
        Vector2 direction = head - tail;

        if (direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        Vector2 side = new Vector2(-direction.y, direction.x).normalized * width;
        Color32 tailColor = GetColor(0f);
        Color32 headColor = GetColor(alpha);
        int first = vh.currentVertCount;

        vh.AddVert(tail - side, tailColor, new Vector2(0f, 0.5f));
        vh.AddVert(head - side, headColor, new Vector2(0f, 0.5f));
        vh.AddVert(head + side, headColor, new Vector2(1f, 0.5f));
        vh.AddVert(tail + side, tailColor, new Vector2(1f, 0.5f));
        AddQuad(vh, first);
    }

    private void AddQuad(VertexHelper vh, int first)
    {
        vh.AddTriangle(first, first + 1, first + 2);
        vh.AddTriangle(first + 2, first + 3, first);
    }

    private Color32 GetColor(float alpha)
    {
        Color result = color;
        result.a *= alpha;
        return result;
    }
}

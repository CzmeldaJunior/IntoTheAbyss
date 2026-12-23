using System.Collections.Generic;
using UnityEngine;

// GDD 5.5: a blood stain on the floor. Stays for a while, then fades away.
public class BloodStain : MonoBehaviour
{
    // More stains than this: the oldest one disappears, so automatic fire cannot fill the floor.
    private const int MaxStains = 80;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly List<BloodStain> _stains = new List<BloodStain>();

    [SerializeField]
    private Renderer _renderer;
    [SerializeField]
    private float _stayTime = 8f;
    [SerializeField]
    private float _fadeTime = 1.5f;
    [SerializeField]
    private float _minScale = 0.8f;
    [SerializeField]
    private float _maxScale = 1.4f;

    private MaterialPropertyBlock _colorBlock;
    private Color _color;
    private float _age;

    private void Awake()
    {
        _colorBlock = new MaterialPropertyBlock();
        _color = _renderer.sharedMaterial.GetColor(BaseColorId);

        transform.localScale *= Random.Range(_minScale, _maxScale);
    }

    private void OnEnable()
    {
        _stains.Add(this);

        if (_stains.Count > MaxStains)
        {
            Destroy(_stains[0].gameObject);
            _stains.RemoveAt(0);
        }
    }

    private void OnDisable()
    {
        _stains.Remove(this);
    }

    private void Update()
    {
        _age += Time.deltaTime;

        if (_age < _stayTime) return;

        float fade = (_age - _stayTime) / _fadeTime;

        if (fade >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        Color color = _color;
        color.a *= 1f - fade;

        _colorBlock.SetColor(BaseColorId, color);
        _renderer.SetPropertyBlock(_colorBlock);
    }
}

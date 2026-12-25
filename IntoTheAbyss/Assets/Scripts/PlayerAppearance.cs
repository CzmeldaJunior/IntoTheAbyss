using UnityEngine;

// GDD 2.8: the colours of one player's model. The hoodie, trousers and skin come from the player's
// character (GDD 6.6) and can be changed at any time, the armbands stay in the player's colour.
public class PlayerAppearance : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField]
    private Renderer _renderer;
    [SerializeField]
    private Material _hoodieMaterial;
    [SerializeField]
    private Material _armbandMaterial;
    [SerializeField]
    private Material _trousersMaterial;
    [SerializeField]
    private Material _skinMaterial;
    [SerializeField]
    private Material _skinDarkMaterial;

    [SerializeField]
    private Color _hoodieColor = Color.white;
    [SerializeField]
    private Color _armbandColor = Color.white;
    // White shows the grey camo as it is.
    [SerializeField]
    private Color _trousersColor = Color.white;
    [SerializeField]
    private Color _skinColor = new Color(0.708f, 0.537f, 0.449f);
    // The darker parts of the face are the skin colour times this.
    [SerializeField]
    private float _skinDarkness = 0.42f;

    private MaterialPropertyBlock _colorBlock;

    public Color HoodieColor
    {
        get { return _hoodieColor; }
    }

    private void OnEnable()
    {
        ApplyColors();
    }

    // Shows a colour changed in the Inspector right away.
    private void OnValidate()
    {
        ApplyColors();
    }

    public void SetHoodieColor(Color color)
    {
        _hoodieColor = color;

        ApplyColors();
    }

    public void SetTrousersColor(Color color)
    {
        _trousersColor = color;

        ApplyColors();
    }

    public void SetSkinColor(Color color)
    {
        _skinColor = color;

        ApplyColors();
    }

    private void ApplyColors()
    {
        if (_renderer == null) return;

        SetColor(_hoodieMaterial, _hoodieColor);
        SetColor(_armbandMaterial, _armbandColor);
        SetColor(_trousersMaterial, _trousersColor);
        SetColor(_skinMaterial, _skinColor);

        Color darkSkinColor = _skinColor * _skinDarkness;
        darkSkinColor.a = 1f;
        SetColor(_skinDarkMaterial, darkSkinColor);
    }

    // Colours only this player: the material itself is shared by both.
    private void SetColor(Material material, Color color)
    {
        int index = System.Array.IndexOf(_renderer.sharedMaterials, material);

        if (index < 0) return;

        if (_colorBlock == null)
        {
            _colorBlock = new MaterialPropertyBlock();
        }

        _colorBlock.SetColor(BaseColorId, color);
        _renderer.SetPropertyBlock(_colorBlock, index);
    }
}

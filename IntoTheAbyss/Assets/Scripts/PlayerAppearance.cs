using UnityEngine;

// GDD 2.8: the colours of one player's model. The hoodie colour can be changed at any time
// (later by the player creator menu), the armbands stay in the player's colour.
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
    private Color _hoodieColor = Color.white;
    [SerializeField]
    private Color _armbandColor = Color.white;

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

    private void ApplyColors()
    {
        if (_renderer == null) return;

        SetColor(_hoodieMaterial, _hoodieColor);
        SetColor(_armbandMaterial, _armbandColor);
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

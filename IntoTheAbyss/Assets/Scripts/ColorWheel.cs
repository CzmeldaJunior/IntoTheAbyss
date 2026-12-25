using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// GDD 6.6: a colour wheel (hue around, paler towards the middle) with a brightness bar under it.
// Dragged with the mouse, or moved with MoveMarker and ChangeBrightness from a gamepad.
public class ColorWheel : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    private const int WheelTextureSize = 256;
    private const int BarTextureWidth = 64;

    [SerializeField]
    private CharacterOptionsData _options;

    [SerializeField]
    private RawImage _wheel;
    [SerializeField]
    private RectTransform _marker;
    [SerializeField]
    private Image _markerColor;

    [SerializeField]
    private RawImage _bar;
    [SerializeField]
    private RectTransform _barMarker;

    private Texture2D _wheelTexture;
    private Texture2D _barTexture;

    // Marker inside the wheel: up is red, the edge is 1.
    private Vector2 _position;
    private float _brightness = 1f;

    private bool _isDraggingBar;
    private bool _isDraggingWheel;

    // Only the player with the keyboard and mouse can drag their wheel.
    public bool AcceptsMouse { get; set; }

    public event Action<Color> OnColorChanged;

    private Color Color
    {
        get { return Color.HSVToRGB(GetHue(_position), Mathf.Clamp01(_position.magnitude), _brightness); }
    }

    private void OnDestroy()
    {
        Destroy(_wheelTexture);
        Destroy(_barTexture);
    }

    // Shows a colour without sending OnColorChanged.
    public void SetColor(Color color)
    {
        float hue;
        float saturation;
        float brightness;
        Color.RGBToHSV(color, out hue, out saturation, out brightness);

        float angle = hue * Mathf.PI * 2f;
        _position = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * saturation;
        _brightness = Mathf.Max(brightness, _options.minBrightness);

        Refresh();
    }

    // In wheel radiuses.
    public void MoveMarker(Vector2 move)
    {
        SetPosition(_position + move);
    }

    public void ChangeBrightness(float change)
    {
        SetBrightness(_brightness + change);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isDraggingWheel = false;
        _isDraggingBar = false;

        if (!AcceptsMouse) return;

        if (RectTransformUtility.RectangleContainsScreenPoint(_bar.rectTransform, eventData.position, eventData.pressEventCamera))
        {
            _isDraggingBar = true;
        }
        else if (GetWheelPoint(eventData).magnitude <= 1f)
        {
            _isDraggingWheel = true;
        }

        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!AcceptsMouse) return;

        if (_isDraggingWheel)
        {
            SetPosition(GetWheelPoint(eventData));
        }
        else if (_isDraggingBar)
        {
            Rect rect = _bar.rectTransform.rect;
            float part = Mathf.InverseLerp(rect.xMin, rect.xMax, GetLocalPoint(_bar.rectTransform, eventData).x);

            SetBrightness(Mathf.Lerp(_options.minBrightness, 1f, part));
        }
    }

    private void SetPosition(Vector2 position)
    {
        _position = Vector2.ClampMagnitude(position, 1f);

        Refresh();
        OnColorChanged?.Invoke(Color);
    }

    private void SetBrightness(float brightness)
    {
        _brightness = Mathf.Clamp(brightness, _options.minBrightness, 1f);

        Refresh();
        OnColorChanged?.Invoke(Color);
    }

    private Vector2 GetWheelPoint(PointerEventData eventData)
    {
        Rect rect = _wheel.rectTransform.rect;

        return (GetLocalPoint(_wheel.rectTransform, eventData) - rect.center) / (rect.width / 2f);
    }

    private static Vector2 GetLocalPoint(RectTransform target, PointerEventData eventData)
    {
        Vector2 point;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(target, eventData.position, eventData.pressEventCamera, out point);

        return point;
    }

    private static float GetHue(Vector2 position)
    {
        return Mathf.Repeat(Mathf.Atan2(position.x, position.y) / (Mathf.PI * 2f), 1f);
    }

    private void Refresh()
    {
        CreateTextures();

        // The markers are anchored to the middle of the wheel and to the left end of the bar.
        _marker.anchoredPosition = _position * _wheel.rectTransform.rect.width / 2f;
        _markerColor.color = Color;

        float part = Mathf.InverseLerp(_options.minBrightness, 1f, _brightness);
        _barMarker.anchoredPosition = new Vector2(_bar.rectTransform.rect.width * part, 0f);

        for (int x = 0; x < BarTextureWidth; x++)
        {
            float brightness = Mathf.Lerp(_options.minBrightness, 1f, x / (BarTextureWidth - 1f));

            _barTexture.SetPixel(x, 0, Color.HSVToRGB(GetHue(_position), Mathf.Clamp01(_position.magnitude), brightness));
        }

        _barTexture.Apply();
    }

    private void CreateTextures()
    {
        if (_wheelTexture != null) return;

        _wheelTexture = new Texture2D(WheelTextureSize, WheelTextureSize, TextureFormat.RGBA32, false);
        _wheelTexture.wrapMode = TextureWrapMode.Clamp;

        float radius = WheelTextureSize / 2f;

        for (int y = 0; y < WheelTextureSize; y++)
        {
            for (int x = 0; x < WheelTextureSize; x++)
            {
                Vector2 pixel = new Vector2(x + 0.5f - radius, y + 0.5f - radius);
                Color color = Color.HSVToRGB(GetHue(pixel), Mathf.Clamp01(pixel.magnitude / radius), 1f);

                // Smooth edge, one pixel wide.
                color.a = Mathf.Clamp01(radius - pixel.magnitude);
                _wheelTexture.SetPixel(x, y, color);
            }
        }

        _wheelTexture.Apply();
        _wheel.texture = _wheelTexture;

        _barTexture = new Texture2D(BarTextureWidth, 1, TextureFormat.RGBA32, false);
        _barTexture.wrapMode = TextureWrapMode.Clamp;
        _bar.texture = _barTexture;
    }
}

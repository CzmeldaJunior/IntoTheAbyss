using UnityEngine;
using UnityEngine.UI;

// GDD 6: item icons have different empty borders around the item.
// Sizes the image so the visible part of the sprite fills the given box and sits in its middle.
public static class IconFitter
{
    public static void Fit(Image image, Sprite sprite, Vector2 box)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;

        if (sprite == null) return;

        Vector2 min = sprite.vertices[0];
        Vector2 max = min;

        foreach (Vector2 vertex in sprite.vertices)
        {
            min = Vector2.Min(min, vertex);
            max = Vector2.Max(max, vertex);
        }

        Vector2 visibleSize = max - min;
        float scale = Mathf.Min(box.x / visibleSize.x, box.y / visibleSize.y);

        Vector2 spriteCenter = sprite.bounds.center;
        Vector2 visibleCenter = (min + max) / 2f;

        image.rectTransform.sizeDelta = (Vector2)sprite.bounds.size * scale;
        image.rectTransform.anchoredPosition = (spriteCenter - visibleCenter) * scale;
    }
}

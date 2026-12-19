using UnityEngine;

// GDD 3.6: two small marks in front of the player that show the spread of the weapon in hand.
// They sit on the edges of the area the next shot can go to, and fade out when the spread has recovered.
public class SpreadIndicator : MonoBehaviour
{
    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private Color _color = Color.white;

    // Distance from the muzzle to the marks, and the size of the marks (metres).
    [SerializeField]
    private float _distance = 3f;
    [SerializeField]
    private float _markLength = 0.5f;
    [SerializeField]
    private float _markWidth = 0.06f;

    // Keeps the two marks apart when the spread is almost zero.
    [SerializeField]
    private float _minHalfGap = 0.06f;

    [SerializeField]
    private float _fadeTime = 0.2f;

    private LineRenderer _leftMark;
    private LineRenderer _rightMark;
    private Material _material;
    private float _alpha;

    private void Awake()
    {
        _material = new Material(Shader.Find("Sprites/Default"));
        _leftMark = CreateMark("SpreadMarkLeft");
        _rightMark = CreateMark("SpreadMarkRight");
    }

    private void OnDisable()
    {
        Hide();
    }

    private void OnDestroy()
    {
        Destroy(_material);
    }

    // After PlayerInput has turned the player.
    private void LateUpdate()
    {
        Weapon weapon = _weaponController.currentWeapon;

        if (weapon == null)
        {
            Hide();
            return;
        }

        if (weapon.HasBloom)
        {
            _alpha = 1f;
        }
        else
        {
            _alpha = Mathf.MoveTowards(_alpha, 0f, Time.deltaTime / _fadeTime);
        }

        if (_alpha <= 0f)
        {
            Hide();
            return;
        }

        DrawMark(_leftMark, weapon, -1f);
        DrawMark(_rightMark, weapon, 1f);
    }

    private void DrawMark(LineRenderer mark, Weapon weapon, float side)
    {
        Transform firePoint = weapon.firePoint;

        Vector3 direction = (firePoint.forward + firePoint.right * (side * weapon.CurrentSpread)).normalized;
        Vector3 start = firePoint.position + firePoint.right * (side * _minHalfGap) + direction * _distance;

        Color color = _color;
        color.a = _color.a * _alpha;

        mark.startColor = color;
        mark.endColor = color;
        mark.SetPosition(0, start);
        mark.SetPosition(1, start + direction * _markLength);
        mark.enabled = true;
    }

    private void Hide()
    {
        _alpha = 0f;

        if (_leftMark != null)
        {
            _leftMark.enabled = false;
        }

        if (_rightMark != null)
        {
            _rightMark.enabled = false;
        }
    }

    private LineRenderer CreateMark(string markName)
    {
        GameObject markObject = new GameObject(markName);
        markObject.transform.SetParent(transform, false);

        LineRenderer mark = markObject.AddComponent<LineRenderer>();
        mark.useWorldSpace = true;
        mark.positionCount = 2;
        mark.startWidth = _markWidth;
        mark.endWidth = _markWidth;
        mark.sharedMaterial = _material;
        mark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mark.receiveShadows = false;
        mark.enabled = false;

        return mark;
    }
}

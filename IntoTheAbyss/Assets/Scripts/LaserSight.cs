using UnityEngine;
using UnityEngine.Rendering;

// GDD 3.7: red aim line of the Laser attachment, from the muzzle of the weapon in hand.
public class LaserSight : MonoBehaviour
{
    [SerializeField]
    private WeaponController _weaponController;
    [SerializeField]
    private Color _color = new Color(1f, 0.1f, 0.1f, 0.7f);
    [SerializeField]
    private float _width = 0.04f;

    private LineRenderer _line;
    private Material _material;

    private void Awake()
    {
        _material = new Material(Shader.Find("Sprites/Default"));

        GameObject lineObject = new GameObject("LaserLine");
        lineObject.transform.SetParent(transform, false);

        _line = lineObject.AddComponent<LineRenderer>();
        _line.useWorldSpace = true;
        _line.positionCount = 2;
        _line.startWidth = _width;
        _line.endWidth = _width;
        _line.startColor = _color;
        _line.endColor = _color;
        _line.sharedMaterial = _material;
        _line.shadowCastingMode = ShadowCastingMode.Off;
        _line.receiveShadows = false;
        _line.enabled = false;
    }

    private void OnDisable()
    {
        if (_line != null)
        {
            _line.enabled = false;
        }
    }

    private void OnDestroy()
    {
        Destroy(_material);
    }

    // After PlayerInput has turned the player.
    private void LateUpdate()
    {
        Weapon weapon = _weaponController.currentWeapon;

        if (weapon == null || !weapon.TryGetLaserLine(out Vector3 start, out Vector3 end))
        {
            _line.enabled = false;
            return;
        }

        _line.SetPosition(0, start);
        _line.SetPosition(1, end);
        _line.enabled = true;
    }
}

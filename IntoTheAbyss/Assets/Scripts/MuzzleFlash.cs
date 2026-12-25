using UnityEngine;

// GDD 3.1: fire and a short light at the muzzle when a weapon shoots. Looks only.
// Each weapon has one, which is reused for every shot.
public class MuzzleFlash : MonoBehaviour
{
    [SerializeField]
    private MeshRenderer _shape;
    [SerializeField]
    private Light _light;

    [SerializeField]
    private float _duration = 0.05f;

    // The shape and the light shrink to this part before they disappear.
    [SerializeField, Range(0f, 1f)]
    private float _endWidth = 0.45f;
    [SerializeField, Range(0f, 1f)]
    private float _endLength = 0.75f;
    [SerializeField, Range(0f, 1f)]
    private float _endLight = 0.35f;

    [Header("Differences between shots")]
    // Turns around the barrel by up to this many degrees to each side.
    [SerializeField, Range(0f, 180f)]
    private float _randomRoll = 180f;
    [SerializeField, Range(0f, 0.5f)]
    private float _randomSize = 0.1f;

    [Header("Quieter weapons (GDD 3.7)")]
    // How fast the flash shrinks when a shot is quieter than a normal one (loudness 1).
    [SerializeField]
    private float _quietShrink = 1.6f;
    [SerializeField, Range(0f, 1f)]
    private float _minSize = 0.2f;

    private float _lightIntensity;
    private float _startTime;
    private float _size;

    private void Awake()
    {
        _lightIntensity = _light.intensity;

        Hide();
    }

    // The weapon was put away in the middle of a flash.
    private void OnDisable()
    {
        Hide();
    }

    // Position and rotation of the muzzle in the world, loudness of the shot (GDD 5.3).
    public void Play(Vector3 position, Quaternion rotation, float loudness)
    {
        float quietSize = Mathf.Clamp(1f - (1f - loudness) * _quietShrink, _minSize, 1f);

        _size = quietSize * Random.Range(1f - _randomSize, 1f + _randomSize);
        _startTime = Time.time;

        transform.SetPositionAndRotation(position, rotation);
        _shape.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-_randomRoll, _randomRoll));

        // Weapons are scaled to fit the hands, the flash keeps its size in metres.
        transform.localScale = Vector3.one / transform.parent.lossyScale.x;

        _shape.enabled = true;
        _light.enabled = true;

        ShowAt(0f);
    }

    private void Update()
    {
        if (!_shape.enabled) return;

        float progress = (Time.time - _startTime) / _duration;

        if (progress >= 1f)
        {
            Hide();
            return;
        }

        ShowAt(progress);
    }

    // 0 = the moment of the shot, 1 = the end of the flash.
    private void ShowAt(float progress)
    {
        float width = _size * Mathf.Lerp(1f, _endWidth, progress);
        float length = _size * Mathf.Lerp(1f, _endLength, progress);

        _shape.transform.localScale = new Vector3(width, width, length);
        _light.intensity = _lightIntensity * _size * Mathf.Lerp(1f, _endLight, progress);
    }

    private void Hide()
    {
        _shape.enabled = false;
        _light.enabled = false;
    }
}

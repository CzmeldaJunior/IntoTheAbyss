using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Spitter: plays the animations, makes its acid flare up when it spits and go dark when it dies.
public class SpitterAnimator : MonoBehaviour
{
    private const float SpeedDampTime = 0.1f;

    // The spit plays on its own layer over the upper body, so the legs keep walking.
    private const int SpitLayer = 1;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int SpitId = Animator.StringToHash("Spit");
    private static readonly int DeathId = Animator.StringToHash("Death");
    private static readonly int LocomotionId = Animator.StringToHash("Locomotion");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField]
    private Animator _animator;
    [SerializeField]
    private Renderer _renderer;
    [SerializeField]
    private Material _acidMaterial;

    // How much brighter the acid gets at the moment it spits, and how many seconds until it is back to normal.
    [SerializeField]
    private float _spitFlare = 4f;
    [SerializeField]
    private float _flareTime = 0.5f;

    // Seconds until the glow is gone after it dies.
    [SerializeField]
    private float _fadeTime = 0.8f;

    private EnemyRanged _spitter;
    private NavMeshAgent _agent;

    private MaterialPropertyBlock _glowBlock;
    private int _acidIndex;
    private bool _isDead;
    private float _glow = 1f;

    private void Awake()
    {
        _spitter = GetComponent<EnemyRanged>();
        _agent = GetComponent<NavMeshAgent>();
        _glowBlock = new MaterialPropertyBlock();
        _acidIndex = System.Array.IndexOf(_renderer.sharedMaterials, _acidMaterial);
    }

    private void Start()
    {
        // A random start keeps several Spitters from moving in step.
        _animator.Play(LocomotionId, 0, Random.value);
    }

    private void OnEnable()
    {
        _spitter.OnSpit += OnSpit;
        _spitter.OnDied += OnDied;
    }

    private void OnDisable()
    {
        _spitter.OnSpit -= OnSpit;
        _spitter.OnDied -= OnDied;
    }

    private void Update()
    {
        // The agent is switched off when it is dead.
        if (_agent.enabled)
        {
            _animator.SetFloat(SpeedId, GetSignedSpeed(), SpeedDampTime, Time.deltaTime);
        }

        UpdateGlow();
    }

    // Negative while it backs away from a player it is facing.
    private float GetSignedSpeed()
    {
        float speed = _agent.velocity.magnitude;

        if (Vector3.Dot(_agent.velocity, transform.forward) < 0f)
        {
            return -speed;
        }

        return speed;
    }

    private void UpdateGlow()
    {
        float target = 1f;
        float step = Time.deltaTime * (_spitFlare - 1f) / _flareTime;

        if (_isDead)
        {
            target = 0f;
            step = Time.deltaTime / _fadeTime;
        }

        if (_glow == target) return;

        _glow = Mathf.MoveTowards(_glow, target, step);

        _glowBlock.SetColor(EmissionColorId, _acidMaterial.GetColor(EmissionColorId) * _glow);
        _renderer.SetPropertyBlock(_glowBlock, _acidIndex);
    }

    private void OnSpit()
    {
        _glow = _spitFlare;
        _animator.SetTrigger(SpitId);
    }

    private void OnDied()
    {
        _isDead = true;
        _glow = Mathf.Min(_glow, 1f);

        // The death animation moves the whole body.
        _animator.SetLayerWeight(SpitLayer, 0f);
        _animator.SetTrigger(DeathId);
    }
}

using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Screamer: plays the animations and makes its chest speaker and eyes glow brighter during the windup.
public class ScreamerAnimator : MonoBehaviour
{
    private const float SpeedDampTime = 0.15f;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int PhaseId = Animator.StringToHash("Phase");
    private static readonly int DeathId = Animator.StringToHash("Death");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField]
    private Animator _animator;
    [SerializeField]
    private Renderer _renderer;
    [SerializeField]
    private Material _glowMaterial;

    // How many times brighter the glow is at the end of the windup and during the scream.
    [SerializeField]
    private float _flareIntensity = 6f;
    // Brightness change per second while it winds up. It should fill up over the whole windup (3 s).
    [SerializeField]
    private float _flareSpeed = 1.7f;
    [SerializeField]
    private float _fadeSpeed = 8f;

    private ScreamerAI _screamerAI;
    private EnemyScreamer _screamer;
    private NavMeshAgent _agent;

    private MaterialPropertyBlock _glowBlock;
    private Color _glowColor;
    private int _glowIndex;
    private float _glow = 1f;
    private float _targetGlow = 1f;

    private void Awake()
    {
        _screamerAI = GetComponent<ScreamerAI>();
        _screamer = GetComponent<EnemyScreamer>();
        _agent = GetComponent<NavMeshAgent>();

        _glowBlock = new MaterialPropertyBlock();
        _glowColor = _glowMaterial.GetColor(EmissionColorId);
        _glowIndex = System.Array.IndexOf(_renderer.sharedMaterials, _glowMaterial);
    }

    private void OnEnable()
    {
        _screamerAI.OnPhaseChanged += OnPhaseChanged;
        _screamer.OnDied += OnDied;
    }

    private void OnDisable()
    {
        _screamerAI.OnPhaseChanged -= OnPhaseChanged;
        _screamer.OnDied -= OnDied;
    }

    private void Update()
    {
        // The agent is switched off when it is dead.
        if (_agent.enabled)
        {
            _animator.SetFloat(SpeedId, _agent.velocity.magnitude, SpeedDampTime, Time.deltaTime);
        }

        UpdateGlow();
    }

    private void UpdateGlow()
    {
        if (Mathf.Approximately(_glow, _targetGlow)) return;

        float speed = _fadeSpeed;

        if (_targetGlow > _glow)
        {
            speed = _flareSpeed;
        }

        _glow = Mathf.MoveTowards(_glow, _targetGlow, speed * Time.deltaTime);

        _glowBlock.SetColor(EmissionColorId, _glowColor * _glow);
        _renderer.SetPropertyBlock(_glowBlock, _glowIndex);
    }

    private void OnPhaseChanged(ScreamerAI.ScreamPhase phase)
    {
        _animator.SetInteger(PhaseId, (int)phase);

        if (phase == ScreamerAI.ScreamPhase.Windup || phase == ScreamerAI.ScreamPhase.Screaming)
        {
            _targetGlow = _flareIntensity;
        }
        else
        {
            _targetGlow = 1f;
        }
    }

    // The glow goes out when it dies.
    private void OnDied()
    {
        // The scream animations must not interrupt the death.
        _animator.SetInteger(PhaseId, (int)ScreamerAI.ScreamPhase.None);
        _animator.SetTrigger(DeathId);
        _targetGlow = 0f;
    }
}

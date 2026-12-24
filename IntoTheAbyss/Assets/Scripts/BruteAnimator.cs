using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Brute: plays the animations and flares the glowing parts during the charge windup.
public class BruteAnimator : MonoBehaviour
{
    private const float SpeedDampTime = 0.15f;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int PhaseId = Animator.StringToHash("Phase");
    private static readonly int PunchId = Animator.StringToHash("Punch");
    private static readonly int DeathId = Animator.StringToHash("Death");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField]
    private Animator _animator;
    [SerializeField]
    private Renderer _renderer;
    [SerializeField]
    private Material _glowMaterial;

    // How many times brighter the glow is at the end of the windup and during the charge.
    [SerializeField]
    private float _flareIntensity = 4f;
    // Brightness change per second.
    [SerializeField]
    private float _flareSpeed = 4f;

    private BruteAI _bruteAI;
    private EnemyBrute _brute;
    private NavMeshAgent _agent;

    private MaterialPropertyBlock _glowBlock;
    private Color _glowColor;
    private int _glowIndex;
    private float _glow = 1f;
    private float _targetGlow = 1f;

    private void Awake()
    {
        _bruteAI = GetComponent<BruteAI>();
        _brute = GetComponent<EnemyBrute>();
        _agent = GetComponent<NavMeshAgent>();

        _glowBlock = new MaterialPropertyBlock();
        _glowColor = _glowMaterial.GetColor(EmissionColorId);
        _glowIndex = System.Array.IndexOf(_renderer.sharedMaterials, _glowMaterial);
    }

    private void OnEnable()
    {
        _bruteAI.OnPhaseChanged += OnPhaseChanged;
        _brute.OnPunch += OnPunch;
        _brute.OnDied += OnDied;
    }

    private void OnDisable()
    {
        _bruteAI.OnPhaseChanged -= OnPhaseChanged;
        _brute.OnPunch -= OnPunch;
        _brute.OnDied -= OnDied;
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

        _glow = Mathf.MoveTowards(_glow, _targetGlow, _flareSpeed * Time.deltaTime);

        _glowBlock.SetColor(EmissionColorId, _glowColor * _glow);
        _renderer.SetPropertyBlock(_glowBlock, _glowIndex);
    }

    private void OnPhaseChanged(BruteAI.ChargePhase phase)
    {
        _animator.SetInteger(PhaseId, (int)phase);

        if (phase == BruteAI.ChargePhase.Windup || phase == BruteAI.ChargePhase.Charging)
        {
            _targetGlow = _flareIntensity;
        }
        else
        {
            _targetGlow = 1f;
        }
    }

    private void OnPunch()
    {
        _animator.SetTrigger(PunchId);
    }

    // The glow goes out when it dies.
    private void OnDied()
    {
        // The charge animations must not interrupt the death.
        _animator.SetInteger(PhaseId, (int)BruteAI.ChargePhase.None);
        _animator.SetTrigger(DeathId);
        _targetGlow = 0f;
    }
}

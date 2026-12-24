using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Runner: plays the animations and makes its vials and claws go dark when it dies.
public class RunnerAnimator : MonoBehaviour
{
    private const float SpeedDampTime = 0.1f;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int AttackId = Animator.StringToHash("Attack");
    private static readonly int DeathId = Animator.StringToHash("Death");
    private static readonly int LocomotionId = Animator.StringToHash("Locomotion");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField]
    private Animator _animator;
    [SerializeField]
    private Renderer _renderer;
    [SerializeField]
    private Material[] _glowMaterials;

    // Seconds until the glow is gone after it dies.
    [SerializeField]
    private float _fadeTime = 0.8f;

    private EnemyRunner _runner;
    private NavMeshAgent _agent;

    private MaterialPropertyBlock _glowBlock;
    private bool _isFading;
    private float _glow = 1f;

    private void Awake()
    {
        _runner = GetComponent<EnemyRunner>();
        _agent = GetComponent<NavMeshAgent>();
        _glowBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        // Runners come in packs: a random start keeps them from moving in step.
        _animator.Play(LocomotionId, 0, Random.value);
    }

    private void OnEnable()
    {
        _runner.OnAttack += OnAttack;
        _runner.OnDied += OnDied;
    }

    private void OnDisable()
    {
        _runner.OnAttack -= OnAttack;
        _runner.OnDied -= OnDied;
    }

    private void Update()
    {
        // The agent is switched off when it is dead.
        if (_agent.enabled)
        {
            _animator.SetFloat(SpeedId, _agent.velocity.magnitude, SpeedDampTime, Time.deltaTime);
        }

        if (_isFading)
        {
            FadeGlow();
        }
    }

    private void FadeGlow()
    {
        _glow = Mathf.MoveTowards(_glow, 0f, Time.deltaTime / _fadeTime);

        Material[] materials = _renderer.sharedMaterials;

        foreach (Material glowMaterial in _glowMaterials)
        {
            int index = System.Array.IndexOf(materials, glowMaterial);

            _glowBlock.SetColor(EmissionColorId, glowMaterial.GetColor(EmissionColorId) * _glow);
            _renderer.SetPropertyBlock(_glowBlock, index);
        }

        if (_glow <= 0f)
        {
            _isFading = false;
        }
    }

    private void OnAttack()
    {
        _animator.SetTrigger(AttackId);
    }

    private void OnDied()
    {
        _animator.SetTrigger(DeathId);
        _isFading = true;
    }
}

using UnityEngine;
using UnityEngine.AI;

// GDD 5.4 Bloater: plays the animations, and while it charges up its glow grows and gas pours out of its valves.
public class BloaterAnimator : MonoBehaviour
{
    private const float SpeedDampTime = 0.15f;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int ChargeUpId = Animator.StringToHash("ChargeUp");
    private static readonly int LocomotionId = Animator.StringToHash("Locomotion");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField]
    private Animator _animator;
    [SerializeField]
    private Renderer _renderer;
    [SerializeField]
    private Material _pustuleMaterial;
    [SerializeField]
    private Material _valveMaterial;
    [SerializeField]
    private ParticleSystem[] _valveGas;

    // How much brighter the pustules are at the end. The valves go from dark to their full glow.
    [SerializeField]
    private float _pustuleFlare = 3f;

    private BloaterAI _bloaterAI;
    private EnemyBloater _bloater;
    private NavMeshAgent _agent;

    private MaterialPropertyBlock _glowBlock;
    private int _pustuleIndex;
    private int _valveIndex;
    private bool _isChargingUp;
    private float _chargeTimer;
    private float _chargeTime;

    private void Awake()
    {
        _bloaterAI = GetComponent<BloaterAI>();
        _bloater = GetComponent<EnemyBloater>();
        _agent = GetComponent<NavMeshAgent>();

        _glowBlock = new MaterialPropertyBlock();

        Material[] materials = _renderer.sharedMaterials;
        _pustuleIndex = System.Array.IndexOf(materials, _pustuleMaterial);
        _valveIndex = System.Array.IndexOf(materials, _valveMaterial);

        SetGlow(_valveMaterial, _valveIndex, 0f);
    }

    private void Start()
    {
        _chargeTime = ((BloaterData)_bloater.EnemyData).swellTime;

        // A random start keeps several Bloaters from moving in step.
        _animator.Play(LocomotionId, 0, Random.value);
    }

    private void OnEnable()
    {
        _bloaterAI.OnSwellStarted += OnSwellStarted;
        _bloater.OnBurst += OnBurst;
    }

    private void OnDisable()
    {
        _bloaterAI.OnSwellStarted -= OnSwellStarted;
        _bloater.OnBurst -= OnBurst;
    }

    private void Update()
    {
        _animator.SetFloat(SpeedId, _agent.velocity.magnitude, SpeedDampTime, Time.deltaTime);

        if (!_isChargingUp) return;

        _chargeTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(_chargeTimer / _chargeTime);

        SetGlow(_pustuleMaterial, _pustuleIndex, Mathf.Lerp(1f, _pustuleFlare, progress));
        SetGlow(_valveMaterial, _valveIndex, progress);
    }

    private void SetGlow(Material material, int index, float strength)
    {
        _glowBlock.SetColor(EmissionColorId, material.GetColor(EmissionColorId) * strength);
        _renderer.SetPropertyBlock(_glowBlock, index);
    }

    private void OnSwellStarted()
    {
        _isChargingUp = true;
        _animator.SetTrigger(ChargeUpId);

        foreach (ParticleSystem gas in _valveGas)
        {
            gas.Play();
        }
    }

    // The Bloater is destroyed, but the gas that is already out stays and fades away.
    private void OnBurst()
    {
        // Shot dead before it charged up: there is no gas.
        if (!_isChargingUp) return;

        foreach (ParticleSystem gas in _valveGas)
        {
            ParticleSystem.MainModule main = gas.main;
            main.stopAction = ParticleSystemStopAction.Destroy;

            // Off the swollen hump, the puffs keep their own size.
            gas.transform.SetParent(null, true);
            gas.transform.localScale = Vector3.one;
            gas.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}

using UnityEngine;
using UnityEngine.AI;

// GDD 7.1: hides this object while no player sees it. Enemies and items on the ground add it to themselves,
// loot boxes have it in the scene. Only the picture is hidden: colliders and scripts keep working.
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public class HiddenInFog : MonoBehaviour
{
    // The object shows as soon as something this far from its middle is in sight. Enemies use the size of their NavMeshAgent.
    [SerializeField]
    private float _radius = 0.4f;

    private bool _isHidden;

    public bool IsHidden => _isHidden;

    public static void AddTo(GameObject target)
    {
        if (target.GetComponent<HiddenInFog>() != null) return;

        target.AddComponent<HiddenInFog>();
    }

    private void Start()
    {
        // Weapons in a player's hands are made from the same prefabs as the ones on the ground.
        if (GetComponentInParent<PlayerVision>(true) != null)
        {
            enabled = false;
            return;
        }

        if (TryGetComponent<NavMeshAgent>(out NavMeshAgent agent))
        {
            _radius = agent.radius * transform.lossyScale.x;
        }
    }

    private void LateUpdate()
    {
        bool shouldHide = !FogOfWarManager.IsVisible(transform.position, _radius);

        if (shouldHide != _isHidden)
        {
            SetHidden(shouldHide);
        }
    }

    private void OnDisable()
    {
        if (_isHidden)
        {
            SetHidden(false);
        }
    }

    private void SetHidden(bool isHidden)
    {
        _isHidden = isHidden;

        // Not Renderer.enabled, because other scripts may use that.
        foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
        {
            part.forceRenderingOff = isHidden;
        }

        // The health bar.
        foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
        {
            canvas.enabled = !isHidden;
        }
    }
}

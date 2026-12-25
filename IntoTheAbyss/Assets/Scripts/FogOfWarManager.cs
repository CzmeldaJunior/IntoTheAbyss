using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

// GDD 7.1: joins the sight of all players and gives it to the fog shader. One per scene; a scene without it has no fog.
// Runs after the players have moved and turned, and before HiddenInFog.
[DefaultExecutionOrder(100)]
public class FogOfWarManager : MonoBehaviour
{
    // Must match MAX_PLAYERS in FogOfWar.shader.
    private const int MaxPlayers = 2;

    private static readonly int DistancesId = Shader.PropertyToID("_FogWallDistances");
    private static readonly int PositionsId = Shader.PropertyToID("_FogPlayerPositions");
    private static readonly int ForwardsId = Shader.PropertyToID("_FogPlayerForwards");
    private static readonly int PlayerCountId = Shader.PropertyToID("_FogPlayerCount");
    private static readonly int RayCountId = Shader.PropertyToID("_FogRayCount");
    private static readonly int ConeId = Shader.PropertyToID("_FogCone");
    private static readonly int NearId = Shader.PropertyToID("_FogNear");
    private static readonly int TintId = Shader.PropertyToID("_FogHiddenTint");

    private static FogOfWarManager _current;

    [SerializeField]
    private FogOfWarData _data;

    private Texture2D _distances;
    private readonly Vector4[] _positions = new Vector4[MaxPlayers];
    private readonly Vector4[] _forwards = new Vector4[MaxPlayers];

    // There is no fog until the first player joins, but it stays when all of them are dead.
    private bool _hasStarted;

    public static bool IsFogActive
    {
        get { return _current != null && _current._hasStarted; }
    }

    private void OnEnable()
    {
        _current = this;
    }

    private void OnDisable()
    {
        if (_current == this)
        {
            _current = null;
        }

        if (_distances != null)
        {
            DestroyImmediate(_distances);
        }
    }

    private void LateUpdate()
    {
        UpdateFog();
    }

    private void UpdateFog()
    {
        IReadOnlyList<PlayerVision> players = PlayerVision.Players;

        if (players.Count > 0)
        {
            _hasStarted = true;
        }

        if (!_hasStarted) return;

        CreateTexture();

        int count = Mathf.Min(players.Count, MaxPlayers);
        NativeArray<float> pixels = _distances.GetPixelData<float>(0);

        for (int i = 0; i < count; i++)
        {
            PlayerVision player = players[i];

            player.UpdateSight(_data);

            _positions[i] = player.Position;

            // The w of the direction holds half of this player's cone angle.
            Vector4 forward = player.Forward;
            forward.w = player.ConeAngle * 0.5f * Mathf.Deg2Rad;
            _forwards[i] = forward;

            NativeArray<float>.Copy(player.WallDistances, 0, pixels, i * _data.rayCount, _data.rayCount);
        }

        _distances.Apply(false);

        Shader.SetGlobalTexture(DistancesId, _distances);
        Shader.SetGlobalVectorArray(PositionsId, _positions);
        Shader.SetGlobalVectorArray(ForwardsId, _forwards);
        Shader.SetGlobalInteger(PlayerCountId, count);
        Shader.SetGlobalInteger(RayCountId, _data.rayCount);
        Shader.SetGlobalVector(ConeId, new Vector4(0f, _data.coneEdgeSoftness * Mathf.Deg2Rad, _data.coneRange, _data.coneRangeSoftness));
        Shader.SetGlobalVector(NearId, new Vector4(_data.nearRange, _data.nearRangeSoftness, _data.wallDepth, 0f));
        Shader.SetGlobalVector(TintId, _data.hiddenTint.linear);
    }

    // One row of distances per player.
    private void CreateTexture()
    {
        if (_distances != null && _distances.width == _data.rayCount) return;

        if (_distances != null)
        {
            DestroyImmediate(_distances);
        }

        _distances = new Texture2D(_data.rayCount, MaxPlayers, TextureFormat.RFloat, false, true);
        _distances.name = "FogWallDistances";
        _distances.filterMode = FilterMode.Point;
        _distances.hideFlags = HideFlags.HideAndDontSave;
    }

    // True when any player sees a part of an object with this radius. Always true without fog.
    public static bool IsVisible(Vector3 center, float radius)
    {
        if (!IsFogActive) return true;

        FogOfWarData data = _current._data;

        foreach (PlayerVision player in PlayerVision.Players)
        {
            if (player.CanSee(center, data)) return true;
            if (player.CanSee(center + Vector3.right * radius, data)) return true;
            if (player.CanSee(center + Vector3.left * radius, data)) return true;
            if (player.CanSee(center + Vector3.forward * radius, data)) return true;
            if (player.CanSee(center + Vector3.back * radius, data)) return true;
        }

        return false;
    }
}

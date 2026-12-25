using UnityEngine;
using UnityEngine.Rendering.Universal;

// GDD 2.7: one shared camera while the players are close, two views with a turning line between them when they are not.
// Sits on the main camera, which shows player 1's view. Player 2's view is drawn by a second camera into a texture,
// and SplitScreenFeature puts it on player 2's side of the line.
// Runs after the players have moved, and before everything that places itself by the camera.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Camera))]
public class SplitScreenCamera : MonoBehaviour
{
    private const int MaxPlayers = 2;

    private static readonly int ViewId = Shader.PropertyToID("_SplitSecondView");
    private static readonly int LineId = Shader.PropertyToID("_SplitLine");
    private static readonly int Color1Id = Shader.PropertyToID("_SplitColor1");
    private static readonly int Color2Id = Shader.PropertyToID("_SplitColor2");

    private static SplitScreenCamera _current;

    [SerializeField]
    private SplitScreenData _data;

    private Camera _camera;
    private Camera _secondCamera;
    private RenderTexture _secondView;

    private readonly Transform[] _players = new Transform[MaxPlayers];
    // Where each player is, smoothed. Stays at the last place after the player dies.
    private readonly Vector3[] _positions = new Vector3[MaxPlayers];
    private readonly Vector3[] _velocities = new Vector3[MaxPlayers];
    // 0 = the camera ignores the player, 1 = it follows them fully.
    private readonly float[] _weights = new float[MaxPlayers];

    private bool _hasStarted;
    private bool _isSplit;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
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

        _isSplit = false;

        if (_secondCamera != null)
        {
            _secondCamera.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (_secondCamera != null)
        {
            Destroy(_secondCamera.gameObject);
        }

        ReleaseView();
    }

    public static void AddPlayer(int playerIndex, Transform player)
    {
        if (_current == null) return;
        if (playerIndex < 0 || playerIndex >= MaxPlayers) return;

        _current.StartFollowing(playerIndex, player);
    }

    // The camera that shows this player. Without split screen in the scene it is the given one.
    public static Camera GetView(int playerIndex, Camera fallback)
    {
        if (_current == null) return fallback;

        if (playerIndex == 1 && _current._isSplit)
        {
            return _current._secondCamera;
        }

        return _current._camera;
    }

    // True when the picture of this camera needs the second view drawn into it.
    public static bool IsSplitOn(Camera camera)
    {
        return _current != null && _current._isSplit && _current._camera == camera;
    }

    private void StartFollowing(int playerIndex, Transform player)
    {
        _players[playerIndex] = player;
        _positions[playerIndex] = player.position;
        _velocities[playerIndex] = Vector3.zero;

        if (!_hasStarted)
        {
            // The first player has nobody to share the camera with: glide to them from where the camera is now.
            _hasStarted = true;
            _weights[playerIndex] = 1f;
            _positions[playerIndex] = transform.position + transform.forward * _data.cameraDistance;
        }
    }

    private void LateUpdate()
    {
        if (!_hasStarted) return;

        for (int i = 0; i < MaxPlayers; i++)
        {
            FollowPlayer(i);
        }

        Vector3 first = GetSharedPosition(0);
        Vector3 second = GetSharedPosition(1);

        PlaceCameras(first, second);
    }

    private void FollowPlayer(int index)
    {
        Transform player = _players[index];
        float target = 0f;

        if (player != null)
        {
            target = 1f;
            _positions[index] = Vector3.SmoothDamp(_positions[index], player.position, ref _velocities[index], _data.followTime);
        }

        // When nobody is left the camera stays where it is.
        bool isAnyoneLeft = _players[0] != null || _players[1] != null;

        if (!isAnyoneLeft) return;

        _weights[index] = Mathf.MoveTowards(_weights[index], target, Time.deltaTime / Mathf.Max(_data.joinTime, 0.01f));
    }

    // A player who is joining or has died is drawn towards the other one, so the views join and split smoothly.
    private Vector3 GetSharedPosition(int index)
    {
        int other = 1 - index;
        float weight = Mathf.SmoothStep(0f, 1f, _weights[index]);

        return Vector3.Lerp(_positions[other], _positions[index], weight);
    }

    private void PlaceCameras(Vector3 first, Vector3 second)
    {
        Quaternion rotation = Quaternion.Euler(_data.cameraPitch, 0f, 0f);
        Vector3 back = rotation * Vector3.back * _data.cameraDistance;

        Vector3 between = second - first;
        float halfDistance = between.magnitude * 0.5f;

        Vector2 lineNormal = Vector2.right;
        float splitDistance = float.MaxValue;
        Vector3 direction = Vector3.zero;

        if (halfDistance > 0.01f)
        {
            direction = between / (halfDistance * 2f);
            splitDistance = GetSplitDistance(direction, rotation, out lineNormal);
        }

        // Up to the split distance both views look at the middle between the players, so they show the same picture.
        // Past it each view keeps its own player at the same place on the screen. That is why nothing jumps.
        float offset = Mathf.Min(halfDistance, splitDistance);
        float past = halfDistance - splitDistance;

        transform.SetPositionAndRotation(first + direction * offset + back, rotation);

        _isSplit = past > 0f;

        if (_isSplit)
        {
            PrepareSecondCamera();
            _secondCamera.transform.SetPositionAndRotation(second - direction * offset + back, rotation);

            SetShaderValues(lineNormal, past);
        }

        if (_secondCamera != null)
        {
            _secondCamera.enabled = _isSplit;
        }
    }

    // How far from the middle between them, in metres, the players can get in this direction before the screen splits.
    // lineNormal is the same direction on the screen, from player 1 to player 2. The line is at a right angle to it.
    private float GetSplitDistance(Vector3 direction, Quaternion rotation, out Vector2 lineNormal)
    {
        Vector2 onScreen = new Vector2(Vector3.Dot(direction, rotation * Vector3.right), Vector3.Dot(direction, rotation * Vector3.up));
        float length = Mathf.Max(onScreen.magnitude, 0.01f);
        lineNormal = onScreen / length;

        // Half the height and width of the picture in metres, at the point the camera looks at.
        float halfHeight = _data.cameraDistance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfWidth = halfHeight * _camera.aspect;

        // An ellipse, not the screen's rectangle, so the views do not jerk while the line turns past a corner.
        Vector2 scaled = new Vector2(lineNormal.x / halfWidth, lineNormal.y / halfHeight);

        return _data.splitPosition / (scaled.magnitude * length);
    }

    private void SetShaderValues(Vector2 lineNormal, float past)
    {
        float fade = Mathf.Clamp01(past / Mathf.Max(_data.lineFadeDistance, 0.01f));
        float halfWidth = _data.lineWidth * 0.5f * fade * _camera.pixelHeight / 1080f;

        Shader.SetGlobalTexture(ViewId, _secondView);
        Shader.SetGlobalVector(LineId, new Vector4(lineNormal.x, lineNormal.y, halfWidth, 0f));
        Shader.SetGlobalVector(Color1Id, _data.player1Color.linear);
        Shader.SetGlobalVector(Color2Id, _data.player2Color.linear);
    }

    private void PrepareSecondCamera()
    {
        if (_secondCamera == null)
        {
            CreateSecondCamera();
        }

        int width = _camera.pixelWidth;
        int height = _camera.pixelHeight;

        if (_secondView != null && _secondView.width == width && _secondView.height == height) return;

        ReleaseView();

        _secondView = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        _secondView.name = "SplitSecondView";
        _secondView.filterMode = FilterMode.Point;
        _secondCamera.targetTexture = _secondView;
    }

    // A copy of the main camera, so both views always look the same.
    private void CreateSecondCamera()
    {
        GameObject cameraObject = new GameObject("SecondViewCamera");
        _secondCamera = cameraObject.AddComponent<Camera>();
        _secondCamera.CopyFrom(_camera);

        // Drawn before the main camera, which needs the finished picture.
        _secondCamera.depth = _camera.depth - 1f;

        UniversalAdditionalCameraData from = _camera.GetUniversalAdditionalCameraData();
        UniversalAdditionalCameraData to = _secondCamera.GetUniversalAdditionalCameraData();

        to.renderPostProcessing = from.renderPostProcessing;
        to.antialiasing = from.antialiasing;
        to.antialiasingQuality = from.antialiasingQuality;
        to.renderShadows = from.renderShadows;
        to.volumeLayerMask = from.volumeLayerMask;
        to.dithering = from.dithering;
        to.stopNaN = from.stopNaN;
        to.requiresDepthOption = from.requiresDepthOption;
        to.requiresColorOption = from.requiresColorOption;
    }

    private void ReleaseView()
    {
        if (_secondView == null) return;

        if (_secondCamera != null)
        {
            _secondCamera.targetTexture = null;
        }

        _secondView.Release();
        Destroy(_secondView);
        _secondView = null;
    }
}

using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(BoxCollider2D), typeof(HazardZone))]
public sealed class HazardEdgeVisual : MonoBehaviour
{
    private const float EdgeInset = .025f;
    private const float TriggerWidth = 2.5f;
    private static HazardEdgeVisual _active;

    private Camera _camera;
    private BoxCollider2D _trigger;
    private Transform _player;
    private SpriteRenderer _visual;
    private Sprite _sprite;
    private Texture2D _texture;
    private float _pulsePhase;
    private float _lethalX;

    private void Awake()
    {
        _camera = GetComponentInParent<Camera>();
        _trigger = GetComponent<BoxCollider2D>();
        transform.localScale = Vector3.one;
        _trigger.isTrigger = true;
        _trigger.offset = Vector2.zero;
        _trigger.enabled = false;
        CreateVisual();
    }

    private void OnEnable()
    {
        _active = this;
    }

    private void OnDisable()
    {
        if (_active == this) _active = null;
        if (_trigger) _trigger.enabled = false;
        if (_visual) _visual.enabled = false;
    }

    private void OnDestroy()
    {
        if (_sprite) Destroy(_sprite);
        if (_texture) Destroy(_texture);
    }

    private void LateUpdate()
    {
        if (!_camera) return;
        var game = GameManager.Instance;
        bool running = !game || game.HasStarted;

        float height = _camera.orthographicSize * 2f;
        float width = height * _camera.aspect;
        Vector3 center = _camera.transform.position;
        float left = center.x - width * .5f;
        _lethalX = left + width * EdgeInset;

        Vector3 position = transform.position;
        position.x = _lethalX - TriggerWidth * .5f;
        position.y = center.y;
        transform.position = position;
        _trigger.size = new Vector2(TriggerWidth, height + 4f);
        _trigger.enabled = running;

        if (!_player)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player) _player = player.transform;
        }

        float proximity = running && _player ? 1f - Mathf.InverseLerp(0f, 4f, _player.position.x - _lethalX) : 0f;
        _pulsePhase = Mathf.Repeat(_pulsePhase + Time.deltaTime * Mathf.Lerp(3f, 17f, proximity), Mathf.PI * 2f);
        float pulse = .5f + .5f * Mathf.Sin(_pulsePhase);
        var tint = Color.white;
        tint.a = running ? Mathf.Lerp(.3f, .9f, proximity) * Mathf.Lerp(.6f, 1f, pulse) : .12f;
        _visual.color = tint;
        _visual.transform.position = new Vector3(left, center.y - height * .5f, position.z);
        _visual.transform.localScale = new Vector3(width * .115f, height * .5f, 1f);
        _visual.enabled = true;
    }

    public static bool IsNear(Vector2 worldPosition, float range = 3f)
    {
        if (!_active || !_active._trigger || !_active._trigger.enabled) return false;
        return Mathf.Abs(worldPosition.x - _active._lethalX) <= range;
    }

    private void CreateVisual()
    {
        const int width = 32;
        const int height = 64;
        _texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            int edge = 7 + ((y * 19 + y / 3) % 5 - 2);
            for (int x = 0; x < width; x++)
            {
                float fade = 1f - x / (width - 1f);
                int delta = Mathf.Abs(x - edge);
                byte alpha = (byte)(delta == 0 ? 230 : delta == 1 ? 145 : fade * fade * (y % 4 == 0 ? 115 : 65));
                pixels[y * width + x] = new Color32(255, (byte)(delta == 0 ? 42 : 12), 45, alpha);
            }
        }
        _texture.SetPixels32(pixels);
        _texture.Apply(false, true);
        _sprite = Sprite.Create(_texture, new Rect(0f, 0f, width, height), Vector2.zero, width, 0, SpriteMeshType.FullRect);

        var overlay = new GameObject("Hazard Overlay");
        overlay.transform.SetParent(transform, false);
        _visual = overlay.AddComponent<SpriteRenderer>();
        _visual.sprite = _sprite;
        _visual.sortingLayerName = "Overlay";
        _visual.sortingOrder = short.MaxValue;
        _visual.enabled = false;
    }
}

using UnityEngine;

[DefaultExecutionOrder(40)]
[RequireComponent(typeof(Camera))]
public sealed class ParallaxBackground : MonoBehaviour
{
    [SerializeField] private Sprite city;
    [SerializeField] private Sprite industry;
    [SerializeField] private Sprite cables;
    [SerializeField] private Material material;

    private const int Copies = 3;
    private readonly SpriteRenderer[,] _tiles = new SpriteRenderer[3, Copies];
    private static readonly float[] Drift = { .12f, .28f, .52f };
    private static readonly float[] Height = { .79f, .62f, .40f };
    private Camera _camera;
    private float _origin;
    private Transform _root;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _origin = transform.position.x;
        _root = new GameObject("Parallax Layers").transform;
        _root.SetParent(transform, false);

        var sprites = new[] { city, industry, cables };
        for (int layer = 0; layer < sprites.Length; layer++)
        {
            if (sprites[layer] == null) continue;
            for (int tile = 0; tile < Copies; tile++)
            {
                var view = new GameObject(sprites[layer].name).AddComponent<SpriteRenderer>();
                view.transform.SetParent(_root, false);
                view.sprite = sprites[layer];
                if (material != null) view.sharedMaterial = material;
                view.sortingLayerName = layer == 0 ? "Background" : "Midground";
                view.sortingOrder = layer == 2 ? 10 : -100 + layer;
                _tiles[layer, tile] = view;
            }
        }
    }

    private void OnEnable()
    {
        if (_root != null) _root.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (_root != null) _root.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_root != null) Destroy(_root.gameObject);
    }

    private void LateUpdate()
    {
        float viewHeight = _camera.orthographicSize * 2f;
        float viewWidth = viewHeight * _camera.aspect;
        for (int layer = 0; layer < Height.Length; layer++)
        {
            var first = _tiles[layer, 0];
            if (first == null) continue;

            Vector3 size = first.sprite.bounds.size;
            float height = viewHeight * Height[layer];
            float width = Mathf.Max(viewWidth, height * size.x / size.y);
            float x = Mathf.Repeat(-(transform.position.x - _origin) * Drift[layer], width);
            float y = layer == 2 ? (viewHeight - height) * .5f : (height - viewHeight) * .5f;
            for (int tile = 0; tile < Copies; tile++)
            {
                Transform view = _tiles[layer, tile].transform;
                view.localPosition = new Vector3(x + (tile - 1.5f) * width, y, 10f);
                view.localScale = new Vector3(width / size.x, height / size.y, 1f);
            }
        }
    }
}

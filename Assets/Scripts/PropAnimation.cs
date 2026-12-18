using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class PropAnimation : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private Vector2[] registration;
    [SerializeField] private Material registeredMaterial;
    [SerializeField] private Vector4 effectRect;
    [SerializeField] private float fps = 8;
    [FormerlySerializedAs("neonSign")]
    [SerializeField] private bool lightSign;
    private SpriteRenderer _body;
    private SpriteRenderer _effect;
    private MaterialPropertyBlock _bodyProperties;
    private MaterialPropertyBlock _effectProperties;
    private float _phase;
    private int _frame = -1;

    private void Awake()
    {
        _body = GetComponent<SpriteRenderer>();
        if (frames == null || frames.Length == 0 || registeredMaterial == null) return;
        var oldAnimator = GetComponent<Animator>();
        if (oldAnimator != null) oldAnimator.enabled = false;
        _body.sprite = frames[0];
        _body.sharedMaterial = registeredMaterial;
        _bodyProperties = new MaterialPropertyBlock();
        _bodyProperties.SetVector("_EffectRect", effectRect);
        _bodyProperties.SetFloat("_LayerMode", lightSign ? 2 : 0);
        _body.SetPropertyBlock(_bodyProperties);
        _phase = Mathf.Abs(transform.position.x * 0.173f + transform.position.y * 0.317f);
        if (lightSign) return;
        var layer = new GameObject("AnimatedEffect");
        layer.transform.SetParent(transform, false);
        _effect = layer.AddComponent<SpriteRenderer>();
        _effect.sharedMaterial = registeredMaterial;
        _effect.sortingLayerID = _body.sortingLayerID;
        _effect.sortingOrder = _body.sortingOrder + 1;
        _effect.color = _body.color;
        _effectProperties = new MaterialPropertyBlock();
        _effectProperties.SetVector("_EffectRect", effectRect);
        _effectProperties.SetFloat("_LayerMode", 1);
        SetFrame(0);
    }

    private void Update()
    {
        if (_bodyProperties == null) return;
        if (lightSign)
        {
            _bodyProperties.SetFloat("_Pulse", 0.8f + 0.2f * Mathf.Sin((Time.time + _phase) * 4));
            _body.SetPropertyBlock(_bodyProperties);
        }
        else SetFrame(Mathf.FloorToInt((Time.time + _phase) * fps) % frames.Length);
    }

    private void SetFrame(int index)
    {
        if (_effect == null || _frame == index) return;
        _frame = index;
        Vector2 offset = registration != null && index < registration.Length ? registration[index] : Vector2.zero;
        _effect.sprite = frames[index];
        _effect.transform.localPosition = offset;
        _effectProperties.SetVector("_RegistrationOffset", new Vector4(offset.x, offset.y, 0, 0));
        _effect.SetPropertyBlock(_effectProperties);
    }
}

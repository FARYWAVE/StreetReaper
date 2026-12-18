using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(HealthComponent))]
public sealed class DamageFlash : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodySprite;

    private HealthComponent _health;
    private Material _originalMaterial;
    private Material _flashMaterial;
    private float _until;
    private bool _flashing;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        if (bodySprite != null) return;

        Transform weapon = transform.Find("WeaponPivot");
        foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (weapon != null && renderer.transform.IsChildOf(weapon)) continue;
            bodySprite = renderer;
            break;
        }
    }

    private void OnEnable() => _health.OnDamaged += Flash;

    private void OnDisable()
    {
        if (_health != null) _health.OnDamaged -= Flash;
        Restore();
    }

    private void LateUpdate()
    {
        if (_flashing && Time.unscaledTime >= _until) Restore();
    }

    private void Flash()
    {
        if (bodySprite == null) return;
        if (_flashMaterial == null)
        {
            var shader = Resources.Load<Shader>("DamageFlash");
            if (shader == null) return;
            _flashMaterial = new Material(shader);
        }

        if (!_flashing) _originalMaterial = bodySprite.sharedMaterial;
        bodySprite.sharedMaterial = _flashMaterial;
        _until = Time.unscaledTime + .05f;
        _flashing = true;
    }

    private void Restore()
    {
        if (!_flashing) return;
        if (bodySprite != null) bodySprite.sharedMaterial = _originalMaterial;
        _flashing = false;
    }

    private void OnDestroy()
    {
        if (_flashMaterial != null) Destroy(_flashMaterial);
    }
}

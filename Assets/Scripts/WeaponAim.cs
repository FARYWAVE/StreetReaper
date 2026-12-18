using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(ProjectileWeapon))]
public sealed class WeaponAim : MonoBehaviour
{
    [SerializeField] private bool followCursor = true;
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private SpriteRenderer weaponSprite;
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private Sprite[] shotFrames;
    [SerializeField] private Vector2 shoulderOffset = new Vector2(0.02f, 0.4f);
    [SerializeField] private float shotFps = 20f;

    private ProjectileWeapon _weapon;
    private PlayerController _movement;
    private Camera _camera;
    private float _shotAt = -100f;
    private bool _bodyFacingLeft;
    private bool _aimingLeft;
    private bool _rangedVisible = true;

    public Vector2 Direction => weaponPivot != null ? (Vector2)weaponPivot.right : Vector2.right;

    private void Awake()
    {
        _weapon = GetComponent<ProjectileWeapon>();
        _movement = GetComponent<PlayerController>();
        _camera = Camera.main;
    }

    private void OnEnable()
    {
        if (_weapon == null) _weapon = GetComponent<ProjectileWeapon>();
        _weapon.Fired += OnFired;
    }

    private void OnDisable()
    {
        if (_weapon != null) _weapon.Fired -= OnFired;
    }

    private void Update()
    {
        if (weaponSprite != null && shotFrames != null && shotFrames.Length > 0)
        {
            int frame = 1 + Mathf.FloorToInt((Time.time - _shotAt) * shotFps);
            weaponSprite.sprite = shotFrames[frame > 0 && frame < shotFrames.Length ? frame : 0];
        }
    }

    private void LateUpdate()
    {
        if (followCursor && _rangedVisible && Time.timeScale > 0f)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera != null)
            {
                Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
                var plane = new Plane(Vector3.forward, transform.position);
                if (plane.Raycast(ray, out float distance)) AimAt(ray.GetPoint(distance));
            }
        }

        if (bodySprite != null)
            bodySprite.flipX = _movement != null ? _movement.IsFacingLeft : _bodyFacingLeft;
    }

    public void SetRangedVisible(bool visible)
    {
        _rangedVisible = visible;
        if (weaponSprite != null) weaponSprite.enabled = visible;
    }

    public void AimAt(Vector3 worldPoint)
    {
        if (weaponPivot == null) return;

        _bodyFacingLeft = _movement != null ? _movement.IsFacingLeft : worldPoint.x < transform.position.x;
        Vector2 offset = shoulderOffset;
        if (_bodyFacingLeft) offset.x = -offset.x;
        if (_movement != null && _movement.IsSliding) offset.y -= 0.65f;
        weaponPivot.localPosition = new Vector3(offset.x, offset.y, -0.02f);

        Vector2 direction = worldPoint - weaponPivot.position;
        if (direction.sqrMagnitude < 0.0001f) return;
        if (Mathf.Abs(direction.x) > .001f) _aimingLeft = direction.x < 0f;
        float weaponFlip = _aimingLeft ? -1f : 1f;

        float angle = Mathf.Atan2(direction.y, direction.x);
        if (_weapon == null) _weapon = GetComponent<ProjectileWeapon>();
        if (_weapon.FirePoint != null)
        {
            Vector3 localMuzzle = weaponPivot.InverseTransformPoint(_weapon.FireOrigin);
            float scale = Mathf.Abs(transform.lossyScale.y);
            float distance = direction.magnitude;
            if (distance > localMuzzle.magnitude * scale + 0.01f)
            {
                float barrelOffset = localMuzzle.y * scale * weaponFlip;
                angle -= Mathf.Asin(Mathf.Clamp(barrelOffset / distance, -1f, 1f));
            }
        }
        weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
        weaponPivot.localScale = new Vector3(1f, weaponFlip, 1f);
        if (bodySprite != null) bodySprite.flipX = _bodyFacingLeft;
    }

    private void OnFired()
    {
        _shotAt = Time.time;
        if (weaponSprite != null && shotFrames != null && shotFrames.Length > 1) weaponSprite.sprite = shotFrames[1];
    }
}

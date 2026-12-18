using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(HealthComponent))]
public class PlayerController : MonoBehaviour
{
    private Rigidbody2D _rb;
    private CapsuleCollider2D _collider;
    private HealthComponent _health;
    private Camera _camera;
    private bool _dead;
    
    private float _moveInput;
    
    private bool _isJumping;
    private bool _isGrounded = true;
    
    [Header("Movement")]
    [SerializeField] private float speed;
    [SerializeField] private float jumpForce;
    [SerializeField] private LayerMask groundLayer;
    
    [Header("Slide")]
    [SerializeField] private float slideSpeed = 12f;
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField, Min(.1f)] private float slideColliderHeight = .72f;
    [SerializeField] private LayerMask ceilingLayer;
    private bool _isSliding;
    public bool IsSliding => _isSliding;
    public bool IsFacingLeft { get; private set; }
    public bool IsGrounded => _isGrounded;
    public float SlideRemaining01 => _isSliding ? Mathf.Clamp01(_slideTimer / Mathf.Max(slideDuration, 0.01f)) : 1f;
    private float _slideTimer;
    private float _slideDirection = 1f;
    private float _currentSlideSpeed;
    public float SlideDirection => _slideDirection;
    
    private Vector2 _originalColliderSize;
    private Vector2 _originalColliderOffset;
    private readonly Collider2D[] _ceilingHits = new Collider2D[1];
    private ContactFilter2D _ceilingFilter;
    
    [Header("Visuals")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer playerSprite;
    
    private Vector3 _originalScale;
    private float _strikeStretch;
    private bool _hasSlideAnimation;

    private static class AnimatorParameters
    {
        public static readonly int IsJumping = Animator.StringToHash("IsJumping");
        public static readonly int IsMoving = Animator.StringToHash("IsMoving");
    }

    private void Awake()
    {
        _camera = Camera.main;
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<CapsuleCollider2D>();
        _health = GetComponent<HealthComponent>();
        _hasSlideAnimation = GetComponent<ActorAnimation>() != null;
        _ceilingFilter.SetLayerMask(ceilingLayer.value | groundLayer.value);
        _ceilingFilter.useTriggers = false;
        
        _originalScale = visualTransform != null ? visualTransform.localScale : transform.localScale;

        if (_collider != null)
        {
            _originalColliderSize = _collider.size;
            _originalColliderOffset = _collider.offset;
        }
    }

    private void OnEnable()
    {
        _health.OnDeath += HandleDeath;
        if (_health.IsDead) HandleDeath();
    }

    private void OnDisable()
    {
        if (_health != null) _health.OnDeath -= HandleDeath;
    }

    private void Update()
    {
        if (_dead || Time.timeScale <= 0f || (GameManager.Instance != null && !GameManager.Instance.HasStarted)) return;
        _moveInput = Input.GetAxisRaw("Horizontal");

        _isGrounded = CheckGround();

        if (animator)
        {
            animator.SetBool(AnimatorParameters.IsJumping, !_isGrounded);
            animator.SetBool(AnimatorParameters.IsMoving, _moveInput != 0);
        }

        if (!_isSliding)
        {
            if (_moveInput > 0f) IsFacingLeft = false;
            else if (_moveInput < 0f) IsFacingLeft = true;
            if (playerSprite != null) playerSprite.flipX = IsFacingLeft;
        }

        if (Input.GetButtonDown("Jump") && _isGrounded && !_isSliding)
        {
            _isJumping = true;
            if (animator) animator.SetBool(AnimatorParameters.IsJumping, true);
        }

        if (_moveInput != 0 && _isGrounded && !_isSliding &&
            (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.C)))
        {
            StartSlide();
        }

        if (_isSliding)
        {
            _slideTimer -= Time.deltaTime;
            if (_slideTimer <= 0)
            {
                if (CanStandUp())
                {
                    StopSlide();
                }
            }
        }
    }
    
    private void FixedUpdate()
    {
        if (_dead || (GameManager.Instance != null && !GameManager.Instance.HasStarted)) return;
        if (_isSliding)
        {
            _rb.linearVelocity = new Vector2(_slideDirection * _currentSlideSpeed, _rb.linearVelocity.y);
        }
        else
        {
            _rb.linearVelocity = new Vector2(_moveInput * speed, _rb.linearVelocity.y);
        }
        
        if (_isJumping)
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
            _isJumping = false;
            _isGrounded = false;
        }

        if (_camera == null) _camera = Camera.main;
        if (_camera)
        {
            float cameraHalfWidth = _camera.orthographicSize * _camera.aspect;
            float rightEdge = _camera.transform.position.x + cameraHalfWidth;
            
            float maxAllowedX = rightEdge - 0.7f;

            if (transform.position.x > maxAllowedX)
            {
                transform.position = new Vector3(maxAllowedX, transform.position.y, transform.position.z);

                float cameraScrollSpeed = 2f;
                if (_rb.linearVelocity.x > 0)
                {
                    _rb.linearVelocity = new Vector2(cameraScrollSpeed, _rb.linearVelocity.y);
                }
            }
        }
    }

    private bool CheckGround()
    {
        if (!_collider) return false;
        Vector2 checkPos = new Vector2(_collider.bounds.center.x, _collider.bounds.min.y - 0.05f);
        return Physics2D.OverlapCircle(checkPos, 0.3f, groundLayer) != null;
    }

    private void StartSlide()
    {
        _isSliding = true;
        _slideTimer = slideDuration;
        
        _slideDirection = Mathf.Sign(_moveInput);
        _currentSlideSpeed = slideSpeed * MetaProgression.SlideMultiplier;

        if (_collider)
        {
            float height = Mathf.Clamp(slideColliderHeight, _originalColliderSize.x, _originalColliderSize.y);
            _collider.size = new Vector2(_originalColliderSize.x, height);
            _collider.offset = _originalColliderOffset - Vector2.up * ((_originalColliderSize.y - height) * .5f);
        }

        ApplyVisualScale();
    }

    private void StopSlide()
    {
        _isSliding = false;
        _slideTimer = slideDuration;

        if (_collider)
        {
            _collider.size = _originalColliderSize;
            _collider.offset = _originalColliderOffset;
        }
        
        ApplyVisualScale();
    }

    private bool CanStandUp()
    {
        if (!_collider) return true;
        
        Bounds bounds = _collider.bounds;
        float bottom = bounds.max.y + .01f;
        float top = transform.TransformPoint(_originalColliderOffset + Vector2.up * (_originalColliderSize.y * .5f)).y;
        if (top <= bottom) return true;

        var center = new Vector2(bounds.center.x, (bottom + top) * .5f);
        var size = new Vector2(bounds.size.x * .94f, top - bottom);
        return Physics2D.OverlapBox(center, size, 0f, _ceilingFilter, _ceilingHits) == 0;
    }

    public void SetStrikeStretch(float stretch)
    {
        if (Mathf.Approximately(_strikeStretch, stretch)) return;
        _strikeStretch = stretch;
        ApplyVisualScale();
    }

    private void ApplyVisualScale()
    {
        if (visualTransform == null || visualTransform == transform) return;
        float slideScale = _isSliding && !_hasSlideAnimation ? .5f : 1f;
        visualTransform.localScale = new Vector3(_originalScale.x * (1f + _strikeStretch),
            _originalScale.y * (1f - _strikeStretch * .65f) * slideScale, _originalScale.z);
    }

    private void HandleDeath()
    {
        if (_dead) return;
        _dead = true;
        _moveInput = 0f;
        _isJumping = false;
        _isSliding = false;
        _slideTimer = 0f;
        SetStrikeStretch(0f);

        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        _rb.interpolation = RigidbodyInterpolation2D.None;
        _rb.bodyType = RigidbodyType2D.Static;

        if (animator != null)
        {
            animator.SetBool(AnimatorParameters.IsMoving, false);
            animator.SetBool(AnimatorParameters.IsJumping, false);
        }

        if (TryGetComponent<WeaponAim>(out var aim)) aim.enabled = false;
        if (TryGetComponent<PlayerCombat>(out var combat)) combat.enabled = false;
        if (TryGetComponent<MeleeWeapon>(out var melee)) melee.enabled = false;
        if (TryGetComponent<WeaponManager>(out var manager)) manager.enabled = false;
    }
}

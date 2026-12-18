using System;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D _rb;
    private CapsuleCollider2D _collider;
    private Camera _camera;
    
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
    [SerializeField] private LayerMask ceilingLayer;
    private bool _isSliding;
    private float _slideTimer;
    private float _slideDirection = 1f;
    
    private Vector2 _originalColliderSize;
    private Vector2 _originalColliderOffset;
    
    [Header("Visuals")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer playerSprite;
    
    private Vector3 _originalScale;

    private static class AnimatorParameters
    {
        public static readonly int IsJumping = Animator.StringToHash("IsJumping");
        public static readonly int IsMoving = Animator.StringToHash("IsMoving");
    }

    private void Start()
    {
        _camera = Camera.main;
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<CapsuleCollider2D>();
        
        _originalScale = visualTransform != null ? visualTransform.localScale : transform.localScale;

        if (_collider != null)
        {
            _originalColliderSize = _collider.size;
            _originalColliderOffset = _collider.offset;
        }
    }

    private void Update()
    {
        _moveInput = Input.GetAxisRaw("Horizontal");

        _isGrounded = CheckGround();

        if (animator)
        {
            animator.SetBool(AnimatorParameters.IsJumping, !_isGrounded);
            animator.SetBool(AnimatorParameters.IsMoving, _moveInput != 0);
        }

        if (!_isSliding && playerSprite)
        {
            if (_moveInput > 0f) playerSprite.flipX = false;
            else if (_moveInput < 0f) playerSprite.flipX = true;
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
        if (_isSliding)
        {
            _rb.linearVelocity = new Vector2(_slideDirection * slideSpeed, _rb.linearVelocity.y);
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
        return Physics2D.OverlapCircle(checkPos, 0.2f, groundLayer) != null;
    }

    private void StartSlide()
    {
        _isSliding = true;
        _slideTimer = slideDuration;
        
        _slideDirection = Mathf.Sign(_moveInput);

        if (_collider)
        {
            _collider.size = new Vector2(_originalColliderSize.x, _originalColliderSize.y * 0.5f);
            _collider.offset = new Vector2(_originalColliderOffset.x, _originalColliderOffset.y - (_originalColliderSize.y * 0.25f));
        }

        Transform targetVisual = visualTransform ? visualTransform : transform;
        targetVisual.localScale = new Vector3(_originalScale.x, _originalScale.y * 0.5f, _originalScale.z);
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
        
        Transform targetVisual = visualTransform ? visualTransform : transform;
        targetVisual.localScale = _originalScale;
    }

    private bool CanStandUp()
    {
        if (!_collider) return true;
        
        Vector2 checkCenter = (Vector2)transform.position 
                              + _originalColliderOffset + Vector2.up * (_originalColliderSize * 0.25f);
        Vector2 checkSize = new Vector2(_originalColliderSize.x * 0.9f, _originalColliderSize.y * 0.5f);
        
        Collider2D ceiling = Physics2D.OverlapBox(checkCenter, checkSize, 0f, ceilingLayer);
        return !ceiling;
    }
}

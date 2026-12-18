using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class DynamicCombatMusic : MonoBehaviour
{
    private const float FadeDuration = .65f;
    private const float HoldDuration = 2f;
    private const float DuckDuration = .10f;
    private readonly List<Collider2D> _enemies = new();
    private ContactFilter2D _filter;
    private AudioSource _calmSource;
    private AudioSource _combatSource;
    private ProjectileWeapon _playerWeapon;
    private Camera _camera;
    private float _scanAt;
    private float _combatUntil = float.NegativeInfinity;
    private float _lastShot = float.NegativeInfinity;
    private float _blend;
    private bool _visibleEnemy;

    internal void Initialize(AudioSource calmSource, AudioSource combatSource)
    {
        _calmSource = calmSource;
        _combatSource = combatSource;
        SetVolume(_calmSource, .30f);
    }

    private void OnEnable()
    {
        _filter.SetLayerMask(LayerMask.GetMask("Enemy"));
        _filter.useTriggers = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindPlayerWeapon();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindPlayerWeapon();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        UnbindPlayerWeapon();
        BindPlayerWeapon();
        _camera = null;
        _enemies.Clear();
        _scanAt = 0f;
        _combatUntil = _lastShot = float.NegativeInfinity;
        _visibleEnemy = false;
    }

    private void BindPlayerWeapon()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || !player.TryGetComponent(out _playerWeapon)) return;
        _playerWeapon.Fired += OnPlayerShot;
    }

    private void UnbindPlayerWeapon()
    {
        if (_playerWeapon != null) _playerWeapon.Fired -= OnPlayerShot;
        _playerWeapon = null;
    }

    private void OnPlayerShot() => _lastShot = Time.unscaledTime;

    private void LateUpdate()
    {
        var game = GameManager.Instance;
        bool running = game != null && game.HasStarted && !game.IsPlayerDead;
        if (running && Time.timeScale > 0f && Time.time >= _scanAt)
        {
            _scanAt = Time.time + .06f;
            bool visible = HasVisibleEnemy();
            if (_visibleEnemy && !visible) _combatUntil = Time.time + HoldDuration;
            _visibleEnemy = visible;
        }

        bool combat = running && (_visibleEnemy || Time.time < _combatUntil);
        _blend = Mathf.MoveTowards(_blend, combat ? 1f : 0f, Time.unscaledDeltaTime / FadeDuration);
        float elapsed = Time.unscaledTime - _lastShot;
        float envelope = Mathf.Min(Mathf.Clamp01(elapsed / .012f), Mathf.Clamp01((DuckDuration - elapsed) / .028f));
        float gain = 1f - .15f * envelope;
        if (running && Time.timeScale == 0f) gain *= .55f;
        SetVolume(_calmSource, .30f * (1f - _blend) * gain);
        SetVolume(_combatSource, .29f * _blend * gain);
    }

    private bool HasVisibleEnemy()
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return false;

        float height = _camera.orthographicSize * 2f;
        Physics2D.OverlapBox(_camera.transform.position, new Vector2(height * _camera.aspect, height),
            _camera.transform.eulerAngles.z, _filter, _enemies);
        foreach (var enemy in _enemies)
        {
            var health = enemy.GetComponentInParent<HealthComponent>();
            if (health != null && health.IsDead) continue;
            if (_camera.WorldToViewportPoint(enemy.bounds.center).z > 0f) return true;
        }
        return false;
    }

    private static void SetVolume(AudioSource source, float volume)
    {
        if (source == null) return;
        source.volume = volume;
        if (volume > 0f && !source.isPlaying) source.Play();
        else if (volume == 0f && source.isPlaying) source.Stop();
    }
}

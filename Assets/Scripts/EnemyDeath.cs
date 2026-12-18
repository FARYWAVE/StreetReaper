using UnityEngine;

public class EnemyDeath : MonoBehaviour
{
    private HealthComponent _healthComponent;
    
    private void Awake()
    {
        _healthComponent = GetComponent<HealthComponent>();
    }

    private void OnEnable()
    {
        _healthComponent.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        _healthComponent.OnDeath -= HandleDeath;
    }
    
    private void HandleDeath()
    {
        Destroy(gameObject);
    }
}

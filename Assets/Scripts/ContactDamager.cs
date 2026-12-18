using UnityEngine;

public class ContactDamager : MonoBehaviour
{
    [SerializeField] private int damage;
    [SerializeField] private float damageInterval;

    private float _nextDamageTime;

    private void OnCollisionStay2D(Collision2D other)
    {
        TryDealDamage(other.gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDealDamage(other.gameObject);
    }

    private void TryDealDamage(GameObject target)
    {
        if (Time.time < _nextDamageTime) return;
        var game = GameManager.Instance;
        if (game != null && !game.HasStarted) return;
        
        if (target.CompareTag("Player") && target.TryGetComponent<HealthComponent>(out HealthComponent playerHealth))
        {
            playerHealth.TakeDamage(damage);
            _nextDamageTime = Time.time + damageInterval;
        }
    }
}

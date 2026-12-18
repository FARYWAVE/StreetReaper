using UnityEngine;

public class ShooterAI : MonoBehaviour
{
    [SerializeField] private ProjectileWeapon weapon;
    [SerializeField] private float shootRange = 10f;
    [SerializeField] private LayerMask obstacleLayer;
    
    private Transform _player;
    
    private Collider2D _myCollider;

    private void Start()
    {
        _myCollider = GetComponent<Collider2D>();
        
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) _player = playerObj.transform;
    }

    private void Update()
    {
        if (!_player || !weapon) return;
        
        float distance = Vector2.Distance(transform.position, _player.position);

        if (distance <= shootRange)
        {
            if (HasLineOfSight(distance))
            {
                if (weapon.CanShoot)
                {
                    Vector2 direction = (_player.position - transform.position).normalized;
                    weapon.Fire(direction);
                }
            }
        }
    }
    
    private bool HasLineOfSight(float distance)
    {
        Vector2 startPos = transform.position;
        Vector2 targetPos = _player.position;
        Vector2 direction = (targetPos - startPos).normalized;
        
        RaycastHit2D hit = Physics2D.Raycast(startPos, direction, distance, obstacleLayer);
        
        if (hit.collider != null && hit.collider != _myCollider)
        {
            return false;
        }

        return true;
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, shootRange);
    }
}

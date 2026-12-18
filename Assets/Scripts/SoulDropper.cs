using UnityEngine;

[RequireComponent(typeof(HealthComponent))]
public sealed class SoulDropper : MonoBehaviour
{
    [SerializeField] private SoulShard shardPrefab;
    [SerializeField, Min(0)] private int shardCount = 3;
    [SerializeField] private Projectile shatterProjectile;

    private const float PointBlankDistance = 1.2f;

    private HealthComponent _health;
    private Rigidbody2D _body;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (_health != null) _health.OnDeath += DropSouls;
    }

    private void OnDisable()
    {
        if (_health != null) _health.OnDeath -= DropSouls;
    }

    private void DropSouls()
    {
        AutoScrollCamera.Punch();
        Vector3 origin = transform.position;
        if (_body != null) origin = new Vector3(_body.position.x, _body.position.y, origin.z);
        if (RunPerks.Has(Perk.Shatter) && _health.LastDamageSource != DamageSource.Shatter) EmitFragments(origin);
        if (shardPrefab == null) return;

        bool meleeKill = _health.LastDamageSource == DamageSource.Melee;
        var player = meleeKill ? GameObject.FindGameObjectWithTag("Player") : null;
        bool pointBlank = false;
        if (player != null)
        {
            Vector2 playerPosition = player.TryGetComponent<Rigidbody2D>(out var playerBody) ? playerBody.position : (Vector2)player.transform.position;
            pointBlank = (playerPosition - (Vector2)origin).sqrMagnitude <= PointBlankDistance * PointBlankDistance;
        }
        bool risky = pointBlank || HazardEdgeVisual.IsNear(origin);
        int count = shardCount * (risky ? 2 : 1);
        if (meleeKill && RunPerks.Has(Perk.SoulHarvest)) count++;

        for (int i = 0; i < count; i++)
        {
            float spread = count > 1 ? i / (float)(count - 1) : .5f;
            Vector2 launch = new Vector2(Mathf.Lerp(-4f, 4f, spread), Random.Range(3.5f, 5f));
            var shard = Instantiate(shardPrefab, origin, Quaternion.identity, transform.parent);
            shard.Launch(launch);
        }
    }

    private void EmitFragments(Vector3 origin)
    {
        if (shatterProjectile == null) return;

        int enemyMask = LayerMask.GetMask("Enemy");
        float angle = Random.Range(15f, 55f);
        for (int i = 0; i < 3; i++)
        {
            float radians = (angle + 120f * i) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            var fragment = Instantiate(shatterProjectile, origin + (Vector3)(direction * .25f), Quaternion.identity);
            fragment.Setup(direction, enemyMask, source: DamageSource.Shatter, maxLifetime: .35f);
        }
    }
}

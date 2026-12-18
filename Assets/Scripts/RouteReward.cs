using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class RouteReward : MonoBehaviour
{
    [SerializeField] private SoulShard shardPrefab;
    [SerializeField, Min(1)] private int shardCount = 4;

    private bool _claimed;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_claimed || shardPrefab == null) return;
        var player = other.GetComponentInParent<HealthComponent>();
        if (player == null || player.IsDead || !player.CompareTag("Player")) return;

        _claimed = true;
        for (int i = 0; i < shardCount; i++)
        {
            var shard = Instantiate(shardPrefab, transform.position, Quaternion.identity, transform.parent);
            float spread = i - (shardCount - 1) * .5f;
            shard.Launch(new Vector2(spread * 1.25f, 2.5f + Mathf.Abs(spread) * .3f));
        }
        Destroy(gameObject);
    }
}

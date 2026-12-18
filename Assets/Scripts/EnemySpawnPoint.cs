using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemySpawnPoint : MonoBehaviour
{
    [SerializeField] private GameObject[] enemyPool;
    [SerializeField, Range(0f, 1f)] private float spawnChance = .75f;

    private void Start()
    {
        if (enemyPool == null || spawnChance <= 0f) return;
        if (spawnChance < 1f && Random.value >= spawnChance) return;

        GameObject[] prefabs = Array.FindAll(enemyPool, prefab => prefab != null);
        if (prefabs.Length == 0) return;

        GameObject enemy = prefabs[Random.Range(0, prefabs.Length)];
        Transform parent = transform.parent ? transform.parent : transform;
        Instantiate(enemy, transform.position, transform.rotation, parent);
    }

    private void OnDrawGizmos()
    {
        Color previousColor = Gizmos.color;
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(transform.position, Vector3.one * .65f);
        Gizmos.color = previousColor;
    }
}

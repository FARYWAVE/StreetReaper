using System.Collections.Generic;
using UnityEngine;

public class EndlessChunkSpawner : MonoBehaviour
{
    private const int CombatRoomsBetweenTerminals = 15;

    [Header("Level Parameters")]
    [SerializeField, Min(1f)] private float chunkWidth = 20f;
    [SerializeField, Min(0f)] private float viewDistanceAhead = 40f;
    [SerializeField, Min(0f)] private float removeDistanceBehind = 30f;
    [SerializeField] private Transform cameraTransform;

    [Header("Chunk Prefabs")]
    [SerializeField] private GameObject startChunk;
    [SerializeField] private GameObject[] obstacleChunks;
    [SerializeField] private GameObject terminalChunk;
    [SerializeField] private GameObject previewRoot;

    private float _nextSpawnX;
    private int _lastIndex = -1;
    private int _chunksSinceLastTerminal;
    private readonly List<GameObject> _activeChunks = new();
    private readonly List<GameObject> _obstacles = new();

    private void Start()
    {
        if (previewRoot)
        {
            previewRoot.SetActive(false);
            Destroy(previewRoot);
        }

        chunkWidth = Mathf.Max(1f, chunkWidth);
        if (!terminalChunk) Debug.LogError("EndlessChunkSpawner requires a terminal chunk.", this);
        if (obstacleChunks != null)
        {
            foreach (GameObject prefab in obstacleChunks)
            {
                if (prefab && prefab != startChunk && prefab != terminalChunk && !_obstacles.Contains(prefab))
                    _obstacles.Add(prefab);
            }
        }

        if (startChunk) SpawnChunk(startChunk);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || (GameManager.Instance != null && !GameManager.Instance.HasStarted)) return;

        if (!cameraTransform)
        {
            Camera mainCamera = Camera.main;
            if (!mainCamera) return;
            cameraTransform = mainCamera.transform;
        }

        float cameraX = cameraTransform.position.x;
        float halfWidth = chunkWidth * .5f;
        if (_nextSpawnX - halfWidth <= cameraX + viewDistanceAhead) SpawnNextChunk();

        float removeBefore = cameraX - removeDistanceBehind;
        for (int i = _activeChunks.Count - 1; i >= 0; i--)
        {
            GameObject chunk = _activeChunks[i];
            if (chunk && chunk.transform.position.x + halfWidth >= removeBefore) continue;

            if (chunk) Destroy(chunk);
            _activeChunks.RemoveAt(i);
        }
    }

    private void SpawnNextChunk()
    {
        if (_chunksSinceLastTerminal == CombatRoomsBetweenTerminals)
        {
            if (!terminalChunk) return;
            SpawnChunk(terminalChunk);
            _chunksSinceLastTerminal = 0;
            return;
        }

        int count = _obstacles.Count;
        if (count == 0) return;

        bool excludeLast = _lastIndex >= 0 && count > 1;
        int index = Random.Range(0, excludeLast ? count - 1 : count);
        if (excludeLast && index >= _lastIndex) index++;
        _lastIndex = index;
        SpawnChunk(_obstacles[index]);
        _chunksSinceLastTerminal++;
    }

    private void SpawnChunk(GameObject prefab)
    {
        GameObject chunk = Instantiate(prefab, new Vector3(_nextSpawnX, 0f, 0f), Quaternion.identity, transform);
        _activeChunks.Add(chunk);
        _nextSpawnX += chunkWidth;
    }
}

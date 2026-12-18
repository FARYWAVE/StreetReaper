using System;
using UnityEngine;

public class PrefabChunkSpawner : MonoBehaviour
{
    [Header("Level Parameters")] 
    [SerializeField] private float chunkWidth = 20f;
    [SerializeField] private float levelLength = 300f;
    
    [Header("Chunk Prefabs")]
    [SerializeField] private GameObject startChunk;
    [SerializeField] private GameObject[] obstacleChunks;
    [SerializeField] private GameObject finishChunk;

    private void Start()
    {
        GenerateTrack();
    }

    private void GenerateTrack()
    {
        float currentX = 0f;
        int lastIndex = -1;

        if (startChunk != null)
        {
            Instantiate(startChunk, new Vector3(currentX, 0f, 0f),  Quaternion.identity, transform);
            currentX += chunkWidth;
        }

        while (currentX < levelLength)
        {
            if (obstacleChunks != null && obstacleChunks.Length > 0)
            {
                int randomIndex;

                do
                {
                    randomIndex = UnityEngine.Random.Range(0, obstacleChunks.Length);
                }
                while (randomIndex == lastIndex && obstacleChunks.Length > 1);

                lastIndex = randomIndex;
                
                Instantiate(obstacleChunks[randomIndex], new Vector3(currentX, 0f, 0f), Quaternion.identity, transform);
            }

            currentX += chunkWidth;
        }

        if (finishChunk != null)
        {
            Instantiate(finishChunk, new Vector3(currentX, 0f, 0f), Quaternion.identity, transform);
        }
    }
}

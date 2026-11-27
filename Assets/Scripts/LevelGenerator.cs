
using System.Collections.Generic;
using UnityEngine;

public class LevelGenerator : MonoBehaviour
{
    GameOver gameOver;
    private DistanceManager distanceManager;
    private Transform player;

    [Header("Chunk Settings")]
    [SerializeField] GameObject[] chunkPrefab;
    [SerializeField] int startingChunkAmount = 2;
    [SerializeField] Transform chunkParent;

    [Header("Movement Settings")]
    [SerializeField] float moveSpeed = 8f;
    [SerializeField] float minMoveSpeed = 2f;
    [SerializeField] float maxMoveSpeed = 20f;

    [Header("Gravity Settings")]
    [SerializeField] float minGravityZ = -22f;
    [SerializeField] float maxGravityZ = -2f;

    [Header("Terrain Settings")]
    [SerializeField] float chunkSpacing = 345.9f;
    [SerializeField] float terrainForwardExtent = 292f;
    [SerializeField] float retirementMargin = 0f;

    [Header("Difficulty Settings")]
    [SerializeField] float startingMoveSpeed = 8f;
    [SerializeField] float speedIncreaseRate = 0.5f;

    public float MoveSpeed => moveSpeed;
    internal bool IsRunIntro => gameOver != null && gameOver.State == RunState.Intro;
    private float OpeningMoveSpeed => Mathf.Clamp(startingMoveSpeed + 2f, minMoveSpeed, maxMoveSpeed);

    List<GameObject> chunks = new List<GameObject>();

    float nextSpawnPositionZ;
    float targetMoveSpeed;

    int chunksSpawned = 0;
    private int lastChunkPrefabIndex = -1;

    private void Start()
    {
        nextSpawnPositionZ = transform.position.z;

        gameOver = FindFirstObjectByType<GameOver>();
        distanceManager = FindFirstObjectByType<DistanceManager>();
        var playerControl = FindFirstObjectByType<PlayerControl>();
        player = playerControl != null ? playerControl.transform : null;

        if (distanceManager == null || player == null)
            Debug.LogWarning("Obstacle difficulty needs a DistanceManager and PlayerControl. Using early probabilities.", this);

        moveSpeed = OpeningMoveSpeed;
        targetMoveSpeed = OpeningMoveSpeed;

        SpawnStartingChunks();
    }

    private void Update()
    {
        if (IsRunIntro || (gameOver != null && gameOver.GameOverFix()))
        {
            return;
        }

        MoveChunk();
    }

    public void UpdateDifficulty(float distance)
    {
        // The early ramp is stronger, then the gain tapers toward the late-run cap.
        float progress = Mathf.Clamp01(distance / 1700f);
        float speedBonus = 6f * progress * (1.6f - 0.6f * progress);
        targetMoveSpeed = Mathf.Min(OpeningMoveSpeed + speedBonus, maxMoveSpeed);

        moveSpeed = Mathf.MoveTowards(
            moveSpeed,
            targetMoveSpeed,
            speedIncreaseRate * Time.deltaTime
        );
    }

    public void ResetMoveSpeed()
    {
        moveSpeed = OpeningMoveSpeed;
        targetMoveSpeed = OpeningMoveSpeed;
    }

    public void ChangeChunkMoveSpeed(float speedAmount)
    {
        float newMoveSpeed = moveSpeed + speedAmount;

        newMoveSpeed = Mathf.Clamp(
            newMoveSpeed,
            minMoveSpeed,
            maxMoveSpeed
        );

        if (newMoveSpeed != moveSpeed)
        {
            moveSpeed = newMoveSpeed;

            float newGravityZ = Physics.gravity.z - speedAmount;

            newGravityZ = Mathf.Clamp(
                newGravityZ,
                minGravityZ,
                maxGravityZ
            );

            Physics.gravity = new Vector3(
                Physics.gravity.x,
                Physics.gravity.y,
                newGravityZ
            );
        }
    }

    private void MoveChunk()
    {
        float movementDistance = moveSpeed * Time.deltaTime;

        // Move existing chunks
        for (int i = 0; i < chunks.Count; i++)
        {
            chunks[i].transform.Translate(
                -transform.forward * movementDistance
            );
        }

        nextSpawnPositionZ -= movementDistance;

        // Remove expired chunks
        float cameraZ = Camera.main.transform.position.z;

        for (int i = chunks.Count - 1; i >= 0; i--)
        {
            GameObject chunk = chunks[i];

            float terrainForwardEdge =
                chunk.transform.position.z + terrainForwardExtent;

            if (terrainForwardEdge <= cameraZ - retirementMargin)
            {
                chunks.RemoveAt(i);
                Destroy(chunk);
            }
        }

        // Spawn replacement chunks
        while (chunks.Count < startingChunkAmount)
        {
            SpawnChunk();
        }
    }

    internal bool TryGetRunnerBiome(out RunnerBiome biome)
    {
        biome = default;
        if (player == null)
            return false;

        // Chunk origins sit ahead of the true terrain start. Use the existing
        // forward extent and spacing to find the incoming terrain seam.
        float terrainStart = terrainForwardExtent - chunkSpacing;
        for (int i = chunks.Count - 1; i >= 0; i--)
        {
            var chunk = chunks[i];
            if (chunk == null || !chunk.activeInHierarchy || player.position.z < chunk.transform.position.z + terrainStart)
                continue;
            if (!chunk.TryGetComponent<Chunk>(out var tile))
                return false;
            biome = tile.AudioBiome;
            return true;
        }
        return false;
    }

    private void SpawnStartingChunks()
    {
        for (int i = 0; i < startingChunkAmount; i++)
        {
            SpawnChunk();
        }
    }

    private void SpawnChunk()
    {
        float spawnPositionZ = CalculateSpawnPositionZ();

        Vector3 chunkSpawnPos = new Vector3(
            transform.position.x,
            transform.position.y,
            spawnPositionZ
        );

        GameObject chunkToSpawn = ChooseChunkToSpawn();

        GameObject newChunkGo = Instantiate(
            chunkToSpawn,
            chunkSpawnPos,
            Quaternion.identity,
            chunkParent
        );

        if (newChunkGo.TryGetComponent<Chunk>(out var chunk))
            chunk.Initialize(distanceManager, player, chunksSpawned == 0);

        chunks.Add(newChunkGo);

        nextSpawnPositionZ = spawnPositionZ + chunkSpacing;

        chunksSpawned++;
    }

    private GameObject ChooseChunkToSpawn()
    {
        if (chunksSpawned == 0)
        {
            for (int i = 0; i < chunkPrefab.Length; i++)
            {
                if (chunkPrefab[i].TryGetComponent<Chunk>(out var chunk) && chunk.SupportsJungleOpening)
                {
                    lastChunkPrefabIndex = i;
                    return chunkPrefab[i];
                }
            }
        }

        int count = chunkPrefab.Length;
        int index;
        if (count > 1 && lastChunkPrefabIndex >= 0 && lastChunkPrefabIndex < count)
        {
            index = Random.Range(0, count - 1);
            if (index >= lastChunkPrefabIndex)
                index++;
        }
        else
        {
            index = Random.Range(0, count);
        }

        lastChunkPrefabIndex = index;
        return chunkPrefab[index];
    }

    private float CalculateSpawnPositionZ()
    {
        if (chunks.Count == 0)
        {
            return nextSpawnPositionZ;
        }

        return chunks[chunks.Count - 1].transform.position.z
               + chunkSpacing;
    }
}

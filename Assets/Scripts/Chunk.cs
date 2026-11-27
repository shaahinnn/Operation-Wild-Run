
using System.Collections.Generic;
using UnityEngine;

public class Chunk : MonoBehaviour
{
    [Header("Obstacle Prefabs")]
    [SerializeField] GameObject fencePrefab;
    [SerializeField] GameObject fenceBombPrefab;
    [SerializeField] GameObject blockadePrefab;

    [Header("Lane Settings")]
    [SerializeField] float[] lanes = { -2f, 0f, 2f };

    [Header("Obstacle Pattern")]
    [SerializeField] float[] rowOffsets = { 60f, 150f, 240f };
    [SerializeField, Range(0f, 1f)] float twoObstacleChance = 0.7f;

    private DistanceManager distanceManager;
    private Transform player;
    private bool isOpeningChunk;

    [Header("Obstacle Probabilities")]
    [SerializeField, Range(0f, 1f)] float earlyBombChance = 0f;
    [SerializeField, Range(0f, 1f)] float midBombChance = 0.3f;
    [SerializeField, Range(0f, 1f)] float lateBombChance = 0.5f;

    [SerializeField, Range(0f, 1f)] float earlyBlockadeChance = 0f;
    [SerializeField, Range(0f, 1f)] float midBlockadeChance = 0.2f;
    [SerializeField, Range(0f, 1f)] float lateBlockadeChance = 0.4f;

    List<int> previousSafeLanes = new List<int>();

    public void Initialize(DistanceManager manager, Transform playerTransform, bool opening = false)
    {
        distanceManager = manager;
        player = playerTransform;
        isOpeningChunk = opening;
    }

    private void Start()
    {
        SpawnObstacles();
    }

    private void SpawnObstacles()
    {
        if (lanes.Length == PlayableLaneCount && rowOffsets.Length == 3
            && (jumpObstacle != null || slideObstacle != null || laneObstacle != null))
        {
            SpawnBiomePattern();
            return;
        }

        previousSafeLanes.Clear();

        for (int row = 0; row < rowOffsets.Length; row++)
        {
            SpawnObstacleRow(rowOffsets[row]);
        }
    }

    private void SpawnObstacleRow(float offset)
    {
        float rowZ = transform.position.z + offset;
        float distance = distanceManager != null && player != null
            ? distanceManager.GetEncounterDistance(rowZ - player.position.z)
            : 0f;
        float bombChance = GetDistanceChance(distance, earlyBombChance, midBombChance, lateBombChance);
        float blockadeChance = GetDistanceChance(distance, earlyBlockadeChance, midBlockadeChance, lateBlockadeChance);

        int obstacleCount = Random.value < twoObstacleChance ? 2 : 1;

        List<int> safeLanes = new List<int>();

        if (obstacleCount == 2)
        {
            int safeLane;

            if (previousSafeLanes.Count > 0)
            {
                safeLane = previousSafeLanes[
                    Random.Range(0, previousSafeLanes.Count)
                ];
            }
            else
            {
                safeLane = Random.Range(0, lanes.Length);
            }

            safeLanes.Add(safeLane);
        }
        else
        {
            List<int> possibleBlockedLanes = new List<int>();

            for (int i = 0; i < lanes.Length; i++)
            {
                if (!previousSafeLanes.Contains(i))
                {
                    possibleBlockedLanes.Add(i);
                }
            }

            int blockedLane;

            if (possibleBlockedLanes.Count > 0)
            {
                blockedLane = possibleBlockedLanes[
                    Random.Range(0, possibleBlockedLanes.Count)
                ];
            }
            else
            {
                blockedLane = Random.Range(0, lanes.Length);
            }

            for (int i = 0; i < lanes.Length; i++)
            {
                if (i != blockedLane)
                    safeLanes.Add(i);
            }
        }

        for (int i = 0; i < lanes.Length; i++)
        {
            if (safeLanes.Contains(i))
                continue;

            GameObject selectedPrefab = ChooseObstaclePrefab(bombChance, blockadeChance);

            Vector3 spawnPosition = new Vector3(
                lanes[i],
                transform.position.y,
                rowZ
            );

            Instantiate(
                selectedPrefab,
                spawnPosition,
                Quaternion.identity,
                transform
            );
        }

        previousSafeLanes = safeLanes;
    }

    private GameObject ChooseObstaclePrefab(float bombChance, float blockadeChance)
    {
        float randomValue = Random.value;

        if (randomValue < bombChance)
            return fenceBombPrefab;

        if (randomValue < bombChance + blockadeChance)
            return blockadePrefab;

        return fencePrefab;
    }

    private float GetDistanceChance(
        float distance,
        float earlyChance,
        float midChance,
        float lateChance)
    {
        if (distance < 100f)
            return earlyChance;

        if (distance < 250f)
        {
            return Mathf.Lerp(
                earlyChance,
                midChance,
                (distance - 100f) / 150f
            );
        }

        if (distance < 500f)
        {
            return Mathf.Lerp(
                midChance,
                lateChance,
                (distance - 250f) / 250f
            );
        }

        return lateChance;
    }

    [Header("Biome Obstacles")]
    [SerializeField] GameObject jumpObstacle;
    [SerializeField] GameObject slideObstacle;
    [SerializeField] GameObject laneObstacle;

    private const int PlayableLaneCount = 3;
    private const int CenterLane = 1;

    // L changes the safe lane by one step. X crosses between outer lanes.
    // J puts a jump in the safe lane.
    // F offers a jump or adjacent bypass. M merges back into the current lane.
    // Q is a low sandbag fork. R is a low rockfall fork.
    // S is a full-width slide. Each sequence ends with the center lane open.
    private static readonly Encounter[] OpeningA =
    {
        new(22, 'L'), new(49, 'F'), new(78, 'M'), new(108, 'S'), new(139, 'L'),
        new(168, 'J'), new(201, 'L'), new(238, 'L'), new(282, 'L')
    };
    private static readonly Encounter[] OpeningB =
    {
        new(24, 'L'), new(52, 'L'), new(81, 'J'), new(108, 'S'), new(140, 'J'),
        new(171, 'L'), new(204, 'J'), new(235, 'L'), new(282, 'J')
    };
    private static readonly Encounter[] OpeningC =
    {
        new(21, 'L'), new(51, 'J'), new(82, 'J'), new(108, 'L'), new(139, 'S'),
        new(172, 'L'), new(204, 'J'), new(238, 'L'), new(282, 'J')
    };

    // Terrain starts at local -53.9. The first gate at -29 belongs to the
    // incoming chunk, with 34.9 m between it and the outgoing gate at 282.
    private static readonly Encounter[] Checkpoint =
    {
        new(-29, 'L'), new(-1, 'L'), new(29, 'L'), new(58, 'Q'), new(86, 'M'),
        new(115, 'M'), new(145, 'L'), new(175, 'L'), new(210, 'L'), new(242, 'X'), new(282, 'L')
    };
    private static readonly Encounter[] CheckpointLate =
    {
        new(-29, 'L'), new(-4, 'L'), new(20, 'L'), new(58, 'Q'), new(83, 'M'),
        new(110, 'M'), new(151, 'L'), new(175, 'L'), new(200, 'L'), new(234, 'L'),
        new(258, 'L'), new(282, 'L')
    };
    private static readonly Encounter[] Cargo =
    {
        new(-29, 'L'), new(-1, 'J'), new(28, 'L'), new(56, 'L'), new(84, 'F'),
        new(115, 'M'), new(145, 'L'), new(173, 'J'), new(204, 'L'), new(240, 'L'), new(282, 'L')
    };
    private static readonly Encounter[] CargoLate =
    {
        new(-29, 'L'), new(-4, 'J'), new(20, 'L'), new(58, 'L'), new(84, 'F'),
        new(108, 'M'), new(148, 'J'), new(172, 'L'), new(196, 'J'), new(236, 'L'),
        new(260, 'J'), new(282, 'J')
    };
    private static readonly Encounter[] Rocky =
    {
        new(-29, 'L'), new(-1, 'L'), new(29, 'L'), new(58, 'L'), new(86, 'L'),
        new(108, 'S'), new(139, 'L'), new(169, 'R'), new(204, 'M'), new(240, 'L'), new(282, 'M')
    };
    private static readonly Encounter[] RockyLate =
    {
        new(-29, 'L'), new(-4, 'L'), new(21, 'L'), new(62, 'L'), new(86, 'L'),
        new(108, 'S'), new(134, 'L'), new(158, 'S'), new(199, 'R'), new(224, 'M'), new(251, 'L'), new(282, 'M')
    };
    private static readonly Encounter[] Jungle =
    {
        new(-29, 'L'), new(-1, 'J'), new(28, 'L'), new(58, 'J'), new(86, 'L'),
        new(108, 'S'), new(139, 'L'), new(168, 'F'), new(200, 'M'), new(239, 'J'), new(282, 'L')
    };
    private static readonly Encounter[] JungleLate =
    {
        new(-29, 'L'), new(-4, 'J'), new(21, 'L'), new(61, 'L'), new(85, 'J'),
        new(108, 'S'), new(135, 'L'), new(159, 'F'), new(199, 'M'), new(224, 'J'),
        new(250, 'J'), new(282, 'L')
    };

    private readonly struct Encounter
    {
        public readonly float Offset;
        public readonly char Action;

        public Encounter(float offset, char action)
        {
            Offset = offset;
            Action = action;
        }
    }

    private Terrain roadTerrain;

    internal RunnerBiome AudioBiome => slideObstacle != null
        ? (jumpObstacle != null ? RunnerBiome.Jungle : RunnerBiome.Cave)
        : (jumpObstacle != null ? RunnerBiome.Convoy : RunnerBiome.Outpost);

    public bool SupportsJungleOpening => jumpObstacle != null && slideObstacle != null;

    private void SpawnBiomePattern()
    {
        roadTerrain = GetComponentInChildren<Terrain>();
        var pattern = SelectPattern();
        int lane = CenterLane;
        int side = Random.value < .5f ? -1 : 1;
        for (int row = 0; row < pattern.Length; row++)
        {
            var encounter = pattern[row];
            if (SpawnRouteChoice(encounter, ref lane, side))
                continue;

            if (encounter.Action == 'S')
            {
                SpawnBiomeObstacle(lanes[CenterLane], encounter.Offset, slideObstacle);
                continue;
            }

            // Finish on center, including a jump or merge on the last row.
            if (row == pattern.Length - 1)
                lane = CenterLane;
            else if (encounter.Action == 'X')
                lane = PlayableLaneCount - 1 - lane;
            else if (encounter.Action == 'L')
            {
                if (lane == CenterLane)
                    lane += side;
                else
                {
                    lane = CenterLane;
                    side = -side;
                }
            }

            GameObject blocker = laneObstacle != null ? laneObstacle : blockadePrefab;
            for (int i = 0; i < PlayableLaneCount; i++)
            {
                if (i == lane)
                {
                    if (encounter.Action == 'J')
                        SpawnBiomeObstacle(lanes[i], encounter.Offset, jumpObstacle);
                }
                else
                {
                    var prop = jumpObstacle == null && slideObstacle == null && (row + i) % 3 == 1
                        ? blockadePrefab : blocker;
                    SpawnBiomeObstacle(lanes[i], encounter.Offset, prop);
                }
            }
        }
    }

    private bool SpawnRouteChoice(Encounter encounter, ref int lane, int side)
    {
        GameObject blocker = laneObstacle != null ? laneObstacle : blockadePrefab;
        char action = encounter.Action;
        if (action != 'F' && action != 'Q' && action != 'R')
            return false;

        int bypass = lane == CenterLane ? CenterLane + side : CenterLane;
        int closedLane = PlayableLaneCount * CenterLane - lane - bypass;
        GameObject low = action == 'F' ? jumpObstacle : action == 'Q' ? blockadePrefab : blocker;
        GameObject direct = SpawnBiomeObstacle(lanes[lane], encounter.Offset, low);
        if (action != 'F')
        {
            // A low pile keeps the original obstacle footprint and floor contact.
            Vector3 scale = direct.transform.localScale;
            scale.y *= action == 'Q' ? .44f : .34f;
            direct.transform.localScale = scale;
        }

        GameObject closed = SpawnBiomeObstacle(lanes[closedLane], encounter.Offset, blocker);
        if (action == 'R')
        {
            ApplyLimestoneTint(direct);
            ApplyLimestoneTint(closed);
        }
        return true;
    }

    private static void ApplyLimestoneTint(GameObject rock)
    {
        var properties = new MaterialPropertyBlock();
        foreach (var renderer in rock.GetComponentsInChildren<MeshRenderer>())
        {
            var material = renderer.sharedMaterial;
            if (material == null || !material.HasProperty("_BaseColor"))
                continue;
            renderer.GetPropertyBlock(properties);
            var color = material.GetColor("_BaseColor");
            properties.SetColor("_BaseColor", new Color(color.r * 1.32f, color.g * 1.24f, color.b * 1.13f, color.a));
            renderer.SetPropertyBlock(properties);
            properties.Clear();
        }
    }

    private Encounter[] SelectPattern()
    {
        if (isOpeningChunk && SupportsJungleOpening)
        {
            int variation = Random.Range(0, 3);
            return variation == 0 ? OpeningA : variation == 1 ? OpeningB : OpeningC;
        }

        bool late = EncounterDistance(0f) >= 760f;
        if (SupportsJungleOpening)
            return late ? JungleLate : Jungle;
        if (slideObstacle != null)
            return late ? RockyLate : Rocky;
        if (jumpObstacle != null)
            return late ? CargoLate : Cargo;
        return late ? CheckpointLate : Checkpoint;
    }

    private GameObject SpawnBiomeObstacle(float x, float offset, GameObject prefab, float yaw = 0f)
    {
        var position = new Vector3(x, transform.position.y, transform.position.z + offset);
        if (roadTerrain != null)
            position.y = roadTerrain.transform.position.y + roadTerrain.SampleHeight(position);

        return Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), transform);
    }

    private float EncounterDistance(float rowZ)
    {
        return distanceManager != null && player != null
            ? distanceManager.GetEncounterDistance(transform.position.z + rowZ - player.position.z)
            : 0f;
    }
}

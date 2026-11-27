using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

internal static class RouteChoicePlaytest
{
    private const string Menu = "Tools/Wild Run/Route choice playtest/";
    private const string Biomes = "Assets/Prefabs/Chunks/P21_Environments/P21_";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem(Menu + "Jungle")]
    private static void Jungle() => Stage("01_DeepJungle", 159f);

    [MenuItem(Menu + "Outpost")]
    private static void Outpost() => Stage("02_AbandonedCheckpoint", 58f);

    [MenuItem(Menu + "Convoy")]
    private static void Convoy() => Stage("03_AbandonedConvoy", 84f);

    [MenuItem(Menu + "Cave")]
    private static void Cave() => Stage("04_RockyWilderness", 199f);

    private static void Stage(string biome, float fork)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Route choice playtest", "Enter Play Mode first, then choose a biome from this menu.", "OK");
            return;
        }

        var generator = Object.FindFirstObjectByType<LevelGenerator>();
        var distance = Object.FindFirstObjectByType<DistanceManager>();
        var player = Object.FindFirstObjectByType<PlayerControl>();
        if (generator == null || distance == null || player == null || player.GetComponent<GameOver>().GameOverFix())
        {
            EditorUtility.DisplayDialog("Route choice playtest", "Start or restart SampleScene before staging a route.", "OK");
            return;
        }

        var chunks = (List<GameObject>)Field<LevelGenerator>("chunks").GetValue(generator);
        if (chunks.Count == 0)
            return;

        Transform parent = chunks[0].transform.parent;
        foreach (var old in chunks)
        {
            old.SetActive(false);
            Object.Destroy(old);
        }
        chunks.Clear();

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Biomes + biome + ".prefab");
        var instance = (GameObject)Object.Instantiate(prefab, new Vector3(0f, 0f, 34f - fork), Quaternion.identity, parent);
        var chunk = instance.GetComponent<Chunk>();
        var distanceField = Field<DistanceManager>("currentDistance");
        var randomState = Random.state;
        float priorDistance = distance.GetCurrentDistance();
        try
        {
            Random.InitState(271);
            distanceField.SetValue(distance, 1700f);
            chunk.Initialize(distance, player.transform);
            typeof(Chunk).GetMethod("SpawnObstacles", PrivateInstance).Invoke(chunk, null);
        }
        finally
        {
            Random.state = randomState;
            distanceField.SetValue(distance, priorDistance);
        }
        chunk.enabled = false;
        chunks.Add(instance);

        var terrain = instance.GetComponentInChildren<Terrain>();
        int lane = 1;
        foreach (Transform obstacle in instance.transform)
        {
            if (!obstacle.CompareTag("Fence"))
                continue;
            if (obstacle.localPosition.z < fork)
                obstacle.gameObject.SetActive(false);
            if (Mathf.Abs(obstacle.localPosition.z - fork) < .01f &&
                (obstacle.localScale.y < .6f || obstacle.name.Contains("Fallen Trunk") || obstacle.name.Contains("Low Cargo")))
                lane = Mathf.RoundToInt(obstacle.position.x / 2f) + 1;
        }

        float x = (lane - 1) * 2f;
        var body = player.GetComponent<Rigidbody>();
        var position = new Vector3(x, 0f, 0f);
        position.y = terrain.transform.position.y + terrain.SampleHeight(position) + .01f;
        body.position = position;
        body.linearVelocity = Vector3.zero;
        Field<PlayerControl>("currentLane").SetValue(player, lane);
        Field<PlayerControl>("targetX").SetValue(player, x);
        player.GetComponent<Animator>().Play("Fast Run", 0, 0f);
        Physics.SyncTransforms();

        distance.enabled = false;
        Field<LevelGenerator>("moveSpeed").SetValue(generator, 16f);
        Field<LevelGenerator>("startingChunkAmount").SetValue(generator, 1);
        EditorApplication.isPaused = true;
        Debug.Log("Route staged 34 m ahead at 16 units/sec. Unpause and use the normal controls. Restage the same biome for the other route. Exit Play Mode to return to the standard game.");
    }

    private static FieldInfo Field<T>(string name) => typeof(T).GetField(name, PrivateInstance);
}

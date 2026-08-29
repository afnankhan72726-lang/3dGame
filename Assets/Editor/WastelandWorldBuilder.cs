using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates the first playable environment for the project.  Re-run from
/// Tools/Wasteland/Create Open World whenever the level needs a clean rebuild.
/// The generated scene remains fully editable after it is created.
/// </summary>
public static class WastelandWorldBuilder
{
    const string ScenePath = "Assets/Scenes/Wasteland_OpenWorld.unity";
    const string PrefabRoot = "Assets/The Wasteland LITE/Prefabs/";
    static Terrain terrain;

    [MenuItem("Tools/Wasteland/Create Open World")]
    public static void CreateOpenWorld()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Random.InitState(8127);

        CreateEnvironment();
        AssetDatabase.DeleteAsset("Assets/Scenes/WastelandTerrain.asset");
        CreateTerrain();
        CreateLandmarks();
        CreateBoundaries();
        CreatePlayerReadyObjects();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        Debug.Log("Wasteland open world created at " + ScenePath);
    }

    static void CreateEnvironment()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.42f, 0.36f, 0.29f);
        RenderSettings.fogStartDistance = 110f;
        RenderSettings.fogEndDistance = 330f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.33f, 0.30f, 0.27f);
        RenderSettings.ambientEquatorColor = new Color(0.25f, 0.21f, 0.17f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.10f, 0.08f);

        GameObject sun = new GameObject("Sun (Late Afternoon)");
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.76f, 0.52f);
        light.intensity = 1.25f;
        light.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
        RenderSettings.sun = light;

        GameObject camera = new GameObject("World Preview Camera");
        camera.tag = "MainCamera";
        Camera c = camera.AddComponent<Camera>();
        c.transform.position = new Vector3(-45f, 38f, -58f);
        c.transform.rotation = Quaternion.Euler(27f, 38f, 0f);
        c.farClipPlane = 500f;
        c.fieldOfView = 62f;
        camera.AddComponent<AudioListener>();
    }

    static void CreateTerrain()
    {
        TerrainData data = new TerrainData { heightmapResolution = 257, size = new Vector3(420f, 45f, 420f) };
        float[,] heights = new float[257, 257];
        for (int z = 0; z < 257; z++)
        for (int x = 0; x < 257; x++)
        {
            float nx = x / 256f - .5f;
            float nz = z / 256f - .5f;
            float broad = Mathf.PerlinNoise(nx * 2.6f + 18f, nz * 2.6f + 31f) * .40f;
            float detail = Mathf.PerlinNoise(nx * 10f + 7f, nz * 10f + 11f) * .07f;
            float basin = Mathf.Clamp01((nx * nx + nz * nz) * .55f);
            heights[z, x] = .075f + broad * .16f + detail * .07f + basin * .08f;
        }
        data.SetHeights(0, 0, heights);
        AssetDatabase.CreateAsset(data, "Assets/Scenes/WastelandTerrain.asset");
        GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
        terrainObject.name = "Wasteland Terrain (420m x 420m)";
        terrain = terrainObject.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 7;
        terrain.basemapDistance = 800;
    }

    static void CreateLandmarks()
    {
        GameObject root = new GameObject("Wasteland Structures");
        GameObject refuge = new GameObject("Survivor Refuge - Future Player Spawn"); refuge.transform.SetParent(root.transform);
        BuildCompound(refuge.transform, Vector3.zero, 24f, false);
        Place("Awning_2A", new Vector3(-7f, 0, 7f), 90f, refuge.transform);
        Place("Awning_2B", new Vector3(8f, 0, 6f), -90f, refuge.transform);
        Place("Wall_1A_Door", new Vector3(0f, 0, -23.2f), 0f, refuge.transform);
        Place("Wall_Broken_1A", new Vector3(-8f, 0, 14f), 15f, refuge.transform);
        Place("Barrier_1A", new Vector3(12f, 0, -4f), 115f, refuge.transform);
        Place("Barrier_1B", new Vector3(-13f, 0, -7f), 250f, refuge.transform);

        GameObject northOutpost = new GameObject("North Outpost"); northOutpost.transform.SetParent(root.transform);
        BuildCompound(northOutpost.transform, new Vector3(62f, 0, 79f), 13f, true);
        GameObject westOutpost = new GameObject("West Outpost"); westOutpost.transform.SetParent(root.transform);
        BuildCompound(westOutpost.transform, new Vector3(-91f, 0, 26f), 13f, true);
        GameObject eastOutpost = new GameObject("East Outpost"); eastOutpost.transform.SetParent(root.transform);
        BuildCompound(eastOutpost.transform, new Vector3(105f, 0, -48f), 13f, true);

        GameObject ruins = new GameObject("Scattered Ruins and Roadblocks"); ruins.transform.SetParent(root.transform);
        Vector3[] locations = { new Vector3(-42,0,41), new Vector3(40,0,-55), new Vector3(-100,0,-79), new Vector3(86,0,51), new Vector3(-30,0,-114), new Vector3(126,0,12), new Vector3(-127,0,94) };
        for (int i = 0; i < locations.Length; i++)
        {
            Vector3 p = locations[i];
            Place(i % 2 == 0 ? "Wall_Broken_1B" : "Wall_Broken_1C", p, Random.Range(0, 360), ruins.transform);
            Place("Barrier_1C", p + new Vector3(Random.Range(-5f,5f), 0, Random.Range(-5f,5f)), Random.Range(0,360), ruins.transform);
        }
    }

    static void BuildCompound(Transform parent, Vector3 center, float halfSize, bool small)
    {
        string wall = small ? "Fortified_Wall_1A" : "Fortified_Wall_2A";
        float spacing = small ? 7.5f : 10f;
        for (float x = -halfSize; x <= halfSize; x += spacing)
        {
            if (!small && Mathf.Abs(x) < spacing) continue;
            Place(wall, center + new Vector3(x, 0, -halfSize), 0f, parent);
            Place(wall, center + new Vector3(x, 0, halfSize), 180f, parent);
        }
        for (float z = -halfSize + spacing; z < halfSize; z += spacing)
        {
            Place(wall, center + new Vector3(-halfSize, 0, z), 90f, parent);
            Place(wall, center + new Vector3(halfSize, 0, z), -90f, parent);
        }
        Place("Awning_2A", center + new Vector3(0, 0, 2f), Random.Range(0, 360), parent);
        Place("Barrier_1A", center + new Vector3(3f, 0, -3f), Random.Range(0, 360), parent);
    }

    static void CreateBoundaries()
    {
        GameObject bounds = new GameObject("World Boundaries (Invisible Physics)");
        float edge = 208f;
        CreateWall(bounds.transform, new Vector3(0, 20, edge), new Vector3(420, 40, 2));
        CreateWall(bounds.transform, new Vector3(0, 20, -edge), new Vector3(420, 40, 2));
        CreateWall(bounds.transform, new Vector3(edge, 20, 0), new Vector3(2, 40, 420));
        CreateWall(bounds.transform, new Vector3(-edge, 20, 0), new Vector3(2, 40, 420));
    }

    static void CreateWall(Transform parent, Vector3 position, Vector3 size)
    {
        GameObject wall = new GameObject("Boundary Collider");
        wall.transform.SetParent(parent);
        wall.transform.position = position;
        BoxCollider collider = wall.AddComponent<BoxCollider>();
        collider.size = size;
    }

    static void CreatePlayerReadyObjects()
    {
        GameObject spawn = new GameObject("Player Spawn - Replace with Character Later");
        spawn.transform.position = Ground(new Vector3(0, 0, -10)) + Vector3.up * .15f;
        spawn.AddComponent<PlayerSpawnMarker>();

        GameObject reset = new GameObject("Fall Safety Reset");
        reset.AddComponent<FallSafetyReset>();
    }

    static void Place(string prefabName, Vector3 position, float yaw, Transform parent)
    {
        string[] folders = { "Fortified_Walls/", "Walls, Blocks/", "Props, Misc/" };
        GameObject prefab = null;
        foreach (string folder in folders)
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + folder + prefabName + ".prefab");
            if (prefab != null) break;
        }
        if (prefab == null) { Debug.LogWarning("Missing prefab: " + prefabName); return; }
        GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        item.name = prefabName;
        item.transform.position = Ground(position);
        item.transform.rotation = Quaternion.Euler(0, yaw, 0);
        item.isStatic = true;
        AddColliders(item);
    }

    static Vector3 Ground(Vector3 position)
    {
        position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        return position;
    }

    static void AddColliders(GameObject root)
    {
        foreach (MeshFilter mesh in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mesh.sharedMesh == null || mesh.GetComponent<Collider>() != null) continue;
            MeshCollider collider = mesh.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh.sharedMesh;
        }
    }
}

// This runs once in the currently open Unity editor after the files are imported.
// It removes the need for new Unity users to find and run an editor menu command.
[InitializeOnLoad]
static class WastelandInitialBuild
{
    const string SessionKey = "WastelandInitialBuild.Completed";

    static WastelandInitialBuild()
    {
        EditorApplication.delayCall += BuildOnce;
    }

    static void BuildOnce()
    {
        if (SessionState.GetBool(SessionKey, false) || AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Wasteland_OpenWorld.unity") != null)
            return;
        SessionState.SetBool(SessionKey, true);
        WastelandWorldBuilder.CreateOpenWorld();
    }
}

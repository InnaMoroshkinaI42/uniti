#if UNITY_EDITOR
using DiplomaVR;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace DiplomaVREditor
{
    public static class ClassroomSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/VRClassroom.unity";
        private const string GeneratedPath = "Assets/Diploma/Generated";
        private const string PrefabPath = "Assets/Diploma/Generated/ClassroomPlayer.prefab";

        [MenuItem("Diploma VR/Build classroom prototype scene")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog("Build VR Classroom", 
                "This creates a new standalone classroom scene at Assets/Scenes/VRClassroom.unity. Existing scenes are not overwritten except this generated scene and player prefab.", "Build", "Cancel")) return;

            EnsureFolder("Assets/Diploma", "Generated");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMaterials();
            BuildRoom();
            BuildPlayerPrefab();
            BuildNetworkManager();
            BuildPanoramaPreview();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool alreadyAdded = false;
            foreach (var buildScene in buildScenes) if (buildScene.path == ScenePath) alreadyAdded = true;
            if (!alreadyAdded) buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Classroom created", "Created Assets/Scenes/VRClassroom.unity.\nOpen the scene and press Play. Use the Host/Client panel in the Game view.", "OK");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }

        private static Material MakeMaterial(string name, Color color, bool unlit = false)
        {
            string path = GeneratedPath + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find(unlit ? "Unlit/Color" : "Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        private static Material floorMat, wallMat, trimMat, deskMat, chairMat, boardMat, screenMat, glassMat;

        private static void CreateMaterials()
        {
            floorMat = MakeMaterial("Classroom_Floor", new Color(.55f, .52f, .45f));
            wallMat = MakeMaterial("Classroom_Walls", new Color(.83f, .85f, .82f));
            trimMat = MakeMaterial("Classroom_Trim", new Color(.24f, .29f, .34f));
            deskMat = MakeMaterial("Classroom_Desk", new Color(.48f, .29f, .15f));
            chairMat = MakeMaterial("Classroom_Chair", new Color(.18f, .24f, .31f));
            boardMat = MakeMaterial("Classroom_Board", new Color(.035f, .16f, .13f));
            screenMat = MakeMaterial("Classroom_VideoScreen", Color.black, true);
            glassMat = MakeMaterial("Classroom_Window", new Color(.35f, .65f, .78f, .55f));
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 size, Material material, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static void BuildRoom()
        {
            GameObject room = new GameObject("CLASSROOM_ENVIRONMENT");
            Cube("Floor", new Vector3(0, -.12f, 0), new Vector3(14, .24f, 10), floorMat, room.transform);
            Cube("Ceiling", new Vector3(0, 3.15f, 0), new Vector3(14, .18f, 10), wallMat, room.transform);
            Cube("BackWall", new Vector3(0, 1.5f, -5), new Vector3(14, 3, .2f), wallMat, room.transform);
            Cube("FrontWall", new Vector3(0, 1.5f, 5), new Vector3(14, 3, .2f), wallMat, room.transform);
            Cube("LeftWall", new Vector3(-7, 1.5f, 0), new Vector3(.2f, 3, 10), wallMat, room.transform);
            Cube("RightWall", new Vector3(7, 1.5f, 0), new Vector3(.2f, 3, 10), wallMat, room.transform);

            // Windows along the left wall.
            for (int i = 0; i < 3; i++)
            {
                GameObject window = Cube("Window_" + (i + 1), new Vector3(-6.87f, 2.0f, -3.1f + i * 2.8f), new Vector3(.035f, 1.25f, 2.1f), glassMat, room.transform);
            }

            // Front teaching area.
            Cube("TeacherPlatform", new Vector3(0, .08f, 3.55f), new Vector3(5.5f, .16f, 1.5f), trimMat, room.transform);
            Cube("Whiteboard", new Vector3(-2.2f, 2.05f, 4.82f), new Vector3(3.2f, 1.45f, .08f), boardMat, room.transform);
            Cube("TeacherDesk", new Vector3(2.4f, .48f, 3.65f), new Vector3(1.8f, .95f, .85f), deskMat, room.transform);

            // Main projection/video surface.
            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "WEBCAM_VIDEO_SCREEN";
            screen.transform.SetParent(room.transform, false);
            screen.transform.SetPositionAndRotation(new Vector3(1.65f, 2.0f, 4.78f), Quaternion.identity);
            screen.transform.localScale = new Vector3(2.8f, 1.55f, 1);
            screen.GetComponent<Renderer>().sharedMaterial = screenMat;
            screen.AddComponent<WebCamTextureScreen>();

            // Six student desks, chairs, and selectable spawn points.
            int seat = 1;
            float[] xs = { -3.6f, 0f, 3.6f };
            float[] zs = { -2.0f, .35f };
            foreach (float z in zs)
            foreach (float x in xs)
            {
                GameObject desk = new GameObject("StudentDesk_" + seat.ToString("00"));
                Cube("TableTop", new Vector3(x, .78f, z), new Vector3(1.45f, .12f, .8f), deskMat, desk.transform);
                Cube("TableLeg", new Vector3(x - .58f, .38f, z - .28f), new Vector3(.09f, .76f, .09f), trimMat, desk.transform);
                Cube("TableLeg", new Vector3(x + .58f, .38f, z - .28f), new Vector3(.09f, .76f, .09f), trimMat, desk.transform);
                Cube("TableLeg", new Vector3(x - .58f, .38f, z + .28f), new Vector3(.09f, .76f, .09f), trimMat, desk.transform);
                Cube("TableLeg", new Vector3(x + .58f, .38f, z + .28f), new Vector3(.09f, .76f, .09f), trimMat, desk.transform);
                Cube("ChairSeat", new Vector3(x, .48f, z - .82f), new Vector3(.62f, .12f, .62f), chairMat, desk.transform);
                Cube("ChairBack", new Vector3(x, .92f, z - 1.08f), new Vector3(.62f, .78f, .1f), chairMat, desk.transform);
                GameObject spawn = new GameObject("Spawn_" + seat.ToString("00") + "_Student");
                spawn.transform.SetParent(room.transform, false);
                spawn.transform.SetPositionAndRotation(new Vector3(x, 1.0f, z - 1.55f), Quaternion.identity);
                spawn.AddComponent<ClassroomSpawnPoint>();
                seat++;
            }

            GameObject teacherSpawn = new GameObject("Spawn_00_Teacher");
            teacherSpawn.transform.SetParent(room.transform, false);
            teacherSpawn.transform.SetPositionAndRotation(new Vector3(0, 1.0f, 2.65f), Quaternion.identity);
            teacherSpawn.AddComponent<ClassroomSpawnPoint>();

            GameObject light = new GameObject("Classroom_Directional_Light");
            Light directional = light.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);

            GameObject cameraGo = new GameObject("EditorPreviewCamera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetPositionAndRotation(new Vector3(0, 2.1f, -6.2f), Quaternion.Euler(8, 0, 0));
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
        }

        private static void BuildPlayerPrefab()
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "ClassroomPlayer";
            player.transform.position = new Vector3(0, 1, 0);
            player.AddComponent<NetworkObject>();
            player.AddComponent<OwnerNetworkTransform>();
            NetworkClassroomPlayer controller = player.AddComponent<NetworkClassroomPlayer>();
            Camera cam = new GameObject("PlayerCamera").AddComponent<Camera>();
            cam.transform.SetParent(player.transform, false);
            cam.transform.localPosition = new Vector3(0, .55f, 0);
            cam.transform.localRotation = Quaternion.identity;
            cam.gameObject.AddComponent<AudioListener>();
            var so = new SerializedObject(controller);
            so.FindProperty("localCamera").objectReferenceValue = cam;
            so.FindProperty("bodyRenderer").objectReferenceValue = player.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
            Object.DestroyImmediate(player);
        }

        private static void BuildNetworkManager()
        {
            GameObject go = new GameObject("NETWORK_MANAGER");
            UnityTransport transport = go.AddComponent<UnityTransport>();
            NetworkManager manager = go.AddComponent<NetworkManager>();
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.PlayerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            manager.NetworkConfig.EnableSceneManagement = true;
            manager.NetworkConfig.TickRate = 30;
            NetworkConnectionPanel panel = go.AddComponent<NetworkConnectionPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("networkManager").objectReferenceValue = manager;
            so.FindProperty("transport").objectReferenceValue = transport;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPanoramaPreview()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "OPTIONAL_360_PANORAMA_VIEWER";
            sphere.transform.position = new Vector3(0, 1.6f, -1.5f);
            sphere.transform.localScale = new Vector3(-12, -12, -12);
            sphere.GetComponent<Collider>().enabled = false;
            sphere.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Panorama360_Unlit", Color.white, true);
            sphere.SetActive(false);
            VideoPlayer video = sphere.AddComponent<VideoPlayer>();
            Panorama360Player panorama = sphere.AddComponent<Panorama360Player>();
            var so = new SerializedObject(panorama);
            so.FindProperty("sphereRenderer").objectReferenceValue = sphere.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif

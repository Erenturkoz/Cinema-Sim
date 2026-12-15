using System.Collections.Generic;
using System.IO;
using Cinema.Game;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using L = Cinema.Editor.GreyboxLayout;

namespace Cinema.Editor
{
    /// <summary>
    /// Batch: tools/unity.ps1 -Method Cinema.Editor.GreyboxBuilder.Build
    /// Builds layers, materials, prefabs, the NavMesh and Scenes/Cinema.unity from code. Safe to run twice.
    /// </summary>
    public static class GreyboxBuilder
    {
        private const string InputPath = "Assets/_Project/Input/Controls.inputactions";
        private const string NavMeshPath = "Assets/_Project/Scenes/CinemaNavMesh.asset";

        public static void Build()
        {
            GreyboxProject.Apply();
            GreyboxMaterials.CreateAll();
            GreyboxPrefabs prefabs = GreyboxPrefabs.CreateAll();

            Directory.CreateDirectory("Assets/_Project/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GreyboxScenery.Configure();

            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (controls == null) throw new FileNotFoundException("Missing " + InputPath);
            var game = new GameObject("CinemaGame").AddComponent<CinemaGame>();
            GreyboxKit.SetField(game, "controls", controls);
            BuildAudio(game);

            GreyboxScenery.BuildShell();
            Light[] hallLights = GreyboxScenery.BuildLights();
            var layout = PlaceObjects(prefabs, game, hallLights);
            GreyboxKit.SetField(game, "spawner", layout.GetComponent<CustomerSpawner>());
            var panel = GreyboxUi.Build();
            GreyboxKit.SetField(game.GetComponent<ProblemRunner>(), "panel", panel);
            try { BakeNavMesh(layout); }
            finally { GreyboxFoyer.RemoveBakeProxies(); }

            EditorSceneManager.SaveScene(scene, GreyboxProject.ScenePath);
            GreyboxProject.RegisterScene();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Cinema] Greybox built: {layout.ActiveSeats.Length} seats, scene {GreyboxProject.ScenePath}");
        }

        private static SceneLayout PlaceObjects(GreyboxPrefabs prefabs, CinemaGame game, Light[] hallLights)
        {
            Transform stations = new GameObject("Stations").transform;
            Transform tools = new GameObject("Tools").transform;
            Transform seatRoot = new GameObject("Seats").transform;

            GameObject desk = Instance(prefabs.TicketDesk, stations, new Vector3(L.TicketDeskX, 0, L.DeskZ), 0);
            var machine = Instance(prefabs.PopcornMachine, stations, new Vector3(L.PopcornX, 0, L.DeskZ), 0).GetComponent<PopcornMachine>();
            Instance(prefabs.BucketStack, stations, new Vector3(L.PopcornX + 2.3f, 0, L.DeskZ), 0);
            BuildBucketShelf(stations);
            var door = Instance(prefabs.HallDoor, stations, new Vector3(L.HallDoorX - L.DoorWidth * 0.5f, 0, L.FoyerDepth), 0).GetComponent<HallDoor>();
            var projector = Instance(prefabs.Projector, stations, new Vector3(14.6f, 0, 22f), 90).GetComponent<Cinema.Game.Projector>();
            var lights = Instance(prefabs.LightSwitch, stations, new Vector3(28.4f, 1.1f, L.FoyerDepth + 0.2f), 0).GetComponent<LightSwitch>();
            if (lights.Toggle != null) GreyboxFoyer.SwitchBakeSources(lights.transform);
            var screen = Instance(prefabs.FilmScreen, stations, new Vector3((L.HallLeft + L.HallRight) * 0.5f, L.PitTop + 1.2f, L.HallTop - 0.25f), 0).GetComponent<FilmScreen>();
            GreyboxKit.SetField(projector, "door", door);
            GreyboxKit.SetField(projector, "screen", screen);
            GreyboxKit.SetObjectArray(lights, "hallLights", hallLights);
            var session = game.gameObject.AddComponent<FilmSession>();
            GreyboxKit.SetField(game.gameObject.AddComponent<ProblemRunner>(), "projector", projector);
            var hallSound = Marker("HallSound", game.transform, new Vector3(
                (L.HallLeft + L.HallRight) * .5f, 1.5f, (L.FoyerDepth + L.HallTop) * .5f));
            GreyboxKit.SetField(game.GetComponent<ProblemRunner>(), "hallSound", hallSound);
            GreyboxKit.SetField(session, "door", door);
            GreyboxKit.SetField(session, "lights", lights);
            GreyboxKit.SetField(session, "screen", screen);
            GreyboxKit.SetField(session, "machine", machine);
            GreyboxKit.SetField(session, "dirtPrefab", prefabs.Dirt);
            var sessionData = new SerializedObject(session);
            sessionData.FindProperty("hallBounds").boundsValue = new Bounds(
                new Vector3((L.HallLeft + L.HallRight) * .5f, 0, (L.FoyerDepth + L.HallTop) * .5f),
                new Vector3(L.HallRight - L.HallLeft, L.WallHeight * 2, L.HallDepth));
            sessionData.ApplyModifiedPropertiesWithoutUndo();

            Instance(prefabs.Flashlight, tools, new Vector3(1.8f, 1f, 23.55f), 180);
            Instance(prefabs.Mop, tools, new Vector3(3.5f, 1f, 23.55f), 90);
            Instance(prefabs.RepairKit, tools, new Vector3(5.2f, 1f, 23.55f), 180);

            var seats = new List<Seat>();
            var extra = new List<Seat>();
            var pit = GreyboxKit.Empty("FifthRow", seatRoot, Vector3.zero);
            var rowVisual = seatRoot.gameObject.AddComponent<UpgradeVisual>();
            rowVisual.upgrade = Cinema.Core.Upgrade.FifthRow;
            rowVisual.after = pit;
            for (int row = 0; row <= L.Rows; row++)
            for (int column = 0; column < L.Columns; column++)
            {
                bool inPit = row == L.Rows;
                float height = inPit ? L.PitTop : L.RowTop(row);
                float z = inPit ? L.PitMinZ + L.PitSeatInset : L.RowMinZ(row) + L.SeatInset;
                GameObject go = Instance(prefabs.Seat, inPit ? pit.transform : seatRoot,
                    new Vector3(L.SeatX(column), height, z), 0);
                go.name = $"Seat_r{row}_c{column}";
                var seat = go.GetComponent<Seat>();
                seat.Row = row;
                seat.Column = column;
                EditorUtility.SetDirty(seat);
                PrefabUtility.RecordPrefabInstancePropertyModifications(seat);
                (inPit ? extra : seats).Add(seat);
            }

            SceneLayout layout = BuildMarkers(seats);
            GreyboxKit.SetObjectArray(layout, "FifthRowSeats", extra.ToArray());
            GreyboxKit.SetObjectArray(layout, "Upgrades", Object.FindObjectsByType<UpgradeVisual>(
                FindObjectsInactive.Include, FindObjectsSortMode.None));
            GreyboxKit.SetField(layout, "CustomerPrefab", prefabs.Customer);
            GreyboxKit.SetField(layout, "ClerkPrefab", prefabs.Clerk.GetComponent<Clerk>());
            GreyboxKit.SetField(layout, "CleanerPrefab", prefabs.Cleaner.GetComponent<Cleaner>());
            if (layout.ClerkPrefab == null || layout.CleanerPrefab == null)
                throw new System.InvalidOperationException("Staff prefabs are not linked to the scene.");
            GreyboxKit.SetField(layout, "ClerkStand", Marker("ClerkStand", layout.transform,
                new Vector3(L.TicketDeskX - 1.18f, 0, L.StandZ), 145));
            GreyboxKit.SetField(layout, "CleanerStand", Marker("CleanerStand", layout.transform,
                new Vector3(30.8f, 0, 10f), -90));
            GameObject player = Instance(prefabs.Player, null, layout.BoxOfficeStand.position, 180);
            player.name = "Player";
            layout.gameObject.AddComponent<SeatMap>();
            var spawner = layout.gameObject.AddComponent<CustomerSpawner>();
            GreyboxKit.SetField(spawner, "desk", desk.GetComponent<TicketDesk>());
            GreyboxKit.SetField(spawner, "view", player.GetComponentInChildren<Camera>().transform);
            return layout;
        }

        private static GameObject Instance(GameObject prefab, Transform parent, Vector3 position, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return go;
        }

        private static void BuildAudio(CinemaGame game)
        {
            var hub = game.gameObject.AddComponent<AudioHub>();
            var hubData = new SerializedObject(hub);
            hubData.FindProperty("projectionBounds").boundsValue = new Bounds(
                new Vector3((L.DepotRight + L.ProjectionRight) * .5f, 0, (L.FoyerDepth + L.ProjectionTop) * .5f),
                new Vector3(L.ProjectionRight - L.DepotRight, L.WallHeight * 2, L.ProjectionTop - L.FoyerDepth));
            hubData.ApplyModifiedPropertiesWithoutUndo();
            var kinds = (Sfx[])System.Enum.GetValues(typeof(Sfx));
            var clips = new AudioClip[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                string path = "Assets/_Project/Audio/" + kinds[i] + ".wav";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                if (importer == null) throw new FileNotFoundException("Run tools/make_sfx.py first: " + path);
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.preloadAudioData = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clips[i] == null) throw new FileNotFoundException(path);
            }
            GreyboxKit.SetObjectArray(hub, "clips", clips);
        }

        private static SceneLayout BuildMarkers(List<Seat> seats)
        {
            var root = new GameObject("Layout");
            var layout = root.AddComponent<SceneLayout>();

            Transform entrance = Marker("Entrance", root.transform, new Vector3(L.EntranceX, 0, -6f));
            Transform exit = Marker("Exit", root.transform, new Vector3(L.EntranceX + 9f, 0, -6f));
            Transform boxStand = Marker("BoxOfficeStand", root.transform, new Vector3(L.TicketDeskX, 0, L.StandZ), 180);
            Transform popStand = Marker("PopcornStand", root.transform, new Vector3(L.PopcornX, 0, L.StandZ), 180);
            Transform doorWait = Marker("HallDoorWait", root.transform, new Vector3(L.HallDoorX, 0, L.FoyerDepth - 1.6f));

            Transform ticketRoot = Marker("TicketQueue", root.transform, new Vector3(L.TicketDeskX, 0, L.QueueFirstZ));
            Transform popcornRoot = Marker("PopcornQueue", root.transform, new Vector3(L.PopcornX, 0, L.QueueFirstZ));
            Transform foyerRoot = Marker("Foyer", root.transform, new Vector3(25f, 0, 12.4f));
            var ticket = new Transform[8];
            var popcorn = new Transform[8];
            for (int i = 0; i < 8; i++)
            {
                float z = L.QueueFirstZ - i * L.QueueSpacing;
                ticket[i] = Marker($"TicketQueue_{i}", ticketRoot, new Vector3(L.TicketDeskX, 0, z));
                popcorn[i] = Marker($"PopcornQueue_{i}", popcornRoot, new Vector3(L.PopcornX, 0, z));
            }
            var foyer = new Transform[(L.Rows + 1) * L.Columns];
            for (int i = 0; i < foyer.Length; i++)
            {
                int column = i % L.Columns, row = i / L.Columns;
                foyer[i] = Marker($"Foyer_{i}", foyerRoot, new Vector3(22f + 1.2f * column, 0, row == L.Rows ? L.ExtraFoyerZ : 10.6f + 1.2f * row));
            }

            GreyboxKit.SetField(layout, "Entrance", entrance);
            GreyboxKit.SetField(layout, "Exit", exit);
            GreyboxKit.SetField(layout, "Foyer", foyerRoot);
            GreyboxKit.SetField(layout, "BoxOfficeStand", boxStand);
            GreyboxKit.SetField(layout, "PopcornStand", popStand);
            GreyboxKit.SetField(layout, "HallDoorWait", doorWait);
            GreyboxKit.SetObjectArray(layout, "TicketQueue", ticket);
            GreyboxKit.SetObjectArray(layout, "PopcornQueue", popcorn);
            GreyboxKit.SetObjectArray(layout, "FoyerSpots", foyer);
            GreyboxKit.SetObjectArray(layout, "baseSeats", seats.ToArray());
            return layout;
        }

        private static Transform Marker(string name, Transform parent, Vector3 worldPosition, float yaw = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0, yaw, 0));
            return go.transform;
        }

        private static void BuildBucketShelf(Transform parent)
        {
            var config = new Cinema.Core.GameConfig();
            var root = GreyboxKit.Empty("PopcornStorageShelf", parent, new Vector3(L.PopcornX - 2.8f, 0, L.StandZ));
            var box = root.AddComponent<BoxCollider>();
            box.center = Vector3.up * (config.BucketShelfHeight - config.BucketShelfThickness / 2);
            box.size = new Vector3(config.BucketShelfWidth, config.BucketShelfThickness, config.BucketShelfDepth);
            Transform visual = GreyboxKit.Empty("Visual", root.transform, Vector3.zero).transform;
            GreyboxKit.Box("Top", visual, box.center, box.size, GreyboxMaterials.Shelf, false);
            foreach (float side in new[] { -1f, 1f })
                GreyboxKit.Box("Leg", visual, new Vector3(side * (config.BucketShelfWidth / 2 - config.BucketShelfThickness),
                    config.BucketShelfHeight / 2, 0), new Vector3(config.BucketShelfThickness,
                    config.BucketShelfHeight, config.BucketShelfDepth), GreyboxMaterials.Shelf, false);
        }

        private static void BakeNavMesh(SceneLayout layout)
        {
            var go = new GameObject("NavMesh");
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.layerMask = 1 << 0;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.RenderMeshes;
            var navigation = go.AddComponent<NavMeshSwitch>();
            layout.Navigation = navigation;
            var pit = layout.FifthRowSeats[0].transform.parent.gameObject;
            pit.SetActive(true);
            navigation.fiveRows = Bake("Assets/_Project/Scenes/CinemaNavMeshFiveRows.asset");
            pit.SetActive(false);
            navigation.fourRows = Bake(NavMeshPath);

            UnityEngine.AI.NavMeshData Bake(string path)
            {
                var previous = surface.navMeshData;
                surface.BuildNavMesh();
                if (surface.navMeshData == null || surface.navMeshData == previous)
                    throw new System.InvalidOperationException("NavMesh bake failed for " + path);
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(surface.navMeshData, path);
                return surface.navMeshData;
            }
        }
    }
}

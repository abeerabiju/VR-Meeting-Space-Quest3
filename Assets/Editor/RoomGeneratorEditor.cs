using UnityEngine;
using UnityEditor;
using System.IO;

public class RoomGeneratorEditor : EditorWindow
{
    private static string materialFolder = "Assets/Materials/GeneratedBoardroom";

    [MenuItem("Tools/Meeting Room/Generate Native Boardroom")]
    public static void GenerateRoom()
    {
        // 1. Clean up existing room
        GameObject existingRoom = GameObject.Find("[Environment_MeetingRoom]");
        if (existingRoom != null)
        {
            DestroyImmediate(existingRoom);
        }

        // 2. Setup Materials
        EnsureMaterialFolder();
        Material wallMat = GetOrCreateMaterial("WallMat", new Color(0.95f, 0.95f, 0.92f), 0f, 0.1f);
        Material floorMat = GetOrCreateMaterial("FloorMat", new Color(0.2f, 0.2f, 0.22f), 0f, 0.05f);
        Material ceilingMat = GetOrCreateMaterial("CeilingMat", new Color(0.9f, 0.9f, 0.9f), 0f, 0f);
        Material tableTopMat = GetOrCreateMaterial("TableWood", new Color(0.45f, 0.28f, 0.15f), 0.1f, 0.6f);
        Material tableTrimMat = GetOrCreateMaterial("TableTrim", new Color(0.1f, 0.1f, 0.1f), 0.8f, 0.5f);
        Material chairFabricMat = GetOrCreateMaterial("ChairFabric", new Color(0.25f, 0.35f, 0.45f), 0f, 0.1f);
        Material sofaFabricMat = GetOrCreateMaterial("SofaFabric", new Color(0.2f, 0.22f, 0.26f), 0.05f, 0.2f);
        Material chairMetalMat = GetOrCreateMaterial("ChairMetal", new Color(0.7f, 0.7f, 0.7f), 0.9f, 0.8f);
        Material whiteboardMat = GetOrCreateMaterial("Whiteboard", Color.white, 0f, 0.9f);
        Material whiteboardFrameMat = GetOrCreateMaterial("WhiteboardFrame", new Color(0.8f, 0.8f, 0.8f), 0.5f, 0.5f);
        
        // Door Materials
        Material doorWoodMat = GetOrCreateMaterial("DoorWood_Walnut", new Color(0.32f, 0.18f, 0.10f), 0.1f, 0.6f);
        Material doorFrameMat = GetOrCreateMaterial("DoorFrame_Dark", new Color(0.15f, 0.12f, 0.10f), 0.1f, 0.4f);
        Material brassMat = GetOrCreateMaterial("DoorBrass", new Color(0.85f, 0.72f, 0.35f), 0.8f, 0.75f);
        Material chromeMat = GetOrCreateMaterial("ChromeMetal", new Color(0.9f, 0.9f, 0.92f), 0.9f, 0.85f);
        
        // Decoration Materials
        Material frameMat = GetOrCreateMaterial("FrameMat", new Color(0.1f, 0.1f, 0.1f), 0f, 0.2f);
        Material canvasMat1 = GetOrCreateMaterial("Canvas1", new Color(0.8f, 0.4f, 0.3f), 0f, 0.1f);
        Material canvasMat2 = GetOrCreateMaterial("Canvas2", new Color(0.3f, 0.6f, 0.7f), 0f, 0.1f);
        Material potMat = GetOrCreateMaterial("PlantPot", new Color(0.9f, 0.9f, 0.9f), 0.1f, 0.8f);
        Material leafMat = GetOrCreateMaterial("PlantLeaves", new Color(0.3f, 0.5f, 0.25f), 0f, 0.3f);
        Material dispenserBaseMat = GetOrCreateMaterial("DispenserBase", new Color(0.95f, 0.95f, 0.95f), 0.1f, 0.9f);
        Material dispenserWaterMat = GetOrCreateMaterial("DispenserWater", new Color(0.4f, 0.7f, 0.9f), 0.1f, 0.9f);

        // Lighting Materials
        Material fixtureMat = GetOrCreateMaterial("LightFixture", new Color(0.8f, 0.8f, 0.8f), 0.5f, 0.5f);
        Material emissiveMat = GetOrCreateEmissiveMaterial("LightPanel", new Color(1.0f, 0.95f, 0.9f), 2.5f);

        // 3. Create Root
        GameObject root = new GameObject("[Environment_MeetingRoom]");
        MeetingSessionManager sessionMgr = root.AddComponent<MeetingSessionManager>();
        
        // 4. Create Structure (8m x 12m x 3.2m - Spacious Executive Boardroom)
        GameObject structureRoot = new GameObject("Structure");
        structureRoot.transform.SetParent(root.transform);

        CreatePrimitive(PrimitiveType.Cube, "Floor", new Vector3(0, -0.05f, 0), new Vector3(8f, 0.1f, 12f), floorMat, structureRoot);
        CreatePrimitive(PrimitiveType.Cube, "Ceiling", new Vector3(0, 3.25f, 0), new Vector3(8f, 0.1f, 12f), ceilingMat, structureRoot);
        CreatePrimitive(PrimitiveType.Cube, "Wall_Right_+X", new Vector3(4.05f, 1.6f, 0), new Vector3(0.1f, 3.2f, 12f), wallMat, structureRoot);
        CreatePrimitive(PrimitiveType.Cube, "Wall_Front_+Z", new Vector3(0, 1.6f, 6.05f), new Vector3(8f, 3.2f, 0.1f), wallMat, structureRoot);
        CreatePrimitive(PrimitiveType.Cube, "Wall_Back_-Z", new Vector3(0, 1.6f, -6.05f), new Vector3(8f, 3.2f, 0.1f), wallMat, structureRoot);

        // Wall -X (Left Wall with flush doorway cutout)
        // Total wall length = 12.0m (from -6m to +6m), height = 3.2m
        // Doorway cutout is exactly between Z = -4.6m and Z = -3.4m (width = 1.2m, height = 2.2m)
        CreatePrimitive(PrimitiveType.Cube, "Wall_Left_Part1", new Vector3(-4.05f, 1.6f, 1.3f), new Vector3(0.1f, 3.2f, 9.4f), wallMat, structureRoot);
        CreatePrimitive(PrimitiveType.Cube, "Wall_Left_Part2", new Vector3(-4.05f, 1.6f, -5.3f), new Vector3(0.1f, 3.2f, 1.4f), wallMat, structureRoot);
        CreatePrimitive(PrimitiveType.Cube, "Wall_Left_Header", new Vector3(-4.05f, 2.7f, -4.0f), new Vector3(0.1f, 1.0f, 1.2f), wallMat, structureRoot);

        // Doorway, Corridor & Interactive Wooden Door
        CreateExecutiveDoorway(new Vector3(-4.05f, 0f, -4.0f), doorWoodMat, doorFrameMat, brassMat, chromeMat, floorMat, ceilingMat, wallMat, structureRoot);
        
        // 5. Create Furniture using Modular Prefabs
        GameObject furnitureRoot = new GameObject("Furniture");
        furnitureRoot.transform.SetParent(root.transform);

        // Ensure prefabs are built and up to date
        FurniturePrefabBuilder.BuildAllPrefabs();

        // Load Prefabs
        GameObject tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Furniture/BoardroomTable.prefab");
        GameObject chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Furniture/ConferenceChair.prefab");
        GameObject sofaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Furniture/ExecutiveSofa.prefab");
        GameObject boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Furniture/MobileWhiteboard.prefab");
        GameObject plantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Furniture/PottedPlant.prefab");

        // Boardroom Table (Centered at 0,0,0)
        if (tablePrefab != null)
        {
            GameObject table = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab, furnitureRoot.transform);
            table.transform.localPosition = Vector3.zero;
            table.transform.localRotation = Quaternion.identity;
        }
        else
        {
            GameObject tableRoot = new GameObject("BoardroomTable");
            tableRoot.transform.SetParent(furnitureRoot.transform);
            CreatePrimitive(PrimitiveType.Cube, "TableTop", new Vector3(0, 0.74f, 0), new Vector3(1.6f, 0.04f, 4.2f), tableTopMat, tableRoot);
            CreatePrimitive(PrimitiveType.Cube, "TablePillar_Front", new Vector3(0, 0.35f, 1.5f), new Vector3(0.8f, 0.7f, 0.2f), tableTrimMat, tableRoot);
            CreatePrimitive(PrimitiveType.Cube, "TablePillar_Back", new Vector3(0, 0.35f, -1.5f), new Vector3(0.8f, 0.7f, 0.2f), tableTrimMat, tableRoot);
            CreatePrimitive(PrimitiveType.Cube, "TableBase_Front", new Vector3(0, 0.02f, 1.5f), new Vector3(1.2f, 0.04f, 0.6f), tableTrimMat, tableRoot);
            CreatePrimitive(PrimitiveType.Cube, "TableBase_Back", new Vector3(0, 0.02f, -1.5f), new Vector3(1.2f, 0.04f, 0.6f), tableTrimMat, tableRoot);
        }

        // Chairs (8 around the table)
        float[] chairZPositions = { 1.5f, 0.5f, -0.5f, -1.5f };
        for (int i = 0; i < chairZPositions.Length; i++)
        {
            if (chairPrefab != null)
            {
                GameObject chairL = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab, furnitureRoot.transform);
                chairL.transform.localPosition = new Vector3(-1.3f, 0, chairZPositions[i]);
                chairL.transform.localRotation = Quaternion.Euler(0, 90f, 0);

                GameObject chairR = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab, furnitureRoot.transform);
                chairR.transform.localPosition = new Vector3(1.3f, 0, chairZPositions[i]);
                chairR.transform.localRotation = Quaternion.Euler(0, -90f, 0);
            }
            else
            {
                CreateConferenceChair(new Vector3(-1.3f, 0, chairZPositions[i]), 90f, chairFabricMat, chairMetalMat, furnitureRoot);
                CreateConferenceChair(new Vector3(1.3f, 0, chairZPositions[i]), -90f, chairFabricMat, chairMetalMat, furnitureRoot);
            }
        }

        // Executive Lounge Sofa (Placed comfortably at back of room)
        if (sofaPrefab != null)
        {
            GameObject sofa = (GameObject)PrefabUtility.InstantiatePrefab(sofaPrefab, furnitureRoot.transform);
            sofa.transform.localPosition = new Vector3(0, 0, -4.8f);
            sofa.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }
        else
        {
            CreateExecutiveSofa(new Vector3(0, 0, -4.8f), 0f, sofaFabricMat, chairMetalMat, furnitureRoot);
        }

        // Interactive Presentation Board (Facing presenter stage at Z = 4.0m)
        if (boardPrefab != null)
        {
            GameObject board = (GameObject)PrefabUtility.InstantiatePrefab(boardPrefab, furnitureRoot.transform);
            board.transform.localPosition = new Vector3(0, 0, 5.0f);
            board.transform.localRotation = Quaternion.identity; // Front face with canvas and tray faces -Z into room
        }
        else
        {
            GameObject boardRoot = new GameObject("PresentationBoard");
            boardRoot.transform.SetParent(furnitureRoot.transform);
            boardRoot.transform.position = new Vector3(0, 1.5f, 5.0f);
            boardRoot.transform.rotation = Quaternion.identity;
            CreatePrimitive(PrimitiveType.Cube, "WhiteboardSurface", Vector3.zero, new Vector3(3f, 1.5f, 0.02f), whiteboardMat, boardRoot);
        }

        // 6. Interactive Marker & Eraser Props
        GameObject propsRoot = new GameObject("InteractiveProps");
        propsRoot.transform.SetParent(root.transform);

        GameObject blueMarkerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/BoardroomMarker_Blue.prefab");
        GameObject redMarkerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/BoardroomMarker_Red.prefab");
        GameObject blackMarkerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/BoardroomMarker_Black.prefab");
        GameObject eraserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/BoardroomEraser.prefab");

        // 6a. Table Marker (Charcoal Black Marker resting on tabletop pen cradle in front of speaker)
        if (blackMarkerPrefab != null)
        {
            // Executive Desktop Pen Stand Cradle slightly elevating marker above table wood
            CreatePrimitive(PrimitiveType.Cube, "DesktopPenCradle", new Vector3(0.25f, 0.765f, 0.45f), new Vector3(0.06f, 0.016f, 0.16f), tableTrimMat, furnitureRoot);

            GameObject tableMarker = (GameObject)PrefabUtility.InstantiatePrefab(blackMarkerPrefab, propsRoot.transform);
            tableMarker.transform.position = new Vector3(0.25f, 0.785f, 0.45f);
            tableMarker.transform.rotation = Quaternion.Euler(0, 0, 0);
        }

        // 6b. Whiteboard Marker Tray Props (Resting solidly on the tray shelf at Y = 1.025m, Z = 4.94m)
        if (blueMarkerPrefab != null)
        {
            GameObject blueMarker = (GameObject)PrefabUtility.InstantiatePrefab(blueMarkerPrefab, propsRoot.transform);
            blueMarker.transform.position = new Vector3(0.18f, 1.025f, 4.94f);
            blueMarker.transform.rotation = Quaternion.Euler(0, 90f, 0);
        }
        if (redMarkerPrefab != null)
        {
            GameObject redMarker = (GameObject)PrefabUtility.InstantiatePrefab(redMarkerPrefab, propsRoot.transform);
            redMarker.transform.position = new Vector3(0.35f, 1.025f, 4.94f);
            redMarker.transform.rotation = Quaternion.Euler(0, 90f, 0);
        }
        if (eraserPrefab != null)
        {
            GameObject eraser = (GameObject)PrefabUtility.InstantiatePrefab(eraserPrefab, propsRoot.transform);
            eraser.transform.position = new Vector3(-0.25f, 1.025f, 4.94f);
            eraser.transform.rotation = Quaternion.identity;
        }

        // 6c. Executive Meeting Management Tablet (Host Session & Attendee Moderation)
        GameObject tabletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MeetingManagementTablet.prefab");
        if (tabletPrefab == null)
        {
            PenPrefabBuilder.BuildAllProps();
            tabletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MeetingManagementTablet.prefab");
        }
        if (tabletPrefab != null)
        {
            // Desktop wedge stand slightly elevating and angling tablet towards the host
            CreatePrimitive(PrimitiveType.Cube, "DesktopTabletStand", new Vector3(0, 0.755f, -0.6f), new Vector3(0.34f, 0.016f, 0.24f), tableTrimMat, furnitureRoot);

            GameObject tablet = (GameObject)PrefabUtility.InstantiatePrefab(tabletPrefab, propsRoot.transform);
            tablet.transform.position = new Vector3(0, 0.775f, -0.6f);
            tablet.transform.rotation = Quaternion.Euler(-12f, 0, 0); // Angled 12 deg towards host at head of table
        }

        // 7. Create Decorations
        GameObject decorRoot = new GameObject("Decorations");
        decorRoot.transform.SetParent(root.transform);

        // Paintings (On side walls)
        CreatePainting(new Vector3(3.95f, 1.6f, 0), new Vector3(0, -90, 0), frameMat, canvasMat1, decorRoot);
        CreatePainting(new Vector3(-3.95f, 1.6f, 1.5f), new Vector3(0, 90, 0), frameMat, canvasMat2, decorRoot);

        // Potted Plants (In back corners)
        if (plantPrefab != null)
        {
            GameObject plantL = (GameObject)PrefabUtility.InstantiatePrefab(plantPrefab, decorRoot.transform);
            plantL.transform.localPosition = new Vector3(-3.5f, 0, -5.4f);
            plantL.transform.localRotation = Quaternion.identity;

            GameObject plantR = (GameObject)PrefabUtility.InstantiatePrefab(plantPrefab, decorRoot.transform);
            plantR.transform.localPosition = new Vector3(3.5f, 0, -5.4f);
            plantR.transform.localRotation = Quaternion.identity;
        }
        else
        {
            CreatePlant(new Vector3(-3.5f, 0, -5.4f), decorRoot, potMat, leafMat);
            CreatePlant(new Vector3(3.5f, 0, -5.4f), decorRoot, potMat, leafMat);
        }

        // Water Dispenser (To the right of the whiteboard)
        GameObject dispenserRoot = new GameObject("WaterDispenser");
        dispenserRoot.transform.SetParent(decorRoot.transform);
        dispenserRoot.transform.position = new Vector3(2.8f, 0, 5.4f);
        CreatePrimitive(PrimitiveType.Cube, "Base", new Vector3(0, 0.5f, 0), new Vector3(0.35f, 1.0f, 0.35f), dispenserBaseMat, dispenserRoot);
        CreatePrimitive(PrimitiveType.Cylinder, "WaterJug", new Vector3(0, 1.2f, 0), new Vector3(0.28f, 0.2f, 0.28f), dispenserWaterMat, dispenserRoot);
        CreatePrimitive(PrimitiveType.Cube, "Spigot", new Vector3(0, 0.8f, -0.2f), new Vector3(0.05f, 0.05f, 0.1f), frameMat, dispenserRoot);

        // 8. Create Balanced Dual Linear Ceiling Lighting
        GameObject lightsRoot = new GameObject("Lighting");
        lightsRoot.transform.SetParent(root.transform);
        
        CreateCeilingLight(new Vector3(0, 3.15f, 2.5f), fixtureMat, emissiveMat, lightsRoot);
        CreateCeilingLight(new Vector3(0, 3.15f, -2.5f), fixtureMat, emissiveMat, lightsRoot);

        // 9. Spawn Points (10 Designated Meeting Positions)
        GameObject spawnRoot = new GameObject("[SpawnPoints]");
        spawnRoot.transform.SetParent(root.transform);
        
        // Spawn 1: Head of Table (Facing board at -2.8m, executive host seat)
        CreateSpawnPoint("Spawn_Head", new Vector3(0, 0, -2.8f), Quaternion.Euler(0, 0, 0), spawnRoot);

        // Spawn 2: Presenter Zone (In front of whiteboard at 4.0m facing attendees)
        CreateSpawnPoint("Spawn_Presenter", new Vector3(0, 0, 4.0f), Quaternion.Euler(0, 180f, 0), spawnRoot);

        // Spawns 3-10: 8 Conference Chair Seats (L1-L4 and R1-R4)
        for (int i = 0; i < chairZPositions.Length; i++)
        {
            CreateSpawnPoint($"Spawn_Seat_L{i + 1}", new Vector3(-1.3f, 0, chairZPositions[i]), Quaternion.Euler(0, 90f, 0), spawnRoot);
            CreateSpawnPoint($"Spawn_Seat_R{i + 1}", new Vector3(1.3f, 0, chairZPositions[i]), Quaternion.Euler(0, -90f, 0), spawnRoot);
        }

        // 10. Make static for lightmapping
        MakeStatic(root);

        // 11. Mark scene dirty and save
        var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(activeScene);
        }

        Debug.Log("🟢 [Agent] Generated Native Boardroom successfully with expanded dimensions, interactive whiteboard, grabbable props, executive tablet, and 10 spawn points!");
    }

    private static void CreateSpawnPoint(string name, Vector3 pos, Quaternion rot, GameObject parent)
    {
        GameObject sp = new GameObject(name);
        sp.transform.SetParent(parent.transform);
        sp.transform.position = pos;
        sp.transform.rotation = rot;
    }

    private static void CreateCeilingLight(Vector3 pos, Material fixtureMat, Material emissiveMat, GameObject parent)
    {
        GameObject lightRoot = new GameObject("CeilingLight");
        lightRoot.transform.SetParent(parent.transform);
        lightRoot.transform.position = pos;

        // Fluorescent fixture casing (Made larger since it's the primary light source)
        CreatePrimitive(PrimitiveType.Cube, "Fixture", new Vector3(0, 0, 0), new Vector3(2.4f, 0.05f, 1.2f), fixtureMat, lightRoot);
        
        // Glowing panel
        CreatePrimitive(PrimitiveType.Cube, "Panel", new Vector3(0, -0.02f, 0), new Vector3(2.3f, 0.02f, 1.1f), emissiveMat, lightRoot);

        // Realtime Unity Light (Increased range and intensity to fill the room)
        Light light = lightRoot.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 25.0f;
        light.intensity = 5.0f;
        light.color = new Color(1.0f, 0.98f, 0.95f);
        light.shadows = LightShadows.Soft; 
        light.lightmapBakeType = LightmapBakeType.Mixed; 
    }

    private static void CreateConferenceChair(Vector3 position, float rotationY, Material fabric, Material metal, GameObject parent)
    {
        GameObject chairRoot = new GameObject("ConferenceChair");
        chairRoot.transform.SetParent(parent.transform);
        chairRoot.transform.position = position;
        chairRoot.transform.rotation = Quaternion.Euler(0, rotationY, 0);

        float seatHeight = 0.45f;
        CreatePrimitive(PrimitiveType.Cube, "Seat", new Vector3(0, seatHeight, 0), new Vector3(0.5f, 0.08f, 0.5f), fabric, chairRoot);
        GameObject backrest = CreatePrimitive(PrimitiveType.Cube, "Backrest", new Vector3(0, seatHeight + 0.4f, -0.22f), new Vector3(0.48f, 0.7f, 0.06f), fabric, chairRoot);
        backrest.transform.localRotation = Quaternion.Euler(10f, 0, 0);
        
        CreatePrimitive(PrimitiveType.Cylinder, "Post", new Vector3(0, seatHeight / 2f, 0), new Vector3(0.06f, seatHeight / 2f, 0.06f), metal, chairRoot);
        CreatePrimitive(PrimitiveType.Cube, "Leg1", new Vector3(0, 0.04f, 0), new Vector3(0.6f, 0.04f, 0.08f), metal, chairRoot);
        GameObject leg2 = CreatePrimitive(PrimitiveType.Cube, "Leg2", new Vector3(0, 0.04f, 0), new Vector3(0.6f, 0.04f, 0.08f), metal, chairRoot);
        leg2.transform.localRotation = Quaternion.Euler(0, 90f, 0);
    }

    private static void CreateExecutiveSofa(Vector3 position, float rotationY, Material fabric, Material metal, GameObject parent)
    {
        GameObject sofaRoot = new GameObject("ExecutiveSofa");
        sofaRoot.transform.SetParent(parent.transform);
        sofaRoot.transform.position = position;
        sofaRoot.transform.rotation = Quaternion.Euler(0, rotationY, 0);

        float seatHeight = 0.40f;
        // Main base frame
        CreatePrimitive(PrimitiveType.Cube, "SofaBase", new Vector3(0, 0.22f, 0), new Vector3(2.0f, 0.20f, 0.85f), fabric, sofaRoot);

        // 3 modular cushions
        float[] cushionOffsets = { -0.62f, 0f, 0.62f };
        for (int i = 0; i < cushionOffsets.Length; i++)
        {
            CreatePrimitive(PrimitiveType.Cube, $"SeatCushion_{i + 1}", new Vector3(cushionOffsets[i], seatHeight + 0.06f, 0.05f), new Vector3(0.60f, 0.12f, 0.65f), fabric, sofaRoot);
        }

        // Backrest
        GameObject backrest = CreatePrimitive(PrimitiveType.Cube, "SofaBackrest", new Vector3(0, seatHeight + 0.35f, -0.35f), new Vector3(2.0f, 0.55f, 0.16f), fabric, sofaRoot);
        backrest.transform.localRotation = Quaternion.Euler(6f, 0, 0);

        // Left and Right Armrests
        CreatePrimitive(PrimitiveType.Cube, "Armrest_Left", new Vector3(-1.05f, seatHeight + 0.18f, 0), new Vector3(0.16f, 0.28f, 0.85f), fabric, sofaRoot);
        CreatePrimitive(PrimitiveType.Cube, "Armrest_Right", new Vector3(1.05f, seatHeight + 0.18f, 0), new Vector3(0.16f, 0.28f, 0.85f), fabric, sofaRoot);

        // 4 Sleek metal feet
        Vector3[] feetPositions = {
            new Vector3(-0.95f, 0.06f, -0.35f),
            new Vector3(0.95f, 0.06f, -0.35f),
            new Vector3(-0.95f, 0.06f, 0.35f),
            new Vector3(0.95f, 0.06f, 0.35f)
        };
        for (int i = 0; i < feetPositions.Length; i++)
        {
            CreatePrimitive(PrimitiveType.Cylinder, $"Foot_{i + 1}", feetPositions[i], new Vector3(0.05f, 0.06f, 0.05f), metal, sofaRoot);
        }
    }

    private static void CreatePlant(Vector3 pos, GameObject parent, Material pot, Material leaf)
    {
        GameObject plantRoot = new GameObject("Plant");
        plantRoot.transform.SetParent(parent.transform);
        plantRoot.transform.position = pos;

        CreatePrimitive(PrimitiveType.Cylinder, "Pot", new Vector3(0, 0.2f, 0), new Vector3(0.35f, 0.2f, 0.35f), pot, plantRoot);
        CreatePrimitive(PrimitiveType.Sphere, "Leaf1", new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.7f, 0.6f), leaf, plantRoot);
        CreatePrimitive(PrimitiveType.Sphere, "Leaf2", new Vector3(0.15f, 0.5f, 0.15f), new Vector3(0.4f, 0.4f, 0.4f), leaf, plantRoot);
        CreatePrimitive(PrimitiveType.Sphere, "Leaf3", new Vector3(-0.1f, 0.55f, -0.1f), new Vector3(0.5f, 0.5f, 0.5f), leaf, plantRoot);
    }

    private static void CreatePainting(Vector3 pos, Vector3 rot, Material frame, Material canvas, GameObject parent)
    {
        GameObject paintRoot = new GameObject("Painting");
        paintRoot.transform.SetParent(parent.transform);
        paintRoot.transform.position = pos;
        paintRoot.transform.rotation = Quaternion.Euler(rot);

        CreatePrimitive(PrimitiveType.Cube, "Frame", Vector3.zero, new Vector3(1.6f, 1.0f, 0.05f), frame, paintRoot);
        CreatePrimitive(PrimitiveType.Cube, "Canvas", new Vector3(0, 0, -0.03f), new Vector3(1.5f, 0.9f, 0.02f), canvas, paintRoot);
    }

    private static GameObject CreatePrimitive(PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat, GameObject parent)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent.transform);
        
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = localScale;

        if (mat != null)
        {
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = mat;
        }
        return obj;
    }

    private static void EnsureMaterialFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(materialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "GeneratedBoardroom");
    }

    private static Material GetOrCreateMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = $"{materialFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color); 
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        return mat;
    }

    private static Material GetOrCreateEmissiveMaterial(string name, Color color, float intensity)
    {
        string path = $"{materialFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * intensity);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        return mat;
    }

    private static void CreateExecutiveDoorway(Vector3 doorwayCenter, Material doorWoodMat, Material doorFrameMat, Material brassMat, Material chromeMat, Material floorMat, Material ceilingMat, Material wallMat, GameObject parent)
    {
        // 1. Doorway Frame Root
        GameObject doorwayRoot = new GameObject("ExecutiveDoorway");
        doorwayRoot.transform.SetParent(parent.transform);

        // Architectural Door Jambs and Casing (Surrounding cutout Z in [-4.6, -3.4])
        CreatePrimitive(PrimitiveType.Cube, "DoorJamb_Left", new Vector3(-4.05f, 1.1f, -4.61f), new Vector3(0.13f, 2.2f, 0.04f), doorFrameMat, doorwayRoot);
        CreatePrimitive(PrimitiveType.Cube, "DoorJamb_Right", new Vector3(-4.05f, 1.1f, -3.39f), new Vector3(0.13f, 2.2f, 0.04f), doorFrameMat, doorwayRoot);
        CreatePrimitive(PrimitiveType.Cube, "DoorHeaderTrim", new Vector3(-4.05f, 2.21f, -4.0f), new Vector3(0.13f, 0.04f, 1.26f), doorFrameMat, doorwayRoot);
        CreatePrimitive(PrimitiveType.Cube, "DoorThresholdPlate", new Vector3(-4.05f, 0.005f, -4.0f), new Vector3(0.16f, 0.01f, 1.20f), brassMat, doorwayRoot);

        // 2. Outside Executive Corridor (Seamless vestibule behind the door)
        GameObject hallwayRoot = new GameObject("OutsideHallway");
        hallwayRoot.transform.SetParent(doorwayRoot.transform);
        CreatePrimitive(PrimitiveType.Cube, "Hallway_Floor", new Vector3(-5.05f, -0.05f, -4.0f), new Vector3(2.0f, 0.1f, 2.6f), floorMat, hallwayRoot);
        CreatePrimitive(PrimitiveType.Cube, "Hallway_Ceiling", new Vector3(-5.05f, 3.25f, -4.0f), new Vector3(2.0f, 0.1f, 2.6f), ceilingMat, hallwayRoot);
        CreatePrimitive(PrimitiveType.Cube, "Hallway_BackWall", new Vector3(-6.05f, 1.6f, -4.0f), new Vector3(0.1f, 3.2f, 2.6f), wallMat, hallwayRoot);
        CreatePrimitive(PrimitiveType.Cube, "Hallway_WallSouth", new Vector3(-5.05f, 1.6f, -5.3f), new Vector3(2.0f, 3.2f, 0.1f), wallMat, hallwayRoot);
        CreatePrimitive(PrimitiveType.Cube, "Hallway_WallNorth", new Vector3(-5.05f, 1.6f, -2.7f), new Vector3(2.0f, 3.2f, 0.1f), wallMat, hallwayRoot);

        // Hallway Warm Recessed Downlight
        GameObject hallLightObj = new GameObject("HallwayLight");
        hallLightObj.transform.SetParent(hallwayRoot.transform);
        hallLightObj.transform.position = new Vector3(-5.05f, 3.1f, -4.0f);
        Light hallLight = hallLightObj.AddComponent<Light>();
        hallLight.type = LightType.Point;
        hallLight.color = new Color(1.0f, 0.95f, 0.88f);
        hallLight.range = 5.0f;
        hallLight.intensity = 1.2f;

        // 3. Interactive Wooden Door Hinge & Leaf
        GameObject hingeObj = new GameObject("BoardroomDoor_Hinge");
        hingeObj.transform.SetParent(doorwayRoot.transform);
        hingeObj.transform.position = new Vector3(-4.05f, 0f, -4.56f);
        hingeObj.transform.rotation = Quaternion.identity;

        BoardroomDoor door = hingeObj.AddComponent<BoardroomDoor>();
        door.doorHinge = hingeObj.transform;
        door.closedAngle = 0f;
        door.openAngle = 85f;
        door.swingSpeed = 3.5f;

        // Door Leaf Slab
        GameObject doorLeaf = CreatePrimitive(PrimitiveType.Cube, "DoorLeaf", new Vector3(0, 1.08f, 0.57f), new Vector3(0.045f, 2.14f, 1.14f), doorWoodMat, hingeObj);

        // Architectural Raised Panels on Door Leaf (Inside & Outside)
        float[] panelY = { 0.55f, 1.55f };
        for (int p = 0; p < panelY.Length; p++)
        {
            CreatePrimitive(PrimitiveType.Cube, $"PanelInside_{p + 1}", new Vector3(0.024f, panelY[p], 0.57f), new Vector3(0.005f, 0.75f, 0.90f), doorWoodMat, hingeObj);
            CreatePrimitive(PrimitiveType.Cube, $"PanelOutside_{p + 1}", new Vector3(-0.024f, panelY[p], 0.57f), new Vector3(0.005f, 0.75f, 0.90f), doorWoodMat, hingeObj);
        }

        // Inside Handle (Room side: local Z = 1.02m, Y = 1.0m, X = +0.026m)
        GameObject handleInRoot = new GameObject("Handle_Inside");
        handleInRoot.transform.SetParent(hingeObj.transform);
        handleInRoot.transform.localPosition = new Vector3(0.026f, 1.0f, 1.02f);
        handleInRoot.transform.localRotation = Quaternion.identity;
        CreatePrimitive(PrimitiveType.Cube, "Escutcheon_In", Vector3.zero, new Vector3(0.006f, 0.18f, 0.05f), chromeMat, handleInRoot);

        GameObject handleInLever = new GameObject("Lever_In");
        handleInLever.transform.SetParent(handleInRoot.transform);
        handleInLever.transform.localPosition = new Vector3(0.015f, 0.02f, 0);
        handleInLever.transform.localRotation = Quaternion.identity;
        GameObject spIn = CreatePrimitive(PrimitiveType.Cylinder, "Spindle", Vector3.zero, new Vector3(0.016f, 0.015f, 0.016f), chromeMat, handleInLever);
        spIn.transform.localRotation = Quaternion.Euler(0, 0, 90f);
        CreatePrimitive(PrimitiveType.Cube, "GripBar", new Vector3(0, 0, -0.055f), new Vector3(0.015f, 0.015f, 0.12f), chromeMat, handleInLever);

        BoxCollider inHandleCol = handleInLever.AddComponent<BoxCollider>();
        inHandleCol.size = new Vector3(0.12f, 0.15f, 0.18f);
        inHandleCol.isTrigger = true;
        BoardroomDoorHandle inHandleScript = handleInLever.AddComponent<BoardroomDoorHandle>();
        inHandleScript.targetDoor = door;

        // Outside Handle (Hallway side: local Z = 1.02m, Y = 1.0m, X = -0.026m)
        GameObject handleOutRoot = new GameObject("Handle_Outside");
        handleOutRoot.transform.SetParent(hingeObj.transform);
        handleOutRoot.transform.localPosition = new Vector3(-0.026f, 1.0f, 1.02f);
        handleOutRoot.transform.localRotation = Quaternion.identity;
        CreatePrimitive(PrimitiveType.Cube, "Escutcheon_Out", Vector3.zero, new Vector3(0.006f, 0.18f, 0.05f), chromeMat, handleOutRoot);

        GameObject handleOutLever = new GameObject("Lever_Out");
        handleOutLever.transform.SetParent(handleOutRoot.transform);
        handleOutLever.transform.localPosition = new Vector3(-0.015f, 0.02f, 0);
        handleOutLever.transform.localRotation = Quaternion.identity;
        GameObject spOut = CreatePrimitive(PrimitiveType.Cylinder, "Spindle", Vector3.zero, new Vector3(0.016f, 0.015f, 0.016f), chromeMat, handleOutLever);
        spOut.transform.localRotation = Quaternion.Euler(0, 0, 90f);
        CreatePrimitive(PrimitiveType.Cube, "GripBar", new Vector3(0, 0, -0.055f), new Vector3(0.015f, 0.015f, 0.12f), chromeMat, handleOutLever);

        BoxCollider outHandleCol = handleOutLever.AddComponent<BoxCollider>();
        outHandleCol.size = new Vector3(0.12f, 0.15f, 0.18f);
        outHandleCol.isTrigger = true;
        BoardroomDoorHandle outHandleScript = handleOutLever.AddComponent<BoardroomDoorHandle>();
        outHandleScript.targetDoor = door;

        door.handleInside = handleInLever.transform;
        door.handleOutside = handleOutLever.transform;
    }

    private static void MakeStatic(GameObject obj)
    {
        if (obj == null) return;
        // Never mark dynamic interactables, rigidbodies, doors, handles, or props as static!
        if (obj.GetComponent<Rigidbody>() != null || 
            obj.GetComponent<Oculus.Interaction.Grabbable>() != null || 
            obj.GetComponent<BoardroomDoor>() != null ||
            obj.GetComponent<BoardroomDoorHandle>() != null ||
            obj.GetComponent<PassableObject>() != null ||
            obj.GetComponent<WhiteboardPen>() != null ||
            obj.name.Contains("Door") ||
            obj.name.Contains("Lever") ||
            obj.name.Contains("Handle") ||
            obj.name.Contains("InteractiveProps") ||
            obj.name.Contains("Marker") ||
            obj.name.Contains("Eraser") ||
            obj.name.Contains("Spawn"))
        {
            return;
        }

        obj.isStatic = true;
        foreach (Transform child in obj.transform) MakeStatic(child.gameObject);
    }
}

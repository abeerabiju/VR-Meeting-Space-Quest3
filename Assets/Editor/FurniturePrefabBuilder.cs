using UnityEngine;
using UnityEditor;
using System.IO;

[InitializeOnLoad]
public class FurniturePrefabBuilder
{
    private const string PrefabFolder = "Assets/Prefabs/Furniture";
    private const string MaterialFolder = "Assets/Materials/GeneratedBoardroom";

    static FurniturePrefabBuilder()
    {
        EditorApplication.delayCall += EnsurePrefabsExist;
    }

    private static void EnsurePrefabsExist()
    {
        if (SessionState.GetBool("FurniturePrefabsBuilt", false)) return;
        SessionState.SetBool("FurniturePrefabsBuilt", true);

        if (!File.Exists($"{PrefabFolder}/ConferenceChair.prefab") ||
            !File.Exists($"{PrefabFolder}/BoardroomTable.prefab") ||
            !File.Exists($"{PrefabFolder}/ExecutiveSofa.prefab"))
        {
            BuildAllPrefabs();
        }
    }

    [MenuItem("Tools/Meeting Room/Generate Furniture Prefabs (Realistic)")]
    public static void BuildAllPrefabs()
    {
        EnsureFolders();

        // 1. Load Materials
        Material tableWood = LoadOrFallbackMat("TableWood", new Color(0.45f, 0.28f, 0.15f), 0.1f, 0.65f);
        Material tableTrim = LoadOrFallbackMat("TableTrim", new Color(0.12f, 0.12f, 0.12f), 0.7f, 0.6f);
        Material chairFabric = LoadOrFallbackMat("ChairFabric", new Color(0.20f, 0.28f, 0.38f), 0.05f, 0.2f);
        Material chairMetal = LoadOrFallbackMat("ChairMetal", new Color(0.85f, 0.85f, 0.87f), 0.95f, 0.85f);
        Material chairPlastic = LoadOrFallbackMat("ChairPlastic", new Color(0.1f, 0.1f, 0.1f), 0.1f, 0.4f);
        Material sofaFabric = LoadOrFallbackMat("SofaFabric", new Color(0.18f, 0.20f, 0.24f), 0.05f, 0.25f);
        Material whiteboardMat = LoadOrFallbackMat("Whiteboard", Color.white, 0.0f, 0.95f);
        Material whiteboardFrame = LoadOrFallbackMat("WhiteboardFrame", new Color(0.75f, 0.75f, 0.75f), 0.8f, 0.7f);
        Material plantPot = LoadOrFallbackMat("PlantPot", new Color(0.9f, 0.9f, 0.9f), 0.1f, 0.8f);
        Material plantLeaves = LoadOrFallbackMat("PlantLeaves", new Color(0.25f, 0.48f, 0.22f), 0f, 0.35f);

        // 2. Build Prefabs
        BuildChairPrefab(chairFabric, chairMetal, chairPlastic);
        BuildTablePrefab(tableWood, tableTrim);
        BuildSofaPrefab(sofaFabric, chairMetal);
        BuildWhiteboardPrefab(whiteboardMat, whiteboardFrame, chairPlastic);
        BuildPlantPrefab(plantPot, plantLeaves, tableTrim);

        // Build Dry-Erase Markers & Eraser props
        PenPrefabBuilder.BuildAllProps();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("🟢 [FurnitureBuilder] Successfully generated realistic drag-and-drop prefabs in Assets/Prefabs/Furniture/ and Assets/Prefabs/Props/!");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Furniture");
        }
    }

    // =========================================================================
    // 1. REALISTIC ERGONOMIC CONFERENCE CHAIR
    // =========================================================================
    private static void BuildChairPrefab(Material fabric, Material metal, Material plastic)
    {
        GameObject root = new GameObject("ConferenceChair");

        // Main Seat Cushion (Contoured bevel)
        GameObject seat = CreateBox("SeatCushion", new Vector3(0, 0.46f, 0), new Vector3(0.52f, 0.09f, 0.50f), fabric, root);
        CreateBox("SeatLipFront", new Vector3(0, 0.445f, 0.23f), new Vector3(0.50f, 0.06f, 0.06f), fabric, root);

        // Ergonomic Lumbar Backrest
        GameObject backrest = CreateBox("BackrestLumbar", new Vector3(0, 0.68f, -0.22f), new Vector3(0.46f, 0.35f, 0.06f), fabric, root);
        backrest.transform.localRotation = Quaternion.Euler(7f, 0, 0);

        GameObject headrest = CreateBox("BackrestUpper", new Vector3(0, 0.94f, -0.26f), new Vector3(0.42f, 0.22f, 0.05f), fabric, root);
        headrest.transform.localRotation = Quaternion.Euler(14f, 0, 0);

        // Armrests (Left & Right with metal uprights + soft pads)
        float armX = 0.28f;
        float armY = 0.65f;
        // Left Armrest
        CreateBox("ArmSupport_L", new Vector3(-armX, armY - 0.10f, 0.02f), new Vector3(0.04f, 0.20f, 0.05f), metal, root);
        CreateBox("ArmPad_L", new Vector3(-armX, armY + 0.02f, 0.05f), new Vector3(0.08f, 0.04f, 0.32f), plastic, root);
        // Right Armrest
        CreateBox("ArmSupport_R", new Vector3(armX, armY - 0.10f, 0.02f), new Vector3(0.04f, 0.20f, 0.05f), metal, root);
        CreateBox("ArmPad_R", new Vector3(armX, armY + 0.02f, 0.05f), new Vector3(0.08f, 0.04f, 0.32f), plastic, root);

        // Under-Seat Mechanism Housing
        CreateBox("TiltMechanism", new Vector3(0, 0.39f, -0.04f), new Vector3(0.24f, 0.07f, 0.22f), plastic, root);

        // Hydraulic Gas-Lift Piston
        CreateCylinder("GasLiftPiston", new Vector3(0, 0.24f, 0), new Vector3(0.05f, 0.16f, 0.05f), metal, root);

        // 5-Star Spider Base (72 degrees apart)
        GameObject baseHub = CreateCylinder("BaseHub", new Vector3(0, 0.10f, 0), new Vector3(0.12f, 0.05f, 0.12f), metal, root);
        float legRadius = 0.30f;
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            Vector3 legMid = dir * (legRadius * 0.5f) + new Vector3(0, 0.08f, 0);

            GameObject leg = CreateBox($"SpiderProng_{i + 1}", legMid, new Vector3(0.04f, 0.035f, legRadius), metal, root);
            leg.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            // Caster Wheel at tip
            Vector3 casterPos = dir * legRadius + new Vector3(0, 0.04f, 0);
            CreateSphere($"CasterWheel_{i + 1}", casterPos, new Vector3(0.05f, 0.05f, 0.05f), plastic, root);
        }

        // Master Bounding Box Collider for chair physics
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.54f, -0.05f);
        box.size = new Vector3(0.66f, 1.08f, 0.66f);

        SaveAndDestroy(root, $"{PrefabFolder}/ConferenceChair.prefab");
    }

    // =========================================================================
    // 2. REALISTIC BOARDROOM CONFERENCE TABLE
    // =========================================================================
    private static void BuildTablePrefab(Material wood, Material trim)
    {
        GameObject root = new GameObject("BoardroomTable");

        // Main Tabletop Slab
        CreateBox("TableTopSurface", new Vector3(0, 0.74f, 0), new Vector3(1.60f, 0.045f, 4.20f), wood, root);

        // Beveled Perimeter Frame Trim
        CreateBox("TrimSide_Left", new Vector3(-0.80f, 0.725f, 0), new Vector3(0.04f, 0.06f, 4.24f), trim, root);
        CreateBox("TrimSide_Right", new Vector3(0.80f, 0.725f, 0), new Vector3(0.04f, 0.06f, 4.24f), trim, root);
        CreateBox("TrimSide_Front", new Vector3(0, 0.725f, 2.10f), new Vector3(1.64f, 0.06f, 0.04f), trim, root);
        CreateBox("TrimSide_Back", new Vector3(0, 0.725f, -2.10f), new Vector3(1.64f, 0.06f, 0.04f), trim, root);

        // Center Executive Power & Cable Wells
        float[] wellZ = { -0.9f, 0.9f };
        for (int i = 0; i < wellZ.Length; i++)
        {
            CreateBox($"PowerGrommet_{i + 1}", new Vector3(0, 0.765f, wellZ[i]), new Vector3(0.24f, 0.005f, 0.40f), trim, root);
        }

        // Heavy Architectural Base Pedestals
        float[] pillarZ = { -1.4f, 1.4f };
        for (int i = 0; i < pillarZ.Length; i++)
        {
            // Vertical Sturdy Pillar
            CreateBox($"PedestalPillar_{i + 1}", new Vector3(0, 0.36f, pillarZ[i]), new Vector3(0.65f, 0.68f, 0.22f), trim, root);
            // Splayed Floor Base Foot
            CreateBox($"FloorPlate_{i + 1}", new Vector3(0, 0.02f, pillarZ[i]), new Vector3(1.10f, 0.04f, 0.55f), trim, root);
            // Non-slip glider pads
            CreateBox($"GliderPad_L_{i + 1}", new Vector3(-0.48f, 0.005f, pillarZ[i]), new Vector3(0.08f, 0.01f, 0.45f), trim, root);
            CreateBox($"GliderPad_R_{i + 1}", new Vector3(0.48f, 0.005f, pillarZ[i]), new Vector3(0.08f, 0.01f, 0.45f), trim, root);
        }

        // Central Wire Spine Beam (connecting pedestals underneath)
        CreateBox("CableSpineBeam", new Vector3(0, 0.55f, 0), new Vector3(0.16f, 0.10f, 2.70f), trim, root);

        // Solid Box Collider for precise tabletop collision
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.74f, 0);
        box.size = new Vector3(1.64f, 0.05f, 4.24f);

        SaveAndDestroy(root, $"{PrefabFolder}/BoardroomTable.prefab");
    }

    // =========================================================================
    // 3. REALISTIC EXECUTIVE LOUNGE SOFA
    // =========================================================================
    private static void BuildSofaPrefab(Material fabric, Material metal)
    {
        GameObject root = new GameObject("ExecutiveSofa");

        float seatHeight = 0.42f;

        // Plinth Base Foundation
        CreateBox("PlinthBase", new Vector3(0, 0.20f, 0), new Vector3(2.16f, 0.18f, 0.88f), fabric, root);

        // 3 Individual Plush Cushions
        float[] cushionX = { -0.66f, 0f, 0.66f };
        for (int i = 0; i < cushionX.Length; i++)
        {
            CreateBox($"SeatCushion_{i + 1}", new Vector3(cushionX[i], seatHeight + 0.06f, 0.04f), new Vector3(0.64f, 0.14f, 0.68f), fabric, root);
        }

        // Angled Lumbar Backrest
        GameObject backrest = CreateBox("SofaBackrest", new Vector3(0, seatHeight + 0.38f, -0.36f), new Vector3(2.16f, 0.58f, 0.18f), fabric, root);
        backrest.transform.localRotation = Quaternion.Euler(7f, 0, 0);

        // Wide Comfort Armrests
        CreateBox("Armrest_Left", new Vector3(-1.14f, seatHeight + 0.20f, 0), new Vector3(0.18f, 0.32f, 0.88f), fabric, root);
        CreateBox("Armrest_Right", new Vector3(1.14f, seatHeight + 0.20f, 0), new Vector3(0.18f, 0.32f, 0.88f), fabric, root);

        // Polished Chrome Standoff Feet
        Vector3[] feetPos = {
            new Vector3(-1.00f, 0.05f, -0.36f),
            new Vector3(1.00f, 0.05f, -0.36f),
            new Vector3(-1.00f, 0.05f, 0.36f),
            new Vector3(1.00f, 0.05f, 0.36f)
        };
        for (int i = 0; i < feetPos.Length; i++)
        {
            CreateCylinder($"ChromeFoot_{i + 1}", feetPos[i], new Vector3(0.06f, 0.05f, 0.06f), metal, root);
        }

        // Master Collider
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.45f, -0.05f);
        box.size = new Vector3(2.32f, 0.90f, 0.95f);

        SaveAndDestroy(root, $"{PrefabFolder}/ExecutiveSofa.prefab");
    }

    // =========================================================================
    // =========================================================================
    // 4. REALISTIC MOBILE WHITEBOARD (INTERACTIVE & POKEABLE)
    // =========================================================================
    private static void BuildWhiteboardPrefab(Material board, Material frame, Material plastic)
    {
        GameObject root = new GameObject("MobileWhiteboard");

        // 1. Backing Board (Structural thickness)
        CreateBox("BoardBacking", new Vector3(0, 1.55f, 0.005f), new Vector3(1.80f, 1.05f, 0.02f), frame, root);

        // 2. Interactive Whiteboard Canvas Quad (Front-facing drawing surface at local Z = -0.012m)
        GameObject canvasObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
        canvasObj.name = "WhiteboardCanvas";
        canvasObj.transform.SetParent(root.transform);
        canvasObj.transform.localPosition = new Vector3(0, 1.55f, -0.012f);
        canvasObj.transform.localRotation = Quaternion.identity;
        canvasObj.transform.localScale = new Vector3(1.76f, 1.01f, 1f);
        canvasObj.GetComponent<Renderer>().sharedMaterial = board;

        // Ensure MeshCollider exists and is NOT a trigger so pen raycast hits with UV textureCoord
        MeshCollider mc = canvasObj.GetComponent<MeshCollider>();
        if (mc == null) mc = canvasObj.AddComponent<MeshCollider>();
        mc.convex = false;
        mc.isTrigger = false;

        WhiteboardCanvas whiteboardCanvas = canvasObj.AddComponent<WhiteboardCanvas>();

        // 3. Perimeter Frame
        CreateBox("FrameTop", new Vector3(0, 2.09f, 0), new Vector3(1.84f, 0.04f, 0.04f), frame, root);
        CreateBox("FrameBottom", new Vector3(0, 1.01f, 0), new Vector3(1.84f, 0.04f, 0.04f), frame, root);
        CreateBox("FrameLeft", new Vector3(-0.91f, 1.55f, 0), new Vector3(0.04f, 1.12f, 0.04f), frame, root);
        CreateBox("FrameRight", new Vector3(0.91f, 1.55f, 0), new Vector3(0.04f, 1.12f, 0.04f), frame, root);

        // 4. Marker & Eraser Tray (Cradled shelf facing user with solid physics colliders)
        GameObject tray = CreateBox("MarkerTray", new Vector3(0, 0.99f, -0.06f), new Vector3(1.20f, 0.02f, 0.12f), frame, root);
        BoxCollider trayCol = tray.AddComponent<BoxCollider>();
        trayCol.size = Vector3.one;

        GameObject trayLip = CreateBox("MarkerTrayLip", new Vector3(0, 1.005f, -0.118f), new Vector3(1.20f, 0.015f, 0.010f), frame, root);
        BoxCollider lipCol = trayLip.AddComponent<BoxCollider>();
        lipCol.size = Vector3.one;

        // 5. Interactive Pokeable "Clear Board" Button (Red push button on bottom-right frame)
        Material clearBtnMat = LoadOrFallbackMat("ClearButton_Red", new Color(0.85f, 0.18f, 0.18f), 0.2f, 0.6f);
        GameObject btnHousing = CreateBox("ClearButtonHousing", new Vector3(0.72f, 1.01f, -0.025f), new Vector3(0.12f, 0.032f, 0.020f), frame, root);
        GameObject btnPiston = CreateBox("ClearButtonPiston", new Vector3(0.72f, 1.01f, -0.038f), new Vector3(0.09f, 0.024f, 0.012f), clearBtnMat, root);

        BoxCollider btnCol = btnPiston.GetComponent<BoxCollider>();
        if (btnCol != null) btnCol.isTrigger = true;

        WhiteboardClearButton clearBtn = btnPiston.AddComponent<WhiteboardClearButton>();
        clearBtn.targetCanvas = whiteboardCanvas;
        clearBtn.buttonPiston = btnPiston.transform;
        clearBtn.pressedLocalOffset = new Vector3(0, 0, 0.010f);

        // 6. Mobile A-Frame Stand
        float uprightX = 0.94f;
        CreateBox("Upright_Left", new Vector3(-uprightX, 1.05f, 0), new Vector3(0.04f, 1.95f, 0.04f), frame, root);
        CreateBox("Upright_Right", new Vector3(uprightX, 1.05f, 0), new Vector3(0.04f, 1.95f, 0.04f), frame, root);
        CreateBox("Crossbar", new Vector3(0, 0.35f, 0), new Vector3(1.88f, 0.04f, 0.04f), frame, root);

        // Base Outriggers with Caster Wheels
        float[] outriggerX = { -uprightX, uprightX };
        for (int i = 0; i < outriggerX.Length; i++)
        {
            CreateBox($"BaseOutrigger_{i + 1}", new Vector3(outriggerX[i], 0.09f, 0), new Vector3(0.05f, 0.04f, 0.65f), frame, root);
            CreateSphere($"Wheel_Front_{i + 1}", new Vector3(outriggerX[i], 0.04f, 0.28f), new Vector3(0.06f, 0.06f, 0.06f), plastic, root);
            CreateSphere($"Wheel_Back_{i + 1}", new Vector3(outriggerX[i], 0.04f, -0.28f), new Vector3(0.06f, 0.06f, 0.06f), plastic, root);
        }

        SaveAndDestroy(root, $"{PrefabFolder}/MobileWhiteboard.prefab");
    }

    // =========================================================================
    // 5. REALISTIC POTTED OFFICE PLANT
    // =========================================================================
    private static void BuildPlantPrefab(Material pot, Material leaves, Material soil)
    {
        GameObject root = new GameObject("PottedPlant");

        // Ceramic Planter Pot
        CreateCylinder("CeramicPot", new Vector3(0, 0.22f, 0), new Vector3(0.38f, 0.22f, 0.38f), pot, root);

        // Dark Soil Top
        CreateCylinder("DarkSoil", new Vector3(0, 0.43f, 0), new Vector3(0.36f, 0.02f, 0.36f), soil, root);

        // Plant Trunk
        CreateCylinder("PlantTrunk", new Vector3(0, 0.58f, 0), new Vector3(0.05f, 0.16f, 0.05f), soil, root);

        // Foliage Cluster Spheres
        CreateSphere("FoliageCluster_1", new Vector3(0, 0.80f, 0), new Vector3(0.65f, 0.45f, 0.65f), leaves, root);
        CreateSphere("FoliageCluster_2", new Vector3(0.14f, 0.95f, 0.12f), new Vector3(0.50f, 0.38f, 0.50f), leaves, root);
        CreateSphere("FoliageCluster_3", new Vector3(-0.12f, 0.90f, -0.14f), new Vector3(0.48f, 0.36f, 0.48f), leaves, root);
        CreateSphere("FoliageCanopyTop", new Vector3(0, 1.12f, 0), new Vector3(0.40f, 0.32f, 0.40f), leaves, root);

        // Bounding Box Collider
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.65f, 0);
        box.size = new Vector3(0.70f, 1.30f, 0.70f);

        SaveAndDestroy(root, $"{PrefabFolder}/PottedPlant.prefab");
    }

    // =========================================================================
    // HELPER UTILITIES
    // =========================================================================
    private static GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Material mat, GameObject parent)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent.transform);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = Quaternion.identity;

        // Remove child colliders so root BoxCollider governs physics
        Object.DestroyImmediate(obj.GetComponent<Collider>());

        Renderer rend = obj.GetComponent<Renderer>();
        if (rend != null && mat != null) rend.sharedMaterial = mat;

        return obj;
    }

    private static GameObject CreateCylinder(string name, Vector3 pos, Vector3 scale, Material mat, GameObject parent)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent.transform);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = Quaternion.identity;

        Object.DestroyImmediate(obj.GetComponent<Collider>());

        Renderer rend = obj.GetComponent<Renderer>();
        if (rend != null && mat != null) rend.sharedMaterial = mat;

        return obj;
    }

    private static GameObject CreateSphere(string name, Vector3 pos, Vector3 scale, Material mat, GameObject parent)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = name;
        obj.transform.SetParent(parent.transform);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = Quaternion.identity;

        Object.DestroyImmediate(obj.GetComponent<Collider>());

        Renderer rend = obj.GetComponent<Renderer>();
        if (rend != null && mat != null) rend.sharedMaterial = mat;

        return obj;
    }

    private static Material LoadOrFallbackMat(string name, Color color, float metallic, float smoothness)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "GeneratedBoardroom");

            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static void SaveAndDestroy(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }
}

using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.IO;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;

public static class PenPrefabBuilder
{
    private const string PropsFolder = "Assets/Prefabs/Props";
    private const string MaterialsFolder = "Assets/Materials/GeneratedBoardroom";

    [MenuItem("Tools/Meeting Room/Build Marker & Eraser Prefabs")]
    public static void BuildAllProps()
    {
        if (!AssetDatabase.IsValidFolder(PropsFolder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }
            AssetDatabase.CreateFolder("Assets/Prefabs", "Props");
        }

        // Materials
        Material whiteBarrelMat = GetOrCreateMaterial("MarkerBarrel_White", new Color(0.92f, 0.92f, 0.92f), 0.2f, 0.6f);
        Material darkGripMat = GetOrCreateMaterial("MarkerGrip_Dark", new Color(0.18f, 0.18f, 0.18f), 0.1f, 0.4f);
        Material blueInkMat = GetOrCreateMaterial("Marker_Blue", new Color(0.10f, 0.35f, 0.88f), 0.2f, 0.7f);
        Material redInkMat = GetOrCreateMaterial("Marker_Red", new Color(0.85f, 0.15f, 0.15f), 0.2f, 0.7f);
        Material blackInkMat = GetOrCreateMaterial("Marker_Black", new Color(0.08f, 0.08f, 0.08f), 0.3f, 0.7f);
        Material eraserFeltMat = GetOrCreateMaterial("EraserFelt", new Color(0.15f, 0.15f, 0.18f), 0.05f, 0.1f);
        Material eraserBodyMat = GetOrCreateMaterial("EraserBody_Blue", new Color(0.12f, 0.28f, 0.55f), 0.2f, 0.6f);

        // Tablet Materials
        Material chassisMat = GetOrCreateMaterial("TabletChassis", new Color(0.12f, 0.12f, 0.14f), 0.8f, 0.7f);
        Material screenMat = GetOrCreateMaterial("TabletScreen", new Color(0.04f, 0.05f, 0.07f), 0.1f, 0.9f);
        Material btnGreenMat = GetOrCreateMaterial("Btn_Green", new Color(0.15f, 0.65f, 0.25f), 0.2f, 0.6f);
        Material btnRedMat = GetOrCreateMaterial("Btn_Red", new Color(0.75f, 0.15f, 0.15f), 0.2f, 0.6f);
        Material btnBlueMat = GetOrCreateMaterial("Btn_Blue", new Color(0.15f, 0.35f, 0.85f), 0.2f, 0.6f);

        // Build Markers
        BuildMarkerPrefab("BoardroomMarker_Blue", new Color(0.10f, 0.35f, 0.88f, 1f), blueInkMat, whiteBarrelMat, darkGripMat);
        BuildMarkerPrefab("BoardroomMarker_Red", new Color(0.85f, 0.15f, 0.15f, 1f), redInkMat, whiteBarrelMat, darkGripMat);
        BuildMarkerPrefab("BoardroomMarker_Black", new Color(0.10f, 0.10f, 0.10f, 1f), blackInkMat, whiteBarrelMat, darkGripMat);

        // Build Eraser
        BuildEraserPrefab("BoardroomEraser", eraserBodyMat, eraserFeltMat);

        // Build Meeting Management Tablet
        BuildTabletPrefab("MeetingManagementTablet", chassisMat, screenMat, btnGreenMat, btnRedMat, btnBlueMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("🟢 [Agent] Marker, Eraser, & Meeting Tablet prefabs built successfully in Assets/Prefabs/Props/");
    }

    private static void BuildMarkerPrefab(string prefabName, Color inkColor, Material accentMat, Material barrelMat, Material gripMat)
    {
        GameObject root = new GameObject(prefabName);

        // 1. Root Collider (Along Z-Axis for physics bouncing/resting)
        CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
        cap.direction = 2; // Z-Axis
        cap.radius = 0.012f;
        cap.height = 0.14f;
        cap.center = Vector3.zero;

        // Generous trigger volume for seamless Meta hand tracking pinch & palm grab detection
        GameObject grabVol = new GameObject("GrabVolume");
        grabVol.transform.SetParent(root.transform);
        grabVol.transform.localPosition = Vector3.zero;
        grabVol.transform.localRotation = Quaternion.identity;
        BoxCollider grabBox = grabVol.AddComponent<BoxCollider>();
        grabBox.size = new Vector3(0.08f, 0.08f, 0.16f);
        grabBox.isTrigger = true;

        // 2. Rigidbody
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.05f;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // 3. Visual Components (Z-aligned marker)
        // Barrel (Middle cylinder, length ~0.08m)
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "Barrel";
        barrel.transform.SetParent(root.transform);
        barrel.transform.localPosition = new Vector3(0, 0, 0);
        barrel.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        barrel.transform.localScale = new Vector3(0.020f, 0.040f, 0.020f);
        barrel.GetComponent<Renderer>().sharedMaterial = barrelMat;
        Object.DestroyImmediate(barrel.GetComponent<Collider>());

        // Grip Ring near front
        GameObject grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        grip.name = "GripRing";
        grip.transform.SetParent(root.transform);
        grip.transform.localPosition = new Vector3(0, 0, 0.035f);
        grip.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        grip.transform.localScale = new Vector3(0.021f, 0.010f, 0.021f);
        grip.GetComponent<Renderer>().sharedMaterial = gripMat;
        Object.DestroyImmediate(grip.GetComponent<Collider>());

        // Cap at the back
        GameObject capObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        capObj.name = "Cap";
        capObj.transform.SetParent(root.transform);
        capObj.transform.localPosition = new Vector3(0, 0, -0.052f);
        capObj.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        capObj.transform.localScale = new Vector3(0.022f, 0.018f, 0.022f);
        capObj.GetComponent<Renderer>().sharedMaterial = accentMat;
        Object.DestroyImmediate(capObj.GetComponent<Collider>());

        // Color Ring near tip
        GameObject colorRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        colorRing.name = "ColorRing";
        colorRing.transform.SetParent(root.transform);
        colorRing.transform.localPosition = new Vector3(0, 0, 0.048f);
        colorRing.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        colorRing.transform.localScale = new Vector3(0.018f, 0.005f, 0.018f);
        colorRing.GetComponent<Renderer>().sharedMaterial = accentMat;
        Object.DestroyImmediate(colorRing.GetComponent<Collider>());

        // Tapered Tip (Small sphere)
        GameObject tipVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        tipVisual.name = "TipVisual";
        tipVisual.transform.SetParent(root.transform);
        tipVisual.transform.localPosition = new Vector3(0, 0, 0.065f);
        tipVisual.transform.localScale = new Vector3(0.007f, 0.007f, 0.012f);
        tipVisual.GetComponent<Renderer>().sharedMaterial = accentMat;
        Object.DestroyImmediate(tipVisual.GetComponent<Collider>());

        // Writing Tip Transform (Point forward +Z)
        GameObject penTip = new GameObject("PenTip");
        penTip.transform.SetParent(root.transform);
        penTip.transform.localPosition = new Vector3(0, 0, 0.072f);
        penTip.transform.localRotation = Quaternion.identity;

        // 4. Meta Building Block Interaction Components
        Grabbable grabbable = root.AddComponent<Grabbable>();
        grabbable.TransferOnSecondSelection = true;

        GrabFreeTransformer transformer = root.AddComponent<GrabFreeTransformer>();
        grabbable.InjectOptionalOneGrabTransformer(transformer);
        grabbable.InjectOptionalRigidbody(rb);
        grabbable.InjectOptionalTargetTransform(root.transform);

        HandGrabInteractable handGrab = root.AddComponent<HandGrabInteractable>();
        handGrab.InjectRigidbody(rb);
        handGrab.InjectOptionalPointableElement(grabbable);

        GrabInteractable grabInteractable = root.AddComponent<GrabInteractable>();
        grabInteractable.InjectRigidbody(rb);
        grabInteractable.InjectOptionalPointableElement(grabbable);

        // 5. PassableObject (Physics stability, void recovery, doesn't respawn on floor drop)
        PassableObject passable = root.AddComponent<PassableObject>();
        passable.floorY = 0.05f;
        passable.voidThresholdY = -4.0f;
        passable.tableCenter = new Vector3(0, 0.77f, 0.5f);
        passable.targetRenderer = barrel.GetComponent<Renderer>();

        // 6. WhiteboardPen runtime drawing logic
        WhiteboardPen pen = root.AddComponent<WhiteboardPen>();
        pen.inkColor = inkColor;
        pen.inkRadius = 0.006f;
        pen.penTip = penTip.transform;
        pen.rayDistance = 0.025f;

        SaveAndDestroy(root, $"{PropsFolder}/{prefabName}.prefab");
    }

    private static void BuildEraserPrefab(string prefabName, Material bodyMat, Material feltMat)
    {
        GameObject root = new GameObject(prefabName);

        // 1. Root Collider (Physical base)
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(0.12f, 0.038f, 0.065f);
        box.center = Vector3.zero;

        // Generous trigger volume for easy hand tracking pinch and palm grabs
        GameObject grabVol = new GameObject("GrabVolume");
        grabVol.transform.SetParent(root.transform);
        grabVol.transform.localPosition = Vector3.zero;
        grabVol.transform.localRotation = Quaternion.identity;
        BoxCollider grabBox = grabVol.AddComponent<BoxCollider>();
        grabBox.size = new Vector3(0.16f, 0.08f, 0.10f);
        grabBox.isTrigger = true;

        // 2. Rigidbody
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.08f;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // 3. Ergonomic Handle Top
        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        handle.name = "EraserHandle";
        handle.transform.SetParent(root.transform);
        handle.transform.localPosition = new Vector3(0, 0.008f, 0);
        handle.transform.localScale = new Vector3(0.116f, 0.022f, 0.062f);
        handle.GetComponent<Renderer>().sharedMaterial = bodyMat;
        Object.DestroyImmediate(handle.GetComponent<Collider>());

        // 4. Cleaning Felt Bottom
        GameObject felt = GameObject.CreatePrimitive(PrimitiveType.Cube);
        felt.name = "EraserFelt";
        felt.transform.SetParent(root.transform);
        felt.transform.localPosition = new Vector3(0, -0.010f, 0);
        felt.transform.localScale = new Vector3(0.120f, 0.016f, 0.065f);
        felt.GetComponent<Renderer>().sharedMaterial = feltMat;
        Object.DestroyImmediate(felt.GetComponent<Collider>());

        // Contact point for erasing
        GameObject eraserTip = new GameObject("PenTip");
        eraserTip.transform.SetParent(root.transform);
        eraserTip.transform.localPosition = new Vector3(0, -0.019f, 0);
        eraserTip.transform.localRotation = Quaternion.Euler(90f, 0, 0); // Point down towards felt face

        // 5. Meta Building Block Interaction Components
        Grabbable grabbable = root.AddComponent<Grabbable>();
        grabbable.TransferOnSecondSelection = true;

        GrabFreeTransformer transformer = root.AddComponent<GrabFreeTransformer>();
        grabbable.InjectOptionalOneGrabTransformer(transformer);
        grabbable.InjectOptionalRigidbody(rb);
        grabbable.InjectOptionalTargetTransform(root.transform);

        HandGrabInteractable handGrab = root.AddComponent<HandGrabInteractable>();
        handGrab.InjectRigidbody(rb);
        handGrab.InjectOptionalPointableElement(grabbable);

        GrabInteractable grabInteractable = root.AddComponent<GrabInteractable>();
        grabInteractable.InjectRigidbody(rb);
        grabInteractable.InjectOptionalPointableElement(grabbable);

        // 6. PassableObject
        PassableObject passable = root.AddComponent<PassableObject>();
        passable.floorY = 0.05f;
        passable.voidThresholdY = -4.0f;
        passable.tableCenter = new Vector3(0, 0.77f, 0.6f);
        passable.targetRenderer = handle.GetComponent<Renderer>();

        // 7. WhiteboardPen in Eraser mode
        WhiteboardPen pen = root.AddComponent<WhiteboardPen>();
        pen.isEraser = true;
        pen.inkRadius = 0.035f;
        pen.penTip = eraserTip.transform;
        pen.rayDistance = 0.025f;

        SaveAndDestroy(root, $"{PropsFolder}/{prefabName}.prefab");
    }

    private static void BuildTabletPrefab(string prefabName, Material chassisMat, Material screenMat, Material greenMat, Material redMat, Material blueMat)
    {
        GameObject root = new GameObject(prefabName);

        // 1. Root Collider (Physical base)
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(0.32f, 0.016f, 0.22f);
        box.center = Vector3.zero;

        // Generous trigger volume for easy hand tracking grab detection
        GameObject grabVol = new GameObject("GrabVolume");
        grabVol.transform.SetParent(root.transform);
        grabVol.transform.localPosition = Vector3.zero;
        grabVol.transform.localRotation = Quaternion.identity;
        BoxCollider grabBox = grabVol.AddComponent<BoxCollider>();
        grabBox.size = new Vector3(0.36f, 0.08f, 0.26f);
        grabBox.isTrigger = true;

        // 2. Rigidbody
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.5f;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // 3. Chassis (Aluminum unibody)
        GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chassis.name = "Chassis";
        chassis.transform.SetParent(root.transform);
        chassis.transform.localPosition = Vector3.zero;
        chassis.transform.localScale = new Vector3(0.32f, 0.012f, 0.22f);
        chassis.GetComponent<Renderer>().sharedMaterial = chassisMat;
        Object.DestroyImmediate(chassis.GetComponent<Collider>());

        // 4. Glossy Screen Surface
        GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.name = "ScreenGlass";
        screen.transform.SetParent(root.transform);
        screen.transform.localPosition = new Vector3(0, 0.007f, 0.015f);
        screen.transform.localScale = new Vector3(0.30f, 0.002f, 0.17f);
        screen.GetComponent<Renderer>().sharedMaterial = screenMat;
        Object.DestroyImmediate(screen.GetComponent<Collider>());

        // 5. World Space Canvas for Display
        GameObject canvasObj = new GameObject("ScreenCanvas");
        canvasObj.transform.SetParent(root.transform);
        canvasObj.transform.localPosition = new Vector3(0, 0.009f, 0.015f);
        canvasObj.transform.localRotation = Quaternion.Euler(90f, 0, 0); // Face upwards
        canvasObj.transform.localScale = Vector3.one * 0.0005f;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = canvasObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(580f, 320f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Header Text
        GameObject headerObj = new GameObject("HeaderText");
        headerObj.transform.SetParent(canvasObj.transform);
        headerObj.transform.localPosition = new Vector3(0, 130f, 0);
        headerObj.transform.localRotation = Quaternion.identity;
        headerObj.transform.localScale = Vector3.one;
        Text headerTxt = headerObj.AddComponent<Text>();
        headerTxt.font = font;
        headerTxt.fontSize = 24;
        headerTxt.fontStyle = FontStyle.Bold;
        headerTxt.alignment = TextAnchor.MiddleCenter;
        headerTxt.color = new Color(0.95f, 0.95f, 0.95f);
        headerTxt.text = "Boardroom Alpha (Invite-Only)";
        RectTransform hrt = headerObj.GetComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(560f, 35f);

        // Session Info Text
        GameObject infoObj = new GameObject("SessionInfoText");
        infoObj.transform.SetParent(canvasObj.transform);
        infoObj.transform.localPosition = new Vector3(0, 95f, 0);
        infoObj.transform.localRotation = Quaternion.identity;
        infoObj.transform.localScale = Vector3.one;
        Text infoTxt = infoObj.AddComponent<Text>();
        infoTxt.font = font;
        infoTxt.fontSize = 17;
        infoTxt.alignment = TextAnchor.MiddleCenter;
        infoTxt.color = new Color(0.7f, 0.85f, 1.0f);
        infoTxt.text = "Invite Token: MRQ-7842 | Status: ACTIVE";
        RectTransform irt = infoObj.GetComponent<RectTransform>();
        irt.sizeDelta = new Vector2(560f, 30f);

        // Attendees List Text
        GameObject listObj = new GameObject("AttendeesListText");
        listObj.transform.SetParent(canvasObj.transform);
        listObj.transform.localPosition = new Vector3(0, -10f, 0);
        listObj.transform.localRotation = Quaternion.identity;
        listObj.transform.localScale = Vector3.one;
        Text listTxt = listObj.AddComponent<Text>();
        listTxt.font = font;
        listTxt.fontSize = 17;
        listTxt.alignment = TextAnchor.UpperLeft;
        listTxt.color = Color.white;
        listTxt.lineSpacing = 1.25f;
        listTxt.text = "Connected Attendees:\n1. [HOST] Host (You) (Head of Table)\n2. [GUEST] Participant_02 (Chair L1)\n3. [GUEST] Participant_03 (Chair R1)";
        RectTransform lrt = listObj.GetComponent<RectTransform>();
        lrt.sizeDelta = new Vector2(540f, 160f);

        // 6. Interactive 3D Moderation Buttons at bottom of tablet (Z = -0.082m)
        MeetingTabletUI tabletUI = root.AddComponent<MeetingTabletUI>();
        tabletUI.headerText = headerTxt;
        tabletUI.sessionInfoText = infoTxt;
        tabletUI.attendeesListText = listTxt;

        // Button 1: Invite Guest (+ green)
        CreateTabletButton("Btn_Invite", new Vector3(0.095f, 0.009f, -0.082f), new Vector3(0.085f, 0.008f, 0.030f), greenMat, "Invite Guest", font, MeetingTabletButton.TabletButtonAction.InviteGuest, tabletUI, root);

        // Button 2: Remove Guest (- red)
        CreateTabletButton("Btn_Remove", new Vector3(-0.095f, 0.009f, -0.082f), new Vector3(0.085f, 0.008f, 0.030f), redMat, "Kick Guest", font, MeetingTabletButton.TabletButtonAction.RemoveGuest, tabletUI, root);

        // Button 3: Lock/Unlock Room (blue)
        CreateTabletButton("Btn_Lock", new Vector3(0f, 0.009f, -0.082f), new Vector3(0.075f, 0.008f, 0.030f), blueMat, "Lock Room", font, MeetingTabletButton.TabletButtonAction.ToggleLock, tabletUI, root);

        // 7. Meta Building Block Interaction Components
        Grabbable grabbable = root.AddComponent<Grabbable>();
        grabbable.TransferOnSecondSelection = true;

        GrabFreeTransformer transformer = root.AddComponent<GrabFreeTransformer>();
        grabbable.InjectOptionalOneGrabTransformer(transformer);
        grabbable.InjectOptionalRigidbody(rb);
        grabbable.InjectOptionalTargetTransform(root.transform);

        HandGrabInteractable handGrab = root.AddComponent<HandGrabInteractable>();
        handGrab.InjectRigidbody(rb);
        handGrab.InjectOptionalPointableElement(grabbable);

        GrabInteractable grabInteractable = root.AddComponent<GrabInteractable>();
        grabInteractable.InjectRigidbody(rb);
        grabInteractable.InjectOptionalPointableElement(grabbable);

        // 8. PassableObject
        PassableObject passable = root.AddComponent<PassableObject>();
        passable.floorY = 0.05f;
        passable.voidThresholdY = -4.0f;
        passable.tableCenter = new Vector3(0, 0.77f, -0.6f);
        passable.targetRenderer = chassis.GetComponent<Renderer>();

        SaveAndDestroy(root, $"{PropsFolder}/{prefabName}.prefab");
    }

    private static void CreateTabletButton(string name, Vector3 pos, Vector3 size, Material mat, string label, Font font, MeetingTabletButton.TabletButtonAction action, MeetingTabletUI tabletUI, GameObject parent)
    {
        GameObject btnObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        btnObj.name = name;
        btnObj.transform.SetParent(parent.transform);
        btnObj.transform.localPosition = pos;
        btnObj.transform.localScale = size;
        btnObj.transform.localRotation = Quaternion.identity;
        btnObj.GetComponent<Renderer>().sharedMaterial = mat;

        BoxCollider col = btnObj.GetComponent<BoxCollider>();
        col.isTrigger = true;

        MeetingTabletButton btn = btnObj.AddComponent<MeetingTabletButton>();
        btn.actionType = action;
        btn.targetTabletUI = tabletUI;
        btn.buttonVisual = btnObj.transform;
        btn.pressOffset = new Vector3(0, -0.004f, 0);

        // Label on top of button
        GameObject labelCanvas = new GameObject("LabelCanvas");
        labelCanvas.transform.SetParent(btnObj.transform);
        labelCanvas.transform.localPosition = new Vector3(0, 0.55f, 0);
        labelCanvas.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        labelCanvas.transform.localScale = Vector3.one * 0.002f;

        Canvas c = labelCanvas.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        RectTransform rt = labelCanvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400f, 150f);

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(labelCanvas.transform);
        txtObj.transform.localPosition = Vector3.zero;
        txtObj.transform.localRotation = Quaternion.identity;
        txtObj.transform.localScale = Vector3.one;
        Text t = txtObj.AddComponent<Text>();
        t.font = font;
        t.fontSize = 42;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.text = label;
        RectTransform trt = txtObj.GetComponent<RectTransform>();
        trt.sizeDelta = new Vector2(400f, 150f);

        if (action == MeetingTabletButton.TabletButtonAction.ToggleLock && tabletUI != null)
        {
            tabletUI.lockButtonText = t;
        }
    }

    private static Material GetOrCreateMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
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

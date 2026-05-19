// Flappy Falcon - Author: Abdulrahman Alkholaifi
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click scene builder: creates the camera, EventSystem, Canvas with start/game-over/HUD panels,
/// falcon (Rigidbody2D + collider + AudioSource + FalconController), bounds, obstacle prefab, and the
/// ObstacleSpawner. Wires all UI button OnClick events to the GameManager methods using
/// UnityEventTools.AddPersistentListener so they survive scene save.
/// </summary>
public static class AutoGameBuilder
{
    private const string SpriteFolder = "Assets/Sprites";
    private const string PrefabFolder = "Assets/Prefabs";
    private const int    PixelsPerUnit = 100;

    [MenuItem("Tools/Build Flappy Game")]
    public static void BuildGame()
    {
        if (!EditorUtility.DisplayDialog(
                "Build Flappy Falcon",
                "This will populate the CURRENT scene with all gameplay objects (camera, canvas, falcon, spawner). " +
                "Existing objects will not be deleted. Continue?",
                "Build", "Cancel"))
            return;

        EnsureFolder(SpriteFolder);
        EnsureFolder(PrefabFolder);

        // Generate sprites once and save as assets so references persist across reloads
        Sprite falconSprite   = GetOrCreateCircleSprite("FalconSprite",   128, new Color(1.00f, 0.55f, 0.10f));
        Sprite seaweedSprite  = GetOrCreateRectSprite  ("SeaweedSprite",   80, 320, new Color(0.10f, 0.55f, 0.20f));
        Sprite groundSprite   = GetOrCreateRectSprite  ("GroundSprite",   320, 32,  new Color(0.65f, 0.45f, 0.20f));
        Sprite buttonSprite   = GetOrCreateRectSprite  ("ButtonSprite",   240, 80,  new Color(1.00f, 0.85f, 0.30f));
        Sprite panelSprite    = GetOrCreateRectSprite  ("PanelSprite",    32,  32,  new Color(0.05f, 0.20f, 0.40f));

        // ---------- Camera ----------
        Camera cam = Camera.main;
        if (cam == null)
        {
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            cam = camGO.AddComponent<Camera>();
            camGO.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.20f, 0.62f, 0.85f); // ocean blue
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        // ---------- EventSystem ----------
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // ---------- Canvas ----------
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // ---------- Start Menu ----------
        var startPanel = CreatePanel(canvasGO.transform, "StartMenuPanel", panelSprite, new Color(0.05f, 0.20f, 0.40f, 0.92f));
        CreateText(startPanel.transform, "TitleText",   "Flappy Falcon",        80,  new Vector2(0,  300), new Vector2(1200, 160));
        CreateImageNode(startPanel.transform, "FalconIcon", falconSprite, new Vector2(0, 100), new Vector2(180, 180));
        var easyBtn = CreateButton(startPanel.transform, "EasyButton", "Easy",  buttonSprite, new Vector2(-200, -120));
        var hardBtn = CreateButton(startPanel.transform, "HardButton", "Hard",  buttonSprite, new Vector2( 200, -120));
        var playBtn = CreateButton(startPanel.transform, "PlayButton", "PLAY",  buttonSprite, new Vector2(   0, -260), new Vector2(280, 90));

        // ---------- Game Over ----------
        var overPanel = CreatePanel(canvasGO.transform, "GameOverPanel", panelSprite, new Color(0f, 0f, 0f, 0.75f));
        CreateText(overPanel.transform, "GameOverText", "GAME OVER", 90, new Vector2(0, 80), new Vector2(1200, 180));
        var restartBtn = CreateButton(overPanel.transform, "RestartButton", "Restart", buttonSprite, new Vector2(0, -100));
        overPanel.SetActive(false);

        // ---------- HUD ----------
        var hud = new GameObject("HUD", typeof(RectTransform));
        hud.transform.SetParent(canvasGO.transform, false);
        StretchFull(hud.GetComponent<RectTransform>());
        var levelLabel = CreateText(hud.transform, "LevelLabel", "Level: Easy", 36,
                                    new Vector2(20, -20), new Vector2(420, 60),
                                    TextAnchor.UpperLeft,
                                    new Vector2(0, 1), new Vector2(0, 1));
        hud.SetActive(false);

        // ---------- Falcon ----------
        var falcon = new GameObject("Falcon");
        falcon.transform.position = new Vector3(-3f, 0f, 0f);
        var falconSR = falcon.AddComponent<SpriteRenderer>();
        falconSR.sprite = falconSprite;
        falconSR.sortingOrder = 5;
        falcon.AddComponent<BoxCollider2D>();
        var falconRB = falcon.AddComponent<Rigidbody2D>();
        falconRB.gravityScale = 1.5f;
        falconRB.constraints = RigidbodyConstraints2D.FreezePositionX;
        falconRB.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        falcon.AddComponent<AudioSource>();
        falcon.AddComponent<FalconController>();
        falcon.SetActive(false);

        // ---------- Obstacle prefab ----------
        var prefabSrc = new GameObject("Obstacle");
        var obsSR = prefabSrc.AddComponent<SpriteRenderer>();
        obsSR.sprite = seaweedSprite;
        obsSR.sortingOrder = 3;
        prefabSrc.AddComponent<BoxCollider2D>();

        string prefabPath = $"{PrefabFolder}/Obstacle.prefab";
        GameObject obstaclePrefab = PrefabUtility.SaveAsPrefabAsset(prefabSrc, prefabPath);
        Object.DestroyImmediate(prefabSrc);

        // ---------- Spawner ----------
        var spawnerGO = new GameObject("ObstacleSpawner");
        var spawner = spawnerGO.AddComponent<ObstacleSpawner>();
        spawner.obstaclePrefab = obstaclePrefab;
        spawnerGO.SetActive(false);

        // ---------- Boundaries (ground + ceiling) ----------
        CreateBoundary("Ground",  new Vector3(0f, -4.7f, 0f), new Vector2(20f, 0.6f), groundSprite);
        CreateBoundary("Ceiling", new Vector3(0f,  4.7f, 0f), new Vector2(20f, 0.6f), groundSprite);

        // ---------- Game Manager ----------
        var gmGO = new GameObject("GameManager");
        var gm = gmGO.AddComponent<GameManager>();
        gm.startMenuPanel = startPanel;
        gm.gameOverPanel  = overPanel;
        gm.hud            = hud;
        gm.levelLabel     = levelLabel;
        gm.falcon         = falcon;
        gm.spawner        = spawner;

        // ---------- Wire button events (persistent) ----------
        AddClick(easyBtn,   gm, nameof(GameManager.SetEasy));
        AddClick(hardBtn,   gm, nameof(GameManager.SetHard));
        AddClick(playBtn,   gm, nameof(GameManager.StartGame));
        AddClick(restartBtn,gm, nameof(GameManager.RestartGame));

        // ---------- Save ----------
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Done",
            "Flappy Falcon scene built.\n\n" +
            "1) Press Ctrl+S to save the scene.\n" +
            "2) (Optional) Drag a collision .wav into the Falcon > FalconController > Collision Sound slot.\n" +
            "3) Press Play.",
            "OK");
    }

    // =====================================================================
    //  Helpers
    // =====================================================================

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parts = path.Split('/');
        string parent = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string sub = parent + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(sub))
                AssetDatabase.CreateFolder(parent, parts[i]);
            parent = sub;
        }
    }

    static GameObject CreatePanel(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        StretchFull(go.GetComponent<RectTransform>());
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = Image.Type.Sliced;
        return go;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text CreateText(Transform parent, string name, string content, int size,
                           Vector2 anchoredPos, Vector2 sizeDelta,
                           TextAnchor align = TextAnchor.MiddleCenter,
                           Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        if (anchorMin.HasValue && anchorMax.HasValue)
        {
            rt.anchorMin = anchorMin.Value;
            rt.anchorMax = anchorMax.Value;
            rt.pivot = new Vector2(anchorMin.Value.x, anchorMax.Value.y);
        }
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        var t = go.AddComponent<Text>();
        t.text = content;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.font = LoadDefaultFont();
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static Image CreateImageNode(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        return img;
    }

    static Button CreateButton(Transform parent, string name, string label, Sprite sprite, Vector2 pos, Vector2? size = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size ?? new Vector2(180, 70);

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        // Label child
        var txtGO = new GameObject("Text", typeof(RectTransform));
        txtGO.transform.SetParent(go.transform, false);
        StretchFull(txtGO.GetComponent<RectTransform>());
        var t = txtGO.AddComponent<Text>();
        t.text = label;
        t.alignment = TextAnchor.MiddleCenter;
        t.fontSize = 32;
        t.color = new Color(0.1f, 0.1f, 0.1f);
        t.font = LoadDefaultFont();

        return btn;
    }

    static void CreateBoundary(string name, Vector3 pos, Vector2 size, Sprite sprite)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = size;
        sr.sortingOrder = 1;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = size;
    }

    /// <summary>
    /// Wire an OnClick to a parameterless method on the target component, persistently
    /// (saved with the scene). Uses runtime UnityAction reflection via GetType().GetMethod.
    /// </summary>
    static void AddClick(Button btn, GameManager target, string methodName)
    {
        var method = typeof(GameManager).GetMethod(methodName);
        if (method == null)
        {
            Debug.LogError($"[AutoGameBuilder] GameManager has no method '{methodName}'");
            return;
        }
        var action = (UnityAction)System.Delegate.CreateDelegate(typeof(UnityAction), target, method);
        UnityEventTools.AddPersistentListener(btn.onClick, action);
    }

    static Font LoadDefaultFont()
    {
        // Unity 2022+ uses LegacyRuntime.ttf, older versions used Arial.ttf.
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    // ---- Procedural sprite generation (saved as PNG assets so references survive) ----

    static Sprite GetOrCreateCircleSprite(string assetName, int size, Color color)
    {
        string path = $"{SpriteFolder}/{assetName}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var clear = new Color(0, 0, 0, 0);
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        float r = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) <= r ? color : clear);
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        ConfigureSpriteImporter(path);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite GetOrCreateRectSprite(string assetName, int w, int h, Color color)
    {
        string path = $"{SpriteFolder}/{assetName}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = color;
        tex.SetPixels(px);
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        ConfigureSpriteImporter(path);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void ConfigureSpriteImporter(string path)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = PixelsPerUnit;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();
    }
}
#endif

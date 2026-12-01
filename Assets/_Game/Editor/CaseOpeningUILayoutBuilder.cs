using CaseOpening.Core;
using CaseOpening.Data;
using CaseOpening.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Builds the whole case-opening UI hierarchy and wires every reference.
// Every element uses a fixed reference size centered on the canvas (Canvas Scaler = Expand,
// 1920x1080), so nothing is stretched on 20:9, 16:9 or 4:3.
public static class CaseOpeningUILayoutBuilder
{
    private const string SpriteFolder = "Assets/_Game/Art/Sprites/";
    private const string PrefabFolder = "Assets/_Game/Prefabs";
    private const string CardPrefabPath = PrefabFolder + "/ui_card_item.prefab";
    private const string FontPath = "Assets/_Game/Fonts/cs_regular SDF.asset";

    private static readonly Color Gold = new Color(1f, 0.82f, 0.25f, 1f);
    private static TMP_FontAsset font;

    [MenuItem("Tools/Case Opening/Create UI Layout (needs generated content)")]
    public static void CreateUILayout()
    {
        CaseData caseData = AssetDatabase.LoadAssetAtPath<CaseData>(CaseOpeningProjectSetup.CasePath);
        RarityStyleData styles = AssetDatabase.LoadAssetAtPath<RarityStyleData>(CaseOpeningProjectSetup.RarityPath);
        AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(CaseOpeningProjectSetup.AudioPath);
        if (caseData == null || styles == null)
        {
            Debug.LogError("Run Tools/Case Opening/Setup Everything first.");
            return;
        }
        Build(caseData, styles, library);
    }

    public static void Build(CaseData caseData, RarityStyleData styles, AudioLibrary library)
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        PrepareSprites();
        EnsureFolder(PrefabFolder);

        // ---- Canvas ----
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
        }
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        for (int i = canvas.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(canvas.transform.GetChild(i).gameObject);
        foreach (var old in canvas.GetComponents<CaseOpeningController>()) Object.DestroyImmediate(old);
        foreach (var old in canvas.GetComponents<AudioService>()) Object.DestroyImmediate(old);

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();

        EnsureEventSystem();
        Transform root = canvas.transform;

        // ---- Background ----
        MakeImage(root, "ui_image_background", LoadSprite("ui_bg_case_vault"), Color.white, stretch: true);

        // ---- Main group (screen-shake target) ----
        RectTransform main = MakeRect(root, "ui_group_main");
        Stretch(main);

        // Chest
        RectTransform caseGroupRect = MakeRect(main, "ui_group_case");
        Center(caseGroupRect, new Vector2(760f, 800f), new Vector2(0f, 70f));
        CanvasGroup caseGroup = caseGroupRect.gameObject.AddComponent<CanvasGroup>();
        caseGroup.blocksRaycasts = false;

        RectTransform caseEffects = MakeRect(caseGroupRect, "ui_effects_case");
        Center(caseEffects, new Vector2(700f, 700f), new Vector2(0f, 40f));
        Image caseGlow = MakeImage(caseEffects, "ui_image_case_glow", LoadSprite("star_glow_alpha"), Gold, preserve: true);
        Center(caseGlow.rectTransform, new Vector2(900f, 900f), Vector2.zero);
        Image caseImage = MakeImage(caseEffects, "ui_image_case", LoadSprite("UI_icon_chest_gold_nolight"), Color.white, preserve: true);
        Center(caseImage.rectTransform, new Vector2(560f, 560f), Vector2.zero);
        TextMeshProUGUI caseName = MakeText(caseGroupRect, "ui_text_case_name_value", "CASE", 56, Color.white);
        Center(caseName.rectTransform, new Vector2(760f, 90f), new Vector2(0f, -350f));

        // Roulette
        RectTransform rouletteGroupRect = MakeRect(main, "ui_group_roulette");
        rouletteGroupRect.anchorMin = new Vector2(0.03f, 0.5f);
        rouletteGroupRect.anchorMax = new Vector2(0.97f, 0.5f);
        rouletteGroupRect.pivot = new Vector2(0.5f, 0.5f);
        rouletteGroupRect.sizeDelta = new Vector2(0f, 460f);
        rouletteGroupRect.anchoredPosition = new Vector2(0f, 70f);
        CanvasGroup rouletteGroup = rouletteGroupRect.gameObject.AddComponent<CanvasGroup>();
        rouletteGroup.alpha = 0f;
        rouletteGroup.blocksRaycasts = false;

        Image frame = MakeImage(rouletteGroupRect, "ui_image_roulette_frame", LoadSprite("ui_card_panel_zone_bg"), new Color(0.1f, 0.11f, 0.16f, 1f), sliced: true, stretch: true);
        RectTransform viewport = MakeRect(rouletteGroupRect, "ui_viewport_roulette");
        Stretch(viewport, 10f, 10f, -10f, -10f);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = MakeRect(viewport, "ui_content_roulette");
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.sizeDelta = new Vector2(1000f, 0f);

        Image indicator = MakeImage(rouletteGroupRect, "ui_image_roulette_indicator", null, Gold);
        indicator.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        indicator.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        indicator.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        indicator.rectTransform.sizeDelta = new Vector2(6f, 60f);
        indicator.rectTransform.anchoredPosition = Vector2.zero;

        // Buttons
        Button openButton = MakeButton(main, "ui_button_open", "OPEN CASE", "UI_button_orange_standard", new Vector2(560f, 150f), new Vector2(0f, -400f));
        Button skipButton = MakeButton(main, "ui_button_skip", "SKIP", "UI_button_grey_standard", new Vector2(360f, 110f), new Vector2(0f, -400f));

        // ---- Flash overlay ----
        Image flash = MakeImage(root, "ui_image_flash", null, new Color(1f, 1f, 1f, 0f), stretch: true);

        // ---- Result panel ----
        RectTransform resultRect = MakeRect(root, "ui_panel_result");
        Stretch(resultRect);
        CanvasGroup resultGroup = resultRect.gameObject.AddComponent<CanvasGroup>();
        resultGroup.alpha = 0f;
        resultGroup.interactable = false;
        resultGroup.blocksRaycasts = false;

        Image dim = MakeImage(resultRect, "ui_image_result_dim", null, new Color(0.01f, 0.015f, 0.03f, 0.9f), stretch: true);
        dim.raycastTarget = true; // blocks clicks to the screen behind the panel

        RectTransform resultContent = MakeRect(resultRect, "ui_content_result");
        Center(resultContent, new Vector2(1500f, 1000f), Vector2.zero);
        Image resultGlow = MakeImage(resultContent, "ui_image_result_glow", LoadSprite("star_glow_alpha"), Gold, preserve: true);
        Center(resultGlow.rectTransform, new Vector2(900f, 900f), new Vector2(0f, 130f));
        TextMeshProUGUI resultTitle = MakeText(resultContent, "ui_text_result_title", "YOU RECEIVED", 54, Color.white);
        Center(resultTitle.rectTransform, new Vector2(900f, 80f), new Vector2(0f, 400f));
        Image resultItem = MakeImage(resultContent, "ui_image_item_value", null, Color.white, preserve: true);
        Center(resultItem.rectTransform, new Vector2(480f, 320f), new Vector2(0f, 130f)); // same center as the glow
        TextMeshProUGUI itemName = MakeText(resultContent, "ui_text_item_name_value", "ITEM NAME", 64, Color.white);
        Center(itemName.rectTransform, new Vector2(1100f, 90f), new Vector2(0f, -85f));
        TextMeshProUGUI itemRarity = MakeText(resultContent, "ui_text_item_rarity_value", "RARITY", 44, Color.white);
        Center(itemRarity.rectTransform, new Vector2(800f, 64f), new Vector2(0f, -160f));
        TextMeshProUGUI itemPrice = MakeText(resultContent, "ui_text_item_price_value", "0.00 $", 48, Gold);
        Center(itemPrice.rectTransform, new Vector2(800f, 64f), new Vector2(0f, -222f));
        Button againButton = MakeButton(resultContent, "ui_button_again", "AGAIN", "UI_button_orange_standard", new Vector2(460f, 135f), new Vector2(-270f, -340f));
        Button backButton = MakeButton(resultContent, "ui_button_back", "BACK", "UI_button_grey_standard", new Vector2(460f, 135f), new Vector2(270f, -340f));

        // ---- Roulette card prefab ----
        ItemCardUI cardPrefab = CreateCardPrefab();

        // ---- Components + wiring ----
        var effects = main.gameObject.AddComponent<CaseOpenEffects>();
        Wire(effects, ("caseGroup", caseGroup), ("rouletteGroup", rouletteGroup), ("caseVisual", caseEffects),
            ("caseGlow", caseGlow), ("flashImage", flash), ("shakeTarget", main));

        // 3D chest (falls back to the flat image when the scene has no CaseRoot).
        GameObject case3DRoot = GameObject.Find("CaseRoot");
        if (case3DRoot != null)
        {
            var case3D = caseEffects.gameObject.AddComponent<Case3DView>();
            Wire(case3D, ("caseRoot", case3DRoot.transform), ("lid", case3DRoot.transform.Find("Case_Top")),
                ("latch", case3DRoot.transform.Find("Fastener")),
                ("flatImage", caseImage));
        }

        var roulette = rouletteGroupRect.gameObject.AddComponent<RouletteController>();
        Wire(roulette, ("content", content), ("itemCardPrefab", cardPrefab), ("viewport", viewport));

        var resultPanel = resultRect.gameObject.AddComponent<ResultPanelUI>();
        Wire(resultPanel, ("panelGroup", resultGroup), ("animatedContent", resultContent), ("itemImage", resultItem),
            ("glowImage", resultGlow), ("itemName_value", itemName), ("itemRarity_value", itemRarity),
            ("itemPrice_value", itemPrice), ("againButton", againButton), ("backButton", backButton));

        var audioService = canvas.gameObject.AddComponent<AudioService>();
        Wire(audioService, ("library", library));

        var controller = canvas.gameObject.AddComponent<CaseOpeningController>();
        Wire(controller, ("caseData", caseData), ("rarityStyles", styles), ("rouletteController", roulette),
            ("resultPanel", resultPanel), ("effects", effects), ("audioService", audioService),
            ("openButton", openButton), ("skipButton", skipButton), ("caseName_value", caseName), ("caseImage", caseImage));

        // Make sure the sorting is right: flash above main, result above flash.
        flash.transform.SetSiblingIndex(main.GetSiblingIndex() + 1);
        resultRect.SetAsLastSibling();

        EditorUtility.SetDirty(canvas.gameObject);
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path))
        {
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene.path, true) };
        }
        Debug.Log("Case Opening UI built and wired.");
    }

    // ------------------------------------------------------------------ prefab

    private static ItemCardUI CreateCardPrefab()
    {
        var cardObject = new GameObject("ui_card_item", typeof(RectTransform));
        var cardRect = (RectTransform)cardObject.transform;
        cardRect.sizeDelta = new Vector2(300f, 340f);

        Image bg = MakeImage(cardRect, "ui_image_card_bg", LoadSprite("ui_card_panel_zone_bg"), new Color(0.16f, 0.18f, 0.24f, 1f), sliced: true, stretch: true);
        bg.maskable = true;
        Image icon = MakeImage(cardRect, "ui_image_item_value", null, Color.white, preserve: true);
        Anchor(icon.rectTransform, 0.08f, 0.27f, 0.92f, 0.93f);
        icon.maskable = true;
        Image bar = MakeImage(cardRect, "ui_image_rarity_value", null, Color.white);
        Anchor(bar.rectTransform, 0f, 0f, 1f, 0.07f);
        bar.maskable = true;
        TextMeshProUGUI label = MakeText(cardRect, "ui_text_item_name_value", "ITEM", 38, Color.white);
        Anchor(label.rectTransform, 0.04f, 0.09f, 0.96f, 0.26f);
        label.maskable = true;

        var card = cardObject.AddComponent<ItemCardUI>();
        Wire(card, ("itemImage", icon), ("rarityBar", bar), ("itemName_value", label));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(cardObject, CardPrefabPath);
        Object.DestroyImmediate(cardObject);
        return prefab.GetComponent<ItemCardUI>();
    }

    // ------------------------------------------------------------------ helpers

    private static void Wire(Object target, params (string field, Object value)[] fields)
    {
        var so = new SerializedObject(target);
        foreach ((string field, Object value) pair in fields)
        {
            SerializedProperty property = so.FindProperty(pair.field);
            if (property == null) { Debug.LogWarning("Field '" + pair.field + "' not found on " + target.GetType().Name); continue; }
            property.objectReferenceValue = pair.value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform MakeRect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image MakeImage(Transform parent, string name, Sprite sprite, Color color,
        bool sliced = false, bool preserve = false, bool stretch = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = sliced && sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.preserveAspect = preserve;
        image.raycastTarget = false;   // only buttons / the result dim enable this
        image.maskable = false;        // only roulette cards need this
        if (stretch) Stretch(image.rectTransform);
        return image;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, string value, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = size * 0.4f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        text.maskable = false;
        Stretch(text.rectTransform);
        return text;
    }

    private static Button MakeButton(Transform parent, string name, string label, string spriteName, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Center((RectTransform)go.transform, size, position);

        // Root image is an invisible raycast target; the visual child is what animates.
        var rootImage = go.GetComponent<Image>();
        rootImage.color = new Color(1f, 1f, 1f, 0f);
        rootImage.raycastTarget = true;
        rootImage.maskable = false;

        var button = go.GetComponent<Button>();
        button.targetGraphic = rootImage;
        button.transition = Selectable.Transition.None;

        Image visual = MakeImage(go.transform, name + "_visual", LoadSprite(spriteName), Color.white, sliced: true, stretch: true);
        TextMeshProUGUI text = MakeText(visual.transform, name + "_value", label, size.y * 0.36f, Color.white);

        var feedback = go.AddComponent<ButtonFeedback>();
        Wire(feedback, ("target", visual.rectTransform));
        return button;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
    }

    private static void Center(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void Anchor(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ------------------------------------------------------------------ sprites

    private static readonly string[] SlicedSprites =
        { "UI_button_orange_standard", "UI_button_grey_standard", "ui_card_panel_zone_bg" };

    public static string SpritePath(string name) => SpriteFolder + name + ".png";

    public static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath(name));

    // Makes sure a texture is imported as a Sprite (the project's PNGs are Default type).
    public static void EnsureSprite(string name, bool sliced)
    {
        string path = SpritePath(name);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            changed = true;
        }

        if (sliced && importer.spriteBorder == Vector4.zero)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null)
            {
                float b = Mathf.Round(Mathf.Min(texture.width, texture.height) * 0.28f);
                importer.spriteBorder = new Vector4(b, b, b, b);
                changed = true;
            }
        }

        if (changed) importer.SaveAndReimport();
    }

    private static void PrepareSprites()
    {
        foreach (string name in new[] { "star_glow_alpha", "UI_icon_chest_gold_nolight", "ui_bg_case_vault" })
            EnsureSprite(name, false);
        foreach (string name in SlicedSprites)
            EnsureSprite(name, true);
        AssetDatabase.Refresh();
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}

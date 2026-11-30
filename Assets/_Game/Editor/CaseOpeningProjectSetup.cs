using System.IO;
using System.Linq;
using CaseOpening.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One-click project setup: content assets, UI scene, Android settings.
public static class CaseOpeningProjectSetup
{
    public const string DataFolder = "Assets/_Game/Data";
    public const string RarityPath = DataFolder + "/RarityStyles.asset";
    public const string AudioPath = DataFolder + "/AudioLibrary.asset";
    public const string CasePath = DataFolder + "/Cases/GloveCase.asset";
    private const string ItemFolder = DataFolder + "/Items";
    private const string SfxFolder = "Assets/_Game/Audio/SFX/";

    private struct ItemDef
    {
        public string Sprite, Name;
        public ItemRarity Rarity;
        public float Value;
        public ItemDef(string sprite, string name, ItemRarity rarity, float value)
        { Sprite = sprite; Name = name; Rarity = rarity; Value = value; }
    }

    // Real CS-style odds per rarity, split evenly across the items of that rarity.
    private static readonly (ItemRarity rarity, float chance)[] Chances =
    {
        (ItemRarity.MilSpec, 79.92f), (ItemRarity.Restricted, 15.98f), (ItemRarity.Classified, 3.2f),
        (ItemRarity.Covert, 0.64f), (ItemRarity.Extraordinary, 0.26f)
    };

    private static readonly ItemDef[] Items =
    {
        new ItemDef("ui_icon_render_cons_grenade_m26", "M26 Grenade", ItemRarity.MilSpec, 0.45f),
        new ItemDef("ui_icon_render_cons_grenade_m67", "M67 Grenade", ItemRarity.MilSpec, 0.60f),
        new ItemDef("ui_icon_render_t_cons_molotov", "Molotov", ItemRarity.MilSpec, 0.85f),
        new ItemDef("ui_icon_render_cons_healthshot_2_regenerator", "Regenerator Shot", ItemRarity.MilSpec, 1.10f),
        new ItemDef("ui_icon_render_cons_healthshot_2_neurostim", "Neurostim Shot", ItemRarity.MilSpec, 1.35f),
        new ItemDef("UI_Icon_Renders_tier1_shotgun", "Street Shotgun", ItemRarity.MilSpec, 1.90f),
        new ItemDef("UI_Icon_Renders_tier2_rifle", "Tactical Rifle", ItemRarity.Restricted, 4.20f),
        new ItemDef("UI_Icon_Renders_tier3_smg", "Stealth SMG", ItemRarity.Restricted, 5.60f),
        new ItemDef("ui_icon_baseball_cap_easter", "Easter Cap", ItemRarity.Restricted, 7.30f),
        new ItemDef("UI_Icon_Renders_tier3_shotgun", "Elite Shotgun", ItemRarity.Classified, 16.50f),
        new ItemDef("ui_icon_aviator_glasses_easter", "Aviator Glasses", ItemRarity.Classified, 22.00f),
        new ItemDef("ui_icon_helmet_pumpkin", "Pumpkin Helmet", ItemRarity.Classified, 28.40f),
        new ItemDef("UI_Icon_Renders_tier3_sniper", "Elite Sniper", ItemRarity.Covert, 96.00f),
        new ItemDef("UI_Icon_Renders_tier2_mle", "Combat Blade", ItemRarity.Covert, 124.50f),
        new ItemDef("ui_icon_mle_bayonet_summer_vice", "Bayonet | Summer Vice", ItemRarity.Extraordinary, 540.00f),
        new ItemDef("ui_icon_mle_bayonet_easter_time", "Bayonet | Easter Time", ItemRarity.Extraordinary, 880.00f),
    };

    [MenuItem("Tools/Case Opening/Setup Everything")]
    public static void SetupEverything()
    {
        AssetDatabase.Refresh();
        CaseOpeningUILayoutBuilder.EnsureFolder(DataFolder + "/Cases");
        CaseOpeningUILayoutBuilder.EnsureFolder(ItemFolder);

        AudioLibrary library = CreateAudioLibrary();
        RarityStyleData styles = CreateRarityStyles();
        CaseData caseData = CreateContent();
        AssetDatabase.SaveAssets();

        CaseOpeningUILayoutBuilder.Build(caseData, styles, library);
        ConfigureAndroid();
        AssetDatabase.SaveAssets();
        Debug.Log("Case Opening setup complete. Press Play.");
    }

    [MenuItem("Tools/Case Opening/Build APK")]
    public static void BuildApk()
    {
        ConfigureAndroid();
        Directory.CreateDirectory("Builds");
        EditorUserBuildSettings.buildAppBundle = false;
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/CaseOpening.apk",
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("APK build result: " + report.summary.result + " -> " + report.summary.outputPath);
    }

    public static void ConfigureAndroid()
    {
        PlayerSettings.productName = "Case Opening";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.enginkutlu.caseopening");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }

    // ------------------------------------------------------------------ assets

    private static T GetOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(SfxFolder + file + ".wav");

    private static AudioLibrary CreateAudioLibrary()
    {
        var library = GetOrCreate<AudioLibrary>(AudioPath);
        (SfxId id, string file, float volume)[] map =
        {
            (SfxId.Click, "sfx_click", 0.9f), (SfxId.ChestOpen, "sfx_chest_open", 1f),
            (SfxId.SpinStart, "sfx_spin_start", 0.8f), (SfxId.Tick, "sfx_tick", 0.55f),
            (SfxId.Win, "sfx_win_common", 1f), (SfxId.Again, "sfx_again", 0.9f), (SfxId.Back, "sfx_back", 0.9f)
        };

        var so = new SerializedObject(library);
        SerializedProperty entries = so.FindProperty("entries");
        entries.arraySize = map.Length;
        for (int i = 0; i < map.Length; i++)
        {
            SerializedProperty e = entries.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("id").enumValueIndex = (int)map[i].id;
            e.FindPropertyRelative("clip").objectReferenceValue = Clip(map[i].file);
            e.FindPropertyRelative("volume").floatValue = map[i].volume;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(library);
        return library;
    }

    private static RarityStyleData CreateRarityStyles()
    {
        var styles = GetOrCreate<RarityStyleData>(RarityPath);
        (ItemRarity rarity, Color color, string clip, float intensity)[] map =
        {
            (ItemRarity.Consumer, new Color(0.69f, 0.72f, 0.78f), "sfx_win_common", 0.10f),
            (ItemRarity.Industrial, new Color(0.37f, 0.62f, 0.90f), "sfx_win_common", 0.10f),
            (ItemRarity.MilSpec, new Color(0.29f, 0.45f, 0.95f), "sfx_win_common", 0.15f),
            (ItemRarity.Restricted, new Color(0.55f, 0.30f, 0.92f), "sfx_win_rare", 0.30f),
            (ItemRarity.Classified, new Color(0.86f, 0.30f, 0.86f), "sfx_win_rare", 0.50f),
            (ItemRarity.Covert, new Color(0.93f, 0.26f, 0.26f), "sfx_win_epic", 0.80f),
            (ItemRarity.Extraordinary, new Color(1f, 0.82f, 0.22f), "sfx_win_legend", 1.00f),
        };

        var so = new SerializedObject(styles);
        SerializedProperty entries = so.FindProperty("entries");
        entries.arraySize = map.Length;
        for (int i = 0; i < map.Length; i++)
        {
            SerializedProperty e = entries.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("rarity").enumValueIndex = (int)map[i].rarity;
            e.FindPropertyRelative("color").colorValue = map[i].color;
            e.FindPropertyRelative("winClip").objectReferenceValue = Clip(map[i].clip);
            e.FindPropertyRelative("intensity").floatValue = map[i].intensity;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(styles);
        return styles;
    }

    private static CaseData CreateContent()
    {
        CaseOpeningUILayoutBuilder.EnsureSprite("UI_icon_chest_gold_nolight", false);
        var created = new System.Collections.Generic.List<(ItemData item, ItemRarity rarity)>();

        foreach (ItemDef def in Items)
        {
            CaseOpeningUILayoutBuilder.EnsureSprite(def.Sprite, false);
            string id = def.Name.ToLowerInvariant().Replace(" | ", "_").Replace(" ", "_");
            var item = GetOrCreate<ItemData>(ItemFolder + "/" + id + ".asset");
            var so = new SerializedObject(item);
            so.FindProperty("itemId").stringValue = id;
            so.FindProperty("displayName").stringValue = def.Name;
            so.FindProperty("rarity").enumValueIndex = (int)def.Rarity;
            so.FindProperty("icon").objectReferenceValue = CaseOpeningUILayoutBuilder.LoadSprite(def.Sprite);
            so.FindProperty("marketValue").floatValue = def.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            created.Add((item, def.Rarity));
        }

        var caseData = GetOrCreate<CaseData>(CasePath);
        var caseSo = new SerializedObject(caseData);
        caseSo.FindProperty("caseId").stringValue = "glove_case";
        caseSo.FindProperty("displayName").stringValue = "GLOVE CASE";
        caseSo.FindProperty("caseIcon").objectReferenceValue = CaseOpeningUILayoutBuilder.LoadSprite("UI_icon_chest_gold_nolight");
        caseSo.FindProperty("openingPrice").floatValue = 2.49f;

        SerializedProperty drops = caseSo.FindProperty("drops");
        drops.arraySize = created.Count;
        for (int i = 0; i < created.Count; i++)
        {
            ItemRarity rarity = created[i].rarity;
            int sameRarity = created.Count(c => c.rarity == rarity);
            float chance = Chances.First(c => c.rarity == rarity).chance;
            SerializedProperty entry = drops.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("item").objectReferenceValue = created[i].item;
            entry.FindPropertyRelative("weight").floatValue = chance / sameRarity;
        }
        caseSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(caseData);
        return caseData;
    }
}

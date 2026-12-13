using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Menu Pixie Pantry > Slice UI Sheet: cuts the UI sheet (Art/UI/pixie_ui_sheet.png) into
/// named sprites, the same as Sprite Editor > Slice by hand, and gives the panels, bars and
/// toasts 9-slice borders so they can stretch without their corners stretching.
/// The sprites are then stored in the UITheme so screens can ask for them by name.
/// Open the sheet in the Sprite Editor to see every slice.
/// </summary>
public static class PixieUISheetImporter
{
    public const string SheetPath = "Assets/_Game/Art/UI/pixie_ui_sheet.png";
    // In the sheet, stars are painted over the top of the "Level Complete!" ribbon, so it
    // can't be cut out whole. This repaired copy (top edge rebuilt, made with
    // Docs/tools/fix_ribbon.py) is added to the theme as if it were one more slice.
    public const string RibbonPath = "Assets/_Game/Art/UI/ribbon_level_complete.png";
    // One blank wooden plank (the Settings plank with its words removed, made white so it can
    // be tinted). Every main menu button uses it, so they all have the same shape and size.
    public const string PlankPath = "Assets/_Game/Art/UI/btn_plank.png";

    /// <summary>
    /// One slice: its name, its box in pixels measured from the TOP-LEFT of the picture
    /// (as in any image editor; x1/y1 are the right/bottom edges) and its 9-slice border
    /// (left, bottom, right, top; zero = not stretchable). Found by measuring the sheet.
    /// </summary>
    private struct Slice
    {
        public string Name;
        public int X0, Y0, X1, Y1;
        public Vector4 Border;

        public Slice(string name, int x0, int y0, int x1, int y1, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            Name = name; X0 = x0; Y0 = y0; X1 = x1; Y1 = y1;
            Border = new Vector4(l, b, r, t);
        }
    }

    private static readonly Slice[] Slices =
    {
        // logo and main buttons
        new Slice("logo", 24, 3, 478, 310),
        // The three menu buttons are cut tight to their painted edges (no empty margin), so
        // when all four menu buttons get the same box they also look the same size.
        new Slice("btn_play", 481, 30, 782, 123),
        new Slice("btn_shop", 497, 123, 790, 209),
        new Slice("btn_settings", 504, 209, 777, 287),
        new Slice("btn_locked", 922, 777, 1178, 849, 45, 0, 45, 0),
        // round icon buttons
        new Slice("icon_home", 813, 28, 912, 125),
        new Slice("icon_back", 919, 28, 1014, 125),
        new Slice("icon_next", 1022, 29, 1116, 126),
        new Slice("icon_close", 1122, 28, 1214, 124),
        new Slice("icon_sound", 813, 137, 911, 233),
        new Slice("icon_mute", 918, 139, 1013, 234),
        new Slice("icon_fullscreen", 1020, 139, 1116, 235),
        new Slice("icon_help", 1122, 139, 1213, 235),
        new Slice("arrow_left", 829, 848, 905, 926),
        new Slice("arrow_right", 925, 849, 999, 926),
        // counters
        new Slice("pill_coins", 1228, 19, 1403, 97),
        new Slice("pill_stars", 1230, 105, 1401, 181),
        new Slice("pill_hearts", 1228, 186, 1408, 257),
        new Slice("sign_hanging", 1409, 2, 1526, 225),
        // panels and messages (stretchable)
        // Panel borders are large on purpose: only a thin plain strip of wood (found by comparing
        // pixel rows/columns) is stretched, so the notched edges, flowers and ribbon keep their shape.
        new Slice("panel_pink", 541, 294, 898, 627, 183, 110, 170, 219),
        new Slice("panel_gold", 898, 276, 1205, 628, 148, 184, 155, 164),
        new Slice("dialog_fairy", 24, 610, 588, 821, 215, 50, 45, 50),
        new Slice("fairy_portrait", 60, 612, 230, 782),
        new Slice("tabs_bar", 38, 322, 531, 406),
        new Slice("toast_success", 606, 625, 833, 690, 75, 0, 30, 0),
        new Slice("toast_oops", 607, 693, 833, 756, 75, 0, 30, 0),
        new Slice("toast_info", 607, 761, 833, 825, 75, 0, 30, 0),
        new Slice("banner_level_complete", 845, 619, 1254, 767),
        // item slots
        new Slice("slot_strawberry", 64, 414, 169, 507),
        new Slice("slot_cupcake", 182, 414, 284, 507),
        new Slice("slot_cake", 297, 414, 401, 507),
        new Slice("slot_cookie", 413, 414, 516, 507),
        new Slice("slot_apple", 64, 510, 169, 606),
        new Slice("slot_honey", 182, 510, 284, 606),
        new Slice("slot_potion", 297, 510, 401, 606),
        new Slice("slot_gift", 413, 510, 516, 606),
        // small icons
        new Slice("icon_star", 1213, 477, 1281, 542),
        new Slice("icon_heart", 1291, 484, 1357, 542),
        new Slice("icon_coin", 1369, 478, 1439, 547),
        new Slice("icon_gem", 1450, 481, 1521, 543),
        new Slice("icon_gift", 1223, 551, 1299, 627),
        new Slice("food_strawberry", 1208, 284, 1270, 371),
        new Slice("food_carrot", 1287, 277, 1354, 377),
        new Slice("item_potion", 1365, 280, 1429, 370),
        new Slice("food_cupcake", 1444, 274, 1517, 369),
        new Slice("food_cookie", 1207, 390, 1278, 461),
        new Slice("food_cake", 1289, 387, 1353, 458),
        new Slice("food_cheese", 1363, 388, 1434, 464),
        new Slice("food_milk", 1447, 382, 1517, 465),
        new Slice("food_mushroom", 1457, 556, 1524, 627),
        // controls
        new Slice("toggle_pink", 1276, 635, 1385, 693),
        new Slice("toggle_green", 1276, 695, 1385, 753),
        new Slice("slider_vertical", 1438, 636, 1477, 756),
        new Slice("bar_pink", 1261, 761, 1518, 804, 30, 0, 30, 0),
        new Slice("bar_star", 1272, 806, 1521, 872, 75, 0, 30, 0),
        // faces
        new Slice("face_happy", 44, 826, 128, 906),
        new Slice("face_laugh", 138, 826, 222, 906),
        new Slice("face_surprised", 243, 827, 327, 907),
        new Slice("face_worried", 355, 826, 440, 907),
        new Slice("face_angry", 457, 826, 540, 907),
        new Slice("face_love", 556, 827, 640, 907),
        new Slice("face_sad", 671, 827, 757, 907),
        // decoration
        new Slice("deco_flower", 1308, 556, 1366, 625),
        new Slice("deco_leaf", 1374, 556, 1447, 626),
        new Slice("deco_signpost", 713, 896, 852, 1021),
        new Slice("deco_gift_big", 1024, 861, 1145, 986),
        new Slice("deco_flower_pink", 1170, 867, 1232, 931),
        new Slice("deco_sprout", 1232, 870, 1324, 959),
        new Slice("deco_barrel", 28, 917, 118, 1018),
        new Slice("deco_crate_apples", 136, 914, 271, 1022),
        new Slice("deco_planter_white", 283, 906, 418, 1020),
        new Slice("deco_planter_pink", 425, 908, 546, 1017),
        new Slice("deco_fence", 555, 926, 708, 1015),
        new Slice("deco_banner_sign", 887, 935, 1014, 1021),
        new Slice("deco_rock", 1163, 945, 1248, 1013),
        new Slice("deco_tree", 1330, 870, 1458, 1019),
        new Slice("deco_bush", 1459, 962, 1527, 1016),
    };

    [MenuItem("Pixie Pantry/Slice UI Sheet")]
    public static void SliceMenu()
    {
        Sprite[] sprites = SliceSheet();
        if (sprites == null) return;
        StoreInTheme(sprites);
        Debug.Log($"Pixie Pantry: UI sheet sliced into {sprites.Length} sprites and stored in the UITheme.");
    }

    /// <summary>Cuts the sheet into the slices above. Returns null if the sheet is missing.</summary>
    public static Sprite[] SliceSheet()
    {
        var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"Pixie Pantry: no UI sheet at {SheetPath}; the code-drawn UI is used instead.");
            return null;
        }

        // Import settings for crisp UI art: a sprite sheet, no mipmaps, no compression blur.
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.filterMode = FilterMode.Bilinear;
        importer.GetSourceTextureWidthAndHeight(out _, out int height);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        // Keep each slice's ID when slicing again, so references to the sprites survive.
        Dictionary<string, SpriteRect> old = provider.GetSpriteRects().ToDictionary(r => r.name);
        var rects = new List<SpriteRect>();
        foreach (Slice s in Slices)
        {
            if (!old.TryGetValue(s.Name, out SpriteRect r))
                r = new SpriteRect { name = s.Name, spriteID = GUID.Generate() };
            // Unity measures sprite rects from the BOTTOM-left, so flip the y.
            r.rect = new Rect(s.X0, height - s.Y1, s.X1 - s.X0, s.Y1 - s.Y0);
            r.border = s.Border;
            r.alignment = SpriteAlignment.Center;
            r.pivot = new Vector2(0.5f, 0.5f);
            rects.Add(r);
        }
        provider.SetSpriteRects(rects.ToArray());

        // Unity 2021.2+ also keeps a name -> ID table for the sprites.
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));

        provider.Apply();
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToList();
        Sprite ribbon = ImportSingleSprite(RibbonPath);
        if (ribbon != null) sprites.Add(ribbon);
        Sprite plank = ImportSingleSprite(PlankPath);
        if (plank != null) sprites.Add(plank);
        return sprites.ToArray();
    }

    /// <summary>One loose UI picture imported as a crisp single sprite (null if the file is missing).</summary>
    private static Sprite ImportSingleSprite(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Puts the sprites into the UITheme asset, where the UI looks them up by name.</summary>
    public static void StoreInTheme(Sprite[] sprites)
    {
        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(PixieUIBuilder.ThemePath);
        if (theme == null)
        {
            Debug.LogWarning("Pixie Pantry: no UITheme yet. Run Pixie Pantry > Build Scene first.");
            return;
        }
        var so = new SerializedObject(theme);
        SerializedProperty list = so.FindProperty("sheetSprites");
        if (list == null)
        {
            Debug.LogError("PixieUISheetImporter: UITheme has no 'sheetSprites' field.");
            return;
        }
        list.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }
}

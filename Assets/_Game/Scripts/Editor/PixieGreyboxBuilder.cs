using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using Object = UnityEngine.Object;

/// <summary>
/// Menu "Pixie Pantry > Build Scene". Builds the whole game in one click: data assets
/// (ingredients, 3 levels, database), materials, and the Pantry scene with every object
/// created and every reference wired. This replaces dragging things around by hand,
/// so the scene can be rebuilt exactly the same way at any time.
///
/// Editor-only (it lives in an "Editor" folder, so it is never part of a game build).
/// Existing data assets and materials are KEPT, so tuning done in the Inspector survives.
/// </summary>
public static class PixieGreyboxBuilder
{
    // ---------- Paths ----------
    private const string Root = "Assets/_Game";
    private const string IngredientsDir = Root + "/Data/Ingredients";
    private const string LevelsDir = Root + "/Data/Levels";
    private const string WorldsDir = Root + "/Data/Worlds";
    private const string MaterialsDir = Root + "/Materials";
    private const string ArtDir = Root + "/Art";
    private const string ScenePath = Root + "/Scenes/Pantry.unity";
    private const string DatabasePath = LevelsDir + "/LevelDatabase.asset";

    // ---------- Board layout (world units) ----------
    private static readonly Vector3 BoardCentre = new Vector3(0f, 0f, 2.2f);
    private static readonly Vector3 CameraRotation = new Vector3(60f, 0f, 0f);
    private const float CameraDistance = 30f;
    private const float CameraSize = 9f;
    private static readonly Color CameraBackground = new Color(0.80f, 0.74f, 0.93f);
    private static readonly Vector3 LightRotation = new Vector3(50f, -30f, 0f);
    private const float LightIntensity = 1.2f;
    private static readonly Color AmbientColor = new Color(0.72f, 0.69f, 0.80f);

    private static readonly Vector3 GroundPosition = new Vector3(0f, -0.05f, 2.2f);
    private static readonly Vector3 GroundScale = new Vector3(1.4f, 1f, 1.8f);

    private const float BeltWidth = 0.9f;
    private const float BeltLift = 0.02f;
    private const int BeltCornerSteps = 16; // smooth look; the gameplay path uses 5
    private static readonly Vector3 GateMarkerScale = new Vector3(0.2f, 0.06f, 1.0f);

    private static readonly float[] BowlX = { -2.4f, 0f, 2.4f };
    private const float BowlZ = -0.9f;
    private const float BowlWidth = 1.3f;
    private const float BowlHeight = 0.12f;          // cylinder Y scale (cylinder is 2 units tall)
    private const float ReceiveAbove = 0.18f;         // receive point above the bowl's top
    private static readonly Vector3 BowlLabelPos = new Vector3(0f, 0.6f, -0.95f);

    private static readonly Vector3 CompostPosition = new Vector3(0f, 0f, 1.15f);
    private const float CompostWidth = 0.9f;
    private const float CompostHeight = 0.3f;
    private static readonly Vector3 CompostLabelPos = new Vector3(1.2f, 0.6f, 0f);

    private static readonly Vector3 ShelfPosition = new Vector3(0f, 0f, 4.2f);

    // TextMeshPro 3D labels: size 3.2 keeps them small (a bigger label covered the belt).
    private const float LabelFontSize = 3.2f;
    private static readonly Vector2 LabelBox = new Vector2(3f, 1.4f);
    private static readonly Color LabelColor = new Color(0.2f, 0.16f, 0.3f);

    // Queen Mirabel (inside the loop, left of the compost pot)
    private static readonly Vector3 QueenPosition = new Vector3(-2.4f, 0f, 1.15f);
    private const float QueenHeight = 1.2f;
    private const string QueenIdleState = "Idle_A";
    private const string QueenCheerState = "Interact"; // the rig has no Cheer clip
    private const string QueenFlinchState = "Hit_A";   // a refused crate: a small flinch
    private const string QueenSadState = "Hit_B";      // the level is lost
    private const string QueenControllerPath = ArtDir + "/Mage/QueenMirabel.controller";

    // Decoration: all below the loop, above the buttons. Not beside the shelf: 4-lane levels
    // fill the shelf row to the screen edge, and props there were cut off on tall phones.
    private const float DecorTreeX = 3.9f, DecorTreeZ = -4.1f, DecorTreeSize = 1.6f;
    private const float DecorPumpkinX = -1.5f, DecorPumpkinZ = -5.4f;
    private const float DecorLanternX = 1.6f, DecorLanternZ = -5.5f;
    private const float DecorPumpkinSize = 0.7f, DecorLanternSize = 1.0f;


    // ---------- Menu ----------

    [MenuItem("Pixie Pantry/Build Scene")]
    public static void BuildScene()
    {
        // Don't throw away unsaved work in the open scene without asking.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        // TextMeshPro must be set up before any screen is built (first run imports it, then stops).
        if (!PixieUIBuilder.EnsureTextMeshPro()) return;

        // Open the new empty scene FIRST. NewScene unloads assets that nothing references;
        // when it ran after the data was made, it unloaded the LevelDatabase, so the
        // GameplayManager got an empty reference ("no level found"). Real bug, fixed here.
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnsureFolders();
        Dictionary<char, IngredientType> food = BuildIngredients();
        LevelDatabase levelData = BuildLevels(food);
        BuildWorlds(levelData);
        Materials mats = BuildMaterials();
        AssetDatabase.SaveAssets();

        // Load it again from disk as an extra safety net, and stop loudly if it is missing.
        LevelDatabase database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
        if (database == null)
        {
            Debug.LogError("Builder: could not load " + DatabasePath);
            return;
        }
        // A4: upgrades, shop catalog and the GameConfig the GameManager loads from Resources.
        GameConfig config = PixieProgressionBuilder.Build(database, PixieUIBuilder.BuildTheme());
        BuildExtras(config);
        BuildWorld(database, mats);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        // The menu scene is built second and goes first in Build Settings: the game starts there.
        PixieMenuBuilder.Build();
        AssetDatabase.SaveAssets();
        Debug.Log("Pixie Pantry: scene built and saved to " + ScenePath +
                  ". Set the Game view to 1080x1920 and press Play.");
    }

    // ---------- Folders ----------

    private static void EnsureFolders()
    {
        foreach (string dir in new[] { IngredientsDir, LevelsDir, WorldsDir, MaterialsDir, Root + "/Scenes", Root + "/Art" })
        {
            if (AssetDatabase.IsValidFolder(dir)) continue;
            Directory.CreateDirectory(dir);
        }
        AssetDatabase.Refresh();
    }

    // ---------- Data assets ----------

    /// <summary>Loads an asset if it exists, otherwise creates it. 'created' tells the caller to fill it.</summary>
    private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        created = asset == null;
        if (created)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    private static Dictionary<char, IngredientType> BuildIngredients()
    {
        return new Dictionary<char, IngredientType>
        {
            { 'S', Ingredient("Strawberry", new Color(0.91f, 0.31f, 0.36f), PrimitiveType.Cube) },
            { 'B', Ingredient("Blueberry", new Color(0.29f, 0.56f, 0.91f), PrimitiveType.Sphere) },
            { 'L', Ingredient("Lemon", new Color(0.97f, 0.80f, 0.20f), PrimitiveType.Capsule) },
            { 'P', Ingredient("Pear", new Color(0.49f, 0.76f, 0.42f), PrimitiveType.Cylinder) },
            { 'M', Ingredient("Mushroom", new Color(0.66f, 0.45f, 0.43f), PrimitiveType.Cube) }, // used from A4
            // Final project: three more foods for worlds 2-5 (levels 6-25).
            { 'G', Ingredient("Grapes", new Color(0.58f, 0.36f, 0.74f), PrimitiveType.Sphere) },
            { 'C', Ingredient("Carrot", new Color(0.96f, 0.55f, 0.20f), PrimitiveType.Capsule) },
            { 'U', Ingredient("Cupcake", new Color(0.98f, 0.72f, 0.82f), PrimitiveType.Cylinder) },
        };
    }

    private static IngredientType Ingredient(string name, Color color, PrimitiveType shape)
    {
        IngredientType type = LoadOrCreate<IngredientType>($"{IngredientsDir}/{name}.asset", out bool created);
        if (created)
        {
            var so = new SerializedObject(type);
            Prop(so, "displayName").stringValue = name;
            Prop(so, "color").colorValue = color;
            Prop(so, "shape").enumValueIndex = Array.IndexOf(Enum.GetValues(typeof(PrimitiveType)), shape);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Art: fill an EMPTY model slot from a file named like the food ("lemon.fbx",
        // "blueberry.glb"). A model chosen by hand in the Inspector is never replaced.
        if (type.ModelPrefab == null)
        {
            GameObject model = FindModel(name);
            if (model != null)
            {
                var so = new SerializedObject(type);
                Prop(so, "modelPrefab").objectReferenceValue = model;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        return type;
    }

    private static LevelDatabase BuildLevels(Dictionary<char, IngredientType> f)
    {
        var levels = new List<PuzzleLevel>
        {
            Level("Level1_DewdropBreakfast", f, "Dewdrop Breakfast",
                "Tap a crate! Its food rides the ribbon and hops into the matching bowl.",
                loopSlots: 12, beltSpeed: 3f, openBowls: 3, bowlSize: 6, orders: "SBL",
                maxLaps: 0, compostLimit: 3, two: 60f, three: 45f, noWilt: false,
                "SSS,SBL", "BBB,SBL", "LLL,SBL"),

            Level("Level2_HoneyHollow", f, "Honey Hollow",
                "Only two bowls are open. Release what the bowls need first, or the loop fills up!",
                loopSlots: 9, beltSpeed: 3f, openBowls: 2, bowlSize: 3, orders: "SSBBLLPP",
                maxLaps: 0, compostLimit: 3, two: 90f, three: 75f, noWilt: false,
                "SSS,BBB,LLP", "SSB,BBP*,LPP", "SLP,LLP*"),

            Level("Level3_WiltingGarden", f, "Wilting Garden",
                "New: Freshness! Food wilts after 3 laps and drops in the compost. 4 wilts = fail.",
                loopSlots: 10, beltSpeed: 3f, openBowls: 3, bowlSize: 3, orders: "SSBBLLPP",
                maxLaps: 3, compostLimit: 3, two: 120f, three: 100f, noWilt: true,
                "SSS,PPL,BB", "BBL,SPP*,LBS", "LLP,SBLP"),

            // A4: two more levels. Every type: crates hold exactly (its orders × bowl size).
            Badge(Level("Level4_MoonlightTea", f, "Moonlight Tea",
                "A calm one! Four laps before anything wilts, and lots of room on the ribbon.",
                loopSlots: 14, beltSpeed: 3f, openBowls: 3, bowlSize: 3, orders: "BBLLPPSS",
                maxLaps: 4, compostLimit: 3, two: 150f, three: 120f, noWilt: false,
                "BBL,PPS,LLB*", "SSL,BPP*,SBL", "LPS,BSP"), new Color(0.30f, 0.66f, 0.45f), ""),

            Badge(Level("Level5_QueensFeast", f, "Queen's Feast",
                "Careful! Mushrooms join the feast, the loop is tight and four wilts lose it.",
                loopSlots: 10, beltSpeed: 3f, openBowls: 2, bowlSize: 3, orders: "SMBSMLPMSBLP",
                maxLaps: 3, compostLimit: 3, two: 240f, three: 200f, noWilt: true,
                "MMS,SSB*,LPM", "MSS,BLP,MMP*", "SMB,LLP,SMM", "BBL,PSB*,SLP"), new Color(0.84f, 0.33f, 0.40f), "Boss"),

            // Final project: levels 6-25 in worlds of five (the fifth of each world is a Boss).
            // Made with Docs/tools/level_gen.py and checked by the rule simulator level_sim.py:
            // careful play wins them, careless play mostly loses. Worlds: 2 Honeybee Orchard,
            // 3 Moonlit Mill, 4 Frosty Cellar, 5 Queen's Palace.
            Badge(Level("Level06_GrapeArbor", f, "Grape Arbor",
                "New food: grapes! Purple grapes join the orders.",
                loopSlots: 11, beltSpeed: 3.0f, openBowls: 3, bowlSize: 3, orders: "LBBLGGSS",
                maxLaps: 0, compostLimit: 3, two: 50f, three: 30f, noWilt: false,
                "LLB,SGG,SSSL", "GSB,BLL,GL", "BBB,GGS"), new Color(0.95f, 0.66f, 0.18f), ""),
            Badge(Level("Level07_BumbleLane", f, "Bumble Lane",
                "Two bowls again. Look at Next: before you tap!",
                loopSlots: 9, beltSpeed: 3.0f, openBowls: 2, bowlSize: 3, orders: "BLSSPLLPGB",
                maxLaps: 0, compostLimit: 2, two: 85f, three: 60f, noWilt: false,
                "PPG,LL*", "PLBB,BLL,GLB", "LLP,SLS,SB", "SSS,PGPB"), new Color(0.95f, 0.66f, 0.18f), ""),
            Badge(Level("Level08_HiddenHives", f, "Hidden Hives",
                "Leaf-covered crates hide their food until they reach the front.",
                loopSlots: 9, beltSpeed: 3.0f, openBowls: 2, bowlSize: 4, orders: "GSSGLB",
                maxLaps: 3, compostLimit: 2, two: 55f, three: 50f, noWilt: true,
                "GS,BGL", "BSG,GSG*,SBG", "SG,LBL*", "SL,SSG"), new Color(0.95f, 0.66f, 0.18f), ""),
            Badge(Level("Level09_OrchardBreeze", f, "Orchard Breeze",
                "Freshness is back: four laps, then food wilts.",
                loopSlots: 9, beltSpeed: 3.0f, openBowls: 2, bowlSize: 3, orders: "GLGBBLPPSL",
                maxLaps: 4, compostLimit: 3, two: 100f, three: 75f, noWilt: true,
                "BGG,BLP,SL", "GLLG,SLL*,SLP", "GBL,PBB", "LGP,PBP"), new Color(0.95f, 0.66f, 0.18f), ""),
            Badge(Level("Level10_HoneyQueensTea", f, "Honey Queen's Tea",
                "Boss level! Mushrooms and grapes, two bowls and a tight ribbon.",
                loopSlots: 9, beltSpeed: 3.0f, openBowls: 2, bowlSize: 3, orders: "PMLMBSBBSLGP",
                maxLaps: 3, compostLimit: 2, two: 85f, three: 70f, noWilt: true,
                "MB,BBSL,LPPG", "BPM,SBG*,BG", "PBPM,LLM,BL", "MML,SSS,BSP"), new Color(0.95f, 0.66f, 0.18f), "Boss"),
            Badge(Level("Level11_CarrotPatch", f, "Carrot Patch",
                "New food: carrots! And every bowl now wants four.",
                loopSlots: 10, beltSpeed: 3.0f, openBowls: 3, bowlSize: 4, orders: "PLBCSPP",
                maxLaps: 2, compostLimit: 3, two: 50f, three: 40f, noWilt: true,
                "BPP,PBB", "CPS,SBC", "LPS,LC*", "LPL,PCPP,PPPS"), new Color(0.52f, 0.42f, 0.80f), ""),
            Badge(Level("Level12_MillstoneMuffins", f, "Millstone Muffins",
                "Three bowls, five foods. Keep the ribbon tidy.",
                loopSlots: 9, beltSpeed: 3.0f, openBowls: 3, bowlSize: 3, orders: "CSPPSCBBGG",
                maxLaps: 3, compostLimit: 3, two: 70f, three: 55f, noWilt: true,
                "SPC,GB,GPB", "GP,SPS", "SCG,CBG,CB", "CSP,CBS,GBP*"), new Color(0.52f, 0.42f, 0.80f), ""),
            Badge(Level("Level13_MoonbeamMash", f, "Moonbeam Mash",
                "Two bowls of four. Big crates can flood the loop!",
                loopSlots: 10, beltSpeed: 3.0f, openBowls: 2, bowlSize: 4, orders: "BLLPBMMC",
                maxLaps: 4, compostLimit: 2, two: 70f, three: 60f, noWilt: true,
                "PLB,PM*,LLC", "LPBL,MM,MM*", "BLC,BMB,CM", "BL,LBM,CPB"), new Color(0.52f, 0.42f, 0.80f), ""),
            Badge(Level("Level14_WindmillPicnic", f, "Windmill Picnic",
                "The compost pot is smaller: three wilts and it's over.",
                loopSlots: 10, beltSpeed: 3.0f, openBowls: 3, bowlSize: 3, orders: "BGPCGSPSBLSG",
                maxLaps: 2, compostLimit: 2, two: 65f, three: 55f, noWilt: true,
                "GPG,GGP,SGL", "BPGC,SS*,GCC*", "PB,BLSP,LBGB", "PB,SSG,SSS"), new Color(0.52f, 0.42f, 0.80f), ""),
            Badge(Level("Level15_MillersMidnight", f, "Miller's Midnight",
                "Boss level! Seven foods, two bowls of four.",
                loopSlots: 10, beltSpeed: 3.0f, openBowls: 2, bowlSize: 4, orders: "SPLMPCBGP",
                maxLaps: 4, compostLimit: 3, two: 110f, three: 90f, noWilt: true,
                "LS,CMSL,GCSL*", "MP,MMPP,GGP", "SPGP,CPP,BPPB*", "PL,CBBP"), new Color(0.52f, 0.42f, 0.80f), "Boss"),
            Badge(Level("Level16_FrostedCupcakes", f, "Frosted Cupcakes",
                "New food: cupcakes! The cold makes the ribbon run faster.",
                loopSlots: 8, beltSpeed: 3.5f, openBowls: 3, bowlSize: 3, orders: "BUSULPBULS",
                maxLaps: 2, compostLimit: 2, two: 60f, three: 50f, noWilt: true,
                "BBP,LSB,SSP", "ULUS,LLLU", "LUU,PU,BB", "SSU,BUU"), new Color(0.32f, 0.62f, 0.86f), ""),
            Badge(Level("Level17_IcicleShelf", f, "Icicle Shelf",
                "Fast ribbon, two bowls. Release only what the bowls need.",
                loopSlots: 10, beltSpeed: 4.0f, openBowls: 2, bowlSize: 3, orders: "UCGCBPCGCCBU",
                maxLaps: 3, compostLimit: 2, two: 65f, three: 55f, noWilt: true,
                "PBBC,GCU", "CCCU,GGCP*,CBCC", "CG,UGB*,GU*", "UCCP,CUC*,BBC"), new Color(0.32f, 0.62f, 0.86f), ""),
            Badge(Level("Level18_SnowdropPantry", f, "Snowdrop Pantry",
                "Bowls of four and a quick belt. Plan ahead!",
                loopSlots: 11, beltSpeed: 4.0f, openBowls: 3, bowlSize: 4, orders: "ULGMSGUMM",
                maxLaps: 2, compostLimit: 3, two: 50f, three: 40f, noWilt: true,
                "ML,GULM,UMM*", "GUS,UMG*,MM*", "UM,LGGG*,UMMS*", "UM,UGL,SSMG"), new Color(0.32f, 0.62f, 0.86f), ""),
            Badge(Level("Level19_ColdStorage", f, "Cold Storage",
                "A tiny compost pot and seven foods.",
                loopSlots: 8, beltSpeed: 3.5f, openBowls: 2, bowlSize: 3, orders: "CBLBPGUPLBSB",
                maxLaps: 3, compostLimit: 2, two: 90f, three: 70f, noWilt: true,
                "BCL,BLP,SSB", "GGBP,ULGU*,BBB*", "BBPB,LUL*", "CPC,BPP,LSB"), new Color(0.32f, 0.62f, 0.86f), ""),
            Badge(Level("Level20_FrostFairysFeast", f, "Frost Fairy's Feast",
                "Boss level! All eight foods, and food wilts after only two laps.",
                loopSlots: 11, beltSpeed: 4.0f, openBowls: 3, bowlSize: 3, orders: "CLUBLPGLSLCGM",
                maxLaps: 2, compostLimit: 3, two: 55f, three: 45f, noWilt: true,
                "LULU,CCL,LGG", "PGLS,CLG,LLMP", "BUL,CSP,MCGM", "CL,BGB,LSL*"), new Color(0.32f, 0.62f, 0.86f), "Boss"),
            Badge(Level("Level21_PalaceKitchen", f, "Palace Kitchen",
                "Welcome to the palace! Every rule is on, so keep calm.",
                loopSlots: 9, beltSpeed: 4.5f, openBowls: 3, bowlSize: 3, orders: "GCGCLGPBBGSGP",
                maxLaps: 2, compostLimit: 2, two: 45f, three: 40f, noWilt: true,
                "PGP,PGL*,SPSS", "GCG,PLG*,BGB*", "GCGC,CGG,GCCB", "BGLG,GBB,GP"), new Color(0.86f, 0.36f, 0.58f), ""),
            Badge(Level("Level22_RoyalPastries", f, "Royal Pastries",
                "Two bowls, seven foods, small compost.",
                loopSlots: 9, beltSpeed: 4.5f, openBowls: 2, bowlSize: 3, orders: "BGGCSUSSLMGM",
                maxLaps: 3, compostLimit: 2, two: 70f, three: 60f, noWilt: true,
                "SSM,SSG,GGM", "BGGC,GU*,MCC*", "SB,LMUS,MLML", "GB,SSG,UGS"), new Color(0.86f, 0.36f, 0.58f), ""),
            Badge(Level("Level23_CrownJewelsJam", f, "Crown Jewels Jam",
                "Bowls of four and two-lap freshness. Every tap counts.",
                loopSlots: 12, beltSpeed: 4.5f, openBowls: 3, bowlSize: 4, orders: "PLPMSUBCG",
                maxLaps: 2, compostLimit: 3, two: 40f, three: 35f, noWilt: true,
                "LPPL,UUG,MGC", "BSG,CCBG,BB*", "PSCM,SPP*", "MPL,LPMU,USP*"), new Color(0.86f, 0.36f, 0.58f), ""),
            Badge(Level("Level24_BallroomBanquet", f, "Ballroom Banquet",
                "Ballroom rush! Every crate is a mix, so watch Next: closely.",
                loopSlots: 9, beltSpeed: 4.0f, openBowls: 3, bowlSize: 3, orders: "SMBPLPMGLPUPC",
                maxLaps: 3, compostLimit: 3, two: 65f, three: 60f, noWilt: true,
                "SSBB,BGMP,PLU", "PU,SMP,CLP", "GLLL,PCPP,MUM*", "PM,LPG,CMPP*"), new Color(0.86f, 0.36f, 0.58f), ""),
            Badge(Level("Level25_QueenMirabelsGala", f, "Queen Mirabel's Gala",
                "The final feast! Serve every order for the Queen.",
                loopSlots: 11, beltSpeed: 4.0f, openBowls: 3, bowlSize: 3, orders: "UCSMSBGUPCMLU",
                maxLaps: 3, compostLimit: 3, two: 85f, three: 65f, noWilt: true,
                "SUCC,UPSM*,MLC", "PC,UUS*,LGM", "UCS,MLS,GUUB*", "MMGU,SBB,PCU"), new Color(0.86f, 0.36f, 0.58f), "Boss"),

            // Levels 26-50: five more worlds (Docs/tools/level_gen50.py).
            Badge(Level("Level26_SugarplumBakery", f, "Sugarplum Bakery",
                "Welcome to the bakery! Only one bowl is open, so release one food at a time.",
                loopSlots: 9, beltSpeed: 3.5f, openBowls: 1, bowlSize: 3, orders: "BLBSLUSL",
                maxLaps: 0, compostLimit: 3, two: 65f, three: 60f, noWilt: false,
                "LB,SBL,SUS*", "BBL,ULLS", "BBSS,LLU,LL*"), new Color(0.95f, 0.55f, 0.65f), ""),
            Badge(Level("Level27_CupcakeCounter", f, "Cupcake Counter",
                "One bowl and four-lap freshness. Watch Next: before you tap!",
                loopSlots: 10, beltSpeed: 3.5f, openBowls: 1, bowlSize: 3, orders: "SPSSBSLUL",
                maxLaps: 4, compostLimit: 3, two: 110f, three: 90f, noWilt: true,
                "BSLS,UBS", "PSS,SLB*", "PPS,LSSU", "SSS,ULLL"), new Color(0.95f, 0.55f, 0.65f), ""),
            Badge(Level("Level28_IcingSwirl", f, "Icing Swirl",
                "Two bowls of four. Big crates fill the ribbon fast!",
                loopSlots: 10, beltSpeed: 3.5f, openBowls: 2, bowlSize: 4, orders: "LGCGLUCB",
                maxLaps: 3, compostLimit: 3, two: 55f, three: 50f, noWilt: true,
                "GU,CGG,LB", "LLC,BU", "CGL,GLGG,CUUC", "CLL,CCB,GLB"), new Color(0.95f, 0.55f, 0.65f), ""),
            Badge(Level("Level29_SprinkleShelf", f, "Sprinkle Shelf",
                "One bowl again, with six different foods.",
                loopSlots: 9, beltSpeed: 3.5f, openBowls: 1, bowlSize: 3, orders: "SLBBUSBMG",
                maxLaps: 4, compostLimit: 3, two: 90f, three: 70f, noWilt: true,
                "BSL,SM,BB", "BL,SU*,MMB", "LSB,SUG", "UB,BSB,GG"), new Color(0.95f, 0.55f, 0.65f), ""),
            Badge(Level("Level30_SugarplumShowdown", f, "Sugarplum Showdown",
                "Boss level! Ten orders and only one bowl at a time.",
                loopSlots: 11, beltSpeed: 3.5f, openBowls: 1, bowlSize: 3, orders: "GMLPUUSMUB",
                maxLaps: 4, compostLimit: 3, two: 95f, three: 80f, noWilt: true,
                "LP,SMS", "GPL,PM,MUBU", "UMG,UUU*,US", "MGL,MBB,UU"), new Color(0.95f, 0.55f, 0.65f), "Boss"),
            Badge(Level("Level31_PumpkinHollow", f, "Pumpkin Hollow",
                "Autumn leaves! Most crates stay covered until they reach the front.",
                loopSlots: 9, beltSpeed: 3.5f, openBowls: 3, bowlSize: 3, orders: "BPCBCBCPLS",
                maxLaps: 3, compostLimit: 3, two: 60f, three: 45f, noWilt: true,
                "CP,BCBC*", "PB,CCC*,SC*", "BLL,PC,SB*", "BBP,BCPP*,SBL"), new Color(0.90f, 0.50f, 0.20f), ""),
            Badge(Level("Level32_HarvestLanes", f, "Harvest Lanes",
                "Covered crates and only two bowls. Tap carefully!",
                loopSlots: 9, beltSpeed: 3.5f, openBowls: 2, bowlSize: 3, orders: "PMPPCMLBLCP",
                maxLaps: 3, compostLimit: 3, two: 75f, three: 65f, noWilt: true,
                "PM,PPB*,PPL*", "PP,MLL,BCL*", "PMM,MBC*,PCC", "PP,LPC*,CML*"), new Color(0.90f, 0.50f, 0.20f), ""),
            Badge(Level("Level33_ScarecrowSupper", f, "Scarecrow Supper",
                "Bowls of four, and most crates are covered.",
                loopSlots: 10, beltSpeed: 4.0f, openBowls: 3, bowlSize: 4, orders: "CCLGSSPLC",
                maxLaps: 3, compostLimit: 3, two: 55f, three: 45f, noWilt: true,
                "CSC,SSLS,PLPS*", "CCSL,PCCC*", "GGC,LLCC", "GCGP,CSLL*,LS"), new Color(0.90f, 0.50f, 0.20f), ""),
            Badge(Level("Level34_LanternPath", f, "Lantern Path",
                "Food wilts after only two laps. Keep the ribbon short!",
                loopSlots: 9, beltSpeed: 4.0f, openBowls: 3, bowlSize: 3, orders: "SBSMSMUCGMSS",
                maxLaps: 2, compostLimit: 3, two: 50f, three: 45f, noWilt: true,
                "MMB,SSSS*", "CMM,CGM,CGUM*", "SBU,SMS*,MSS", "SSS,SBS,GSMU*"), new Color(0.90f, 0.50f, 0.20f), ""),
            Badge(Level("Level35_HarvestMoonFeast", f, "Harvest Moon Feast",
                "Boss level! Covered crates, two bowls and every food.",
                loopSlots: 10, beltSpeed: 4.0f, openBowls: 2, bowlSize: 3, orders: "CPGGMCUBSPL",
                maxLaps: 4, compostLimit: 3, two: 80f, three: 75f, noWilt: true,
                "CCP,PSS,LLP*", "PGC,BBUU*,SLP", "GCC,MGMG", "BGGP,UCM"), new Color(0.90f, 0.50f, 0.20f), "Boss"),
            Badge(Level("Level36_StarlightGrove", f, "Starlight Grove",
                "New: bowls of five! Each bowl wants five of one food.",
                loopSlots: 9, beltSpeed: 3.5f, openBowls: 3, bowlSize: 5, orders: "PLSPBB",
                maxLaps: 3, compostLimit: 2, two: 50f, three: 45f, noWilt: true,
                "PLPS,SB,BSBB", "LBL,PBL", "SPP,BBSB", "PPB,PLPP"), new Color(0.30f, 0.40f, 0.75f), ""),
            Badge(Level("Level37_FireflyPicnic", f, "Firefly Picnic",
                "Bowls of five and four-lap freshness.",
                loopSlots: 10, beltSpeed: 3.5f, openBowls: 3, bowlSize: 5, orders: "LBBSBUG",
                maxLaps: 4, compostLimit: 3, two: 75f, three: 65f, noWilt: true,
                "GBU,BBBU,BUL*", "USL,SGB", "SUB,BBS*,GGGLB*", "BBLB,BLBS"), new Color(0.30f, 0.40f, 0.75f), ""),
            Badge(Level("Level38_MoonpetalTea", f, "Moonpetal Tea",
                "Two bowls of five. The ribbon fills up fast!",
                loopSlots: 12, beltSpeed: 4.0f, openBowls: 2, bowlSize: 5, orders: "MPMCBLP",
                maxLaps: 3, compostLimit: 3, two: 50f, three: 45f, noWilt: true,
                "MPP,CPPL*", "PMMM,CCP,LPL", "MPMC,MMCL,PPB", "BLBB,MMB"), new Color(0.30f, 0.40f, 0.75f), ""),
            Badge(Level("Level39_OwlsSupper", f, "Owl's Supper",
                "Bowls of five and a compost pot of two.",
                loopSlots: 12, beltSpeed: 4.0f, openBowls: 3, bowlSize: 5, orders: "UMGCSMLL",
                maxLaps: 3, compostLimit: 2, two: 50f, three: 45f, noWilt: true,
                "CCM,SGU,LGM", "UUMG,LLL*,SM", "UUGC,CMM,LLSC", "MMLG,LMML,LSS*"), new Color(0.30f, 0.40f, 0.75f), ""),
            Badge(Level("Level40_MidnightStarFeast", f, "Midnight Star Feast",
                "Boss level! Two bowls of five and almost every food.",
                loopSlots: 13, beltSpeed: 4.0f, openBowls: 2, bowlSize: 5, orders: "PCMSPBLG",
                maxLaps: 3, compostLimit: 3, two: 50f, three: 45f, noWilt: true,
                "PSC,MBP,BB*", "CSPC,MPCM,LGGL", "MPM,LSSP,BBSL", "CPP,LPP,GGG*"), new Color(0.30f, 0.40f, 0.75f), "Boss"),
            Badge(Level("Level41_CrystalCaves", f, "Crystal Caves",
                "Deep in the caves the ribbon runs at its fastest!",
                loopSlots: 8, beltSpeed: 4.5f, openBowls: 3, bowlSize: 3, orders: "SLSBSSLPBG",
                maxLaps: 3, compostLimit: 3, two: 55f, three: 35f, noWilt: true,
                "SLSL,SBB*,PGBB", "SSS,PGGB", "LSL,SSP*", "BLS,LSS"), new Color(0.35f, 0.65f, 0.80f), ""),
            Badge(Level("Level42_GlimmerPool", f, "Glimmer Pool",
                "Fast ribbon and only two bowls.",
                loopSlots: 8, beltSpeed: 4.5f, openBowls: 2, bowlSize: 3, orders: "PBBPLCPBCLU",
                maxLaps: 3, compostLimit: 3, two: 70f, three: 60f, noWilt: true,
                "PPPB,CCU,PU", "BB,PBL,PLC*", "BBB,PPL,LLU*", "BLC,PCCB"), new Color(0.35f, 0.65f, 0.80f), ""),
            Badge(Level("Level43_GemGarden", f, "Gem Garden",
                "Bowls of four on the fastest ribbon.",
                loopSlots: 9, beltSpeed: 4.5f, openBowls: 3, bowlSize: 4, orders: "CGSMGMBCU",
                maxLaps: 3, compostLimit: 3, two: 45f, three: 40f, noWilt: true,
                "GGC,UMSS", "CGM,CBBB", "GMM,CMB,MGGC", "GCG,SMCS,UUUCM*"), new Color(0.35f, 0.65f, 0.80f), ""),
            Badge(Level("Level44_EchoHall", f, "Echo Hall",
                "Two-lap freshness and a tiny compost pot.",
                loopSlots: 9, beltSpeed: 4.5f, openBowls: 3, bowlSize: 3, orders: "SBPBCCGLGBMM",
                maxLaps: 2, compostLimit: 2, two: 50f, three: 45f, noWilt: true,
                "CPPS,CGGB,LBMM*", "BBBC,PBM,GMM*", "GCLC,MBG", "BSS,BCLG"), new Color(0.35f, 0.65f, 0.80f), ""),
            Badge(Level("Level45_CrystalQueensBanquet", f, "Crystal Queen's Banquet",
                "Boss level! Every food, two bowls, fastest ribbon.",
                loopSlots: 9, beltSpeed: 4.5f, openBowls: 2, bowlSize: 3, orders: "LUSMBPCMPGUMB",
                maxLaps: 3, compostLimit: 3, two: 85f, three: 70f, noWilt: true,
                "SSB,MPC*,BMCC", "MUUM,PMP,BBU*", "ULL,BPM,PBM", "LSP,MGU,GMGU*"), new Color(0.35f, 0.65f, 0.80f), "Boss"),
            Badge(Level("Level46_CoronationHall", f, "Coronation Hall",
                "The coronation! Every rule from every world is back.",
                loopSlots: 11, beltSpeed: 4.0f, openBowls: 3, bowlSize: 3, orders: "MPBGULGLGSLMC",
                maxLaps: 3, compostLimit: 3, two: 85f, three: 60f, noWilt: true,
                "PGB,LGSB*", "GGL,UBG,MMSL*", "MMG,PLLM,GCCC*", "PMG,UGLU*,LSLL"), new Color(0.85f, 0.65f, 0.15f), ""),
            Badge(Level("Level47_RoyalBakery", f, "Royal Bakery",
                "One bowl again, on a fast ribbon.",
                loopSlots: 9, beltSpeed: 4.0f, openBowls: 1, bowlSize: 3, orders: "SLBBUSBPG",
                maxLaps: 4, compostLimit: 3, two: 75f, three: 65f, noWilt: true,
                "BSL,PS,SB", "BL,BU*,PBP", "LSB,SUG", "BU,SBB,GG"), new Color(0.85f, 0.65f, 0.15f), ""),
            Badge(Level("Level48_GoldenBanquet", f, "Golden Banquet",
                "Bowls of five and covered crates.",
                loopSlots: 12, beltSpeed: 4.0f, openBowls: 3, bowlSize: 5, orders: "MBMGCCLP",
                maxLaps: 3, compostLimit: 3, two: 45f, three: 40f, noWilt: true,
                "GCC,LCCL", "CGPG,MMPG,MMC*", "MMM,LBBB*,PMCC*", "MBM,LBG,LPPCC*"), new Color(0.85f, 0.65f, 0.15f), ""),
            Badge(Level("Level49_CrownProcession", f, "Crown Procession",
                "Two bowls and every food. Nearly there!",
                loopSlots: 11, beltSpeed: 4.0f, openBowls: 2, bowlSize: 3, orders: "BPBSCBUSMLG",
                maxLaps: 3, compostLimit: 3, two: 60f, three: 50f, noWilt: true,
                "SBPB,UUBS*,GML", "SBB,CBMB", "PPS,LSG*", "BCU,BCS*,MLG*"), new Color(0.85f, 0.65f, 0.15f), ""),
            Badge(Level("Level50_TheGrandCoronation", f, "The Grand Coronation",
                "The final feast! Serve every order and crown Queen Mirabel.",
                loopSlots: 11, beltSpeed: 4.5f, openBowls: 3, bowlSize: 3, orders: "MPBGULGLGSLMC",
                maxLaps: 3, compostLimit: 3, two: 60f, three: 55f, noWilt: true,
                "MBG,LGLG*", "GLU,PSB,MLSM*", "GMM,LMLL,LCLG*", "PGG,UBGU*,CPSC"), new Color(0.85f, 0.65f, 0.15f), "Boss"),
        };

        LevelDatabase db = LoadOrCreate<LevelDatabase>(DatabasePath, out _);
        var so = new SerializedObject(db);
        SerializedProperty list = Prop(so, "levels");
        // Keep the existing order (Aliya may have changed it) and add any level that is missing.
        // Time limits, a bit longer than each level's 2-star time (only set if still 0, so
        // Inspector tuning survives a rebuild).
        float[] limits = { 75f, 105f, 135f, 165f, 260f,
            70f, 115f, 75f, 135f, 115f, 60f, 85f, 85f, 75f, 130f, 65f, 75f, 55f, 100f, 60f, 50f, 75f, 45f, 70f, 90f,
            70f, 115f, 60f, 95f, 100f, 65f, 80f, 60f, 55f, 85f, 55f, 80f, 55f, 55f, 55f, 60f, 75f, 50f, 55f, 90f, 90f, 80f, 50f, 65f, 65f };
        for (int i = 0; i < levels.Count && i < limits.Length; i++) TimeLimit(levels[i], limits[i]);

        // Drop empty entries (a level asset that was deleted), so the list has no gaps.
        for (int i = list.arraySize - 1; i >= 0; i--)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == null) list.DeleteArrayElementAtIndex(i);

        var present = new HashSet<Object>();
        for (int i = 0; i < list.arraySize; i++) present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
        foreach (PuzzleLevel lvl in levels)
        {
            if (present.Contains(lvl)) continue;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = lvl;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return db;
    }

    // ---------- Extras (gift basket, wheel, stickers, recipes, looks, garden, modes) ----------

    private const string ExtrasPath = Root + "/Data/ExtrasConfig.asset";

    /// <summary>
    /// Creates the ExtrasConfig once (its defaults are written in ExtrasConfig.cs, so Inspector
    /// tuning survives rebuilds), fills each empty garden model from its file name, and links
    /// it into the GameConfig.
    /// </summary>
    private static void BuildExtras(GameConfig config)
    {
        ExtrasConfig extras = LoadOrCreate<ExtrasConfig>(ExtrasPath, out _);
        foreach (ExtrasConfig.GardenItem item in extras.Garden)
            if (item.model == null && !string.IsNullOrEmpty(item.modelName)) item.model = FindModel(item.modelName);
        EditorUtility.SetDirty(extras);

        if (config != null)
        {
            var so = new SerializedObject(config);
            SerializedProperty field = Prop(so, "extras");
            if (field != null && field.objectReferenceValue == null)
            {
                field.objectReferenceValue = extras;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        AssetDatabase.SaveAssets();
    }

    // ---------- Worlds (final project) ----------

    /// <summary>
    /// The ten world environments (one per five levels), listed in the LevelDatabase.
    /// Props stand only in the free ground below the loop (and, in world 1, beside the
    /// shelf), never on the loop, the crates or under the HUD.
    /// </summary>
    private static void BuildWorlds(LevelDatabase db)
    {
        var worlds = new List<WorldEnvironment>
        {
            World("World1_DewdropMeadow", "Dewdrop Meadow",
                new Color(0.93f, 0.90f, 0.99f), CameraBackground, Color.white, LightIntensity, AmbientColor,
                AmbientEffect.Petals, new Color(1f, 0.74f, 0.84f), 5f,
                Prop("tree_single_A", -DecorTreeX, DecorTreeZ, DecorTreeSize, 20f),
                Prop("tree_single_B", DecorTreeX, DecorTreeZ, DecorTreeSize, -35f),
                Prop("pumpkin_orange", DecorPumpkinX, DecorPumpkinZ, DecorPumpkinSize, 160f),
                Prop("lantern_standing", DecorLanternX, DecorLanternZ, DecorLanternSize, 180f)),

            World("World2_HoneybeeOrchard", "Honeybee Orchard",
                new Color(0.93f, 0.94f, 0.80f), new Color(0.96f, 0.86f, 0.62f), new Color(1f, 0.95f, 0.84f), 1.25f,
                new Color(0.78f, 0.74f, 0.62f), AmbientEffect.Pollen, new Color(1f, 0.85f, 0.30f), 8f,
                Prop("trees_B_medium", -3.9f, -4.4f, 2.0f, 20f),
                Prop("tree_pine_yellow_medium", 4.0f, -4.5f, 1.9f, -30f),
                Prop("wheelbarrow", -1.6f, -5.4f, 1.1f, 30f),
                Prop("crate_A_small", -0.5f, -5.9f, 0.55f, 10f),
                Prop("barrel", 0.5f, -5.8f, 0.6f, 0f),
                Prop("sack", 1.5f, -5.7f, 0.5f, 40f)),

            World("World3_MoonlitMill", "Moonlit Mill",
                new Color(0.66f, 0.66f, 0.86f), new Color(0.20f, 0.20f, 0.40f), new Color(0.72f, 0.78f, 1f), 0.95f,
                new Color(0.48f, 0.48f, 0.68f), AmbientEffect.Fireflies, new Color(1f, 0.95f, 0.50f), 10f,
                Prop("building_windmill_blue", -3.7f, -4.5f, 2.6f, 25f),
                Prop("trees_B_medium", 4.0f, -4.4f, 1.8f, 0f),
                Prop("lantern_standing", -1.5f, -5.3f, 1.0f, 180f),
                Prop("candle_triple", 0.6f, -5.7f, 0.5f, 0f),
                Prop("lantern_standing", 2.2f, -5.6f, 1.0f, 180f)),

            World("World4_FrostyCellar", "Frosty Cellar",
                new Color(0.86f, 0.93f, 0.98f), new Color(0.72f, 0.84f, 0.95f), new Color(0.88f, 0.95f, 1f), 1.15f,
                new Color(0.70f, 0.78f, 0.88f), AmbientEffect.Snow, Color.white, 14f,
                Prop("mountain_B", -3.8f, -4.6f, 2.4f, 0f),
                Prop("rock_single_C", 4.0f, -4.3f, 1.0f, 30f),
                Prop("jar_B_large", -1.5f, -5.3f, 0.8f, 0f),
                Prop("jar_C_large", -0.6f, -5.8f, 0.7f, 20f),
                Prop("crate_cheese", 1.0f, -5.6f, 1.0f, -15f),
                Prop("barrel", 3.8f, -5.7f, 0.7f, 0f)),

            World("World5_QueensPalace", "Queen's Palace",
                new Color(0.98f, 0.88f, 0.90f), new Color(0.95f, 0.72f, 0.80f), new Color(1f, 0.92f, 0.80f), 1.3f,
                new Color(0.80f, 0.70f, 0.74f), AmbientEffect.Sparkles, new Color(1f, 0.85f, 0.35f), 12f,
                Prop("building_castle_red", -3.7f, -4.7f, 2.8f, 20f),
                Prop("building_tower_A_red", 4.0f, -4.5f, 2.2f, -20f),
                Prop("flag_red", -1.6f, -5.0f, 1.1f, 0f),
                Prop("table_round_A_decorated", 0.4f, -5.7f, 1.1f, 15f),
                Prop("flag_red", 2.4f, -5.4f, 1.1f, 0f)),

            // Levels 26-50: five more worlds.
            World("World6_SugarplumBakery", "Sugarplum Bakery",
                new Color(0.99f, 0.90f, 0.86f), new Color(0.98f, 0.78f, 0.80f), new Color(1f, 0.94f, 0.88f), 1.25f,
                new Color(0.82f, 0.72f, 0.72f), AmbientEffect.Sparkles, new Color(1f, 0.75f, 0.85f), 8f,
                Prop("kitchencabinet", -3.8f, -4.5f, 2.0f, 15f),
                Prop("barrel", 3.9f, -4.6f, 0.8f, 0f),
                Prop("jar_A_medium", -1.6f, -5.3f, 0.7f, 0f),
                Prop("table_round_A_decorated", 0.4f, -5.7f, 1.1f, 15f),
                Prop("crate_cheese", 2.2f, -5.6f, 0.9f, -15f)),

            World("World7_PumpkinHollow", "Pumpkin Hollow",
                new Color(0.96f, 0.88f, 0.74f), new Color(0.95f, 0.72f, 0.50f), new Color(1f, 0.88f, 0.72f), 1.2f,
                new Color(0.78f, 0.66f, 0.56f), AmbientEffect.Petals, new Color(0.95f, 0.55f, 0.25f), 7f,
                Prop("tree_single_B", -3.9f, -4.4f, 2.0f, 20f),
                Prop("pumpkin_orange", 4.0f, -4.6f, 1.1f, 160f),
                Prop("wheelbarrow", -1.5f, -5.4f, 1.1f, 30f),
                Prop("pumpkin_orange", 0.4f, -5.8f, 0.7f, 200f),
                Prop("lantern_standing", 2.3f, -5.5f, 1.0f, 180f)),

            World("World8_StarlightGrove", "Starlight Grove",
                new Color(0.62f, 0.70f, 0.80f), new Color(0.16f, 0.22f, 0.36f), new Color(0.74f, 0.82f, 1f), 0.95f,
                new Color(0.44f, 0.50f, 0.66f), AmbientEffect.Fireflies, new Color(0.70f, 1f, 0.75f), 12f,
                Prop("tree_pine_yellow_medium", -3.8f, -4.4f, 2.0f, 0f),
                Prop("trees_B_medium", 4.0f, -4.4f, 1.9f, 0f),
                Prop("candle_triple", -1.4f, -5.5f, 0.5f, 0f),
                Prop("lantern_standing", 0.6f, -5.8f, 1.0f, 180f),
                Prop("rock_single_C", 2.4f, -5.5f, 0.8f, 30f)),

            World("World9_CrystalCaves", "Crystal Caves",
                new Color(0.84f, 0.88f, 0.96f), new Color(0.52f, 0.56f, 0.78f), new Color(0.86f, 0.88f, 1f), 1.1f,
                new Color(0.60f, 0.62f, 0.80f), AmbientEffect.Sparkles, new Color(0.75f, 0.90f, 1f), 12f,
                Prop("mountain_B", -3.8f, -4.6f, 2.4f, 0f),
                Prop("rock_single_C", 4.0f, -4.4f, 1.2f, 30f),
                Prop("jar_C_large", -1.5f, -5.4f, 0.8f, 20f),
                Prop("rock_single_C", 0.5f, -5.8f, 0.7f, -40f),
                Prop("jar_B_large", 2.4f, -5.6f, 0.8f, 0f)),

            World("World10_QueensCoronation", "Queen's Coronation",
                new Color(1f, 0.94f, 0.80f), new Color(0.98f, 0.82f, 0.62f), new Color(1f, 0.94f, 0.82f), 1.3f,
                new Color(0.84f, 0.76f, 0.66f), AmbientEffect.Sparkles, new Color(1f, 0.84f, 0.30f), 16f,
                Prop("building_tower_A_red", -3.8f, -4.6f, 2.2f, 20f),
                Prop("building_castle_red", 4.0f, -4.7f, 2.6f, -20f),
                Prop("flag_red", -1.6f, -5.1f, 1.1f, 0f),
                Prop("table_round_A_decorated", 0.4f, -5.7f, 1.1f, 15f),
                Prop("flag_red", 2.4f, -5.4f, 1.1f, 0f)),
        };

        // Fill the database's world list only where it is empty (keeps hand-made changes).
        var so = new SerializedObject(db);
        SerializedProperty list = Prop(so, "worlds");
        for (int i = 0; i < worlds.Count; i++)
        {
            // Growing a serialized list COPIES the last entry into the new slot (it is not
            // empty), so a new slot, or one holding another of these worlds, is set too.
            bool added = i >= list.arraySize;
            if (added) list.arraySize = i + 1;
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            Object current = item.objectReferenceValue;
            bool wrongWorld = current != null && current != worlds[i] && worlds.Contains(current as WorldEnvironment);
            if (added || current == null || wrongWorld) item.objectReferenceValue = worlds[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(db);
    }

    /// <summary>Creates one world asset (only if it doesn't exist yet, so tuning survives).</summary>
    private static WorldEnvironment World(string file, string title, Color ground, Color sky, Color light, float intensity,
        Color ambient, AmbientEffect effect, Color effectColor, float rate, params PropSpot[] props)
    {
        WorldEnvironment world = LoadOrCreate<WorldEnvironment>($"{WorldsDir}/{file}.asset", out bool created);
        if (!created && world.Props.Count > 0) return world;
        world.Configure(title, ground, sky, light, intensity, ambient, effect, effectColor, rate,
            props.Where(p => p.model != null).ToList()); // a missing model is just left out
        EditorUtility.SetDirty(world);
        return world;
    }

    private static PropSpot Prop(string modelName, float x, float z, float size, float turnY) =>
        new PropSpot(FindModel(modelName), new Vector3(x, 0f, z), size, turnY);

    private static void TimeLimit(PuzzleLevel level, float seconds)
    {
        var so = new SerializedObject(level);
        SerializedProperty p = Prop(so, "timeLimit");
        if (p.floatValue > 0f) return;
        p.floatValue = seconds;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Sets a level's HUD badge colour and word, only if they are still unset.</summary>
    private static PuzzleLevel Badge(PuzzleLevel level, Color color, string label)
    {
        var so = new SerializedObject(level);
        SerializedProperty c = Prop(so, "badgeColor");
        if (c.colorValue.a <= 0f)
        {
            c.colorValue = color;
            Prop(so, "badgeLabel").stringValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return level;
    }

    /// <summary>
    /// Creates one level (only if it doesn't exist yet). Lanes are written as text:
    /// "SSS,BBP*" = a crate of 3 strawberries, then a leaf-covered crate of B, B, P.
    /// </summary>
    private static PuzzleLevel Level(string file, Dictionary<char, IngredientType> f, string title, string hint,
        int loopSlots, float beltSpeed, int openBowls, int bowlSize, string orders,
        int maxLaps, int compostLimit, float two, float three, bool noWilt, params string[] lanes)
    {
        PuzzleLevel level = LoadOrCreate<PuzzleLevel>($"{LevelsDir}/{file}.asset", out bool created);
        // Keep Inspector tuning, but fill an asset that is still empty (no lanes), e.g. one that
        // was half-made when its file was deleted outside Unity.
        if (!created && level.Lanes.Count > 0) return level;

        var laneData = new List<LaneData>();
        foreach (string lane in lanes)
        {
            var crates = new List<CrateData>();
            foreach (string crate in lane.Split(','))
            {
                bool covered = crate.EndsWith("*");
                List<IngredientType> items = crate.TrimEnd('*').Select(c => f[c]).ToList();
                crates.Add(new CrateData(items, covered));
            }
            laneData.Add(new LaneData(crates));
        }

        level.Configure(title, hint, loopSlots, beltSpeed, openBowls, bowlSize,
            orders.Select(c => f[c]).ToList(), laneData, maxLaps, compostLimit, two, three, noWilt);
        EditorUtility.SetDirty(level);

        if (!level.Validate(out string msg))
            Debug.LogError($"Builder: {title} is not winnable:\n{msg}", level);
        return level;
    }

    // ---------- Materials ----------

    private class Materials
    {
        public Material ground, gate, crate, leafCover, bowl, compost, ingredient, belt, particle;
    }

    private static Materials BuildMaterials()
    {
        const string lit = "Universal Render Pipeline/Lit";
        const string unlit = "Universal Render Pipeline/Unlit";
        const string particles = "Universal Render Pipeline/Particles/Unlit";
        return new Materials
        {
            ground = Mat("Ground", new Color(0.93f, 0.90f, 0.99f), lit, "Standard"),
            gate = Mat("Gate", new Color(0.56f, 0.84f, 0.71f), lit, "Standard"),
            crate = Mat("Crate", new Color(0.77f, 0.55f, 0.31f), lit, "Standard"),
            leafCover = Mat("LeafCover", new Color(0.36f, 0.64f, 0.35f), lit, "Standard"),
            bowl = Mat("Bowl", Color.white, lit, "Standard"),
            compost = Mat("Compost", new Color(0.55f, 0.35f, 0.24f), lit, "Standard"),
            ingredient = Mat("Ingredient", Color.white, lit, "Standard"),
            belt = TwoSided(Mat("Belt", new Color(0.97f, 0.63f, 0.77f), unlit, "Unlit/Color")),
            particle = ParticleMat("Particle", particles),
        };
    }

    /// <summary>Loads Materials/name.mat or creates it with the first shader that exists.</summary>
    private static Material Mat(string name, Color color, params string[] shaderNames)
    {
        string path = $"{MaterialsDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        Shader shader = shaderNames.Select(Shader.Find).FirstOrDefault(s => s != null);
        mat = new Material(shader) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    /// <summary>
    /// Draws both faces (Cull Off), so the flat belt is visible whichever way its
    /// triangles face. Applied every build, so the existing Belt.mat gets it too.
    /// </summary>
    private static Material TwoSided(Material mat)
    {
        if (mat.HasProperty("_Cull"))
        {
            mat.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    /// <summary>Soft round transparent particles (URP Particles/Unlit set to Transparent).</summary>
    private static Material ParticleMat(string name, string shaderName)
    {
        string path = $"{MaterialsDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        Shader shader = Shader.Find(shaderName) ?? Shader.Find("Sprites/Default");
        mat = new Material(shader) { name = name };
        Texture2D dot = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", dot);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", dot);
        if (mat.HasProperty("_Surface"))
        {
            // URP's "Surface Type: Transparent, Blend: Alpha", set by hand because no Inspector runs.
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ---------- Scene ----------

    private static void BuildWorld(LevelDatabase database, Materials mats)
    {
        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(PixieUIBuilder.ThemePath);
        TMP_FontAsset font = theme != null ? theme.Font : TMP_Settings.defaultFontAsset;

        // Camera + light
        Camera cam = BuildCamera();
        Light sun = BuildLight();
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = AmbientColor;

        // Ground
        GameObject ground = Primitive(PrimitiveType.Plane, "Ground", null, GroundPosition, GroundScale, mats.ground);

        // Ribbon Loop: path + conveyor + belt line + gate marker
        var loopGo = new GameObject("Ribbon Loop");
        LoopPath path = loopGo.AddComponent<LoopPath>();
        path.GenerateWaypoints();
        LoopConveyor conveyor = loopGo.AddComponent<LoopConveyor>();
        Wire(conveyor, "path", path);
        BuildBelt(loopGo, path, mats.belt);
        Primitive(PrimitiveType.Cube, "Drop Gate", loopGo.transform, path.GatePoint + Vector3.up * GateMarkerScale.y / 2f,
            GateMarkerScale, mats.gate);

        // Counter: three bowls
        var counter = new GameObject("Counter");
        var bowls = new Bowl[BowlX.Length];
        for (int i = 0; i < BowlX.Length; i++)
            bowls[i] = BuildBowl(i, counter.transform, new Vector3(BowlX[i], 0f, BowlZ), mats.bowl, font);

        // Compost Pot
        CompostPot compost = BuildCompost(mats.compost, font);

        // Pantry Shelf: crates are created here at runtime by GameplayManager
        var shelf = new GameObject("Pantry Shelf");
        shelf.transform.position = ShelfPosition;

        // UI
        (Canvas canvas, HUD hud) = BuildUI();

        // Systems
        var systems = new GameObject("Systems");
        InputController input = systems.AddComponent<InputController>();
        Wire(input, "cam", cam);

        GameplayManager manager = systems.AddComponent<GameplayManager>();
        Wire(manager, "conveyor", conveyor);
        Wire(manager, "path", path);
        WireArray(manager, "bowls", bowls);
        Wire(manager, "compost", compost);
        Wire(manager, "lanesRoot", shelf.transform);
        Wire(manager, "input", input);
        Wire(manager, "hud", hud);
        Wire(manager, "crateMaterial", mats.crate);
        Wire(manager, "coverMaterial", mats.leafCover);
        Wire(manager, "ingredientMaterial", mats.ingredient);
        Wire(manager, "cratePrefab", FindModel("crate")); // empty = brown box
        Wire(manager, "beltRenderer", loopGo.transform.Find("Belt").GetComponent<Renderer>());
        Wire(hud, "manager", manager);
        Wire(hud, "pipModel", AssetDatabase.LoadAssetAtPath<GameObject>(PixieArtImporter.MagePath));
        Wire(hud, "ingredientMaterial", mats.ingredient);
        Wire(hud, "compostAnchor", compost.transform);

        BuildFeedback(systems.transform, cam, canvas, mats.particle);

        // Each world dresses the board differently (colours, props, particles) at Play time.
        WorldScenery scenery = systems.AddComponent<WorldScenery>();
        Wire(scenery, "ground", ground.GetComponent<Renderer>());
        Wire(scenery, "cam", cam);
        Wire(scenery, "sun", sun);
        Wire(scenery, "particleMaterial", mats.particle);
        Wire(manager, "scenery", scenery);

        // Art-only extra: skipped if its files are missing. (The decoration is per world now.)
        BuildQueen();

        Selection.activeGameObject = systems;
    }

    private static Camera BuildCamera()
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = CameraSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CameraBackground;
        go.transform.rotation = Quaternion.Euler(CameraRotation);
        // Step back along the view direction so the board centre is in the middle of the screen.
        go.transform.position = BoardCentre - go.transform.forward * CameraDistance;
        go.AddComponent<AudioListener>();

        // Cinemachine (course topic): the brain on the real camera copies whatever the active
        // CinemachineCamera says. Ours is a FIXED camera (no Follow / LookAt target) in exactly
        // the same spot, with an Impulse Listener so GameFeedback can shake it with impulses.
        go.AddComponent<CinemachineBrain>();
        var vcamGo = new GameObject("Fixed Camera (Cinemachine)");
        vcamGo.transform.SetPositionAndRotation(go.transform.position, go.transform.rotation);
        CinemachineCamera vcam = vcamGo.AddComponent<CinemachineCamera>();
        vcam.Lens = LensSettings.FromCamera(cam); // same orthographic size and clip planes
        // Taller phones than 16:9 would cut off the loop's sides; CameraFit zooms out just enough.
        CameraFit fit = vcamGo.AddComponent<CameraFit>();
        var fitSo = new SerializedObject(fit);
        fitSo.FindProperty("designSize").floatValue = CameraSize;
        fitSo.ApplyModifiedPropertiesWithoutUndo();
        CinemachineImpulseListener listener = vcamGo.AddComponent<CinemachineImpulseListener>();
        listener.UseCameraSpace = true; // shake along the screen's own left/right and up/down
        listener.Gain = 1f;
        listener.ChannelMask = 1;
        return cam;
    }

    private static Light BuildLight()
    {
        var go = new GameObject("Directional Light");
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = LightIntensity;
        light.shadows = LightShadows.Soft;
        go.transform.rotation = Quaternion.Euler(LightRotation);
        return light;
    }

    /// <summary>
    /// The pink belt as a flat ribbon mesh lying on the ground, built from the loop's shape.
    /// (A LineRenderer was tried first: on these tight corners it bulged and wobbled.)
    /// The shape is sampled with many steps per corner, so the curves look smooth, while
    /// the gameplay path keeps its 25 waypoints.
    /// </summary>
    private static void BuildBelt(GameObject loopGo, LoopPath path, Material beltMat)
    {
        List<Vector3> centre = path.ShapePoints(BeltCornerSteps);
        int n = centre.Count;
        float half = BeltWidth / 2f;

        var vertices = new Vector3[n * 2];
        var normals = new Vector3[n * 2];
        for (int i = 0; i < n; i++)
        {
            Vector3 prev = centre[(i - 1 + n) % n];
            Vector3 here = centre[i];
            Vector3 next = centre[(i + 1) % n];

            // Sideways direction of the segment before and after this point (flat on the ground).
            Vector3 side1 = Vector3.Cross(Vector3.up, (here - prev).normalized);
            Vector3 side2 = Vector3.Cross(Vector3.up, (next - here).normalized);
            // "Miter": the average sideways direction, made longer at a bend so the
            // ribbon keeps the same width everywhere instead of pinching at corners.
            Vector3 miter = (side1 + side2).normalized;
            float length = half / Mathf.Max(0.1f, Vector3.Dot(miter, side1));

            Vector3 lift = Vector3.up * BeltLift;
            vertices[2 * i] = here + miter * length + lift;      // one edge
            vertices[2 * i + 1] = here - miter * length + lift;  // other edge
            normals[2 * i] = Vector3.up;
            normals[2 * i + 1] = Vector3.up;
        }

        // Two triangles between every pair of neighbouring points, wrapping round to the start.
        var triangles = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            int a0 = 2 * i, b0 = 2 * i + 1;
            int a1 = 2 * ((i + 1) % n), b1 = a1 + 1;
            int t = i * 6;
            triangles[t] = a0; triangles[t + 1] = a1; triangles[t + 2] = b0;
            triangles[t + 3] = b0; triangles[t + 4] = a1; triangles[t + 5] = b1;
        }

        var mesh = new Mesh { name = "Belt Mesh", vertices = vertices, normals = normals, triangles = triangles };
        mesh.RecalculateBounds();

        var beltGo = new GameObject("Belt");
        beltGo.transform.SetParent(loopGo.transform, false); // loop root is at the origin: local = world
        beltGo.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = beltGo.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = beltMat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static Bowl BuildBowl(int index, Transform parent, Vector3 position, Material mat, TMP_FontAsset font)
    {
        var root = new GameObject($"Bowl {index + 1}");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        Bowl bowl = root.AddComponent<Bowl>();

        // The bowl model fitted to the width, or a flat white cylinder.
        // (A cylinder is 2 units tall, so Y scale h makes it 2h tall; lift it by h to sit on the ground.)
        GameObject body = ModelOrPrimitive("bowl", root.transform, BowlWidth, PrimitiveType.Cylinder,
            new Vector3(BowlWidth, BowlHeight, BowlWidth), mat);

        var receive = new GameObject("ReceivePoint").transform;
        receive.SetParent(root.transform, false);
        receive.localPosition = new Vector3(0f, TopOf(body, root.transform) + ReceiveAbove, 0f);

        TextMeshPro label = Label(root.transform, BowlLabelPos, font);

        Wire(bowl, "body", body.transform);
        Wire(bowl, "receivePoint", receive);
        Wire(bowl, "label", label);
        return bowl;
    }

    private static CompostPot BuildCompost(Material mat, TMP_FontAsset font)
    {
        var root = new GameObject("Compost Pot");
        root.transform.position = CompostPosition;
        CompostPot pot = root.AddComponent<CompostPot>();

        GameObject body = ModelOrPrimitive("pot_large", root.transform, CompostWidth, PrimitiveType.Cylinder,
            new Vector3(CompostWidth, CompostHeight, CompostWidth), mat);

        var receive = new GameObject("ReceivePoint").transform;
        receive.SetParent(root.transform, false);
        receive.localPosition = new Vector3(0f, TopOf(body, root.transform) + ReceiveAbove, 0f);

        TextMeshPro label = Label(root.transform, CompostLabelPos, font);

        Wire(pot, "body", body.transform);
        Wire(pot, "receivePoint", receive);
        Wire(pot, "label", label);
        return pot;
    }

    /// <summary>A 3D text label turned to face the camera.</summary>
    private static TextMeshPro Label(Transform parent, Vector3 localPos, TMP_FontAsset font)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.rotation = Quaternion.Euler(CameraRotation);
        TextMeshPro tm = go.AddComponent<TextMeshPro>(); // TextMeshPro text in the 3D world
        tm.font = font;
        tm.fontSize = LabelFontSize;
        tm.rectTransform.sizeDelta = LabelBox;
        tm.alignment = TextAlignmentOptions.Center;
        tm.textWrappingMode = TextWrappingModes.NoWrap;
        tm.color = LabelColor;
        tm.richText = true; // lets the label use <b>bold</b> for the count
        return tm;
    }

    private static (Canvas, HUD) BuildUI()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        // Screen Space - Overlay, 1080 × 1920, Expand: the same setup as every canvas (UIFactory).
        UIFactory.ConfigureCanvas(canvas, UIFactory.HudOrder);
        HUD hud = canvasGo.AddComponent<HUD>();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions(); // without actions the buttons would not react
#else
        es.AddComponent<StandaloneInputModule>();
#endif
        return (canvas, hud);
    }

    private static void BuildFeedback(Transform systems, Camera cam, Canvas canvas, Material particleMat)
    {
        var go = new GameObject("Feedback");
        go.transform.SetParent(systems, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        GameFeedback feedback = go.AddComponent<GameFeedback>();

        ParticleSystem burst = Particles("Serve Burst", go.transform, particleMat, 0.6f, 3f, 0.2f);
        ParticleSystem puff = Particles("Wilt Puff", go.transform, particleMat, 0.8f, 1.2f, 0.3f);

        Wire(feedback, "serveBurst", burst);
        Wire(feedback, "wiltPuff", puff);
        Wire(feedback, "cameraTransform", cam.transform);

        // Cinemachine impulse: one source for every shake. Uniform = same strength for any
        // listener, Rumble = a short wobble. Strength and length are set per shake in code.
        CinemachineImpulseSource impulse = go.AddComponent<CinemachineImpulseSource>();
        impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble;
        impulse.ImpulseDefinition.ImpulseChannel = 1;
        impulse.DefaultVelocity = new Vector3(1f, 0.6f, 0f); // diagonal on screen (camera space)
        Wire(feedback, "impulse", impulse);
        Wire(feedback, "popLayer", canvas.GetComponent<RectTransform>());

        // Kenney interface sounds; a missing file leaves the slot empty -> generated tone.
        Wire(feedback, "releaseClip", FindArt<AudioClip>("pluck_001"));
        Wire(feedback, "chimeClip", FindArt<AudioClip>("confirmation_001"));
        Wire(feedback, "rejectClip", FindArt<AudioClip>("error_004"));
        Wire(feedback, "wiltClip", FindArt<AudioClip>("drop_003"));
        Wire(feedback, "winClip", FindArt<AudioClip>("confirmation_004"));
        Wire(feedback, "loseClip", FindArt<AudioClip>("error_006"));
    }

    // ---------- Art (A3-8) ----------

    private static readonly string[] ModelExtensions = { ".fbx", ".obj", ".glb", ".gltf", ".prefab" };

    /// <summary>
    /// Finds an asset under Assets/_Game/Art by file name (case-insensitive), e.g. "Lemon"
    /// finds Food/lemon.fbx. Returns null if there is none, so the greybox is used.
    /// </summary>
    private static T FindArt<T>(string fileName, params string[] extensions) where T : Object
    {
        if (!AssetDatabase.IsValidFolder(ArtDir)) return null;
        foreach (string guid in AssetDatabase.FindAssets(fileName, new[] { ArtDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileNameWithoutExtension(path).Equals(fileName, StringComparison.OrdinalIgnoreCase)) continue;
            if (extensions.Length > 0 && !extensions.Contains(Path.GetExtension(path).ToLowerInvariant())) continue;
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
        }
        return null;
    }

    private static GameObject FindModel(string fileName) => FindArt<GameObject>(fileName, ModelExtensions);

    /// <summary>The named model fitted to 'size' wide and sitting on the ground, or a primitive if it's missing.</summary>
    private static GameObject ModelOrPrimitive(string modelName, Transform parent, float size,
        PrimitiveType fallback, Vector3 fallbackScale, Material fallbackMat)
    {
        GameObject model = FindModel(modelName);
        if (model != null)
        {
            GameObject body = ModelFit.Spawn(model, parent, size, true, Vector3.zero, true);
            body.name = "Body";
            return body;
        }
        return Primitive(fallback, "Body", parent, new Vector3(0f, fallbackScale.y, 0f), fallbackScale, fallbackMat, local: true);
    }

    /// <summary>Height of the top of 'body' above 'root' (from the renderers' bounds).</summary>
    private static float TopOf(GameObject body, Transform root) =>
        ModelFit.TryGetBounds(body, out Bounds b) ? b.max.y - root.position.y : 0f;

    /// <summary>
    /// Queen Mirabel: the KayKit Mage inside the loop, with an Animator Controller holding
    /// Idle_A (default) plus Cheer, Flinch and Sad reactions on triggers. No Mage file = no queen; no clips = she stands still.
    /// </summary>
    private static void BuildQueen()
    {
        GameObject mage = AssetDatabase.LoadAssetAtPath<GameObject>(PixieArtImporter.MagePath);
        if (mage == null) return;

        var root = new GameObject("Queen Mirabel");
        root.transform.position = QueenPosition;
        // Rotated 180 degrees so she faces the camera; fitted by her tallest side (her height).
        GameObject model = ModelFit.Spawn(mage, root.transform, QueenHeight, true, new Vector3(0f, 180f, 0f), false);

        Animator animator = model.GetComponentInChildren<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false; // stay on the spot
        animator.runtimeAnimatorController = BuildQueenController();

        QueenMirabel queen = root.AddComponent<QueenMirabel>();
        Wire(queen, "animator", animator);
    }

    private static UnityEditor.Animations.AnimatorController BuildQueenController()
    {
        EnsureMageAnimations();
        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(PixieArtImporter.AnimationsPath)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__"))
            .ToArray();
        AnimationClip idle = clips.FirstOrDefault(c => c.name == QueenIdleState);
        if (idle == null)
        {
            Debug.LogWarning("Builder: no Idle_A clip found in Rig_Medium_General.fbx, so Queen Mirabel stays still.");
            return null;
        }

        // Made fresh each build so it always matches the current clips.
        AssetDatabase.DeleteAsset(QueenControllerPath);
        var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(QueenControllerPath);
        UnityEditor.Animations.AnimatorStateMachine sm = controller.layers[0].stateMachine;

        // State 1: Idle (default, loops).
        UnityEditor.Animations.AnimatorState idleState = sm.AddState(QueenIdleState);
        idleState.motion = idle;
        sm.defaultState = idleState;

        // States 2-4: each starts from Any State when its trigger is set, plays once, then
        // goes back to Idle on its own (exit time). QueenMirabel only sets the triggers.
        AddReaction(controller, sm, idleState, clips, QueenCheerState, QueenMirabel.WinTrigger);
        AddReaction(controller, sm, idleState, clips, QueenFlinchState, QueenMirabel.FlinchTrigger);
        AddReaction(controller, sm, idleState, clips, QueenSadState, QueenMirabel.LoseTrigger);
        return controller;
    }

    /// <summary>Adds one reaction state: Any State --trigger--> state --exit time--> Idle.</summary>
    private static void AddReaction(UnityEditor.Animations.AnimatorController controller,
        UnityEditor.Animations.AnimatorStateMachine sm, UnityEditor.Animations.AnimatorState idle,
        AnimationClip[] clips, string clipName, string trigger)
    {
        AnimationClip clip = clips.FirstOrDefault(c => c.name == clipName);
        if (clip == null)
        {
            Debug.LogWarning($"Builder: no {clipName} clip in Rig_Medium_General.fbx, so Queen Mirabel skips that reaction.");
            return;
        }
        controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        UnityEditor.Animations.AnimatorState state = sm.AddState(clipName);
        state.motion = clip;

        UnityEditor.Animations.AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
        enter.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, trigger);
        enter.canTransitionToSelf = false; // a second trigger mid-reaction does not restart it
        enter.duration = 0.1f;

        UnityEditor.Animations.AnimatorStateTransition back = state.AddTransition(idle);
        back.hasExitTime = true;
        back.exitTime = 0.95f; // when the clip is almost done
        back.duration = 0.2f;
    }

    /// <summary>
    /// The animations file copies the Mage's avatar. If the animations were imported before the
    /// Mage (first import), the copy was skipped; importing again now fixes that.
    /// </summary>
    private static void EnsureMageAnimations()
    {
        if (AssetImporter.GetAtPath(PixieArtImporter.AnimationsPath) is ModelImporter importer &&
            importer.sourceAvatar == null)
            AssetDatabase.ImportAsset(PixieArtImporter.AnimationsPath, ImportAssetOptions.ForceUpdate);
    }

    /// <summary>Trees and pumpkins/lanterns in the empty corners, away from the loop, crates and HUD.</summary>
    /// <summary>A particle system that only emits when GameFeedback calls Emit().</summary>
    private static ParticleSystem Particles(string name, Transform parent, Material mat,
        float lifetime, float speed, float size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.simulationSpace = ParticleSystemSimulationSpace.World; // particles stay where they were born

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f; // no automatic emission

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f)); // shrink 1 -> 0

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    // ---------- Helpers ----------

    /// <summary>A primitive with its collider removed (DestroyImmediate: we are in edit mode).</summary>
    private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position,
        Vector3 scale, Material mat, bool local = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        if (local) go.transform.localPosition = position;
        else go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private static SerializedProperty Prop(SerializedObject so, string field)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
            Debug.LogError($"Builder: field '{field}' not found on {so.targetObject.GetType().Name}. Was it renamed?");
        return p;
    }

    /// <summary>Sets a private [SerializeField] reference, like dragging it in the Inspector.</summary>
    private static void Wire(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = Prop(so, field);
        if (p == null) return;
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireArray(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = Prop(so, field);
        if (p == null) return;
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Restart uses LoadScene, which only works for scenes in Build Settings.</summary>
    public static void AddSceneToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Builds Scenes/Menu.unity: a camera, a 1080 × 1920 Canvas with the MenuUI (which builds
/// every menu screen in code) and an EventSystem. Called at the end of Build Scene. The menu
/// scene is put FIRST in Build Settings, so a build starts on the splash screen.
/// </summary>
public static class PixieMenuBuilder
{
    public const string MenuPath = "Assets/_Game/Scenes/Menu.unity";
    private const string BackgroundsDir = "Assets/_Game/Art/Backgrounds";
    private static readonly Color Background = new Color(0.86f, 0.82f, 0.96f);

    public static void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        cam.orthographic = true;
        camGo.AddComponent<AudioListener>(); // the music plays on the GameManager; someone must hear it

        // A light, so the queen's portrait photo is lit like in the game.
        var lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        MenuUI menu = canvasGo.AddComponent<MenuUI>();

        var so = new SerializedObject(menu);
        // Background pictures (any that are missing simply leave the plain lilac base).
        so.FindProperty("menuBackground").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundsDir + "/menu_bg.png");
        so.FindProperty("shopBackground").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundsDir + "/shop_bg.png");
        so.FindProperty("settingsBackground").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundsDir + "/settings_bg.png");
        so.ApplyModifiedPropertiesWithoutUndo();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif

        EditorSceneManager.SaveScene(scene, MenuPath);
        PixieGreyboxBuilder.AddSceneToBuildSettings(MenuPath); // index 0: the game starts here
        Debug.Log("Pixie Pantry: Menu scene built. Open Scenes/Menu.unity and press Play to start from the splash screen.");
    }
}

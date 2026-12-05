using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for Queen Mirabel's files, applied automatically whenever Unity imports
/// them (an AssetPostprocessor runs inside the import). This replaces the manual steps:
///   - Mage.fbx and Rig_Medium_General.fbx: Rig = Generic.
///   - Rig_Medium_General.fbx: Avatar = Copy From Other Avatar (the Mage's), so the clips
///     drive the Mage's bones.
///   - Idle_A: Loop Time on, so she keeps idling.
/// </summary>
public class PixieArtImporter : AssetPostprocessor
{
    private const string MageFolder = "Assets/_Game/Art/Mage/";
    public const string MagePath = MageFolder + "Mage.fbx";
    public const string AnimationsPath = MageFolder + "Rig_Medium_General.fbx";
    private const string LoopingClip = "Idle_A";

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(MageFolder)) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;

        if (assetPath == AnimationsPath)
        {
            // The Mage may not be imported yet the very first time; then the builder
            // re-imports this file later (see PixieGreyboxBuilder.EnsureMageAnimations).
            Avatar mageAvatar = AssetDatabase.LoadAllAssetsAtPath(MagePath).OfType<Avatar>().FirstOrDefault();
            if (mageAvatar != null)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = mageAvatar;
            }
        }
        else
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
    }

    /// <summary>Menu backgrounds are imported as UI sprites, sharp enough for a 1080 × 1920 screen.</summary>
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Game/Art/Backgrounds/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }

    private void OnPreprocessAnimation()
    {
        if (assetPath != AnimationsPath) return;
        var importer = (ModelImporter)assetImporter;

        // Start from the clips already set up (or the file's defaults) and switch on looping for Idle_A.
        ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0
            ? importer.clipAnimations
            : importer.defaultClipAnimations;
        foreach (ModelImporterClipAnimation clip in clips)
            if (clip.name == LoopingClip) clip.loopTime = true;
        importer.clipAnimations = clips;
    }
}

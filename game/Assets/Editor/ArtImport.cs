using System.IO;
using UnityEditor;
using UnityEngine;

namespace EchoesNorth.EditorTools
{
    /// <summary>Import settings for everything under Assets/Art and Assets/Audio, so nobody has to set them by hand.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private bool Is(string folder) => assetPath.StartsWith("Assets/Art/" + folder + "/");

        private void OnPreprocessModel()
        {
            if (!Is("People") && !Is("Animations")) return;
            var model = (ModelImporter)assetImporter;
            model.animationType = ModelImporterAnimationType.Human;
            model.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            model.materialImportMode = Is("People") ? ModelImporterMaterialImportMode.ImportStandard : ModelImporterMaterialImportMode.None;
            model.importAnimation = Is("Animations");
            model.importBlendShapes = false;
            model.importCameras = false;
            model.importLights = false;
            model.isReadable = Is("People");
        }

        private void OnPreprocessAnimation()
        {
            if (!Is("Animations")) return;
            var model = (ModelImporter)assetImporter;
            var clips = model.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = Path.GetFileNameWithoutExtension(assetPath);
                clip.loopTime = true;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = !(clip.name.Contains("walk") || clip.name.Contains("run"));
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }
            model.clipAnimations = clips;
        }

        private void OnPreprocessAudio()
        {
            // A sound that comes from a place needs one channel. Unity places it left or right.
            ((AudioImporter)assetImporter).forceToMono = true;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var texture = (TextureImporter)assetImporter;
            if (assetPath.Contains("_normal.")) texture.textureType = TextureImporterType.NormalMap;
            if (assetPath.Contains("_hair.")) texture.alphaIsTransparency = true;
            if (assetPath.EndsWith(".hdr"))
            {
                texture.textureShape = TextureImporterShape.TextureCube;
                var settings = new TextureImporterSettings();
                texture.ReadTextureSettings(settings);
                // Blurred steps, so that dull surfaces reflect a dull sky.
                settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                texture.SetTextureSettings(settings);
            }
            texture.maxTextureSize = 2048;
            texture.anisoLevel = 4;
        }
    }
}

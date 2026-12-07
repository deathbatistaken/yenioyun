#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace GardenArcade.Editor
{
    /// <summary>
    /// Mixamo klasörüne atılan FBX animasyonlarını otomatik olarak Humanoid yapar,
    /// tüm kliplerde Root Transform pozisyon/rotasyon ayarlarını poz içine sabitler (Bake Into Pose)
    /// ve döngüsel kliplerin Loop Time / Loop Pose ayarlarını açar.
    /// </summary>
    public class MixamoAnimationPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (assetPath.Contains("_Project/Art/Animations/Mixamo") && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                ModelImporter modelImporter = assetImporter as ModelImporter;
                if (modelImporter != null)
                {
                    modelImporter.animationType = ModelImporterAnimationType.Human;
                    modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                }
            }
        }

        private void OnPreprocessAnimation()
        {
            if (assetPath.Contains("_Project/Art/Animations/Mixamo") && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                ModelImporter modelImporter = assetImporter as ModelImporter;
                if (modelImporter == null) return;

                ModelImporterClipAnimation[] clips = modelImporter.defaultClipAnimations;
                if (clips == null || clips.Length == 0) return;

                string lowerPath = assetPath.ToLowerInvariant();
                bool isLoopClip = lowerPath.Contains("idle") ||
                                  lowerPath.Contains("walk") ||
                                  lowerPath.Contains("run") ||
                                  lowerPath.Contains("carry") ||
                                  lowerPath.Contains("slash");

                for (int i = 0; i < clips.Length; i++)
                {
                    // Root motion sızıntısı ve kamera/pozisyon sıçramasını önlemek için tüm root eksenlerini poz içine kilitle
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = true;

                    if (isLoopClip)
                    {
                        clips[i].loopTime = true;
                        clips[i].loopPose = true;
                    }
                }

                modelImporter.clipAnimations = clips;
            }
        }
    }
}
#endif

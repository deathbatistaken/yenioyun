#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.Customers;
using GardenArcade.Data;
using GardenArcade.Counter;

namespace GardenArcade.Editor
{
    public static class GameSceneEnhancer
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Tools/GardenGame/✨ Apply Complete Game & Visual Enhancement", false, 5)]
        public static void EnhanceEverything()
        {
            Debug.Log("<color=cyan><b>[Enhancer]</b> Kapsamlı geliştirme ve temizlik başlatılıyor...</color>");

            // 0. Asset ve FBX import/materyal ayarlarını güncelle
            AssetIntegrationPipeline.ProcessAllAssets();

            // 1. Animator Controller'ı (BlendTree + UpperBody Slash Mask) temiz kur
            RebuildGardenCharacterAnimator();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Zemin kaplama dokusu ve materyalini hazırla
            SetupGroundGrassMaterial();

            // 3. Player_Hero prefab'ını temizle (tek Animator + temiz hand_r)
            CleanPlayerPrefab();

            // 4. Alet ScriptableObject'lerinin el tutuş (grip) açılarını kalibre et
            FixToolHandGrips();

            // 5. Müşteri ve İşçi prefab'larını tekil Animator + doğru Avatar ile hazırla
            EnsureCustomerPrefabs();
            EnsureWorkerPrefabs();

            // 6. GameSceneBuilder üzerinden sahneyi kusursuz ilerleyiş mantığıyla baştan inşa et
            GameSceneBuilder.BuildFullPlayableScene();

            // 7. Sahneyi kaydet
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log("<color=green><b>[Enhancer]</b> Tüm geliştirmeler, animasyonlar, zemin ve ilerleyiş zinciri tamamlandı!</color>");
        }

        public static void RebuildGardenCharacterAnimator()
        {
            string ctrlPath = "Assets/_Project/Art/Animations/GardenCharacterAnimator.controller";
            string maskPath = "Assets/_Project/Art/Animations/UpperBodyMask.mask";

            AnimationClip idleClip = LoadMixamoClip("Assets/_Project/Art/Animations/Mixamo/Idle.fbx");
            AnimationClip walkClip = LoadMixamoClip("Assets/_Project/Art/Animations/Mixamo/Walk.fbx");
            AnimationClip runClip = LoadMixamoClip("Assets/_Project/Art/Animations/Mixamo/Run.fbx");
            AnimationClip slashClip = LoadMixamoClip("Assets/_Project/Art/Animations/Mixamo/Slash.fbx");
            AnimationClip cheerClip = LoadMixamoClip("Assets/_Project/Art/Animations/Mixamo/Cheer.fbx");

            // UpperBody AvatarMask oluştur (Bacaklar ve gövde Base Layer'da kalsın; sadece kollar ve eller farm hareketini uygulasın)
            AvatarMask upperMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (upperMask == null)
            {
                upperMask = new AvatarMask();
                AssetDatabase.CreateAsset(upperMask, maskPath);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                AvatarMaskBodyPart part = (AvatarMaskBodyPart)i;
                bool enable = part == AvatarMaskBodyPart.LeftArm ||
                              part == AvatarMaskBodyPart.RightArm ||
                              part == AvatarMaskBodyPart.LeftFingers ||
                              part == AvatarMaskBodyPart.RightFingers;
                upperMask.SetHumanoidBodyPartActive(part, enable);
            }
            EditorUtility.SetDirty(upperMask);

            var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsCarrying", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsFarming", AnimatorControllerParameterType.Bool);
            controller.AddParameter("FarmState", AnimatorControllerParameterType.Int);
            controller.AddParameter("Cheer", AnimatorControllerParameterType.Trigger);

            // LAYER 0: Base Layer (1D BlendTree Locomotion + Cheer)
            var baseLayer = controller.layers[0];
            var baseSm = baseLayer.stateMachine;

            var locomotionState = baseSm.AddState("Locomotion");
            var blendTree = new UnityEditor.Animations.BlendTree
            {
                name = "LocomotionBlendTree",
                blendType = UnityEditor.Animations.BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(blendTree, ctrlPath);
            if (idleClip != null) blendTree.AddChild(idleClip, 0f);
            if (walkClip != null) blendTree.AddChild(walkClip, 0.5f);
            if (runClip != null) blendTree.AddChild(runClip, 1.0f);
            locomotionState.motion = blendTree;
            baseSm.defaultState = locomotionState;

            var cheerState = baseSm.AddState("Cheer");
            cheerState.motion = cheerClip;
            cheerState.speed = 1.15f;

            var anyToCheer = baseSm.AddAnyStateTransition(cheerState);
            anyToCheer.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Cheer");
            anyToCheer.hasExitTime = false;
            anyToCheer.duration = 0.08f;
            anyToCheer.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;
            anyToCheer.canTransitionToSelf = false;

            var cheerToLoco = cheerState.AddTransition(locomotionState);
            cheerToLoco.hasExitTime = true;
            cheerToLoco.exitTime = 0.85f;
            cheerToLoco.duration = 0.15f;
            cheerToLoco.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

            // LAYER 1: UpperBody Layer - Açık Farm Durum Makinesi: Idle -> FarmStart -> FarmLoop -> FarmEnd -> Idle
            var upperLayer = new UnityEditor.Animations.AnimatorControllerLayer
            {
                name = "UpperBody",
                defaultWeight = 1f,
                avatarMask = upperMask,
                blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Override,
                stateMachine = new UnityEditor.Animations.AnimatorStateMachine { name = "UpperBody" }
            };
            AssetDatabase.AddObjectToAsset(upperLayer.stateMachine, ctrlPath);
            controller.AddLayer(upperLayer);

            var upperSm = upperLayer.stateMachine;
            var idleState = upperSm.AddState("Idle");
            idleState.motion = null;
            upperSm.defaultState = idleState;

            var farmStartState = upperSm.AddState("FarmStart");
            farmStartState.motion = slashClip;
            farmStartState.speed = 2.4f;

            var farmLoopState = upperSm.AddState("FarmLoop");
            farmLoopState.motion = slashClip;
            farmLoopState.speed = 2.4f;

            var farmEndState = upperSm.AddState("FarmEnd");
            farmEndState.motion = slashClip;
            farmEndState.speed = 2.0f;

            var idleToStart = idleState.AddTransition(farmStartState);
            idleToStart.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "IsFarming");
            idleToStart.hasExitTime = false;
            idleToStart.duration = 0.06f;
            idleToStart.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

            var startToLoop = farmStartState.AddTransition(farmLoopState);
            startToLoop.hasExitTime = true;
            startToLoop.exitTime = 0.35f;
            startToLoop.duration = 0.06f;
            startToLoop.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

            var startToEnd = farmStartState.AddTransition(farmEndState);
            startToEnd.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "IsFarming");
            startToEnd.hasExitTime = false;
            startToEnd.duration = 0.06f;
            startToEnd.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

            var loopToEnd = farmLoopState.AddTransition(farmEndState);
            loopToEnd.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "IsFarming");
            loopToEnd.hasExitTime = false;
            loopToEnd.duration = 0.08f;
            loopToEnd.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

            var endToIdle = farmEndState.AddTransition(idleState);
            endToIdle.hasExitTime = true;
            endToIdle.exitTime = 0.85f;
            endToIdle.duration = 0.12f;
            endToIdle.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

            var endToStart = farmEndState.AddTransition(farmStartState);
            endToStart.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "IsFarming");
            endToStart.hasExitTime = false;
            endToStart.duration = 0.06f;
            endToStart.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[Enhancer] GardenCharacterAnimator.controller (Idle -> FarmStart -> FarmLoop -> FarmEnd -> Idle) yeniden oluşturuldu.");
        }

        private static AnimationClip LoadMixamoClip(string fbxPath)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (var a in assets)
            {
                if (a is AnimationClip clip && !clip.name.Contains("__preview__"))
                {
                    return clip;
                }
            }
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(fbxPath);
        }

        private static void SetupGroundGrassMaterial()
        {
            string texPath = "Assets/_Project/Art/Materials/Textures/T_StylizedGrass_Albedo.png";
            Texture2D grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (grassTex != null)
            {
                TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (ti != null && ti.wrapMode != TextureWrapMode.Repeat)
                {
                    ti.wrapMode = TextureWrapMode.Repeat;
                    ti.SaveAndReimport();
                }
            }

            string matPath = "Assets/_Project/Art/Materials/GroundGrass_Mat.mat";
            Material grassMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (grassMat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                grassMat = new Material(litShader);
                AssetDatabase.CreateAsset(grassMat, matPath);
            }

            if (grassTex != null)
            {
                grassMat.SetTexture("_BaseMap", grassTex);
                grassMat.SetTexture("_MainTex", grassTex);
                grassMat.SetTextureScale("_BaseMap", new Vector2(16f, 16f));
                grassMat.SetTextureScale("_MainTex", new Vector2(16f, 16f));
            }

            grassMat.color = new Color(0.95f, 1.0f, 0.92f);
            if (grassMat.HasProperty("_BaseColor")) grassMat.SetColor("_BaseColor", new Color(0.95f, 1.0f, 0.92f));
            if (grassMat.HasProperty("_Smoothness")) grassMat.SetFloat("_Smoothness", 0.05f);
            if (grassMat.HasProperty("_SpecularHighlights")) grassMat.SetFloat("_SpecularHighlights", 0f);
            EditorUtility.SetDirty(grassMat);
        }

        private static void FixToolHandGrips()
        {
            // Humanoid hand_r için avuç içi doğal tutuş pozisyonu ve açısı
            // Sap elin içinde dik/hafif öne açılı durur, orak/bıçak ucu öne doğru kesime hazırdır
            Vector3 sicklePos = new Vector3(0.018f, 0.082f, 0.012f);
            Vector3 sickleRot = new Vector3(175f, 15f, -20f);

            SetToolGrip("Assets/_Project/ScriptableObjects/Tools/tool_sickle.asset",
                sicklePos, sickleRot, new Vector3(1.05f, 1.05f, 1.05f));

            SetToolGrip("Assets/_Project/ScriptableObjects/Tools/tool_spade.asset",
                new Vector3(0.015f, 0.075f, 0.010f), new Vector3(180f, 15f, -20f), new Vector3(0.045f, 0.045f, 0.045f));

            SetToolGrip("Assets/_Project/ScriptableObjects/Tools/tool_axe.asset",
                new Vector3(0.018f, 0.080f, 0.012f), new Vector3(175f, 15f, -20f), new Vector3(1.0f, 1.0f, 1.0f));

            SetToolGrip("Assets/_Project/ScriptableObjects/Tools/tool_golden_scythe.asset",
                new Vector3(0.018f, 0.085f, 0.012f), new Vector3(175f, 15f, -20f), new Vector3(1.0f, 1.0f, 1.0f));

            SetToolGrip("Assets/_Project/ScriptableObjects/Tools/tool_motor_mower.asset",
                new Vector3(0.015f, 0.075f, 0.010f), new Vector3(170f, 10f, -15f), new Vector3(0.9f, 0.9f, 0.9f));

            Debug.Log("[Enhancer] Tüm aletlerin el tutuş (grip) açı ve pozisyonları başarıyla kalibre edildi.");
        }

        private static void SetToolGrip(string assetPath, Vector3 offsetPos, Vector3 offsetRot, Vector3 scale)
        {
            ToolDefinitionSO tool = AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>(assetPath);
            if (tool == null) return;
            tool.handOffsetPosition = offsetPos;
            tool.handOffsetRotation = offsetRot;
            tool.handScale = scale;
            EditorUtility.SetDirty(tool);
        }

        private static void CleanPlayerPrefab()
        {
            string playerPrefabPath = "Assets/_Project/Prefabs/Player_Hero.prefab";
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(playerPrefabPath);
            if (playerPrefab == null) return;

            RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/GardenCharacterAnimator.controller");
            Avatar maleAvatar = LoadAvatarFromFbx("Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Male_FullBody.fbx");

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            try
            {
                bool modified = false;

                // Eski Mower_Tool ve birikmiş Tool_Equipment_Slot objelerini temizle
                Transform[] allChildren = instance.GetComponentsInChildren<Transform>(true);
                foreach (var child in allChildren)
                {
                    if (child == null) continue;
                    if (child.name.Equals("Mower_Tool", System.StringComparison.OrdinalIgnoreCase) ||
                        child.name.Equals("Cutter_Blade", System.StringComparison.OrdinalIgnoreCase) ||
                        child.name.Equals("Tool_Equipment_Slot", System.StringComparison.OrdinalIgnoreCase) ||
                        child.name.Equals("Tool_Equipment_Slot_Root", System.StringComparison.OrdinalIgnoreCase) ||
                        child.CompareTag("ToolBlade"))
                    {
                        Object.DestroyImmediate(child.gameObject);
                        modified = true;
                    }
                }

                // Player_Hero prefab'ında VisualRoot ve ana objede tekil valid Animator garantisi
                Animator[] anims = instance.GetComponentsInChildren<Animator>(true);
                Animator validAnim = null;
                foreach (var a in anims)
                {
                    if (a.avatar != null || a.gameObject.name == "VisualRoot")
                    {
                        validAnim = a;
                        break;
                    }
                }
                if (validAnim == null && anims.Length > 0) validAnim = anims[0];
                if (validAnim != null)
                {
                    if (animCtrl != null) validAnim.runtimeAnimatorController = animCtrl;
                    if (validAnim.avatar == null && maleAvatar != null) validAnim.avatar = maleAvatar;
                    validAnim.applyRootMotion = false;
                    validAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    foreach (var a in anims)
                    {
                        if (a != validAnim) Object.DestroyImmediate(a);
                    }
                    modified = true;
                }

                // Saçı aktif et
                Transform hair = FindChildRecursive(instance.transform, "Hair_SimpleParted");
                if (hair != null) { hair.gameObject.SetActive(true); modified = true; }

                // HumanoidToolGrip bileşenini garantiye al
                HumanoidToolGrip grip = instance.GetComponent<HumanoidToolGrip>();
                if (grip == null)
                {
                    instance.AddComponent<HumanoidToolGrip>();
                    modified = true;
                }

                // ToolEquipmentController bileşenini garantiye al ve alet listesini bağla
                ToolEquipmentController tec = instance.GetComponent<ToolEquipmentController>();
                if (tec == null)
                {
                    tec = instance.AddComponent<ToolEquipmentController>();
                    modified = true;
                }
                if (tec != null)
                {
                    List<ToolDefinitionSO> toolList = new List<ToolDefinitionSO>
                    {
                        AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>("Assets/_Project/ScriptableObjects/Tools/tool_sickle.asset"),
                        AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>("Assets/_Project/ScriptableObjects/Tools/tool_spade.asset"),
                        AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>("Assets/_Project/ScriptableObjects/Tools/tool_axe.asset"),
                        AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>("Assets/_Project/ScriptableObjects/Tools/tool_golden_scythe.asset"),
                        AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>("Assets/_Project/ScriptableObjects/Tools/tool_motor_mower.asset")
                    };
                    toolList.RemoveAll(t => t == null);
                    tec.SetToolsList(toolList);
                    modified = true;
                }

                // PlayerActionStateMachine bileşenini garantiye al
                PlayerActionStateMachine sm = instance.GetComponent<PlayerActionStateMachine>();
                if (sm == null)
                {
                    instance.AddComponent<PlayerActionStateMachine>();
                    modified = true;
                }

                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(instance, playerPrefabPath);
                    Debug.Log("[Enhancer] Player_Hero prefab'ı temizlendi ve güncellendi.");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static Avatar LoadAvatarFromFbx(string fbxPath)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (var a in assets)
            {
                if (a is Avatar av) return av;
            }
            return null;
        }

        private static void EnsureCustomerPrefabs()
        {
            RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/GardenCharacterAnimator.controller");
            Avatar maleAvatar = LoadAvatarFromFbx("Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Male_FullBody.fbx");
            Avatar femaleAvatar = LoadAvatarFromFbx("Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Female_FullBody.fbx");
            Avatar farmerAvatar = LoadAvatarFromFbx("Assets/_Project/Art/Meshes/Characters/Farmers/source/Farmers.fbx");

            Material heroMaleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Hero_Male.mat");
            Material marbleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MarbleWhite_Lit.mat");

            // 1. Customer_Male.prefab (Tekil Animator + Superhero_Male Avatar)
            string malePrefabPath = "Assets/_Project/Prefabs/Customer_Male.prefab";
            GameObject maleFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Male_FullBody.fbx");
            if (maleFbx != null)
            {
                GameObject maleObj = Object.Instantiate(maleFbx);
                maleObj.name = "Customer_Male";

                ConfigureSingleAnimator(maleObj, animCtrl, maleAvatar);

                Customer cust = maleObj.GetComponent<Customer>() ?? maleObj.AddComponent<Customer>();
                CreateOrUpdateSpeechBubble(maleObj, cust, marbleMat);

                if (heroMaleMat != null)
                {
                    Renderer[] rends = maleObj.GetComponentsInChildren<Renderer>();
                    foreach (var r in rends)
                    {
                        if (!r.name.Contains("SpeechBubble")) r.sharedMaterial = heroMaleMat;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(maleObj, malePrefabPath);
                Object.DestroyImmediate(maleObj);
                AssetDatabase.ImportAsset(malePrefabPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[Enhancer] Customer_Male prefab'ı tekil Animator + Avatar ile hazırlandı.");
            }

            // 2. Customer_Peasant.prefab (Çoklu karakter/armatür karmaşasını temizle: sadece Farmman bırak ve Humanoid Avatar oluştur)
            string peasantPrefabPath = "Assets/_Project/Prefabs/Customer_Peasant.prefab";
            GameObject peasantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(peasantPrefabPath);
            if (peasantPrefab != null)
            {
                GameObject peasantObj = (GameObject)PrefabUtility.InstantiatePrefab(peasantPrefab);
                peasantObj.name = "Customer_Peasant";

                if (PrefabUtility.IsPartOfPrefabInstance(peasantObj))
                {
                    PrefabUtility.UnpackPrefabInstance(peasantObj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                for (int i = 0; i < peasantObj.transform.childCount; i++)
                {
                    GameObject ch = peasantObj.transform.GetChild(i).gameObject;
                    if (PrefabUtility.IsPartOfPrefabInstance(ch))
                    {
                        PrefabUtility.UnpackPrefabInstance(ch, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    }
                }

                // Farmers.fbx içindeki fazla karakterleri (Woodman, Workman) ve çift balonları temizle
                string[] extraRigsAndDuplicates = { "Woodman", "Workman", "SpeechBubble_Anchor" };
                foreach (var dupName in extraRigsAndDuplicates)
                {
                    Transform dup = FindChildRecursive(peasantObj.transform, dupName);
                    if (dup != null) Object.DestroyImmediate(dup.gameObject);
                }

                string[] propsToHide = new string[] {
                    "AXE_toporishe", "Rake_LP", "Farm_basket_LP", "Bag_helpers",
                    "Bag_LP", "Ice", "Object001", "Object004",
                    "Hat_workman_LP", "Hat_LP"
                };
                foreach (var p in propsToHide)
                {
                    Transform t = FindChildRecursive(peasantObj.transform, p);
                    if (t != null) t.gameObject.SetActive(false);
                }

                // Farmman aktif mixamorig:* iskeleti üzerinden gerçek Humanoid Avatar üret ve kaydet
                Avatar peasantHumanAvatar = CreateAndSaveMixamoHumanoidAvatar(
                    peasantObj,
                    "Assets/_Project/Art/Animations/PeasantHumanoidAvatar.asset");
                ConfigureSingleAnimator(peasantObj, animCtrl, peasantHumanAvatar ?? farmerAvatar);

                Customer cust = peasantObj.GetComponent<Customer>() ?? peasantObj.AddComponent<Customer>();
                CreateOrUpdateSpeechBubble(peasantObj, cust, marbleMat);

                PrefabUtility.SaveAsPrefabAsset(peasantObj, peasantPrefabPath);
                Object.DestroyImmediate(peasantObj);
                AssetDatabase.ImportAsset(peasantPrefabPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[Enhancer] Customer_Peasant prefab'ı tekil Farmman iskeleti + Humanoid Avatar + Controller ile güncellendi.");
            }

            // 3. Customer_Female.prefab (Kök boş Animator'ı sil, VisualRoot'taki Superhero_Female Avatar'lı Animator'ı koru)
            string femalePrefabPath = "Assets/_Project/Prefabs/Customer_Female.prefab";
            GameObject femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(femalePrefabPath);
            if (femalePrefab != null)
            {
                GameObject femaleObj = (GameObject)PrefabUtility.InstantiatePrefab(femalePrefab);
                femaleObj.name = "Customer_Female";

                ConfigureSingleAnimator(femaleObj, animCtrl, femaleAvatar);

                Customer cust = femaleObj.GetComponent<Customer>() ?? femaleObj.AddComponent<Customer>();
                CreateOrUpdateSpeechBubble(femaleObj, cust, marbleMat);

                PrefabUtility.SaveAsPrefabAsset(femaleObj, femalePrefabPath);
                Object.DestroyImmediate(femaleObj);
                AssetDatabase.ImportAsset(femalePrefabPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[Enhancer] Customer_Female prefab'ı tekil Animator + Avatar ile güncellendi.");
            }

            // 4. Legacy Customer_Stylized.prefab (Varsa boş/controllersız Animator'ı kaldır, ProceduralBodyAnimator çalışsın)
            string stylizedCustPath = "Assets/_Project/Prefabs/Customer_Stylized.prefab";
            GameObject stylizedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(stylizedCustPath);
            if (stylizedPrefab != null)
            {
                GameObject stylizedObj = (GameObject)PrefabUtility.InstantiatePrefab(stylizedPrefab);
                Animator[] anims = stylizedObj.GetComponentsInChildren<Animator>(true);
                bool removed = false;
                foreach (var a in anims)
                {
                    if (a != null && a.avatar == null)
                    {
                        Object.DestroyImmediate(a);
                        removed = true;
                    }
                }
                if (removed)
                {
                    PrefabUtility.SaveAsPrefabAsset(stylizedObj, stylizedCustPath);
                }
                Object.DestroyImmediate(stylizedObj);
            }
        }

        private static void EnsureWorkerPrefabs()
        {
            RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/GardenCharacterAnimator.controller");
            Avatar maleAvatar = LoadAvatarFromFbx("Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Male_FullBody.fbx");

            string[] workerPaths = new string[]
            {
                "Assets/_Project/Prefabs/Worker_Assistant.prefab",
                "Assets/_Project/Prefabs/Worker_Specialist.prefab"
            };

            foreach (var wp in workerPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(wp);
                if (prefab == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                ConfigureSingleAnimator(inst, animCtrl, maleAvatar);
                PrefabUtility.SaveAsPrefabAsset(inst, wp);
                Object.DestroyImmediate(inst);
            }
        }

        private static Avatar CreateAndSaveMixamoHumanoidAvatar(GameObject root, string assetPath)
        {
            Transform animatorHost = FindChildRecursive(root.transform, "Peasant_Mesh") ?? root.transform;

            (string humanName, string boneName)[] map =
            {
                ("Hips", "mixamorig:Hips"),
                ("Spine", "mixamorig:Spine"),
                ("Chest", "mixamorig:Spine1"),
                ("UpperChest", "mixamorig:Spine2"),
                ("Neck", "mixamorig:Neck"),
                ("Head", "mixamorig:Head"),
                ("LeftUpperLeg", "mixamorig:LeftUpLeg"),
                ("RightUpperLeg", "mixamorig:RightUpLeg"),
                ("LeftLowerLeg", "mixamorig:LeftLeg"),
                ("RightLowerLeg", "mixamorig:RightLeg"),
                ("LeftFoot", "mixamorig:LeftFoot"),
                ("RightFoot", "mixamorig:RightFoot"),
                ("LeftToes", "mixamorig:LeftToeBase"),
                ("RightToes", "mixamorig:RightToeBase"),
                ("LeftShoulder", "mixamorig:LeftShoulder"),
                ("RightShoulder", "mixamorig:RightShoulder"),
                ("LeftUpperArm", "mixamorig:LeftArm"),
                ("RightUpperArm", "mixamorig:RightArm"),
                ("LeftLowerArm", "mixamorig:LeftForeArm"),
                ("RightLowerArm", "mixamorig:RightForeArm"),
                ("LeftHand", "mixamorig:LeftHand"),
                ("RightHand", "mixamorig:RightHand")
            };

            List<HumanBone> humanBones = new List<HumanBone>();
            foreach (var pair in map)
            {
                Transform t = FindChildRecursive(animatorHost, pair.boneName);
                if (t == null) continue;
                humanBones.Add(new HumanBone
                {
                    humanName = pair.humanName,
                    boneName = t.name,
                    limit = new HumanLimit { useDefaultValues = true }
                });
            }

            Transform[] allTransforms = animatorHost.GetComponentsInChildren<Transform>(true);
            List<SkeletonBone> skeletonBones = new List<SkeletonBone>(allTransforms.Length);
            foreach (var tr in allTransforms)
            {
                skeletonBones.Add(new SkeletonBone
                {
                    name = tr.name,
                    position = tr.localPosition,
                    rotation = tr.localRotation,
                    scale = tr.localScale
                });
            }

            HumanDescription desc = new HumanDescription
            {
                human = humanBones.ToArray(),
                skeleton = skeletonBones.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };

            Avatar avatar = AvatarBuilder.BuildHumanAvatar(animatorHost.gameObject, desc);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning("[Enhancer] Peasant Humanoid Avatar oluşturulamadı!");
                return null;
            }

            avatar.name = "PeasantHumanoidAvatar";
            if (File.Exists(assetPath)) AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(avatar, assetPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Avatar>(assetPath);
        }

        private static void ConfigureSingleAnimator(GameObject root, RuntimeAnimatorController ctrl, Avatar fallbackAvatar)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(root))
            {
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            for (int i = 0; i < root.transform.childCount; i++)
            {
                GameObject childGo = root.transform.GetChild(i).gameObject;
                if (PrefabUtility.IsPartOfPrefabInstance(childGo))
                {
                    PrefabUtility.UnpackPrefabInstance(childGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
            }

            Animator[] anims = root.GetComponentsInChildren<Animator>(true);
            Animator best = null;
            foreach (var a in anims)
            {
                if (a.avatar != null && a.avatar.isValid && a.avatar.isHuman)
                {
                    best = a;
                    break;
                }
            }
            if (best == null)
            {
                foreach (var a in anims)
                {
                    if (a.avatar != null && a.avatar.isValid)
                    {
                        best = a;
                        break;
                    }
                }
            }
            if (best == null && anims.Length > 0) best = anims[0];
            if (best == null) best = root.AddComponent<Animator>();

            bool needsHumanUpgrade = best.avatar == null || !best.avatar.isValid ||
                                     (!best.avatar.isHuman && fallbackAvatar != null && fallbackAvatar.isHuman);
            if (needsHumanUpgrade && fallbackAvatar != null) best.avatar = fallbackAvatar;
            if (ctrl != null) best.runtimeAnimatorController = ctrl;
            best.applyRootMotion = false;
            best.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            foreach (var a in anims)
            {
                if (a != null && a != best)
                {
                    Object.DestroyImmediate(a);
                }
            }
        }

        private static void CreateOrUpdateSpeechBubble(GameObject root, Customer cust, Material bubbleMat)
        {
            Transform existingBubble = root.transform.Find("SpeechBubble");
            GameObject bubble;
            if (existingBubble != null)
            {
                bubble = existingBubble.gameObject;
            }
            else
            {
                bubble = GameObject.CreatePrimitive(PrimitiveType.Quad);
                bubble.name = "SpeechBubble";
                bubble.transform.SetParent(root.transform, false);
                bubble.transform.localPosition = new Vector3(0f, 2.35f, 0f);
                bubble.transform.localRotation = Quaternion.Euler(45f, -35f, 0f);
                bubble.transform.localScale = new Vector3(1.1f, 0.85f, 1f);
                if (bubbleMat != null) bubble.GetComponent<Renderer>().sharedMaterial = bubbleMat;
                Object.DestroyImmediate(bubble.GetComponent<Collider>());
            }

            TextMeshPro tmp = bubble.GetComponentInChildren<TextMeshPro>();
            if (tmp == null)
            {
                GameObject txtObj = new GameObject("DemandText");
                txtObj.transform.SetParent(bubble.transform, false);
                txtObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
                txtObj.transform.localScale = Vector3.one;
                tmp = txtObj.AddComponent<TextMeshPro>();
                tmp.fontSize = 6.5f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.12f, 0.12f, 0.12f);
            }

            SerializedObject sCust = new SerializedObject(cust);
            SerializedProperty pBubble = sCust.FindProperty("speechBubble");
            if (pBubble != null) pBubble.objectReferenceValue = bubble;
            SerializedProperty pText = sCust.FindProperty("demandText");
            if (pText != null) pText.objectReferenceValue = tmp;
            sCust.ApplyModifiedProperties();
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase)) return child;
                Transform found = FindChildRecursive(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
#endif

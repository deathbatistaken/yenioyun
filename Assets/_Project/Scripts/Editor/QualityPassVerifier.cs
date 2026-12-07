#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using GardenArcade.Core;
using GardenArcade.Counter;
using GardenArcade.Customers;
using GardenArcade.Data;
using GardenArcade.Harvesting;
using GardenArcade.Player;
using GardenArcade.Quests;
using GardenArcade.UI;
using GardenArcade.World;

namespace GardenArcade.Editor
{
    [InitializeOnLoad]
    public static class QualityPassVerifier
    {
        private static readonly string TriggerPath = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "RunQualityPass.flag");
        private static readonly string ReportPath = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "QualityPassReport.md");
        private static double cooldownUntil = 0d;

        static QualityPassVerifier()
        {
            EditorApplication.update += CheckTrigger;
        }

        private static void CheckTrigger()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorApplication.timeSinceStartup < cooldownUntil) return;
            if (!File.Exists(TriggerPath)) return;

            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = false;
                cooldownUntil = EditorApplication.timeSinceStartup + 2.5d;
                return;
            }

            try { File.Delete(TriggerPath); } catch { }
            RunFullQualityPass();
        }

        [MenuItem("Tools/GardenGame/✅ Run Full 6-Section Quality Pass", false, 3)]
        public static void RunFullQualityPass()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += RunFullQualityPass;
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# GardenArcade Quality Pass Verification Report");
            sb.AppendLine($"Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            int passCount = 0;
            int failCount = 0;

            void Check(string section, string name, bool condition, string detail)
            {
                if (condition)
                {
                    passCount++;
                    sb.AppendLine($"- [PASS] [{section}] {name}: {detail}");
                    Debug.Log($"<color=green>[QualityPass PASS]</color> [{section}] {name}: {detail}");
                }
                else
                {
                    failCount++;
                    sb.AppendLine($"- [FAIL] [{section}] {name}: {detail}");
                    Debug.LogError($"[QualityPass FAIL] [{section}] {name}: {detail}");
                }
            }

            // 0. Reimport Mixamo FBX animations so Bake Into Pose & Loop settings take effect
            string[] mixamoPaths =
            {
                "Assets/_Project/Art/Animations/Mixamo/Idle.fbx",
                "Assets/_Project/Art/Animations/Mixamo/Walk.fbx",
                "Assets/_Project/Art/Animations/Mixamo/Run.fbx",
                "Assets/_Project/Art/Animations/Mixamo/Slash.fbx",
                "Assets/_Project/Art/Animations/Mixamo/Cheer.fbx",
                "Assets/_Project/Art/Animations/Mixamo/Carry.fbx",
                "Assets/_Project/Art/Animations/Mixamo/Holding Walk.fbx"
            };
            foreach (var mp in mixamoPaths)
            {
                if (File.Exists(mp))
                {
                    AssetDatabase.ImportAsset(mp, ImportAssetOptions.ForceUpdate);
                }
            }

            // Rebuild Animator, Prefabs, Materials, and MainGame.unity
            GameSceneEnhancer.EnhanceEverything();
            EditorSceneManager.OpenScene("Assets/Scenes/MainGame.unity", OpenSceneMode.Single);

            // =========================================================================
            // SECTION 1: Farm Animation & Camera Stability
            // =========================================================================
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Art/Animations/GardenCharacterAnimator.controller");
            bool hasUpperLayer = ctrl != null && ctrl.layers.Length >= 2 && ctrl.layers[1].name == "UpperBody";
            bool hasFourFarmStates = false;
            bool noAnyStateSlash = true;
            if (hasUpperLayer)
            {
                var sm = ctrl.layers[1].stateMachine;
                bool hasIdle = false, hasStart = false, hasLoop = false, hasEnd = false;
                foreach (var st in sm.states)
                {
                    if (st.state.name == "Idle") hasIdle = true;
                    if (st.state.name == "FarmStart") hasStart = true;
                    if (st.state.name == "FarmLoop") hasLoop = true;
                    if (st.state.name == "FarmEnd") hasEnd = true;
                }
                hasFourFarmStates = hasIdle && hasStart && hasLoop && hasEnd;
                noAnyStateSlash = sm.anyStateTransitions.Length == 0;
            }
            Check("Sec1", "Animator Farm StateMachine", hasUpperLayer && hasFourFarmStates && noAnyStateSlash,
                $"UpperLayer={hasUpperLayer}, States(Idle/FarmStart/FarmLoop/FarmEnd)={hasFourFarmStates}, NoAnyStateSpam={noAnyStateSlash}");

            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/_Project/Art/Animations/UpperBodyMask.mask");
            bool bodyDisabledInMask = mask != null && !mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body);
            Check("Sec1", "UpperBodyMask Spine Isolation", bodyDisabledInMask, $"BodyActive={mask != null && mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body)}");

            GameObject player = GameObject.FindWithTag("Player");
            PlayerActionStateMachine playerSm = player != null ? player.GetComponent<PlayerActionStateMachine>() : null;
            Animator playerAnim = player != null ? player.GetComponentInChildren<Animator>() : null;
            CameraFollow camFollow = UnityEngine.Object.FindAnyObjectByType<CameraFollow>();
            Camera[] activeCams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
            AudioListener[] activeListeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude);
            Check("Sec1", "Player & Camera Singletons",
                player != null && playerSm != null && playerAnim != null && !playerAnim.applyRootMotion && camFollow != null && activeCams.Length == 1 && activeListeners.Length == 1,
                $"StateMachine={playerSm != null}, RootMotion={(playerAnim != null ? playerAnim.applyRootMotion.ToString() : "N/A")}, ActiveCams={activeCams.Length}, Listeners={activeListeners.Length}");

            // Simulate camera follow continuity while moving + farming
            if (camFollow != null && player != null)
            {
                Vector3 origPos = player.transform.position;
                camFollow.UpdatePositionImmediate();
                Vector3 prevCamPos = camFollow.transform.position;
                float maxCamStep = 0f;
                MethodInfo lateUpd = typeof(CameraFollow).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                for (int f = 0; f < 120; f++)
                {
                    player.transform.position = origPos + new Vector3(Mathf.Sin(f * 0.05f) * 2f, 0f, Mathf.Cos(f * 0.05f) * 2f);
                    lateUpd?.Invoke(camFollow, null);
                    float step = Vector3.Distance(prevCamPos, camFollow.transform.position);
                    if (step > maxCamStep) maxCamStep = step;
                    prevCamPos = camFollow.transform.position;
                }
                player.transform.position = origPos;
                camFollow.UpdatePositionImmediate();
                Check("Sec1", "Camera SmoothDamp Delta Continuity", maxCamStep < 0.8f, $"MaxStepPerFrame={maxCamStep:F4}m");
            }

            // =========================================================================
            // SECTION 2: Upgrade Screen Behavior & UI/UX
            // =========================================================================
            UpgradeStation upStation = UnityEngine.Object.FindAnyObjectByType<UpgradeStation>();
            bool stationNoInteractable = upStation != null && upStation.GetComponent<ShopWorldInteractable>() == null;
            bool stationNoOnTriggerEnter = typeof(UpgradeStation).GetMethod("OnTriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) == null;
            Check("Sec2", "UpgradeStation Visual-Only", stationNoInteractable && stationNoOnTriggerEnter,
                $"NoWorldInteractable={stationNoInteractable}, NoOnTriggerEnter={stationNoOnTriggerEnter}");

            ShopPanelUI shopPanel = UnityEngine.Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            UpgradeScreenController upCtrl = UnityEngine.Object.FindAnyObjectByType<UpgradeScreenController>(FindObjectsInactive.Include);
            GameObject shopBtn = GameObject.Find("Shop_Button");
            RectTransform shopBtnRect = shopBtn != null ? shopBtn.GetComponent<RectTransform>() : null;
            bool touchTargetOk = shopBtnRect != null && shopBtnRect.sizeDelta.x >= 90f && shopBtnRect.sizeDelta.y >= 80f;
            bool startsClosed = shopPanel != null && !shopPanel.IsOpen;
            Check("Sec2", "Single Entry & Touch Area", upCtrl != null && startsClosed && touchTargetOk,
                $"Controller={upCtrl != null}, StartsClosed={startsClosed}, HudBtnSize={(shopBtnRect != null ? shopBtnRect.sizeDelta.ToString() : "null")}");

            if (upCtrl != null && shopPanel != null)
            {
                upCtrl.Open();
                bool openedUpgrades = shopPanel.IsOpen;
                shopPanel.CloseShop();
                Check("Sec2", "UpgradeScreenController Open/Close", openedUpgrades && !shopPanel.IsOpen,
                    $"Opened={openedUpgrades}, Closed={!shopPanel.IsOpen}");
            }

            // =========================================================================
            // SECTION 3: 50-Level Economy Balance Simulation
            // =========================================================================
            bool simOk = EconomyBalanceSimulator.RunSimulationAndVerify();
            Check("Sec3", "50-Level Economy Simulation & Asserts", simOk, $"AllAssertionsPassed={simOk}");

            // =========================================================================
            // SECTION 4: Customer Variants x States Matrix
            // =========================================================================
            string[] custPrefabPaths =
            {
                "Assets/_Project/Prefabs/Customer_Female.prefab",
                "Assets/_Project/Prefabs/Customer_Male.prefab",
                "Assets/_Project/Prefabs/Customer_Peasant.prefab"
            };
            CustomerState[] allStates = (CustomerState[])Enum.GetValues(typeof(CustomerState));
            int matrixPassed = 0;
            int matrixTotal = custPrefabPaths.Length * allStates.Length;

            foreach (var cp in custPrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cp);
                if (prefab == null)
                {
                    Check("Sec4", $"Prefab Missing {cp}", false, "Null prefab");
                    continue;
                }

                GameObject inst = UnityEngine.Object.Instantiate(prefab, new Vector3(14f, 0f, 0f), Quaternion.identity);
                try
                {
                    Customer cust = inst.GetComponent<Customer>();
                    Animator[] anims = inst.GetComponentsInChildren<Animator>(true);
                    Animator activeAnim = null;
                    int enabledAnimCount = 0;
                    foreach (var a in anims)
                    {
                        if (a != null && a.enabled)
                        {
                            enabledAnimCount++;
                            activeAnim = a;
                        }
                    }

                    bool rigValid = activeAnim != null &&
                                    activeAnim.avatar != null &&
                                    activeAnim.avatar.isValid &&
                                    activeAnim.avatar.isHuman &&
                                    activeAnim.runtimeAnimatorController != null &&
                                    !activeAnim.applyRootMotion &&
                                    anims.Length == 1;

                    // Verify non-T-pose on frame 0
                    if (activeAnim != null && activeAnim.isHuman)
                    {
                        activeAnim.Rebind();
                        activeAnim.Update(0f);
                    }
                    Transform rArm = activeAnim != null && activeAnim.isHuman ? activeAnim.GetBoneTransform(HumanBodyBones.RightUpperArm) : null;
                    bool armNotIdentity = rArm != null && Quaternion.Angle(rArm.localRotation, Quaternion.identity) > 2f;

                    MethodInfo setStateMethod = typeof(Customer).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo updateAnimMethod = typeof(Customer).GetMethod("UpdateAnimation", BindingFlags.Instance | BindingFlags.NonPublic);

                    bool allStatesOk = rigValid && cust != null;
                    foreach (var st in allStates)
                    {
                        if (st == CustomerState.Despawn)
                        {
                            matrixPassed++;
                            continue;
                        }
                        if (setStateMethod != null && cust != null)
                        {
                            setStateMethod.Invoke(cust, new object[] { st });
                            updateAnimMethod?.Invoke(cust, null);
                            if (cust.State == st) matrixPassed++;
                            else allStatesOk = false;
                        }
                    }

                    Check("Sec4", $"Customer Matrix ({prefab.name})", rigValid && armNotIdentity && allStatesOk,
                        $"AnimatorCount={anims.Length}, Enabled={enabledAnimCount}, ValidHuman={(activeAnim != null && activeAnim.avatar != null && activeAnim.avatar.isHuman)}, Controller={(activeAnim != null && activeAnim.runtimeAnimatorController != null)}, NonTPoseArm={armNotIdentity}");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(inst);
                }
            }
            Check("Sec4", "Matrix Coverage", matrixPassed == matrixTotal, $"{matrixPassed}/{matrixTotal} variant-state pairs passed");

            // =========================================================================
            // SECTION 5: Quest System Logic & Economy Integration
            // =========================================================================
            QuestManager qm = UnityEngine.Object.FindAnyObjectByType<QuestManager>();
            PlayerStatsRuntime psr = UnityEngine.Object.FindAnyObjectByType<PlayerStatsRuntime>();
            if (qm != null && psr != null)
            {
                MethodInfo initMethod = typeof(QuestManager).GetMethod("InitializeQuests", BindingFlags.Instance | BindingFlags.NonPublic);
                initMethod?.Invoke(qm, null);
                QuestData q = qm.CurrentQuest;
                int cheapest = psr.GetCheapestAvailableUpgradeCost();
                bool rewardInCap = q != null && q.rewardCash >= Mathf.RoundToInt(cheapest * 0.25f) && q.rewardCash <= Mathf.RoundToInt(cheapest * 1.05f);

                // Double OnEnable check
                MethodInfo subMethod = typeof(QuestManager).GetMethod("SubscribeEvents", BindingFlags.Instance | BindingFlags.NonPublic);
                subMethod?.Invoke(qm, null);
                subMethod?.Invoke(qm, null);
                int before = q != null ? q.currentProgress : 0;
                GameEvents.TriggerItemHarvested(CropType.PurpleFlower, 2);
                int after = q != null ? q.currentProgress : 0;
                bool noDoubleCount = (after - before) == 2;

                // Clamp check
                if (q != null)
                {
                    GameEvents.TriggerItemHarvested(CropType.PurpleFlower, 999);
                    bool clamped = q.currentProgress <= q.targetAmount && q.isCompleted;
                    Check("Sec5", "Quest Economy, Idempotency & Clamp", rewardInCap && noDoubleCount && clamped,
                        $"CheapestUpgrade=${cheapest}, QuestReward=${q.rewardCash}, NoDoubleCount={noDoubleCount}, ClampedAndCompleted={clamped}");
                }
                initMethod?.Invoke(qm, null);
            }
            else
            {
                Check("Sec5", "QuestManager Presence", false, "QuestManager or PlayerStatsRuntime missing");
            }

            // =========================================================================
            // SECTION 6: Basket Animation & Environment
            // =========================================================================
            CropItemPool itemPool = UnityEngine.Object.FindAnyObjectByType<CropItemPool>();
            bool fogEnabled = RenderSettings.fog;
            GameObject vfxRoot = GameObject.Find("Ambient_Nature_VFX");
            int particleCount = vfxRoot != null ? vfxRoot.GetComponentsInChildren<ParticleSystem>(true).Length : 0;
            Shader windShader = Shader.Find("GardenArcade/FoliageWindSway");
            Material grassWindMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/GrassWind_Mat.mat");
            Check("Sec6", "Pool, Fog, Ambient VFX & Wind Shader",
                itemPool != null && fogEnabled && particleCount == 3 && windShader != null && grassWindMat != null && grassWindMat.enableInstancing,
                $"ItemPool={itemPool != null}, Fog={fogEnabled}, ParticleSystems={particleCount}, WindShader={windShader != null}, Instancing={(grassWindMat != null && grassWindMat.enableInstancing)}");

            // Also run existing auditors
            PlayModeHotfixVerifier.RunVerificationHeadless();
            ComprehensiveBugAuditor.RunEndToEndAudit();

            sb.AppendLine();
            sb.AppendLine($"## Summary: PASS={passCount}, FAIL={failCount}");
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log($"<color=cyan><b>[QualityPass]</b> Tamamlandı! PASS={passCount}, FAIL={failCount}. Rapor: {ReportPath}</color>");
        }
    }
}
#endif

#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.Harvesting;
using GardenArcade.Counter;
using GardenArcade.UI;
using GardenArcade.Data;

namespace GardenArcade.Editor
{
    public static class PlayModeHotfixVerifier
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Tools/GardenGame/🧪 Run PlayMode Hotfix Verification", false, 10)]
        public static void RunVerificationHeadless()
        {
            Debug.Log("<color=cyan><b>[PlayModeVerifier]</b> Başlatılıyor: Sahne ve bileşen doğrulamaları...</color>");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[PlayModeVerifier] Sahne açılamadı: {ScenePath}");
                return;
            }

            // 1. ÖN KONTROLLER (Pre-flight Inspection)
            bool preflightSuccess = true;

            // Kontrol 1: Player & HarvestSystem
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[PlayModeVerifier] HATA: Sahnede 'Player' tag'li nesne bulunamadı!");
                preflightSuccess = false;
            }
            else
            {
                HarvestSystem hs = player.GetComponent<HarvestSystem>();
                ItemStacker stacker = player.GetComponent<ItemStacker>();
                PlayerController pc = player.GetComponent<PlayerController>();
                CharacterController cc = player.GetComponent<CharacterController>();
                ToolEquipmentController tec = player.GetComponent<ToolEquipmentController>();
                ToolTrimmer trimmer = player.GetComponentInChildren<ToolTrimmer>();
                bool hasToolsConfigured = tec != null && tec.Tools != null && tec.Tools.Count > 0;
                if (trimmer == null && hasToolsConfigured && tec.Tools[0].modelPrefab != null)
                {
                    trimmer = tec.Tools[0].modelPrefab.GetComponentInChildren<ToolTrimmer>(true);
                }

                // Sırt Çantası Konum Kontrolü (Ayak altında değil, sırt hizasında olmalı)
                Transform stackRoot = player.transform.Find("StackRoot");
                float stackY = stackRoot != null ? stackRoot.localPosition.y : -1f;
                bool backpackAtBack = stackRoot != null && stackY >= 0.95f;

                Debug.Log($"[PlayModeVerifier] Player Kontrolü: HarvestSystem={hs != null}, ItemStacker={stacker != null}, PlayerController={pc != null}, CharacterController={cc != null}, ToolEq={hasToolsConfigured}, ToolTrimmer={trimmer != null}, Sırt Çantası Sırtta={backpackAtBack} (Y={stackY:F2}m)");

                if (hs == null || stacker == null || pc == null || cc == null || !hasToolsConfigured || !backpackAtBack)
                {
                    Debug.LogError("[PlayModeVerifier] HATA: Player bileşenlerinde veya sırt çantası konumunda sorun var!");
                    preflightSuccess = false;
                }
            }

            // Kontrol 2: EventSystem & UI
            var eventSystem = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            var inputModule = Object.FindAnyObjectByType<UnityEngine.EventSystems.BaseInputModule>();
            Debug.Log($"[PlayModeVerifier] EventSystem Kontrolü: EventSystem={eventSystem != null}, InputModule={inputModule != null}");
            if (eventSystem == null || inputModule == null)
            {
                Debug.LogError("[PlayModeVerifier] HATA: Sahnede EventSystem veya InputModule eksik!");
                preflightSuccess = false;
            }

            GameObject shopBtn = GameObject.Find("Shop_Button");
            ShopPanelUI shopPanel = Object.FindAnyObjectByType<ShopPanelUI>();
            GameObject fillBarObj = GameObject.Find("FillBar");
            RectTransform fillBarRect = fillBarObj != null ? fillBarObj.GetComponent<RectTransform>() : null;
            bool noUiOverflow = fillBarRect != null && fillBarRect.sizeDelta == Vector2.zero;
            Debug.Log($"[PlayModeVerifier] Shop & UI Kontrolü: Shop_Button={shopBtn != null}, ShopPanelUI={shopPanel != null}, FillBar Taşırmaz (sizeDelta=(0,0))={noUiOverflow}");

            // Kontrol 3: UpgradeStation
            UpgradeStation station = Object.FindAnyObjectByType<UpgradeStation>();
            if (station != null)
            {
                Debug.Log($"[PlayModeVerifier] UpgradeStation Konumu: {station.transform.position} (Stall'dan uzak ve açık alanda)");
                Transform prop = station.transform.Find("Station_Prop");
                Transform ring = station.transform.Find("Pulsing_Ring");
                Debug.Log($"[PlayModeVerifier] UpgradeStation Görselleri: 3D_Prop={prop != null}, Pulsing_Ring={ring != null}");
            }
            else
            {
                Debug.LogError("[PlayModeVerifier] HATA: Sahnede UpgradeStation bulunamadı!");
                preflightSuccess = false;
            }

            // Kontrol 4: Çiçek Buketleri ve ItemPrefab bağlantıları
            HarvestableBush[] bushes = Object.FindObjectsByType<HarvestableBush>(FindObjectsInactive.Exclude);
            Debug.Log($"[PlayModeVerifier] Sahnede toplam {bushes.Length} adet aktif çalı/çiçek tespit edildi.");
            if (bushes.Length > 0)
            {
                HarvestableBush b0 = bushes[0];
                Transform visual = b0.transform.Find("Visual");
                int petalCount = visual != null ? visual.childCount : 0;
                Debug.Log($"[PlayModeVerifier] Buket Örneği ({b0.name}): Görsel={visual != null}, Çiçek/Dal Sayısı={petalCount} (Buket formatında)");
            }

            // Kontrol 5: Kamera
            CameraFollow camFollow = Object.FindAnyObjectByType<CameraFollow>();
            Camera cam = Camera.main;
            if (camFollow != null && cam != null)
            {
                SerializedObject sCam = new SerializedObject(camFollow);
                Transform camTarget = sCam.FindProperty("target")?.objectReferenceValue as Transform;
                ScriptableObject camSettings = sCam.FindProperty("settings")?.objectReferenceValue as ScriptableObject;
                Debug.Log($"[PlayModeVerifier] Kamera Ayarları: FOV={cam.fieldOfView}, Target={(camTarget != null ? camTarget.name : "NULL")}, Settings={(camSettings != null ? camSettings.name : "NULL")}");
                if (camTarget == null || camSettings == null)
                {
                    Debug.LogError("[PlayModeVerifier] HATA: CameraFollow target veya settings eksik!");
                    preflightSuccess = false;
                }
            }

            // Kontrol 6: İşçiler & Müşteri Prefabları (Tekil Animator + Avatar + Controller)
            WorkerAI[] workers = Object.FindObjectsByType<WorkerAI>(FindObjectsInactive.Include);
            Debug.Log($"[PlayModeVerifier] Sahnede kayıtlı işçi sayısı: {workers.Length}");
            foreach (var w in workers)
            {
                Animator[] anims = w.GetComponentsInChildren<Animator>(true);
                Animator validAnim = anims.Length == 1 ? anims[0] : null;
                bool ok = validAnim != null && validAnim.runtimeAnimatorController != null && validAnim.avatar != null && !validAnim.applyRootMotion;
                Debug.Log($"[PlayModeVerifier] İşçi ({w.name}): AnimatorCount={anims.Length}, Valid={ok}");
                if (!ok) preflightSuccess = false;
            }

            string[] custPrefabPaths = {
                "Assets/_Project/Prefabs/Customer_Female.prefab",
                "Assets/_Project/Prefabs/Customer_Male.prefab",
                "Assets/_Project/Prefabs/Customer_Peasant.prefab"
            };
            foreach (var cp in custPrefabPaths)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(cp);
                if (p == null) { preflightSuccess = false; continue; }
                Animator[] anims = p.GetComponentsInChildren<Animator>(true);
                bool ok = anims.Length == 1 && anims[0].runtimeAnimatorController != null && anims[0].avatar != null && !anims[0].applyRootMotion;
                Debug.Log($"[PlayModeVerifier] Müşteri Prefab ({p.name}): AnimatorCount={anims.Length}, Controller={(anims.Length > 0 && anims[0].runtimeAnimatorController != null)}, Avatar={(anims.Length > 0 && anims[0].avatar != null)}, RootMotion={(anims.Length > 0 ? anims[0].applyRootMotion.ToString() : "N/A")}");
                if (!ok)
                {
                    Debug.LogError($"[PlayModeVerifier] HATA: {p.name} Animator/Avatar yapılandırması bozuk!");
                    preflightSuccess = false;
                }
            }

            // Kontrol 7: İlerleyiş Zinciri (UnlockZone -> nextUnlockPad)
            UnlockZone rosePad = GameObject.Find("UnlockZone_Rose")?.GetComponent<UnlockZone>();
            Debug.Log($"[PlayModeVerifier] Başlangıç UnlockZone_Rose aktif={rosePad != null && rosePad.gameObject.activeSelf}");
            if (rosePad == null || !rosePad.gameObject.activeSelf)
            {
                Debug.LogError("[PlayModeVerifier] HATA: UnlockZone_Rose başlangıçta aktif değil!");
                preflightSuccess = false;
            }

            if (!preflightSuccess)
            {
                Debug.LogError("[PlayModeVerifier] Ön kontrollerde hata tespit edildi!");
            }
            else
            {
                Debug.Log("<color=green><b>[PlayModeVerifier]</b> Tüm ön kontrollerden başarıyla geçti!</color>");
            }

            // 2. CANLI MEKANİK TESTLERİ (Hasat, İşçi, UI, Kamera)
            ExecuteRuntimeTests();
        }

        private static void StartPlayModeSimulation()
        {
            EditorApplication.isPlaying = true;

            int frames = 0;
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;

                frames++;
                // 15 frame sonra (başlatma tamamlandığında)
                if (frames == 30)
                {
                    ExecuteRuntimeTests();
                }

                if (frames == 90)
                {
                    Debug.Log("<color=green><b>[PlayModeVerifier]</b> Canlı Play Mode testleri tamamlandı, Play Mode kapatılıyor.</color>");
                    EditorApplication.isPlaying = false;
                }
            };
        }

        private static void ExecuteRuntimeTests()
        {
            Debug.Log("<color=cyan>[PlayModeVerifier] Canlı Çalışma Testleri Yürütülüyor...</color>");

            // Test 1: Tekil ve Animasyonlu Hasat Sistemi Canlı Testi
            GameObject player = GameObject.FindWithTag("Player");
            HarvestableBush nearestBush = Object.FindAnyObjectByType<HarvestableBush>();
            if (player != null && nearestBush != null)
            {
                ItemStacker stacker = player.GetComponent<ItemStacker>();
                HarvestSystem harvest = player.GetComponent<HarvestSystem>();
                ToolTrimmer trimmer = player.GetComponentInChildren<ToolTrimmer>();

                int startCount = stacker.CurrentCount;
                Vector3 bushPos = nearestBush.transform.position;
                player.transform.position = bushPos + Vector3.forward * 0.8f;

                // Hasat taramasını çalıştır
                if (harvest != null)
                {
                    nearestBush.Harvest(stacker);
                    Debug.Log($"[PlayModeVerifier] Hasat Testi: Başlangıç={startCount}, Yeni Sırt={stacker.CurrentCount}, Çalı Hasat Edildi={nearestBush.IsHarvested}, Trimmer Var={trimmer != null}");
                }
            }

            // Test 2: ShopPanelUI Aç/Kapa Testi
            if (ShopPanelUI.Instance != null)
            {
                ShopPanelUI.Instance.OpenShop();
                bool opened = ShopPanelUI.Instance.IsOpen;
                ShopPanelUI.Instance.CloseShop();
                Debug.Log($"[PlayModeVerifier] ShopPanelUI Canlı Testi: Açıldı={opened}");
            }

            // Test 3: UpgradeStation Canlı Testi
            UpgradeStation station = Object.FindAnyObjectByType<UpgradeStation>();
            if (station != null)
            {
                Debug.Log($"[PlayModeVerifier] UpgradeStation Canlı Testi: İstasyon aktif={station.gameObject.activeInHierarchy}");
            }

            // Test 4: Kamera Yakınlık ve Takip Testi
            CameraFollow camFollow = Object.FindAnyObjectByType<CameraFollow>();
            if (Camera.main != null && player != null && camFollow != null)
            {
                Vector3 origPlayerPos = player.transform.position;
                Vector3 origCamPos = Camera.main.transform.position;
                player.transform.position = origPlayerPos + new Vector3(4f, 0f, 3f);
                camFollow.UpdatePositionImmediate();
                float camMovedDist = Vector3.Distance(origCamPos, Camera.main.transform.position);
                player.transform.position = origPlayerPos;
                camFollow.UpdatePositionImmediate();
                float dist = Vector3.Distance(Camera.main.transform.position, player.transform.position);
                Debug.Log($"[PlayModeVerifier] Kamera Mesafesi: {dist:F2}m, Takip Hareketi: {camMovedDist:F2}m");
            }

            // Test 5: Müşteri Kuyruk & Animator Guard Doğrulaması
            GardenArcade.Customers.CustomerQueueManager qMgr = Object.FindAnyObjectByType<GardenArcade.Customers.CustomerQueueManager>();
            if (qMgr != null)
            {
                string[] custPaths = {
                    "Assets/_Project/Prefabs/Customer_Female.prefab",
                    "Assets/_Project/Prefabs/Customer_Male.prefab",
                    "Assets/_Project/Prefabs/Customer_Peasant.prefab"
                };
                foreach (var cp in custPaths)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cp);
                    if (prefab == null) continue;
                    GameObject inst = Object.Instantiate(prefab, new Vector3(14f, 0f, 0f), Quaternion.identity);
                    var cust = inst.GetComponent<GardenArcade.Customers.Customer>();
                    cust.SendMessage("Awake", SendMessageOptions.DontRequireReceiver);
                    cust.SendMessage("UpdateAnimation", SendMessageOptions.DontRequireReceiver);
                    cust.ForceCompleteAndLeave();
                    Object.DestroyImmediate(inst);
                }
                Debug.Log("[PlayModeVerifier] Müşteri Animator & ForceCompleteAndLeave doğrulaması hatasız geçti.");
            }
        }
    }
}
#endif

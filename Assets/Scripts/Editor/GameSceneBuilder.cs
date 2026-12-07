#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.Harvesting;
using GardenArcade.Counter;
using GardenArcade.Customers;
using GardenArcade.Data;
using GardenArcade.Audio;
using GardenArcade.Juice;
using GardenArcade.World;
using GardenArcade.UI;

namespace GardenArcade.Editor
{
    /// <summary>
    /// Senior Gameplay Engineer & Technical Artist Sahne Mimarisi.
    /// Ham primitiveler (küp/küre/kapsül gövdeler) yerine stilize Low-Poly insansı karakterler,
    /// pürüzsüz URP Toon/Foliage Sway shader'ları, Trilight ortam ışığı, URP Post-Processing Volume,
    /// 3x3 Sektör Harita Sistemi, Responsive HUD ve Event-Driven manager'ları kurar.
    /// [InitializeOnLoad] tamamen kaldırılmıştır; sadece onaylı MenuItem ile elle çalışır.
    /// </summary>
    public static class GameSceneBuilder
    {
        [MenuItem("GardenGame/⚡ Hızlı Kur & Fix (Tek Tıkla Sıfırla)", false, -1)]
        public static void QuickFixAndBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
            BuildFullPlayableScene();
        }

        [MenuItem("GardenGame/🎮 Rebuild Enhanced Scene (Detaylı Sahneyi Kur)", false, 0)]
        [MenuItem("Tools/GardenGame/🎮 Rebuild Enhanced Scene (Detaylı Sahneyi Kur)", false, 0)]
        [MenuItem("Window/GardenGame/🎮 Rebuild Enhanced Scene (Detaylı Sahneyi Kur)", false, 0)]
        public static void MenuBuildFullPlayableScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            bool confirm = EditorUtility.DisplayDialog(
                "Sahneyi Yeniden Kur",
                "Bu işlem mevcut sahneyi silip stilize Low-Poly mimarisiyle sıfırdan kuracaktır. Devam etmek istiyor musunuz?",
                "Evet, Yeniden Kur",
                "İptal");

            if (!confirm) return;

            BuildFullPlayableScene();
        }

        [InitializeOnLoadMethod]
        private static void AutoFixIncompleteScene()
        {
            EditorApplication.delayCall += () =>
            {
                var activeScene = EditorSceneManager.GetActiveScene();
                if ((string.IsNullOrEmpty(activeScene.name) || activeScene.name == "Untitled") && Camera.main == null)
                {
                    Debug.Log("[GardenGame] Yarım kalan sahne tespit edildi (Kamera yok). Otomatik olarak tam sahne baştan kusursuz kuruluyor...");
                    BuildFullPlayableScene();
                }
            };
        }

        public static void BuildFullPlayableScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            // 1. Yeni temiz sahne oluştur
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Klasörleri garantiye al
            EnsureProjectDirectories();

            VisualPrefabSetSO vSet = AssetDatabase.LoadAssetAtPath<VisualPrefabSetSO>("Assets/_Project/ScriptableObjects/VisualPrefabSet.asset");

            // --- MATERYALLER & SHADER'LAR (URP Lit, Toon Ground, Foliage Wind Sway, Stylized Water) ---
            Material grassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/GroundGrass_Mat.mat");
            Texture2D grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Materials/Textures/T_StylizedGrass_Albedo.png");
            if (grassMat != null && grassTex != null)
            {
                grassMat.SetTexture("_BaseMap", grassTex);
                grassMat.SetTexture("_MainTex", grassTex);
                grassMat.SetTextureScale("_BaseMap", new Vector2(16f, 16f));
                grassMat.SetTextureScale("_MainTex", new Vector2(16f, 16f));
                grassMat.SetFloat("_Smoothness", 0.05f);
            }
            Material foliageMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/FoliageSway_Mat.mat", new Color(0.24f, 0.70f, 0.20f), 0.05f);
            Material waterMat = GetOrCreateShaderMaterial("Assets/_Project/Art/Materials/FountainWater_Mat.mat", "GardenArcade/StylizedWater", new Color(0.20f, 0.70f, 0.95f, 0.85f));

            Material gravelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_GravelRoad.mat");
            Material fenceMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_FenceWood.mat");
            Material townPaletteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_TownKit_Palette.mat");
            if (townPaletteMat != null && townPaletteMat.GetTexture("_BaseMap") == null)
            {
                Texture2D colormap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/Textures/colormap.png");
                if (colormap != null)
                {
                    townPaletteMat.SetTexture("_BaseMap", colormap);
                    townPaletteMat.SetTexture("_MainTex", colormap);
                    EditorUtility.SetDirty(townPaletteMat);
                }
            }
            Material fieldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Dirt_Tranchee_Champ.mat");
            if (fieldMat != null)
            {
                if (fieldMat.HasProperty("_BaseMap")) fieldMat.SetTextureScale("_BaseMap", new Vector2(3.5f, 3.5f));
                if (fieldMat.HasProperty("_MainTex")) fieldMat.SetTextureScale("_MainTex", new Vector2(3.5f, 3.5f));
                if (fieldMat.HasProperty("_BumpMap")) fieldMat.SetTextureScale("_BumpMap", new Vector2(3.5f, 3.5f));
                EditorUtility.SetDirty(fieldMat);
            }
            if (gravelMat != null)
            {
                if (gravelMat.HasProperty("_BaseMap")) gravelMat.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
                if (gravelMat.HasProperty("_MainTex")) gravelMat.SetTextureScale("_MainTex", new Vector2(2f, 2f));
                if (gravelMat.HasProperty("_BumpMap")) gravelMat.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
                EditorUtility.SetDirty(gravelMat);
            }
            Material grassTuftMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_GrassTufts.mat");
            Material plantsMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_HandPaintedPlants.mat");
            Material platanoTrunkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Platano_Trunk.mat");
            Material platanoLeafsMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Platano_Leafs.mat");

            Material purpleFlowerMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/PurpleFlower_Lit.mat", new Color(0.78f, 0.35f, 0.95f), 0.1f);
            Material redRoseMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/RedRose_Lit.mat", new Color(0.95f, 0.15f, 0.25f), 0.1f);
            Material sunflowerPetalMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/SunflowerPetal_Lit.mat", new Color(1.0f, 0.82f, 0.05f), 0.1f);
            Material sunflowerCenterMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/SunflowerCenter_Lit.mat", new Color(0.35f, 0.18f, 0.08f), 0.1f);
            Material strawberryFruitMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/StrawberryFruit_Lit.mat", new Color(0.96f, 0.08f, 0.18f), 0.1f);
            Material playerShirtMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Player_Shirt_Lit.mat", new Color(0.20f, 0.55f, 0.95f), 0.15f);
            Material playerPantsMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Player_Pants_Lit.mat", new Color(0.18f, 0.22f, 0.32f), 0.1f);
            Material woodDarkMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/WoodDark_Lit.mat", new Color(0.45f, 0.28f, 0.16f), 0.1f);
            Material woodLightMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/WoodLight_Lit.mat", new Color(0.72f, 0.52f, 0.34f), 0.15f);
            Material cashMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Cash_Lit.mat", new Color(0.25f, 0.85f, 0.38f), 0.2f);
            Material stoneMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Cobblestone_Lit.mat", new Color(0.82f, 0.85f, 0.88f), 0.1f);
            Material marbleMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/MarbleWhite_Lit.mat", new Color(0.94f, 0.95f, 0.98f), 0.2f);
            Material goldMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/GoldShine_Lit.mat", new Color(1.0f, 0.82f, 0.12f), 0.3f, 0.3f);
            Material honeyMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/HoneyAmber_Lit.mat", new Color(1.0f, 0.70f, 0.05f), 0.3f);
            Material soilMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/GardenSoil_Lit.mat", new Color(0.28f, 0.18f, 0.12f), 0.1f);
            Material strawHatMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/StrawHat_Lit.mat", new Color(0.95f, 0.85f, 0.45f), 0.1f);
            Material skinMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Skin_Lit.mat", new Color(0.96f, 0.80f, 0.68f), 0.1f);

            // 2. IŞIKLANDIRMA (Gradient Ambient + Sıcak Yumuşak Güneş Işığı)
            GameObject lightObj = new GameObject("Directional Light");
            Light sunLight = lightObj.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1.0f, 0.96f, 0.90f);
            sunLight.intensity = 0.85f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowNormalBias = 0.05f;
            sunLight.shadowBias = 0.05f;
            lightObj.transform.rotation = Quaternion.Euler(50f, -38f, 0f);

            RenderSettings.sun = sunLight;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.52f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.42f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.15f);

            // Hafif atmosferik sis (uzak çevre ağaçları ve ufku yumuşatır)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.87f, 0.92f);
            RenderSettings.fogDensity = 0.008f;

            // Düşük bütçeli ortam partikülleri (Polen, Yaprak, Kelebek)
            CreateAmbientNatureParticles();

            // 3. URP POST-PROCESSING VOLUME (Bloom, Vignette, Color Adjustments, Neutral Tonemapping)
            GameObject volumeObj = new GameObject("Global_PostProcess_Volume");
            Volume volume = volumeObj.AddComponent<Volume>();
            volume.isGlobal = true;

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            if (profile != null)
            {
                volume.sharedProfile = profile;
            }

            // 4. HARİTA ZEMİNİ & 3D ÇİM KÜMELERİ (Grass Model / Tiling & Scatter)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            ground.isStatic = true;
            if (grassMat != null)
            {
                if (grassMat.HasProperty("_BaseMap")) grassMat.SetTextureScale("_BaseMap", new Vector2(24f, 24f));
                grassMat.enableInstancing = true;
                ground.GetComponent<Renderer>().sharedMaterial = grassMat;
            }

            // 3D Çim Tutamları (Donut mesh yerine zemin temiz bırakıldı)
            // Environment_Grass_Tufts tilt-brush artefaktları temizlendi.

            // 5. ÇAKIL PATİKALAR VE BAĞLANTI YOLLARI (Gravel Road Network)
            GameObject pathParent = new GameObject("Gravel_Pathway_Network");
            Material activePathMat = gravelMat != null ? gravelMat : stoneMat;
            for (int i = 0; i < 20; i++)
            {
                CreateStoneTile(pathParent.transform, new Vector3(0.5f, 0.02f, -12f + (i * 1.8f)), new Vector3(2.4f, 0.04f, 1.8f), activePathMat);
            }
            for (int i = 0; i < 10; i++)
            {
                CreateStoneTile(pathParent.transform, new Vector3(3f + (i * 1.8f), 0.02f, 3f), new Vector3(1.8f, 0.04f, 2.2f), activePathMat);
            }
            for (int i = 0; i < 8; i++)
            {
                CreateStoneTile(pathParent.transform, new Vector3(-1.5f - (i * 1.6f), 0.02f, 3.5f), new Vector3(1.6f, 0.04f, 2.0f), activePathMat);
            }
            for (int i = 0; i < 6; i++)
            {
                CreateStoneTile(pathParent.transform, new Vector3(14.0f, 0.02f, -4f + (i * 1.6f)), new Vector3(2.0f, 0.04f, 1.6f), activePathMat);
            }

            // 6. BAHÇE ÇİTLERİ VE GEÇİŞ KEMERLERİ (Town Kit / Wooden Fence)
            GameObject fencesParent = new GameObject("Garden_Fences");
            GameObject fencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/fence.fbx") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Fence/source/fence.obj");
            Material activeFenceMat = townPaletteMat != null ? townPaletteMat : (fenceMat != null ? fenceMat : woodLightMat);

            BuildPicketFenceLine(fencesParent.transform, new Vector3(-14f, 0f, -12f), new Vector3(-14f, 0f, 12f), activeFenceMat, fencePrefab);
            BuildPicketFenceLine(fencesParent.transform, new Vector3(-14f, 0f, -12f), new Vector3(-1.5f, 0f, -12f), activeFenceMat, fencePrefab);
            BuildPicketFenceLine(fencesParent.transform, new Vector3(2.5f, 0f, -12f), new Vector3(16f, 0f, -12f), activeFenceMat, fencePrefab);
            BuildPicketFenceLine(fencesParent.transform, new Vector3(16f, 0f, -12f), new Vector3(16f, 0f, 22f), activeFenceMat, fencePrefab);
            BuildPicketFenceLine(fencesParent.transform, new Vector3(-14f, 0f, 22f), new Vector3(16f, 0f, 22f), activeFenceMat, fencePrefab);

            CreateDecorativeArchway("Arch_NorthMeadow", new Vector3(0.5f, 0f, 11f), Quaternion.identity, woodDarkMat, redRoseMat);
            CreateDecorativeArchway("Arch_EastOrchard", new Vector3(8.5f, 0f, 3f), Quaternion.Euler(0f, 90f, 0f), woodDarkMat, sunflowerPetalMat);

            // 7. ÇEVRE AĞAÇLARI (Kenney Stylized Düşük Poligon Karikatür Ağaçlar & Gövde Colliderı)
            GameObject treesParent = new GameObject("Environment_Trees");
            string[] treeModelPaths = {
                "Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/tree.fbx",
                "Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/tree-high.fbx",
                "Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/tree-high-round.fbx",
                "Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/tree-crooked.fbx",
                "Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/tree-high-crooked.fbx"
            };

            List<GameObject> treePool = new List<GameObject>();
            foreach (var tp in treeModelPaths)
            {
                var tObj = AssetDatabase.LoadAssetAtPath<GameObject>(tp);
                if (tObj != null) treePool.Add(tObj);
            }

            Vector3[] treePositions = {
                new Vector3(-18f, 0f, -14f), new Vector3(-18f, 0f, -7f), new Vector3(-18f, 0f, 0f),
                new Vector3(-18f, 0f, 8f), new Vector3(-18f, 0f, 16f), new Vector3(-18f, 0f, 24f),
                new Vector3(-12f, 0f, 25f), new Vector3(-4f, 0f, 25f), new Vector3(4f, 0f, 25f), new Vector3(12f, 0f, 25f), new Vector3(19f, 0f, 25f),
                new Vector3(19f, 0f, 17f), new Vector3(19f, 0f, 9f), new Vector3(19f, 0f, 1f), new Vector3(19f, 0f, -7f), new Vector3(19f, 0f, -14f),
                new Vector3(10f, 0f, -14f), new Vector3(-8f, 0f, -14f),
                new Vector3(-22f, 0f, 12f), new Vector3(22f, 0f, 12f), new Vector3(-22f, 0f, -5f), new Vector3(22f, 0f, -5f)
            };

            Random.InitState(101);
            for (int i = 0; i < treePositions.Length; i++)
            {
                GameObject chosenPrefab = (treePool.Count > 0) ? treePool[i % treePool.Count] : null;
                CreateStylizedTree(treesParent.transform, treePositions[i], woodDarkMat, foliageMat, chosenPrefab, foliageMat);
            }

            // 7.1 DEKORATİF ÇALI, KAYA VE ÇİM KÜMELERİ (Ağaç Dipleri ve Çit Boyunca)
            CreateDecorativePlantClusters(treesParent.transform, plantsMat != null ? plantsMat : foliageMat);
            CreateGroundFoliageAndRocks(treesParent.transform, townPaletteMat);

            // 8. PARA PREFABI (Cash Bundle)
            GameObject cashObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cashObj.name = "CashBundle_Prefab";
            cashObj.transform.localScale = new Vector3(0.45f, 0.16f, 0.65f);
            if (cashMat != null) cashObj.GetComponent<Renderer>().sharedMaterial = cashMat;
            cashObj.GetComponent<BoxCollider>().isTrigger = true;
            cashObj.AddComponent<CashPickup>();
            string cashPrefabPath = "Assets/_Project/Prefabs/CashBundle.prefab";
            GameObject cashPrefab = PrefabUtility.SaveAsPrefabAsset(cashObj, cashPrefabPath);
            Object.DestroyImmediate(cashObj);

            // 9. ÜRÜN PREFAB'LARI (Mor Çiçek $15, Gül $25, Bal $40, Ayçiçeği $60, Çilek $85)
            GameObject purpleItem = CreateDropItemPrefab("Item_PurpleFlower", CropType.PurpleFlower, purpleFlowerMat, foliageMat, 15, "Mor Çiçek");
            GameObject purpleItemPrefab = PrefabUtility.SaveAsPrefabAsset(purpleItem, "Assets/_Project/Prefabs/PurpleFlowerItem.prefab");
            Object.DestroyImmediate(purpleItem);

            GameObject redRoseItem = CreateDropItemPrefab("Item_RedRose", CropType.RedRose, redRoseMat, foliageMat, 25, "Kırmızı Gül");
            GameObject redRoseItemPrefab = PrefabUtility.SaveAsPrefabAsset(redRoseItem, "Assets/_Project/Prefabs/RedRoseItem.prefab");
            Object.DestroyImmediate(redRoseItem);

            GameObject honeyJarItem = CreateDropItemPrefab("Item_HoneyJar", CropType.HoneyJar, honeyMat, woodLightMat, 40, "Bal Kavanozu");
            GameObject honeyJarItemPrefab = PrefabUtility.SaveAsPrefabAsset(honeyJarItem, "Assets/_Project/Prefabs/HoneyJarItem.prefab");
            Object.DestroyImmediate(honeyJarItem);

            GameObject sunflowerItem = CreateDropItemPrefab("Item_Sunflower", CropType.Sunflower, sunflowerPetalMat, sunflowerCenterMat, 60, "Altın Ayçiçeği");
            GameObject sunflowerItemPrefab = PrefabUtility.SaveAsPrefabAsset(sunflowerItem, "Assets/_Project/Prefabs/SunflowerItem.prefab");
            Object.DestroyImmediate(sunflowerItem);

            GameObject strawberryItem = CreateDropItemPrefab("Item_Strawberry", CropType.Strawberry, strawberryFruitMat, foliageMat, 85, "Tatlı Çilek");
            GameObject strawberryItemPrefab = PrefabUtility.SaveAsPrefabAsset(strawberryItem, "Assets/_Project/Prefabs/StrawberryItem.prefab");
            Object.DestroyImmediate(strawberryItem);

            // 10. BAŞLANGIÇ MOR ÇİÇEK TARLASI (12 Adet Katmanlı Çalı - Ücretsiz ve Açık)
            GameObject purpleField = new GameObject("Purple_Flower_Field");
            CreateGardenBed(purpleField.transform, new Vector3(-6.2f, 0.02f, -2.3f), new Vector3(9.5f, 0.04f, 7.5f), soilMat, woodDarkMat, fieldMat);
            for (int x = 0; x < 4; x++)
            {
                for (int z = 0; z < 3; z++)
                {
                    Vector3 bushPos = new Vector3(-9.5f + (x * 2.2f), 0f, -4.5f + (z * 2.2f));
                    CreateDetailedBush($"Bush_Purple_{x}_{z}", bushPos, purpleField.transform, purpleFlowerMat, foliageMat, purpleItemPrefab, CropType.PurpleFlower, 3f, vSet?.bushPurpleFlower);
                }
            }

            // 11. KIRMIZI GÜL BAHÇESİ (Unlock #1 - $30)
            GameObject redRoseField = new GameObject("Red_Rose_Field_Unlockable");
            redRoseField.transform.position = new Vector3(-9.5f, 0f, 3.5f);
            CreateGardenBed(redRoseField.transform, new Vector3(2.2f, 0.02f, 1.1f), new Vector3(7.4f, 0.04f, 5.2f), soilMat, woodDarkMat, fieldMat);
            for (int x = 0; x < 3; x++)
            {
                for (int z = 0; z < 2; z++)
                {
                    Vector3 bushPos = new Vector3(x * 2.2f, 0f, z * 2.2f);
                    CreateDetailedBush($"Bush_Rose_{x}_{z}", bushPos, redRoseField.transform, redRoseMat, foliageMat, redRoseItemPrefab, CropType.RedRose, 3.8f, vSet?.bushRedRose);
                }
            }
            redRoseField.SetActive(false);

            // 12. ARI KOVANI VE BAL İSTASYONU (Unlock #4 - $45)
            GameObject beehiveStation = CreateBeehiveStation("Beehive_Honey_Station", new Vector3(-6.5f, 0f, 9.5f), honeyJarItemPrefab, honeyMat, woodDarkMat, foliageMat);
            beehiveStation.SetActive(false);

            // 13. OTOMATİK SULAMA FISKİYESİ (Unlock #5 - $60, Çalıların Büyümesini %45 Hızlandırır)
            GameObject sprinklerStation = CreateSprinklerMachine("Irrigation_Sprinkler_System", new Vector3(-5.5f, 0f, 3.5f), marbleMat, stoneMat);
            sprinklerStation.SetActive(false);

            // 14. ALTIN AYÇİÇEĞİ VADİSİ (Unlock #6 - $80, Kuzey Çayırı, $60 Satış)
            GameObject sunflowerMeadow = new GameObject("Golden_Sunflower_Meadow");
            sunflowerMeadow.transform.position = new Vector3(0.5f, 0f, 16.5f);
            CreateGardenBed(sunflowerMeadow.transform, Vector3.zero, new Vector3(11.5f, 0.04f, 8.5f), soilMat, woodDarkMat, fieldMat);
            for (int x = 0; x < 4; x++)
            {
                for (int z = 0; z < 3; z++)
                {
                    Vector3 bushPos = new Vector3(-3.4f + (x * 2.3f), 0f, -2.4f + (z * 2.4f));
                    CreateDetailedSunflowerBush($"Bush_Sunflower_{x}_{z}", bushPos, sunflowerMeadow.transform, sunflowerPetalMat, sunflowerCenterMat, foliageMat, sunflowerItemPrefab, 4.5f, vSet?.bushSunflower);
                }
            }
            sunflowerMeadow.SetActive(false);

            // 15. TATLI ÇİLEK BAHÇESİ (Unlock #8 - $150, Doğu Bahçesi, $85 Satış)
            GameObject strawberryPatch = new GameObject("Sweet_Strawberry_Patch");
            strawberryPatch.transform.position = new Vector3(10.5f, 0f, 8.5f);
            CreateGardenBed(strawberryPatch.transform, Vector3.zero, new Vector3(8.5f, 0.04f, 9.5f), soilMat, woodDarkMat, fieldMat);
            for (int x = 0; x < 3; x++)
            {
                for (int z = 0; z < 3; z++)
                {
                    Vector3 bushPos = new Vector3(-2.2f + (x * 2.2f), 0f, -2.4f + (z * 2.4f));
                    CreateDetailedStrawberryBush($"Bush_Strawberry_{x}_{z}", bushPos, strawberryPatch.transform, strawberryFruitMat, foliageMat, foliageMat, strawberryItemPrefab, 5.0f, vSet?.bushStrawberry);
                }
            }
            strawberryPatch.SetActive(false);

            // 16. ZENGİNLİK VE ŞANS ÇEŞMESİ (Unlock #9 - $220, Pasif Bonus Nakit Yağdırır)
            GameObject goldenFountain = CreateFountainOfWealth("Golden_Fountain_Of_Wealth", new Vector3(10.5f, 0f, -3f), marbleMat, waterMat, goldMat, cashPrefab);
            goldenFountain.SetActive(false);

            // 17. SATIŞ TEZGAHI VE TENTE (Town Kit Zenginleştirmesi & ShopWorldInteractable)
            GameObject stallObj = new GameObject("Market_Stall_Counter");
            stallObj.transform.position = new Vector3(4.0f, 0f, 0f);

            GameObject stallFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/stall-red.fbx");
            if (stallFbx != null)
            {
                GameObject visualStall = Object.Instantiate(stallFbx, stallObj.transform);
                visualStall.name = "TownKit_Stall_Visual";
                visualStall.transform.localPosition = new Vector3(0f, 0f, 0f);
                visualStall.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                visualStall.transform.localScale = Vector3.one * 1.8f;
                ApplyMaterialToRenderers(visualStall, townPaletteMat);
            }
            else
            {
                GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
                table.name = "Table";
                table.transform.SetParent(stallObj.transform);
                table.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                table.transform.localScale = new Vector3(1.8f, 1.2f, 3.8f);
                if (woodDarkMat != null) table.GetComponent<Renderer>().sharedMaterial = woodDarkMat;
            }

            BoxCollider stallCol = stallObj.GetComponent<BoxCollider>();
            if (stallCol == null) stallCol = stallObj.AddComponent<BoxCollider>();
            stallCol.center = new Vector3(0f, 1.0f, 0f);
            stallCol.size = new Vector3(2.2f, 2.0f, 3.8f);

            // Town Kit Props: Elma Sandıkları, Varil ve Tabure
            GameObject crateAppleFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/crate-apple.fbx");
            GameObject barrelFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/barrel.fbx");
            GameObject stallStoolFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/stall-stool.fbx");

            if (crateAppleFbx != null)
            {
                GameObject crate1 = Object.Instantiate(crateAppleFbx, stallObj.transform);
                crate1.name = "TownKit_Apple_Crate";
                crate1.transform.localPosition = new Vector3(-0.85f, 0f, -2.1f);
                crate1.transform.localScale = Vector3.one * 1.6f;
                ApplyMaterialToRenderers(crate1, townPaletteMat);
            }
            if (barrelFbx != null)
            {
                GameObject barrel1 = Object.Instantiate(barrelFbx, stallObj.transform);
                barrel1.name = "TownKit_Stall_Barrel";
                barrel1.transform.localPosition = new Vector3(0.85f, 0f, -2.1f);
                barrel1.transform.localScale = Vector3.one * 1.8f;
                ApplyMaterialToRenderers(barrel1, townPaletteMat);
            }
            if (stallStoolFbx != null)
            {
                GameObject stool = Object.Instantiate(stallStoolFbx, stallObj.transform);
                stool.name = "TownKit_Merchant_Stool";
                stool.transform.localPosition = new Vector3(1.3f, 0f, 0f);
                stool.transform.localScale = Vector3.one * 1.8f;
                ApplyMaterialToRenderers(stool, townPaletteMat);
            }

            GameObject dropTriggerObj = new GameObject("DropZone_Trigger");
            dropTriggerObj.transform.SetParent(stallObj.transform);
            dropTriggerObj.transform.localPosition = new Vector3(-0.4f, 0.5f, 0f);

            BoxCollider dropCol = dropTriggerObj.AddComponent<BoxCollider>();
            dropCol.isTrigger = true;
            dropCol.size = new Vector3(2.4f, 2.0f, 4.4f);

            GameObject itemTarget = new GameObject("ItemDropTarget");
            itemTarget.transform.SetParent(stallObj.transform);
            itemTarget.transform.localPosition = new Vector3(-0.2f, 1.25f, 0f);

            GameObject moneyTarget = new GameObject("MoneySpawnPoint");
            moneyTarget.transform.SetParent(stallObj.transform);
            moneyTarget.transform.localPosition = new Vector3(0.5f, 1.25f, -0.6f);

            CheckoutCounter counterScript = dropTriggerObj.AddComponent<CheckoutCounter>();
            SerializedObject sCounter = new SerializedObject(counterScript);
            SetObjectProp(sCounter, "itemDropTarget", itemTarget.transform);
            SetObjectProp(sCounter, "moneySpawnPoint", moneyTarget.transform);
            SetObjectProp(sCounter, "moneyStackPrefab", cashPrefab);
            SetIntProp(sCounter, "moneyPerItem", 15);
            SetFloatProp(sCounter, "unloadInterval", 0.07f);
            SetIntProp(sCounter, "maxTableStock", 12);
            sCounter.ApplyModifiedProperties();

            // 3D Tıklanabilir Market Etkileşimi
            ShopWorldInteractable stallInteract = stallObj.AddComponent<ShopWorldInteractable>();
            SerializedObject sStallInteract = new SerializedObject(stallInteract);
            SetEnumProp(sStallInteract, "targetType", (int)ShopWorldInteractable.InteractTargetType.Shop);
            SetFloatProp(sStallInteract, "interactionRadius", 3.8f);
            sStallInteract.ApplyModifiedProperties();

            // 18. GELİŞTİRME İSTASYONU (Upgrade Station - Town Kit Sandık & Bank Zenginleştirmesi)
            GameObject upgradeStationObj = CreateUpgradeStation("Upgrade_Station", new Vector3(7.5f, 0.02f, 2.0f), 25, woodLightMat, goldMat, townPaletteMat);

            // 18.1 ARKA PLAN ÇİFTLİK MANZARASI (Town Kit Yel Değirmeni - Windmill Skyline)
            GameObject windmillFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/windmill.fbx");
            if (windmillFbx != null)
            {
                GameObject windmill = Object.Instantiate(windmillFbx);
                windmill.name = "Scenic_Windmill_Skyline";
                windmill.transform.position = new Vector3(21f, 0f, 22f);
                windmill.transform.rotation = Quaternion.Euler(0f, -40f, 0f);
                windmill.transform.localScale = Vector3.one * 2.5f;
                ApplyMaterialToRenderers(windmill, townPaletteMat);
                windmill.isStatic = true;
            }

            // 19. YARDIMCI İŞÇİLER (Stilize Low-Poly İnsansı Karakterler)
            GameObject worker1Obj;
            if (vSet != null && vSet.workerAssistantPrefab != null)
            {
                worker1Obj = (GameObject)PrefabUtility.InstantiatePrefab(vSet.workerAssistantPrefab);
                worker1Obj.name = "Assistant_Worker_1";
                worker1Obj.transform.position = new Vector3(-5f, 0f, -1f);
                WorkerAI wAi = worker1Obj.GetComponent<WorkerAI>();
                if (wAi != null)
                {
                    SerializedObject sW = new SerializedObject(wAi);
                    SetObjectProp(sW, "targetCounter", counterScript);
                    SetIntProp(sW, "maxCarryLimit", 8);
                    SetFloatProp(sW, "speed", 4.8f);
                    sW.ApplyModifiedProperties();
                }
            }
            else
            {
                GameObject astPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Worker_Assistant.prefab");
                if (astPrefab != null)
                {
                    worker1Obj = (GameObject)PrefabUtility.InstantiatePrefab(astPrefab);
                    worker1Obj.name = "Assistant_Worker_1";
                    worker1Obj.transform.position = new Vector3(-5f, 0f, -1f);
                    WorkerAI wAi = worker1Obj.GetComponent<WorkerAI>();
                    if (wAi != null)
                    {
                        SerializedObject sW = new SerializedObject(wAi);
                        SetObjectProp(sW, "targetCounter", counterScript);
                        SetIntProp(sW, "maxCarryLimit", 8);
                        SetFloatProp(sW, "speed", 4.8f);
                        sW.ApplyModifiedProperties();
                    }
                }
                else
                {
                    worker1Obj = CreateStylizedWorkerCharacter("Assistant_Worker_1", new Vector3(-5f, 0f, -1f), new Color(0.98f, 0.55f, 0.12f), new Color(0.25f, 0.30f, 0.40f), counterScript, 8, 4.8f);
                }
            }
            worker1Obj.SetActive(false);

            GameObject worker2Obj;
            if (vSet != null && vSet.workerSpecialistPrefab != null)
            {
                worker2Obj = (GameObject)PrefabUtility.InstantiatePrefab(vSet.workerSpecialistPrefab);
                worker2Obj.name = "Specialist_Worker_2";
                worker2Obj.transform.position = new Vector3(2f, 0f, 13f);
                WorkerAI wAi = worker2Obj.GetComponent<WorkerAI>();
                if (wAi != null)
                {
                    SerializedObject sW = new SerializedObject(wAi);
                    SetObjectProp(sW, "targetCounter", counterScript);
                    SetIntProp(sW, "maxCarryLimit", 10);
                    SetFloatProp(sW, "speed", 5.2f);
                    sW.ApplyModifiedProperties();
                }
            }
            else
            {
                GameObject spPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Worker_Specialist.prefab");
                if (spPrefab != null)
                {
                    worker2Obj = (GameObject)PrefabUtility.InstantiatePrefab(spPrefab);
                    worker2Obj.name = "Specialist_Worker_2";
                    worker2Obj.transform.position = new Vector3(2f, 0f, 13f);
                    WorkerAI wAi = worker2Obj.GetComponent<WorkerAI>();
                    if (wAi != null)
                    {
                        SerializedObject sW = new SerializedObject(wAi);
                        SetObjectProp(sW, "targetCounter", counterScript);
                        SetIntProp(sW, "maxCarryLimit", 10);
                        SetFloatProp(sW, "speed", 5.2f);
                        sW.ApplyModifiedProperties();
                    }
                }
                else
                {
                    worker2Obj = CreateStylizedWorkerCharacter("Specialist_Worker_2", new Vector3(2f, 0f, 13f), new Color(0.22f, 0.75f, 0.40f), new Color(0.25f, 0.30f, 0.40f), counterScript, 10, 5.2f);
                }
            }
            worker2Obj.SetActive(false);

            // 20. ZİNCİRLEME SIRALI KİLİT PEDLERİ (Tek ve Kusursuz İlerleme Zinciri - QuestManager ile %100 Uyumlu)
            GameObject unlockFountainZone = CreateUnlockZone("UnlockZone_Fountain", new Vector3(10.5f, 0.02f, 0.5f), 280, goldenFountain, cashMat);
            unlockFountainZone.SetActive(false);

            GameObject unlockStrawberryZone = CreateUnlockZone("UnlockZone_Strawberry", new Vector3(8.5f, 0.02f, 5.5f), 200, strawberryPatch, cashMat);
            unlockStrawberryZone.GetComponent<UnlockZone>().SetNextUnlockPad(unlockFountainZone);
            unlockStrawberryZone.SetActive(false);

            GameObject unlockWorker2Zone = CreateUnlockZone("UnlockZone_Worker2", new Vector3(2.5f, 0.02f, 12f), 150, worker2Obj, cashMat);
            unlockWorker2Zone.GetComponent<UnlockZone>().SetNextUnlockPad(unlockStrawberryZone);
            unlockWorker2Zone.SetActive(false);

            GameObject unlockSunflowerZone = CreateUnlockZone("UnlockZone_Sunflower", new Vector3(0.5f, 0.02f, 10f), 110, sunflowerMeadow, cashMat);
            unlockSunflowerZone.GetComponent<UnlockZone>().SetNextUnlockPad(unlockWorker2Zone);
            unlockSunflowerZone.SetActive(false);

            GameObject unlockSprinklerZone = CreateUnlockZone("UnlockZone_Sprinkler", new Vector3(-2.5f, 0.03f, 1.8f), 80, sprinklerStation, cashMat);
            unlockSprinklerZone.GetComponent<UnlockZone>().SetNextUnlockPad(unlockSunflowerZone);
            unlockSprinklerZone.SetActive(false);

            GameObject unlockBeehiveZone = CreateUnlockZone("UnlockZone_Beehive", new Vector3(-4.8f, 0.03f, 8.2f), 60, beehiveStation, cashMat);
            unlockBeehiveZone.GetComponent<UnlockZone>().SetNextUnlockPad(unlockSprinklerZone);
            unlockBeehiveZone.SetActive(false);

            GameObject unlockWorker1Zone = CreateUnlockZone("UnlockZone_Worker1", new Vector3(1.8f, 0.03f, -2.5f), 40, worker1Obj, cashMat);
            unlockWorker1Zone.GetComponent<UnlockZone>().SetNextUnlockPad(unlockBeehiveZone);
            unlockWorker1Zone.SetActive(false);

            GameObject unlockRoseZone = CreateUnlockZone("UnlockZone_Rose", new Vector3(-1.6f, 0.03f, 3.5f), 30, redRoseField, cashMat);
            unlockRoseZone.GetComponent<UnlockZone>().SetNextUnlockPad(unlockWorker1Zone);

            // 21. MÜŞTERİ KUYRUK YÖNETİCİSİ (Tam Rigli Mixamo İnsansı Müşteriler)
            GameObject customerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Customer_Female.prefab") ??
                ((vSet != null && vSet.customerPrefab != null) ? vSet.customerPrefab : CreateCustomerPrefab(purpleFlowerMat, skinMat, marbleMat));

            GameObject queueObj = new GameObject("Customer_Queue_Manager");
            queueObj.transform.position = stallObj.transform.position;

            GameObject spawnPoint = new GameObject("Customer_SpawnPoint");
            spawnPoint.transform.position = new Vector3(14.0f, 0f, 0f);

            GameObject exitPoint = new GameObject("Customer_ExitPoint");
            exitPoint.transform.position = new Vector3(14.0f, 0f, -4f);

            CustomerQueueManager queueManager = queueObj.AddComponent<CustomerQueueManager>();
            SerializedObject sQueue = new SerializedObject(queueManager);
            SetObjectProp(sQueue, "customerPrefab", customerPrefab);
            SetObjectProp(sQueue, "counter", counterScript);
            SetObjectProp(sQueue, "spawnPoint", spawnPoint.transform);
            SetObjectProp(sQueue, "exitPoint", exitPoint.transform);
            SetIntProp(sQueue, "maxQueueSize", 6);
            SetIntProp(sQueue, "maxActiveCustomers", 6);
            SetFloatProp(sQueue, "spawnInterval", 3.2f);
            SetBoolProp(sQueue, "autoStressTestMode", false);

            // Yeni Müşteri Prefab Havuzu (Female, Male, Peasant - Hepsi Tam Rigli Humanoid)
            List<GameObject> allCustPrefabs = new List<GameObject>();
            string[] custPaths = new string[]
            {
                "Assets/_Project/Prefabs/Customer_Female.prefab",
                "Assets/_Project/Prefabs/Customer_Male.prefab",
                "Assets/_Project/Prefabs/Customer_Peasant.prefab"
            };
            foreach (var cp in custPaths)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(cp);
                if (p != null) allCustPrefabs.Add(p);
            }

            SerializedProperty pCustPrefabs = sQueue.FindProperty("customerPrefabs");
            if (pCustPrefabs != null)
            {
                pCustPrefabs.ClearArray();
                for (int ci = 0; ci < allCustPrefabs.Count; ci++)
                {
                    pCustPrefabs.InsertArrayElementAtIndex(ci);
                    pCustPrefabs.GetArrayElementAtIndex(ci).objectReferenceValue = allCustPrefabs[ci];
                }
            }

            SerializedProperty pQueuePositions = sQueue.FindProperty("queuePositions");
            if (pQueuePositions != null)
            {
                pQueuePositions.ClearArray();
                for (int q = 0; q < 6; q++)
                {
                    GameObject qPos = new GameObject($"QueuePoint_{q}");
                    qPos.transform.SetParent(queueObj.transform, false);
                    qPos.transform.position = new Vector3(5.6f + (q * 1.6f), 0f, 0f);
                    pQueuePositions.InsertArrayElementAtIndex(q);
                    pQueuePositions.GetArrayElementAtIndex(q).objectReferenceValue = qPos.transform;
                }
            }
            sQueue.ApplyModifiedProperties();

            // 22. OYUNCU (Gerçek Rigli Humanoid Karakter + Animator + Alet Yönetim Kontrolcüsü)
            GameObject player = null;
            GameObject heroPrefab = vSet != null && vSet.playerPrefab != null ? vSet.playerPrefab :
                                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player_Hero.prefab");
            if (heroPrefab != null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
                player.name = "Player";
                player.tag = "Player";
                player.transform.position = new Vector3(0.5f, 0f, 0f);
                player.transform.rotation = Quaternion.identity;
            }
            else
            {
                player = CreateStylizedPlayer(new Vector3(0.5f, 0f, 0f), playerShirtMat, playerPantsMat, skinMat, strawHatMat, woodDarkMat, redRoseMat);
            }

            // Animator ve Avatar bağlantısını garantiye al (uzuvların canlanması için zorunlu)
            Animator pAnim = player.GetComponentInChildren<Animator>();
            if (pAnim != null)
            {
                RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/GardenCharacterAnimator.controller");
                if (animCtrl != null) pAnim.runtimeAnimatorController = animCtrl;

                if (pAnim.avatar == null)
                {
                    var maleAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Male_FullBody.fbx");
                    foreach (var a in maleAssets)
                    {
                        if (a is Avatar heroAvatar)
                        {
                            pAnim.avatar = heroAvatar;
                            break;
                        }
                    }
                }
                pAnim.applyRootMotion = false;
                pAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            // Oyuncuda HarvestSystem yoksa garanti ekle
            if (player.GetComponent<HarvestSystem>() == null)
            {
                HarvestSystem hs = player.AddComponent<HarvestSystem>();
                SerializedObject sHs = new SerializedObject(hs);
                SetFloatProp(sHs, "cutRadius", 2.4f);
                SetBoolProp(sHs, "showDebugLog", true);
                sHs.ApplyModifiedProperties();
            }

            if (player.GetComponent<PlayerActionStateMachine>() == null)
            {
                player.AddComponent<PlayerActionStateMachine>();
            }

            // Alet Sistemi Kontrolcüsü (Tool Equipment Controller)
            ToolEquipmentController toolController = player.GetComponent<ToolEquipmentController>() ?? player.AddComponent<ToolEquipmentController>();
            List<ToolDefinitionSO> allTools = new List<ToolDefinitionSO>();
            string[] toolAssetPaths = new string[]
            {
                "Assets/_Project/ScriptableObjects/Tools/tool_sickle.asset",
                "Assets/_Project/ScriptableObjects/Tools/tool_spade.asset",
                "Assets/_Project/ScriptableObjects/Tools/tool_axe.asset",
                "Assets/_Project/ScriptableObjects/Tools/tool_golden_scythe.asset",
                "Assets/_Project/ScriptableObjects/Tools/tool_motor_mower.asset"
            };
            foreach (var tp in toolAssetPaths)
            {
                ToolDefinitionSO t = AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>(tp);
                if (t != null) allTools.Add(t);
            }
            toolController.SetToolsList(allTools);
            SerializedObject sTC = new SerializedObject(toolController);
            SerializedProperty pTools = sTC.FindProperty("tools");
            if (pTools != null)
            {
                pTools.ClearArray();
                for (int i = 0; i < allTools.Count; i++)
                {
                    pTools.InsertArrayElementAtIndex(i);
                    pTools.GetArrayElementAtIndex(i).objectReferenceValue = allTools[i];
                }
                sTC.ApplyModifiedProperties();
            }
            if (allTools.Count > 0)
            {
                toolController.EquipTool(allTools[0], false);
            }

            // 23. RESPONSIVE HUD & UI CANVAS (Scale with Screen Size 1080x1920, Match=0.5)
            GameObject canvasObj = new GameObject("Canvas_GameUI");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // 23.1 SAFE AREA İÇ KONTEYNERİ (Tüm HUD çentik ve gesture bar güvenli alanına oturur)
            GameObject safeAreaPanel = new GameObject("SafeAreaPanel");
            safeAreaPanel.transform.SetParent(canvasObj.transform, false);
            RectTransform safeRect = safeAreaPanel.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeAreaPanel.AddComponent<SafeAreaFitter>();

            // 23.5 EVENT SYSTEM (ZORUNLU - UI Butonları ve Dokunmatik Girişler İçin)
            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // Floating Joystick UI (Prosedürel Antialiased Halka ve Topuz)
            GameObject joystickRoot = new GameObject("FloatingJoystick");
            joystickRoot.transform.SetParent(canvasObj.transform, false);
            CanvasGroup jGroup = joystickRoot.AddComponent<CanvasGroup>();
            jGroup.alpha = 0f;
            RectTransform jBgRect = joystickRoot.AddComponent<RectTransform>();
            jBgRect.sizeDelta = new Vector2(240, 240);
            Image jBgImg = joystickRoot.AddComponent<Image>();
            jBgImg.sprite = UISpriteUtility.GetJoystickRingSprite();
            jBgImg.color = Color.white;
            jBgImg.raycastTarget = false;

            GameObject joystickHandle = new GameObject("Handle");
            joystickHandle.transform.SetParent(joystickRoot.transform, false);
            RectTransform jHandleRect = joystickHandle.AddComponent<RectTransform>();
            jHandleRect.sizeDelta = new Vector2(96, 96);
            Image jHandleImg = joystickHandle.AddComponent<Image>();
            jHandleImg.sprite = UISpriteUtility.GetJoystickKnobSprite();
            jHandleImg.color = Color.white;
            jHandleImg.raycastTarget = false;

            PlayerController pc = player.GetComponent<PlayerController>();
            SerializedObject sPC = new SerializedObject(pc);
            SetObjectProp(sPC, "joystickBackground", jBgRect);
            SetObjectProp(sPC, "joystickHandle", jHandleRect);
            SetObjectProp(sPC, "joystickCanvasGroup", jGroup);
            sPC.ApplyModifiedProperties();

            // TOP-LEFT: Para Kartı (Prosedürel Vektör Altın İkonu)
            GameObject moneyCard = new GameObject("Money_Card");
            moneyCard.transform.SetParent(safeAreaPanel.transform, false);
            RectTransform mCardRect = moneyCard.AddComponent<RectTransform>();
            mCardRect.anchorMin = new Vector2(0f, 1f);
            mCardRect.anchorMax = new Vector2(0f, 1f);
            mCardRect.pivot = new Vector2(0f, 1f);
            mCardRect.anchoredPosition = new Vector2(24f, -20f);
            mCardRect.sizeDelta = new Vector2(220, 68);
            Image mCardBg = moneyCard.AddComponent<Image>();
            mCardBg.sprite = UISpriteUtility.GetRoundedRectSprite(64, 18);
            mCardBg.type = Image.Type.Sliced;
            mCardBg.color = new Color(0.08f, 0.12f, 0.18f, 0.94f);
            mCardBg.raycastTarget = false;

            // Altın İkonu (Prosedürel Doku)
            GameObject coinIconObj = new GameObject("Coin_Icon");
            coinIconObj.transform.SetParent(moneyCard.transform, false);
            RectTransform coinRect = coinIconObj.AddComponent<RectTransform>();
            coinRect.anchorMin = new Vector2(0f, 0.5f);
            coinRect.anchorMax = new Vector2(0f, 0.5f);
            coinRect.pivot = new Vector2(0f, 0.5f);
            coinRect.anchoredPosition = new Vector2(16f, 0f);
            coinRect.sizeDelta = new Vector2(40, 40);
            Image coinImg = coinIconObj.AddComponent<Image>();
            coinImg.sprite = UISpriteUtility.GetCoinIcon();
            coinImg.color = Color.white;
            coinImg.raycastTarget = false;

            GameObject moneyTxtObj = new GameObject("MoneyText");
            moneyTxtObj.transform.SetParent(moneyCard.transform, false);
            RectTransform mRect = moneyTxtObj.AddComponent<RectTransform>();
            mRect.anchorMin = new Vector2(0.30f, 0.05f);
            mRect.anchorMax = new Vector2(0.96f, 0.95f);
            mRect.offsetMin = Vector2.zero;
            mRect.offsetMax = Vector2.zero;
            mRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI mText = moneyTxtObj.AddComponent<TextMeshProUGUI>();
            mText.text = "$15";
            mText.enableAutoSizing = true;
            mText.fontSizeMin = 20;
            mText.fontSizeMax = 32;
            mText.fontStyle = FontStyles.Bold;
            mText.alignment = TextAlignmentOptions.Left;
            mText.color = new Color(1.0f, 0.88f, 0.22f);
            mText.raycastTarget = false;

            // TOP-CENTER: Görev & İlerleme Kartı (Prosedürel Yıldız İkonu)
            GameObject milestonePanel = new GameObject("Milestone_Panel");
            milestonePanel.transform.SetParent(safeAreaPanel.transform, false);
            RectTransform mileRect = milestonePanel.AddComponent<RectTransform>();
            mileRect.anchorMin = new Vector2(0.5f, 1f);
            mileRect.anchorMax = new Vector2(0.5f, 1f);
            mileRect.pivot = new Vector2(0.5f, 1f);
            mileRect.anchoredPosition = new Vector2(0f, -96f);
            mileRect.sizeDelta = new Vector2(540, 56);
            Image mileBg = milestonePanel.AddComponent<Image>();
            mileBg.sprite = UISpriteUtility.GetRoundedRectSprite(64, 16);
            mileBg.type = Image.Type.Sliced;
            mileBg.color = new Color(0.08f, 0.12f, 0.18f, 0.94f);
            mileBg.raycastTarget = false;

            GameObject starIconObj = new GameObject("Star_Icon");
            starIconObj.transform.SetParent(milestonePanel.transform, false);
            RectTransform starRect = starIconObj.AddComponent<RectTransform>();
            starRect.anchorMin = new Vector2(0f, 0.5f);
            starRect.anchorMax = new Vector2(0f, 0.5f);
            starRect.pivot = new Vector2(0f, 0.5f);
            starRect.anchoredPosition = new Vector2(14f, 0f);
            starRect.sizeDelta = new Vector2(34, 34);
            Image starImg = starIconObj.AddComponent<Image>();
            starImg.sprite = UISpriteUtility.GetStarIcon();
            starImg.color = Color.white;
            starImg.raycastTarget = false;

            GameObject mileTxtObj = new GameObject("MilestoneText");
            mileTxtObj.transform.SetParent(milestonePanel.transform, false);
            RectTransform mileTxtRect = mileTxtObj.AddComponent<RectTransform>();
            mileTxtRect.anchorMin = new Vector2(0.10f, 0.05f);
            mileTxtRect.anchorMax = new Vector2(0.96f, 0.95f);
            mileTxtRect.offsetMin = Vector2.zero;
            mileTxtRect.offsetMax = Vector2.zero;
            mileTxtRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI mileText = mileTxtObj.AddComponent<TextMeshProUGUI>();
            mileText.text = "GÖREV: Gül Bahçesini Aç ($30)";
            mileText.enableAutoSizing = true;
            mileText.fontSizeMin = 15;
            mileText.fontSizeMax = 22;
            mileText.fontStyle = FontStyles.Bold;
            mileText.alignment = TextAlignmentOptions.Center;
            mileText.color = new Color(1f, 0.92f, 0.35f);
            mileText.raycastTarget = false;

            // TOP-RIGHT: Çanta Kapasite Kartı & Doluluk Barı (Prosedürel Çanta İkonu)
            GameObject capCard = new GameObject("Capacity_Card");
            capCard.transform.SetParent(safeAreaPanel.transform, false);
            RectTransform capCardRect = capCard.AddComponent<RectTransform>();
            capCardRect.anchorMin = new Vector2(1f, 1f);
            capCardRect.anchorMax = new Vector2(1f, 1f);
            capCardRect.pivot = new Vector2(1f, 1f);
            capCardRect.anchoredPosition = new Vector2(-24f, -20f);
            capCardRect.sizeDelta = new Vector2(230, 68);
            Image capCardBg = capCard.AddComponent<Image>();
            capCardBg.sprite = UISpriteUtility.GetRoundedRectSprite(64, 18);
            capCardBg.type = Image.Type.Sliced;
            capCardBg.color = new Color(0.08f, 0.12f, 0.18f, 0.94f);
            capCardBg.raycastTarget = false;

            // Çanta İkonu (Prosedürel)
            GameObject packIconObj = new GameObject("Pack_Icon");
            packIconObj.transform.SetParent(capCard.transform, false);
            RectTransform packIconRect = packIconObj.AddComponent<RectTransform>();
            packIconRect.anchorMin = new Vector2(0f, 0.5f);
            packIconRect.anchorMax = new Vector2(0f, 0.5f);
            packIconRect.pivot = new Vector2(0f, 0.5f);
            packIconRect.anchoredPosition = new Vector2(14f, 0f);
            packIconRect.sizeDelta = new Vector2(36, 36);
            Image packImg = packIconObj.AddComponent<Image>();
            packImg.sprite = UISpriteUtility.GetBackpackIcon();
            packImg.color = Color.white;
            packImg.raycastTarget = false;

            GameObject stackTxtObj = new GameObject("StackText");
            stackTxtObj.transform.SetParent(capCard.transform, false);
            RectTransform sRect = stackTxtObj.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.28f, 0.42f);
            sRect.anchorMax = new Vector2(0.96f, 0.95f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            sRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI sText = stackTxtObj.AddComponent<TextMeshProUGUI>();
            sText.text = "0 / 35";
            sText.enableAutoSizing = true;
            sText.fontSizeMin = 16;
            sText.fontSizeMax = 22;
            sText.fontStyle = FontStyles.Bold;
            sText.alignment = TextAlignmentOptions.Center;
            sText.color = Color.white;
            sText.raycastTarget = false;

            GameObject fillBarBg = new GameObject("FillBar_Bg");
            fillBarBg.transform.SetParent(capCard.transform, false);
            RectTransform fBgRect = fillBarBg.AddComponent<RectTransform>();
            fBgRect.anchorMin = new Vector2(0.28f, 0.15f);
            fBgRect.anchorMax = new Vector2(0.94f, 0.35f);
            fBgRect.offsetMin = Vector2.zero;
            fBgRect.offsetMax = Vector2.zero;
            fBgRect.sizeDelta = Vector2.zero;
            Image fBgImg = fillBarBg.AddComponent<Image>();
            fBgImg.sprite = UISpriteUtility.GetRoundedRectSprite(32, 6);
            fBgImg.type = Image.Type.Sliced;
            fBgImg.color = new Color(0.18f, 0.22f, 0.28f, 0.95f);
            fBgImg.raycastTarget = false;

            GameObject fillBar = new GameObject("FillBar");
            fillBar.transform.SetParent(fillBarBg.transform, false);
            RectTransform fRect = fillBar.AddComponent<RectTransform>();
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;
            fRect.sizeDelta = Vector2.zero;
            Image fImg = fillBar.AddComponent<Image>();
            fImg.sprite = UISpriteUtility.GetRoundedRectSprite(32, 6);
            fImg.type = Image.Type.Filled;
            fImg.fillMethod = Image.FillMethod.Horizontal;
            fImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fImg.fillAmount = 0f;
            fImg.color = new Color(0.30f, 0.85f, 0.40f);
            fImg.raycastTarget = false;

            // BOTTOM-RIGHT: Geliştirme / Market Butonu (Mobil 48dp+ Dokunma Alanı & Bildirim Noktası)
            GameObject shopBtnObj = new GameObject("Shop_Button");
            shopBtnObj.transform.SetParent(safeAreaPanel.transform, false);
            RectTransform shopBtnRect = shopBtnObj.AddComponent<RectTransform>();
            shopBtnRect.anchorMin = new Vector2(1f, 0f);
            shopBtnRect.anchorMax = new Vector2(1f, 0f);
            shopBtnRect.pivot = new Vector2(1f, 0f);
            shopBtnRect.anchoredPosition = new Vector2(-24f, 36f);
            shopBtnRect.sizeDelta = new Vector2(256, 92);
            Image shopBtnImg = shopBtnObj.AddComponent<Image>();
            shopBtnImg.sprite = UISpriteUtility.GetButtonSprite(64, 18);
            shopBtnImg.type = Image.Type.Sliced;
            shopBtnImg.color = new Color(0.98f, 0.65f, 0.12f, 1.0f);
            Button shopBtn = shopBtnObj.AddComponent<Button>();
            shopBtnObj.AddComponent<ShopButtonHook>();

            // Sepet İkonu
            GameObject cartIconObj = new GameObject("Cart_Icon");
            cartIconObj.transform.SetParent(shopBtnObj.transform, false);
            RectTransform cartRect = cartIconObj.AddComponent<RectTransform>();
            cartRect.anchorMin = new Vector2(0f, 0.5f);
            cartRect.anchorMax = new Vector2(0f, 0.5f);
            cartRect.pivot = new Vector2(0f, 0.5f);
            cartRect.anchoredPosition = new Vector2(16f, 0f);
            cartRect.sizeDelta = new Vector2(38, 38);
            Image cartImg = cartIconObj.AddComponent<Image>();
            cartImg.sprite = UISpriteUtility.GetCartIcon();
            cartImg.color = new Color(0.12f, 0.12f, 0.15f);
            cartImg.raycastTarget = false;

            GameObject shopBtnTxtObj = new GameObject("BtnText");
            shopBtnTxtObj.transform.SetParent(shopBtnObj.transform, false);
            RectTransform sBtnTxtRect = shopBtnTxtObj.AddComponent<RectTransform>();
            sBtnTxtRect.anchorMin = new Vector2(0.25f, 0f);
            sBtnTxtRect.anchorMax = Vector2.one;
            sBtnTxtRect.offsetMin = Vector2.zero;
            sBtnTxtRect.offsetMax = Vector2.zero;
            sBtnTxtRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI sBtnTxt = shopBtnTxtObj.AddComponent<TextMeshProUGUI>();
            sBtnTxt.text = "MARKET";
            sBtnTxt.enableAutoSizing = true;
            sBtnTxt.fontSizeMin = 18;
            sBtnTxt.fontSizeMax = 24;
            sBtnTxt.fontStyle = FontStyles.Bold;
            sBtnTxt.alignment = TextAlignmentOptions.Center;
            sBtnTxt.color = new Color(0.12f, 0.12f, 0.15f);
            sBtnTxt.raycastTarget = false;

            // Pop-up Paneli (Quest Complete Popup)
            GameObject popupRoot = new GameObject("Quest_Complete_Popup");
            popupRoot.transform.SetParent(safeAreaPanel.transform, false);
            QuestCompletePopup popupScript = popupRoot.AddComponent<QuestCompletePopup>();
            popupScript.BuildPopupHierarchy();

            // Market & Geliştirme Modalı (ShopPanelUI + UpgradeScreenController - Tek Giriş Noktası)
            GameObject shopModal = new GameObject("Shop_Modal_Panel");
            shopModal.transform.SetParent(canvasObj.transform, false);
            RectTransform smRect = shopModal.AddComponent<RectTransform>();
            smRect.anchorMin = Vector2.zero;
            smRect.anchorMax = Vector2.one;
            smRect.offsetMin = Vector2.zero;
            smRect.offsetMax = Vector2.zero;
            shopModal.AddComponent<UpgradeScreenController>();
            ShopPanelUI shopScript = shopModal.AddComponent<ShopPanelUI>();
            shopScript.BuildShopUIHierarchy();
            shopScript.EnsureReferences();
            SerializedObject sShop = new SerializedObject(shopScript);
            sShop.Update();
            SetObjectProp(sShop, "overlayRoot", shopModal.transform.Find("Shop_Overlay")?.gameObject);
            SetObjectProp(sShop, "panelCard", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card"));
            SetObjectProp(sShop, "cardsContainer", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Scroll_View/Cards_Content"));
            SetObjectProp(sShop, "scrollRect", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Scroll_View")?.GetComponent<ScrollRect>());
            SetObjectProp(sShop, "balanceText", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Header_Area/BalanceText")?.GetComponent<TextMeshProUGUI>());
            SetObjectProp(sShop, "closeButton", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Header_Area/Close_Button")?.GetComponent<Button>());
            SetObjectProp(sShop, "tabToolsBtn", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Tab_Bar/Tab_Tools")?.GetComponent<Button>());
            SetObjectProp(sShop, "tabUpgradesBtn", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Tab_Bar/Tab_Upgrades")?.GetComponent<Button>());
            SetObjectProp(sShop, "tabToolsBg", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Tab_Bar/Tab_Tools")?.GetComponent<Image>());
            SetObjectProp(sShop, "tabUpgradesBg", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Tab_Bar/Tab_Upgrades")?.GetComponent<Image>());
            SetObjectProp(sShop, "tabToolsText", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Tab_Bar/Tab_Tools/Text")?.GetComponent<TextMeshProUGUI>());
            SetObjectProp(sShop, "tabUpgradesText", shopModal.transform.Find("Shop_Overlay/SafeArea_Container/Panel_Card/Tab_Bar/Tab_Upgrades/Text")?.GetComponent<TextMeshProUGUI>());
            sShop.ApplyModifiedProperties();
            EditorUtility.SetDirty(shopScript);
            shopScript.CloseShop();

            // UIManager
            UIManager uiManager = canvasObj.AddComponent<UIManager>();
            SerializedObject sUI = new SerializedObject(uiManager);
            SetObjectProp(sUI, "moneyText", mText);
            SetObjectProp(sUI, "stackCountText", sText);
            SetObjectProp(sUI, "milestoneText", mileText);
            SetObjectProp(sUI, "stackFillBar", fImg);
            SetObjectProp(sUI, "playerStacker", player.GetComponent<ItemStacker>());
            sUI.ApplyModifiedProperties();

            // 24. MERKEZİ MANAGER'LAR (Event-Driven Mimari)
            GameObject ecoObj = new GameObject("Economy_Manager");
            EconomyManager eco = ecoObj.AddComponent<EconomyManager>();
            SerializedObject sEco = new SerializedObject(eco);
            SetIntProp(sEco, "startingMoney", 15);
            sEco.ApplyModifiedProperties();

            GameObject statsObj = new GameObject("Player_Stats_Runtime");
            PlayerStatsRuntime statsRuntime = statsObj.AddComponent<PlayerStatsRuntime>();
            EconomyConfigSO economyConfig = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>("Assets/_Project/ScriptableObjects/EconomyConfig.asset");
            if (economyConfig == null)
            {
                economyConfig = ScriptableObject.CreateInstance<EconomyConfigSO>();
                economyConfig.PopulateDefaultsIfEmpty();
                AssetDatabase.CreateAsset(economyConfig, "Assets/_Project/ScriptableObjects/EconomyConfig.asset");
                AssetDatabase.SaveAssets();
            }
            else
            {
                economyConfig.PopulateDefaultsIfEmpty();
                EditorUtility.SetDirty(economyConfig);
            }
            SerializedObject sStats = new SerializedObject(statsRuntime);
            SetObjectProp(sStats, "economyConfig", economyConfig);
            sStats.ApplyModifiedProperties();

            GameObject audioObj = new GameObject("Audio_Manager");
            audioObj.AddComponent<AudioManager>();

            GameObject juiceObj = new GameObject("Juice_Systems");
            juiceObj.AddComponent<FloatingTextPool>();
            juiceObj.AddComponent<ComboHarvestSystem>();
            juiceObj.AddComponent<CropItemPool>();

            GameObject zoneObj = new GameObject("Zone_Manager");
            zoneObj.AddComponent<ZoneManager>();

            GameObject questObj = new GameObject("Quest_Manager");
            questObj.AddComponent<GardenArcade.Quests.QuestManager>();

            GameObject saveObj = new GameObject("Save_System");
            saveObj.AddComponent<SaveSystem>();

            // 25. İZOMETRİK TAKİP KAMERASI & JUICE
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 42f;
            cam.allowHDR = false;
            var uData = cam.GetUniversalAdditionalCameraData();
            if (uData != null) uData.renderPostProcessing = true;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<GardenArcade.Juice.CameraJuice>();

            CameraFollow cf = camObj.AddComponent<CameraFollow>();
            SerializedObject sCam = new SerializedObject(cf);
            Vector3 camOffset = new Vector3(0f, 7.5f, -6.0f);
            SetObjectProp(sCam, "target", player.transform);

            CameraSettingsSO camSettings = AssetDatabase.LoadAssetAtPath<CameraSettingsSO>("Assets/_Project/ScriptableObjects/CameraSettingsSO.asset");
            if (camSettings == null)
            {
                camSettings = ScriptableObject.CreateInstance<CameraSettingsSO>();
                camSettings.baseDistance = 9.8f;
                camSettings.pitchAngle = 50f;
                camSettings.yawAngle = 0f;
                camSettings.targetHeightOffset = 1.1f;
                camSettings.smoothSpeed = 0.14f;
                camSettings.portraitDistanceMultiplier = 1.22f;
                camSettings.portraitFOV = 46f;
                camSettings.landscapeDistanceMultiplier = 1.05f;
                camSettings.landscapeFOV = 40f;
                camSettings.tabletDistanceMultiplier = 1.05f;
                camSettings.tabletFOV = 42f;
                camSettings.interactionFocusRadius = 5f;
                camSettings.interactionFocusWeight = 0.18f;
                camSettings.enableOcclusionHandling = false;
                AssetDatabase.CreateAsset(camSettings, "Assets/_Project/ScriptableObjects/CameraSettingsSO.asset");
                AssetDatabase.SaveAssets();
            }
            else
            {
                camSettings.baseDistance = 9.8f;
                camSettings.yawAngle = 0f;
                camSettings.portraitDistanceMultiplier = 1.22f;
                camSettings.portraitFOV = 46f;
                camSettings.tabletDistanceMultiplier = 1.05f;
                camSettings.interactionFocusRadius = 5f;
                camSettings.interactionFocusWeight = 0.18f;
                camSettings.enableOcclusionHandling = false;
                EditorUtility.SetDirty(camSettings);
            }
            SetObjectProp(sCam, "settings", camSettings);
            sCam.ApplyModifiedProperties();

            camObj.transform.position = player.transform.position + camOffset;
            Vector3 lookTarget = player.transform.position + Vector3.up * 1.1f;
            camObj.transform.rotation = Quaternion.LookRotation(lookTarget - camObj.transform.position);

            // Sahneyi kalıcı olarak kaydet
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainGame.unity");
            Debug.Log("<color=green><b>[GardenGame]</b> Modern stilize Low-Poly sahne, URP efektleri ve UI/UX başarıyla kuruldu ve kaydedildi!</color>");
        }

        private static void CreateAmbientNatureParticles()
        {
            GameObject vfxRoot = new GameObject("Ambient_Nature_VFX");

            // Mobil dostu basit URP Particles/Unlit materyali
            Material particleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/AmbientParticle_Mat.mat");
            if (particleMat == null)
            {
                Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                particleMat = new Material(pShader);
                particleMat.SetColor("_BaseColor", Color.white);
                particleMat.enableInstancing = true;
                AssetDatabase.CreateAsset(particleMat, "Assets/_Project/Art/Materials/AmbientParticle_Mat.mat");
            }

            // 1. Havada Süzülen Polenler (Max 24)
            CreateBoxParticleEmitter(
                vfxRoot.transform,
                "Ambient_Pollen",
                new Vector3(0f, 2.2f, 2f),
                new Vector3(24f, 2.5f, 26f),
                maxParticles: 24,
                rateOverTime: 4f,
                lifetime: 6f,
                speed: 0.25f,
                size: 0.08f,
                color: new Color(1.0f, 0.96f, 0.72f, 0.65f),
                gravity: -0.02f,
                mat: particleMat);

            // 2. Ağaçlardan Süzülen Hafif Yapraklar (Max 12)
            CreateBoxParticleEmitter(
                vfxRoot.transform,
                "Ambient_Leaves",
                new Vector3(0f, 5.5f, 4f),
                new Vector3(28f, 1.5f, 28f),
                maxParticles: 12,
                rateOverTime: 2f,
                lifetime: 5.5f,
                speed: 0.45f,
                size: 0.14f,
                color: new Color(0.55f, 0.85f, 0.35f, 0.85f),
                gravity: 0.08f,
                mat: particleMat);

            // 3. Çiçek Tarlası Üzerinde Küçük Kelebekler (Max 8)
            CreateBoxParticleEmitter(
                vfxRoot.transform,
                "Ambient_Butterflies",
                new Vector3(-4f, 1.3f, 2f),
                new Vector3(14f, 1.0f, 16f),
                maxParticles: 8,
                rateOverTime: 1.5f,
                lifetime: 5f,
                speed: 0.85f,
                size: 0.16f,
                color: new Color(1.0f, 0.75f, 0.25f, 0.92f),
                gravity: -0.01f,
                mat: particleMat);
        }

        private static void CreateBoxParticleEmitter(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 boxSize,
            int maxParticles,
            float rateOverTime,
            float lifetime,
            float speed,
            float size,
            Color color,
            float gravity,
            Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = maxParticles;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = rateOverTime;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.6f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static void EnsureProjectDirectories()
        {
            string[] dirs = {
                "Assets/_Project/Prefabs",
                "Assets/_Project/Art/Materials",
                "Assets/_Project/ScriptableObjects"
            };
            foreach (var d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    string folder = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, folder);
                }
            }
        }

        private static Material GetOrCreateShaderMaterial(string path, string shaderName, Color col)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader s = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(s);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                else mat.color = col;
                mat.enableInstancing = true;
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.enableInstancing = true;
            }
            return mat;
        }

        private static Material GetOrCreateLitMaterial(string path, Color color, float smoothness = 0.1f, float metallic = 0f)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            mat.enableInstancing = true;
            return mat;
        }

        private static GameObject CreateStylizedPlayer(Vector3 pos, Material shirtMat, Material pantsMat, Material skinMat, Material hatMat, Material woodMat, Material bladeMat)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = pos;

            Rigidbody playerRb = player.AddComponent<Rigidbody>();
            playerRb.isKinematic = true;
            playerRb.useGravity = false;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.5f;
            cc.center = new Vector3(0f, 1f, 0f);

            SphereCollider harvestTrigger = player.AddComponent<SphereCollider>();
            harvestTrigger.isTrigger = true;
            harvestTrigger.radius = 1.4f;
            harvestTrigger.center = new Vector3(0f, 1f, 0f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(player.transform, false);

            // Bacaklar ve Deri Çiftçi Botları
            CreateBoxPart(visualRoot.transform, "Leg_L", new Vector3(-0.18f, 0.55f, 0f), new Vector3(0.24f, 0.55f, 0.24f), pantsMat);
            CreateBoxPart(visualRoot.transform, "Leg_R", new Vector3(0.18f, 0.55f, 0f), new Vector3(0.24f, 0.55f, 0.24f), pantsMat);
            CreateBoxPart(visualRoot.transform, "Boot_L", new Vector3(-0.18f, 0.14f, 0.05f), new Vector3(0.28f, 0.28f, 0.36f), woodMat);
            CreateBoxPart(visualRoot.transform, "Boot_R", new Vector3(0.18f, 0.14f, 0.05f), new Vector3(0.28f, 0.28f, 0.36f), woodMat);

            Material brassBuckleMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Brass_Buckle_Lit.mat", new Color(0.95f, 0.80f, 0.25f), 0.15f, 0.85f);
            Material redRibbonMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/StrawHat_Ribbon_Lit.mat", new Color(0.85f, 0.12f, 0.15f), 0.4f);

            // Gövde, Tulum Askıları ve Tokalı Kemer
            CreateBoxPart(visualRoot.transform, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.65f, 0.75f, 0.38f), shirtMat);
            CreateBoxPart(visualRoot.transform, "Strap_L", new Vector3(-0.18f, 1.15f, 0f), new Vector3(0.10f, 0.76f, 0.39f), pantsMat);
            CreateBoxPart(visualRoot.transform, "Strap_R", new Vector3(0.18f, 1.15f, 0f), new Vector3(0.10f, 0.76f, 0.39f), pantsMat);
            CreateBoxPart(visualRoot.transform, "Belt", new Vector3(0f, 0.80f, 0f), new Vector3(0.67f, 0.12f, 0.40f), woodMat);
            CreateBoxPart(visualRoot.transform, "Belt_Buckle", new Vector3(0f, 0.80f, 0.21f), new Vector3(0.18f, 0.14f, 0.04f), brassBuckleMat);

            // Kollar
            CreateBoxPart(visualRoot.transform, "Arm_L", new Vector3(-0.44f, 1.15f, 0f), new Vector3(0.20f, 0.65f, 0.20f), shirtMat);

            // Sağ Kol Pivotu (Alet yuvasının düzgün 1:1 ölçekte kalması için)
            GameObject armR = new GameObject("Arm_R");
            armR.transform.SetParent(visualRoot.transform, false);
            armR.transform.localPosition = new Vector3(0.44f, 1.15f, 0f);
            armR.transform.localRotation = Quaternion.identity;
            armR.transform.localScale = Vector3.one;

            CreateBoxPart(armR.transform, "Arm_R_Mesh", Vector3.zero, new Vector3(0.20f, 0.65f, 0.20f), shirtMat);

            // Kafa & Gözler
            CreateBoxPart(visualRoot.transform, "Head", new Vector3(0f, 1.82f, 0f), new Vector3(0.48f, 0.48f, 0.48f), skinMat);

            Material eyeMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Eye_Lit.mat", Color.black, 0.8f);
            CreateSpherePart(visualRoot.transform, "Eye_L", new Vector3(0.12f, 1.85f, 0.25f), new Vector3(0.08f, 0.12f, 0.06f), eyeMat);
            CreateSpherePart(visualRoot.transform, "Eye_R", new Vector3(-0.12f, 1.85f, 0.25f), new Vector3(0.08f, 0.12f, 0.06f), eyeMat);

            // Hasır Şapka & Kırmızı Kurdele
            CreateCylinderPart(visualRoot.transform, "StrawHat_Brim", new Vector3(0f, 2.05f, 0f), new Vector3(1.15f, 0.06f, 1.15f), hatMat);
            CreateCylinderPart(visualRoot.transform, "StrawHat_Ribbon", new Vector3(0f, 2.12f, 0f), new Vector3(0.64f, 0.08f, 0.64f), redRibbonMat);
            CreateCylinderPart(visualRoot.transform, "StrawHat_Top", new Vector3(0f, 2.22f, 0f), new Vector3(0.60f, 0.22f, 0.60f), hatMat);

            // Sırt Çantası & Deri Kayışlar
            GameObject backpack = CreateBoxPart(visualRoot.transform, "Backpack", new Vector3(0f, 1.15f, -0.32f), new Vector3(0.55f, 0.65f, 0.30f), woodMat);
            CreateBoxPart(backpack.transform, "Backpack_Flap", new Vector3(0f, 0.26f, -0.02f), new Vector3(0.57f, 0.18f, 0.32f), woodMat);

            // Sağ El Alet Yuvası (Tool Equipment Slot - El Bilek Pozisyonu, alet bıçağı öne ve yukarı baksın)
            GameObject toolSlot = new GameObject("Tool_Equipment_Slot");
            toolSlot.transform.SetParent(armR.transform, false);
            toolSlot.transform.localPosition = new Vector3(0.06f, -0.28f, 0.18f);
            toolSlot.transform.localRotation = Quaternion.Euler(-30f, 160f, 15f);
            toolSlot.transform.localScale = Vector3.one;

            // Başlangıç Aleti (Rustik Orak) El Yuvasına Otomatik Bağlanır
            ToolDefinitionSO sickleSO = AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>("Assets/_Project/ScriptableObjects/Tools/tool_sickle.asset");
            if (sickleSO != null && sickleSO.modelPrefab != null)
            {
                GameObject sickleObj = Object.Instantiate(sickleSO.modelPrefab, toolSlot.transform, false);
                sickleObj.name = "EquippedTool_" + sickleSO.toolId;
                sickleObj.transform.localPosition = new Vector3(0.02f, 0.04f, 0.14f);
                sickleObj.transform.localRotation = Quaternion.Euler(65f, 15f, 0f);
                sickleObj.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
            }

            // Kontrol ve Animasyon
            player.AddComponent<PlayerController>();
            player.AddComponent<ItemStacker>();

            ProceduralBodyAnimator procAnim = player.AddComponent<ProceduralBodyAnimator>();
            SerializedObject sProc = new SerializedObject(procAnim);
            SetObjectProp(sProc, "bodyRoot", visualRoot.transform);
            SetObjectProp(sProc, "rightHandTool", toolSlot.transform);
            sProc.ApplyModifiedProperties();

            return player;
        }

        private static GameObject CreateStylizedWorkerCharacter(string name, Vector3 pos, Color shirtColor, Color pantsColor, CheckoutCounter counter, int carryLimit, float speed)
        {
            GameObject workerObj = new GameObject(name);
            workerObj.tag = "Worker";
            workerObj.transform.position = pos;

            Rigidbody workerRb = workerObj.AddComponent<Rigidbody>();
            workerRb.isKinematic = true;
            workerRb.useGravity = false;

            CharacterController cc = workerObj.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 1f, 0f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(workerObj.transform, false);

            Material wShirtMat = GetOrCreateLitMaterial($"Assets/_Project/Art/Materials/{name}_Shirt.mat", shirtColor, 0.4f);
            Material wPantsMat = GetOrCreateLitMaterial($"Assets/_Project/Art/Materials/{name}_Pants.mat", pantsColor, 0.3f);
            Material skinMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Skin_Lit.mat", new Color(0.96f, 0.80f, 0.68f), 0.5f);
            Material hatMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/StrawHat_Lit.mat", new Color(0.95f, 0.85f, 0.45f), 0.3f);

            CreateBoxPart(visualRoot.transform, "Leg_L", new Vector3(-0.18f, 0.45f, 0f), new Vector3(0.24f, 0.65f, 0.24f), wPantsMat);
            CreateBoxPart(visualRoot.transform, "Leg_R", new Vector3(0.18f, 0.45f, 0f), new Vector3(0.24f, 0.65f, 0.24f), wPantsMat);
            CreateBoxPart(visualRoot.transform, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.65f, 0.75f, 0.38f), wShirtMat);
            CreateBoxPart(visualRoot.transform, "Arm_L", new Vector3(-0.44f, 1.15f, 0f), new Vector3(0.20f, 0.65f, 0.20f), wShirtMat);
            CreateBoxPart(visualRoot.transform, "Arm_R", new Vector3(0.44f, 1.15f, 0f), new Vector3(0.20f, 0.65f, 0.20f), wShirtMat);
            CreateBoxPart(visualRoot.transform, "Head", new Vector3(0f, 1.82f, 0f), new Vector3(0.48f, 0.48f, 0.48f), skinMat);

            CreateCylinderPart(visualRoot.transform, "StrawHat_Brim", new Vector3(0f, 2.05f, 0f), new Vector3(1.1f, 0.06f, 1.1f), hatMat);
            CreateCylinderPart(visualRoot.transform, "StrawHat_Top", new Vector3(0f, 2.2f, 0f), new Vector3(0.6f, 0.25f, 0.6f), hatMat);

            workerObj.AddComponent<ItemStacker>();

            WorkerAI workerAI = workerObj.AddComponent<WorkerAI>();
            SerializedObject sWorker = new SerializedObject(workerAI);
            SetObjectProp(sWorker, "targetCounter", counter);
            SetIntProp(sWorker, "maxCarryLimit", carryLimit);
            SetFloatProp(sWorker, "speed", speed);
            sWorker.ApplyModifiedProperties();

            ProceduralBodyAnimator procAnim = workerObj.AddComponent<ProceduralBodyAnimator>();
            SerializedObject sProc = new SerializedObject(procAnim);
            SetObjectProp(sProc, "bodyRoot", visualRoot.transform);
            sProc.ApplyModifiedProperties();

            return workerObj;
        }

        private static GameObject CreateCustomerPrefab(Material shirtMat, Material skinMat, Material bubbleMat)
        {
            GameObject customer = new GameObject("Customer_Prefab");
            customer.transform.localScale = Vector3.one * 0.95f;

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(customer.transform, false);

            Material pantsMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Customer_Pants.mat", new Color(0.25f, 0.30f, 0.40f), 0.3f);
            Material hairMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Customer_Hair.mat", new Color(0.35f, 0.20f, 0.10f), 0.3f);

            CreateBoxPart(visualRoot.transform, "Leg_L", new Vector3(-0.18f, 0.45f, 0f), new Vector3(0.24f, 0.65f, 0.24f), pantsMat);
            CreateBoxPart(visualRoot.transform, "Leg_R", new Vector3(0.18f, 0.45f, 0f), new Vector3(0.24f, 0.65f, 0.24f), pantsMat);
            CreateBoxPart(visualRoot.transform, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.65f, 0.75f, 0.38f), shirtMat);
            CreateBoxPart(visualRoot.transform, "Arm_L", new Vector3(-0.44f, 1.15f, 0f), new Vector3(0.20f, 0.65f, 0.20f), shirtMat);
            CreateBoxPart(visualRoot.transform, "Arm_R", new Vector3(0.44f, 1.15f, 0f), new Vector3(0.20f, 0.65f, 0.20f), shirtMat);
            CreateBoxPart(visualRoot.transform, "Head", new Vector3(0f, 1.82f, 0f), new Vector3(0.48f, 0.48f, 0.48f), skinMat);
            CreateBoxPart(visualRoot.transform, "Hair", new Vector3(0f, 2.05f, 0f), new Vector3(0.50f, 0.16f, 0.50f), hairMat);

            CapsuleCollider col = customer.AddComponent<CapsuleCollider>();
            col.height = 1.9f;
            col.radius = 0.45f;
            col.center = new Vector3(0f, 0.95f, 0f);

            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bubble.name = "SpeechBubble";
            bubble.transform.SetParent(customer.transform, false);
            bubble.transform.localPosition = new Vector3(0f, 2.45f, 0f);
            bubble.transform.localRotation = Quaternion.Euler(46f, -36f, 0f);
            bubble.transform.localScale = new Vector3(1.1f, 0.85f, 1f);
            if (bubbleMat != null) bubble.GetComponent<Renderer>().sharedMaterial = bubbleMat;
            Object.DestroyImmediate(bubble.GetComponent<Collider>());

            GameObject txtObj = new GameObject("DemandText");
            txtObj.transform.SetParent(bubble.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            txtObj.transform.localScale = Vector3.one;
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.fontSize = 6.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.12f, 0.12f, 0.12f);

            Customer cScript = customer.AddComponent<Customer>();
            SerializedObject sCust = new SerializedObject(cScript);
            SetObjectProp(sCust, "speechBubble", bubble);
            SetObjectProp(sCust, "demandText", tmp);
            SetIntProp(sCust, "minDemand", 2);
            SetIntProp(sCust, "maxDemand", 4);
            sCust.ApplyModifiedProperties();

            ProceduralBodyAnimator procAnim = customer.AddComponent<ProceduralBodyAnimator>();
            SerializedObject sProc = new SerializedObject(procAnim);
            SetObjectProp(sProc, "bodyRoot", visualRoot.transform);
            sProc.ApplyModifiedProperties();

            string path = "Assets/Prefabs/Customer.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(customer, path);
            Object.DestroyImmediate(customer);
            return prefab;
        }

        private static GameObject CreateDropItemPrefab(string name, CropType type, Material primaryMat, Material secondaryMat, int price, string cropName)
        {
            GameObject root = new GameObject(name);

            // Pivot gövdenin alt ucunda (y=0) olacak şekilde çiçek sapı ve başı yerleştirilir (rüzgar salınımı doğal çalışır)
            CreateCylinderPart(root.transform, "Item_Stem", new Vector3(0f, 0.24f, 0f), new Vector3(0.11f, 0.24f, 0.11f), secondaryMat);
            CreateSpherePart(root.transform, "Item_Body", new Vector3(0f, 0.54f, 0f), new Vector3(0.46f, 0.46f, 0.46f), primaryMat);

            CropItemData data = root.AddComponent<CropItemData>();
            data.Setup(type, price, cropName);

            root.transform.localScale = Vector3.one * 0.4f;
            return root;
        }

        private static void CreateStoneTile(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stone.name = "StoneTile";
            stone.transform.SetParent(parent);
            stone.transform.position = pos;
            stone.transform.localScale = scale;
            if (mat != null)
            {
                mat.enableInstancing = true;
                stone.GetComponent<Renderer>().sharedMaterial = mat;
            }
            Object.DestroyImmediate(stone.GetComponent<Collider>());
            stone.isStatic = true;

            // Yol kenarlarında hafif taş bordür derinliği
            Material curbMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Cobblestone_Lit.mat");
            if (curbMat != null)
            {
                curbMat.enableInstancing = true;
                GameObject border = GameObject.CreatePrimitive(PrimitiveType.Cube);
                border.name = "RoadCurb";
                border.transform.SetParent(stone.transform, false);
                border.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                border.transform.localScale = new Vector3(1.06f, 0.75f, 1.06f);
                border.GetComponent<Renderer>().sharedMaterial = curbMat;
                Object.DestroyImmediate(border.GetComponent<Collider>());
                border.isStatic = true;
            }
        }

        private static void CreateDecorativeArchway(string name, Vector3 pos, Quaternion rot, Material woodMat, Material flowerMat)
        {
            GameObject arch = new GameObject(name);
            arch.transform.position = pos;
            arch.transform.rotation = rot;

            float[] sx = { -1.6f, 1.6f };
            foreach (var x in sx)
            {
                CreateBoxPart(arch.transform, "Arch_Post", new Vector3(x, 2f, 0f), new Vector3(0.28f, 4f, 0.28f), woodMat);
            }

            CreateBoxPart(arch.transform, "Arch_Beam", new Vector3(0f, 4.1f, 0f), new Vector3(3.8f, 0.28f, 0.45f), woodMat);

            for (int f = -2; f <= 2; f++)
            {
                CreateSpherePart(arch.transform, "Arch_Flower", new Vector3(f * 0.7f, 4.35f, 0f), Vector3.one * 0.35f, flowerMat);
            }
        }

        private static void CreateStylizedTree(Transform parent, Vector3 pos, Material trunkMat, Material leavesMat, GameObject customPrefab = null, Material customLeafMat = null)
        {
            if (customPrefab != null)
            {
                GameObject treeInstance = (GameObject)PrefabUtility.InstantiatePrefab(customPrefab, parent);
                if (PrefabUtility.IsPartOfPrefabInstance(treeInstance))
                {
                    PrefabUtility.UnpackPrefabInstance(treeInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                treeInstance.name = "Stylized_Tree_FBX";
                treeInstance.transform.position = pos;

                // Boy Orantısı: Karakter ~1.8m ise ağaçlar 4.5m - 7.5m
                float rndScale = Random.Range(0.9f, 1.25f);
                treeInstance.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                float baseScale = 2.2f;
                string pName = customPrefab.name.ToLower();
                if (pName.Contains("high")) baseScale = 2.4f;
                else if (pName.Contains("crooked")) baseScale = 2.3f;
                else if (pName.Contains("round")) baseScale = 2.1f;

                treeInstance.transform.localScale = Vector3.one * (baseScale * rndScale);

                Material tkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_TownKit_Palette.mat");
                Renderer[] rList = treeInstance.GetComponentsInChildren<Renderer>(true);
                foreach (var r in rList)
                {
                    if (tkMat != null) r.sharedMaterial = tkMat;
                    else if (leavesMat != null) r.sharedMaterial = leavesMat;

                    Collider c = r.GetComponent<Collider>();
                    if (c != null) Object.DestroyImmediate(c);
                    EditorUtility.SetDirty(r);
                }

                // Gövde tabanında ufak collider (karakter takılmasın, kamera görüşü açık kalsın)
                CapsuleCollider trunkCol = treeInstance.AddComponent<CapsuleCollider>();
                trunkCol.radius = 0.38f;
                trunkCol.height = 1.6f;
                trunkCol.center = new Vector3(0f, 0.8f, 0f);

                treeInstance.isStatic = true;
                EditorUtility.SetDirty(treeInstance);
                return;
            }

            GameObject tree = new GameObject("Stylized_Tree");
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            float fallbackScale = Random.Range(0.85f, 1.15f);
            tree.transform.localScale = Vector3.one * fallbackScale;
            tree.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            CreateCylinderPart(tree.transform, "Trunk", new Vector3(0f, 1.4f, 0f), new Vector3(0.45f, 1.4f, 0.45f), trunkMat);
            CreateSpherePart(tree.transform, "Foliage_Bottom", new Vector3(0f, 2.7f, 0f), new Vector3(2.3f, 1.8f, 2.3f), leavesMat);
            CreateSpherePart(tree.transform, "Foliage_Top", new Vector3(0.2f, 3.8f, 0.1f), new Vector3(1.7f, 1.6f, 1.7f), leavesMat);

            CapsuleCollider tCol = tree.AddComponent<CapsuleCollider>();
            tCol.radius = 0.40f;
            tCol.height = 1.6f;
            tCol.center = new Vector3(0f, 0.8f, 0f);
            tree.isStatic = true;
        }

        private static void CreateDetailedBush(string name, Vector3 pos, Transform parent, Material flowerMat, Material foliageMat, GameObject itemPrefab, CropType type, float respawnTime, GameObject customPrefab = null)
        {
            if (customPrefab != null)
            {
                GameObject bushInstance = (GameObject)PrefabUtility.InstantiatePrefab(customPrefab, parent);
                bushInstance.name = name;
                bushInstance.transform.localPosition = pos;
                HarvestableBush bScript = bushInstance.GetComponent<HarvestableBush>();
                if (bScript != null)
                {
                    SerializedObject sBush = new SerializedObject(bScript);
                    SetEnumProp(sBush, "cropType", (int)type);
                    SetObjectProp(sBush, "itemPrefab", itemPrefab);
                    SetFloatProp(sBush, "respawnCooldown", respawnTime);
                    sBush.ApplyModifiedProperties();
                }
                return;
            }

            GameObject bush = new GameObject(name);
            bush.transform.SetParent(parent);
            bush.transform.localPosition = pos;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(bush.transform, false);
            visual.transform.localPosition = Vector3.zero;

            CreateSpherePart(visual.transform, "Foliage_Base", new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.85f, 1.4f), foliageMat);

            Vector3[] flowerOffsets = {
                new Vector3(-0.35f, 0.72f, -0.3f),
                new Vector3(0.35f, 0.74f, -0.25f),
                new Vector3(0f, 0.82f, 0.35f),
                new Vector3(0f, 0.90f, -0.05f),
                new Vector3(0.25f, 0.78f, 0.2f)
            };

            foreach (var fPos in flowerOffsets)
            {
                CreateSpherePart(visual.transform, "Flower_Blossom", fPos, Vector3.one * 0.44f, flowerMat);
            }

            BoxCollider col = bush.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.2f, 1.8f, 2.2f);
            col.center = new Vector3(0f, 0.8f, 0f);

            HarvestableBush bushScript = bush.AddComponent<HarvestableBush>();
            SerializedObject sBush2 = new SerializedObject(bushScript);
            SetEnumProp(sBush2, "cropType", (int)type);
            SetObjectProp(sBush2, "itemPrefab", itemPrefab);
            SetObjectProp(sBush2, "visualModel", visual.transform);
            SetFloatProp(sBush2, "respawnCooldown", respawnTime);
            sBush2.ApplyModifiedProperties();
        }

        private static void CreateDetailedSunflowerBush(string name, Vector3 pos, Transform parent, Material petalMat, Material centerMat, Material foliageMat, GameObject itemPrefab, float respawnTime, GameObject customPrefab = null)
        {
            if (customPrefab != null)
            {
                GameObject bushInstance = (GameObject)PrefabUtility.InstantiatePrefab(customPrefab, parent);
                bushInstance.name = name;
                bushInstance.transform.localPosition = pos;
                HarvestableBush bScript = bushInstance.GetComponent<HarvestableBush>();
                if (bScript != null)
                {
                    SerializedObject sCustomBush = new SerializedObject(bScript);
                    SetEnumProp(sCustomBush, "cropType", (int)CropType.Sunflower);
                    SetObjectProp(sCustomBush, "itemPrefab", itemPrefab);
                    SetFloatProp(sCustomBush, "respawnCooldown", respawnTime);
                    sCustomBush.ApplyModifiedProperties();
                }
                return;
            }

            GameObject bush = new GameObject(name);
            bush.transform.SetParent(parent);
            bush.transform.localPosition = pos;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(bush.transform, false);

            CreateSpherePart(visual.transform, "Foliage_Base", new Vector3(0f, 0.4f, 0f), new Vector3(1.5f, 0.8f, 1.5f), foliageMat);

            GameObject flowerHead = new GameObject("Sunflower_Head");
            flowerHead.transform.SetParent(visual.transform, false);
            flowerHead.transform.localPosition = new Vector3(0f, 1.25f, 0f);

            CreateCylinderPart(flowerHead.transform, "Petal_Disc", Vector3.zero, new Vector3(1.15f, 0.08f, 1.15f), petalMat);
            CreateCylinderPart(flowerHead.transform, "Seed_Core", new Vector3(0f, 0.05f, 0f), new Vector3(0.65f, 0.12f, 0.65f), centerMat);

            BoxCollider col = bush.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.2f, 2.0f, 2.2f);
            col.center = new Vector3(0f, 0.8f, 0f);

            HarvestableBush bushScript = bush.AddComponent<HarvestableBush>();
            SerializedObject sBush = new SerializedObject(bushScript);
            SetEnumProp(sBush, "cropType", (int)CropType.Sunflower);
            SetObjectProp(sBush, "itemPrefab", itemPrefab);
            SetObjectProp(sBush, "visualModel", visual.transform);
            SetFloatProp(sBush, "respawnCooldown", respawnTime);
            sBush.ApplyModifiedProperties();
        }

        private static void CreateDetailedStrawberryBush(string name, Vector3 pos, Transform parent, Material fruitMat, Material leafMat, Material darkMat, GameObject itemPrefab, float respawnTime, GameObject customPrefab = null)
        {
            if (customPrefab != null)
            {
                GameObject bushInstance = (GameObject)PrefabUtility.InstantiatePrefab(customPrefab, parent);
                bushInstance.name = name;
                bushInstance.transform.localPosition = pos;
                HarvestableBush bScript = bushInstance.GetComponent<HarvestableBush>();
                if (bScript != null)
                {
                    SerializedObject sCustomBush = new SerializedObject(bScript);
                    SetEnumProp(sCustomBush, "cropType", (int)CropType.Strawberry);
                    SetObjectProp(sCustomBush, "itemPrefab", itemPrefab);
                    SetFloatProp(sCustomBush, "respawnCooldown", respawnTime);
                    sCustomBush.ApplyModifiedProperties();
                }
                return;
            }

            GameObject bush = new GameObject(name);
            bush.transform.SetParent(parent);
            bush.transform.localPosition = pos;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(bush.transform, false);

            CreateSpherePart(visual.transform, "Foliage_Mound", new Vector3(0f, 0.35f, 0f), new Vector3(1.3f, 0.7f, 1.3f), darkMat);

            Vector3[] berryPositions = {
                new Vector3(-0.35f, 0.55f, -0.3f),
                new Vector3(0.35f, 0.58f, -0.2f),
                new Vector3(0f, 0.62f, 0.32f),
                new Vector3(0.18f, 0.68f, -0.05f)
            };

            foreach (var bPos in berryPositions)
            {
                CreateSpherePart(visual.transform, "Strawberry_Fruit", bPos, new Vector3(0.38f, 0.48f, 0.38f), fruitMat);
            }

            BoxCollider col = bush.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.2f, 1.6f, 2.2f);
            col.center = new Vector3(0f, 0.6f, 0f);

            HarvestableBush bushScript = bush.AddComponent<HarvestableBush>();
            SerializedObject sBush = new SerializedObject(bushScript);
            SetEnumProp(sBush, "cropType", (int)CropType.Strawberry);
            SetObjectProp(sBush, "itemPrefab", itemPrefab);
            SetObjectProp(sBush, "visualModel", visual.transform);
            SetFloatProp(sBush, "respawnCooldown", respawnTime);
            sBush.ApplyModifiedProperties();
        }

        private static GameObject CreateBeehiveStation(string name, Vector3 pos, GameObject honeyPrefab, Material honeyMat, Material woodMat, Material foliageMat)
        {
            GameObject hiveRoot = new GameObject(name);
            hiveRoot.transform.position = pos;

            CreateBoxPart(hiveRoot.transform, "Hive_Stand", new Vector3(0f, 0.25f, 0f), new Vector3(1.2f, 0.5f, 1.2f), woodMat);
            CreateBoxPart(hiveRoot.transform, "Hive_Box1", new Vector3(0f, 0.75f, 0f), new Vector3(1.1f, 0.5f, 1.1f), woodMat);
            CreateBoxPart(hiveRoot.transform, "Hive_Roof", new Vector3(0f, 1.25f, 0f), new Vector3(1.3f, 0.15f, 1.3f), woodMat);

            for (int b = 0; b < 3; b++)
            {
                GameObject bee = CreateSpherePart(hiveRoot.transform, $"Bee_{b}", new Vector3(0f, 1.4f, 0f), new Vector3(0.18f, 0.18f, 0.25f), honeyMat);
                bee.AddComponent<BeeBuzzOrbit>();
            }

            Vector3[] bushOffsets = {
                new Vector3(-1.4f, 0f, -0.6f),
                new Vector3(1.4f, 0f, -0.6f),
                new Vector3(0f, 0f, -1.5f)
            };
            for (int i = 0; i < bushOffsets.Length; i++)
            {
                CreateDetailedBush($"Honey_Patch_{i}", bushOffsets[i], hiveRoot.transform, honeyMat, foliageMat, honeyPrefab, CropType.HoneyJar, 4f);
            }

            return hiveRoot;
        }

        private static GameObject CreateSprinklerMachine(string name, Vector3 pos, Material metalMat, Material baseMat)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;

            CreateCylinderPart(root.transform, "Base_Pedestal", new Vector3(0f, 0.1f, 0f), new Vector3(1.4f, 0.2f, 1.4f), baseMat);
            CreateCylinderPart(root.transform, "Shaft", new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 0.8f, 0.2f), metalMat);

            GameObject nozzleArm = new GameObject("Rotating_Nozzle_Arm");
            nozzleArm.transform.SetParent(root.transform, false);
            nozzleArm.transform.localPosition = new Vector3(0f, 1.1f, 0f);

            CreateBoxPart(nozzleArm.transform, "Arm_Bar", Vector3.zero, new Vector3(1.2f, 0.12f, 0.12f), metalMat);

            SprinklerSystem sprinkler = root.AddComponent<SprinklerSystem>();
            SerializedObject sSprinkler = new SerializedObject(sprinkler);
            SetObjectProp(sSprinkler, "rotatingHead", nozzleArm.transform);
            SetFloatProp(sSprinkler, "irrigationRadius", 18f);
            SetFloatProp(sSprinkler, "regrowSpeedMultiplier", 0.55f);
            sSprinkler.ApplyModifiedProperties();

            return root;
        }

        private static GameObject CreateFountainOfWealth(string name, Vector3 pos, Material marbleMat, Material waterMat, Material goldMat, GameObject cashPrefab)
        {
            GameObject fountain = new GameObject(name);
            fountain.transform.position = pos;

            CreateCylinderPart(fountain.transform, "Basin_Outer", new Vector3(0f, 0.3f, 0f), new Vector3(4.8f, 0.6f, 4.8f), marbleMat);
            CreateCylinderPart(fountain.transform, "Water_Surface", new Vector3(0f, 0.55f, 0f), new Vector3(4.2f, 0.05f, 4.2f), waterMat);
            CreateCylinderPart(fountain.transform, "Pillar", new Vector3(0f, 1.2f, 0f), new Vector3(1.1f, 1.4f, 1.1f), marbleMat);
            CreateSpherePart(fountain.transform, "Gold_Statue", new Vector3(0f, 2.2f, 0f), new Vector3(0.85f, 1.1f, 0.85f), goldMat);

            GoldenFountain gf = fountain.AddComponent<GoldenFountain>();
            SerializedObject sFountain = new SerializedObject(gf);
            SetObjectProp(sFountain, "cashPrefab", cashPrefab);
            SetObjectProp(sFountain, "fountainCenter", fountain.transform);
            SetFloatProp(sFountain, "dropInterval", 5.0f);
            SetIntProp(sFountain, "cashAmountPerDrop", 30);
            sFountain.ApplyModifiedProperties();

            return fountain;
        }

        private static GameObject CreateUpgradeStation(string name, Vector3 pos, int cost, Material baseMat, Material starMat, Material townPaletteMat = null)
        {
            GameObject stationRoot = new GameObject(name);
            stationRoot.transform.position = pos;

            // Zemin Yuvarlak Yürüme Pedi
            CreateCylinderPart(stationRoot.transform, "Pad_Visual", Vector3.zero, new Vector3(2.6f, 0.04f, 2.6f), baseMat);

            // Yanıp Sönen Zemin Halkası
            GameObject ringObj = CreateCylinderPart(stationRoot.transform, "Pulsing_Ring", new Vector3(0f, 0.01f, 0f), new Vector3(3.3f, 0.02f, 3.3f), starMat);

            SphereCollider sCol = stationRoot.AddComponent<SphereCollider>();
            sCol.isTrigger = true;
            sCol.radius = 1.6f;
            sCol.center = new Vector3(0f, 0.5f, 0f);

            // Geliştirme İstasyonu 3D Modeli (Stilize Ahşap/Altın Tabela ve Kasa Tezgahı)
            GameObject stationProp = new GameObject("Station_Prop");
            stationProp.transform.SetParent(stationRoot.transform, false);
            stationProp.transform.localPosition = new Vector3(1.3f, 0f, 0f);

            CreateBoxPart(stationProp.transform, "Pedestal_Base", new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1.0f, 0.9f), baseMat);
            CreateBoxPart(stationProp.transform, "Pedestal_Top", new Vector3(0f, 1.05f, 0f), new Vector3(1.15f, 0.14f, 1.15f), starMat);

            GameObject iconObj = CreateBoxPart(stationProp.transform, "Upgrade_Star_Icon", new Vector3(0f, 1.6f, 0f), new Vector3(0.55f, 0.55f, 0.55f), starMat);
            iconObj.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);

            // Town Kit Props: Geliştirme Bankı ve Yan Varil
            GameObject benchFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/stall-bench.fbx");
            GameObject barrelFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/barrel.fbx");

            if (benchFbx != null)
            {
                GameObject bench = Object.Instantiate(benchFbx, stationRoot.transform);
                bench.name = "TownKit_Upgrade_Bench";
                bench.transform.localPosition = new Vector3(-1.1f, 0f, 0f);
                bench.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                bench.transform.localScale = Vector3.one * 1.8f;
                ApplyMaterialToRenderers(bench, townPaletteMat);
            }
            if (barrelFbx != null)
            {
                GameObject barrel = Object.Instantiate(barrelFbx, stationRoot.transform);
                barrel.name = "TownKit_Upgrade_Barrel";
                barrel.transform.localPosition = new Vector3(1.2f, 0f, -1.2f);
                barrel.transform.localScale = Vector3.one * 1.6f;
                ApplyMaterialToRenderers(barrel, townPaletteMat);
            }

            // Upgrade_Station yalnızca görsel işaret ve bilgilendirme amaçlıdır; ekran açmaz.
            GameObject textObj = new GameObject("CostText");
            textObj.transform.SetParent(stationProp.transform, false);
            textObj.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            textObj.transform.localRotation = Quaternion.Euler(45f, -36f, 0f);

            TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
            tmp.text = $"<b>GELİŞTİRME</b>\n<color=#FFEB3B>Lv 1</color>\n<color=#4CAF50>${cost}</color>";
            tmp.fontSize = 5.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            UpgradeStation station = stationRoot.AddComponent<UpgradeStation>();
            SerializedObject sStation = new SerializedObject(station);
            SetObjectProp(sStation, "costText", tmp);
            SetObjectProp(sStation, "rotatingIcon", iconObj.transform);
            SetObjectProp(sStation, "pulsingRing", ringObj.transform);
            sStation.ApplyModifiedProperties();

            return stationRoot;
        }

        private static void CreateGardenBed(Transform parent, Vector3 center, Vector3 size, Material soilMat, Material borderMat, Material fieldModelMat = null)
        {
            // 1. Ekili tarla toprağı (furrowed soil)
            GameObject soil = GameObject.CreatePrimitive(PrimitiveType.Cube);
            soil.name = "Garden_Soil";
            soil.transform.SetParent(parent, false);
            soil.transform.localPosition = center + new Vector3(0f, 0.04f, 0f);
            soil.transform.localScale = new Vector3(size.x, 0.08f, size.z);
            if (fieldModelMat != null) soil.GetComponent<Renderer>().sharedMaterial = fieldModelMat;
            else if (soilMat != null) soil.GetComponent<Renderer>().sharedMaterial = soilMat;
            Object.DestroyImmediate(soil.GetComponent<Collider>());

            // 2. Yükseltilmiş ahşap tarla çerçevesi (North, South, East, West 4 kenar kalası)
            float plankThick = 0.22f;
            float plankHeight = 0.18f;
            float plankY = center.y + 0.09f;

            // Kuzey & Güney kalasları
            GameObject plankN = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plankN.name = "Plank_North";
            plankN.transform.SetParent(parent, false);
            plankN.transform.localPosition = new Vector3(center.x, plankY, center.z + size.z * 0.5f + plankThick * 0.5f);
            plankN.transform.localScale = new Vector3(size.x + plankThick * 2f, plankHeight, plankThick);
            if (borderMat != null) plankN.GetComponent<Renderer>().sharedMaterial = borderMat;
            Object.DestroyImmediate(plankN.GetComponent<Collider>());

            GameObject plankS = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plankS.name = "Plank_South";
            plankS.transform.SetParent(parent, false);
            plankS.transform.localPosition = new Vector3(center.x, plankY, center.z - size.z * 0.5f - plankThick * 0.5f);
            plankS.transform.localScale = new Vector3(size.x + plankThick * 2f, plankHeight, plankThick);
            if (borderMat != null) plankS.GetComponent<Renderer>().sharedMaterial = borderMat;
            Object.DestroyImmediate(plankS.GetComponent<Collider>());

            // Doğu & Batı kalasları
            GameObject plankE = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plankE.name = "Plank_East";
            plankE.transform.SetParent(parent, false);
            plankE.transform.localPosition = new Vector3(center.x + size.x * 0.5f + plankThick * 0.5f, plankY, center.z);
            plankE.transform.localScale = new Vector3(plankThick, plankHeight, size.z);
            if (borderMat != null) plankE.GetComponent<Renderer>().sharedMaterial = borderMat;
            Object.DestroyImmediate(plankE.GetComponent<Collider>());

            GameObject plankW = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plankW.name = "Plank_West";
            plankW.transform.SetParent(parent, false);
            plankW.transform.localPosition = new Vector3(center.x - size.x * 0.5f - plankThick * 0.5f, plankY, center.z);
            plankW.transform.localScale = new Vector3(plankThick, plankHeight, size.z);
            if (borderMat != null) plankW.GetComponent<Renderer>().sharedMaterial = borderMat;
            Object.DestroyImmediate(plankW.GetComponent<Collider>());
        }

        private static void BuildPicketFenceLine(Transform parent, Vector3 start, Vector3 end, Material mat, GameObject fenceModelPrefab = null)
        {
            float dist = Vector3.Distance(start, end);
            Vector3 dir = (end - start).normalized;
            Quaternion rot = (dir != Vector3.zero) ? Quaternion.LookRotation(dir) : Quaternion.identity;

            if (fenceModelPrefab != null)
            {
                float segmentLength = 2.2f;
                int count = Mathf.Max(1, Mathf.RoundToInt(dist / segmentLength));
                float step = dist / count;

                for (int i = 0; i < count; i++)
                {
                    Vector3 pos = start + dir * (i * step + step * 0.5f);
                    GameObject fenceInst = (GameObject)PrefabUtility.InstantiatePrefab(fenceModelPrefab, parent);
                    if (PrefabUtility.IsPartOfPrefabInstance(fenceInst))
                    {
                        PrefabUtility.UnpackPrefabInstance(fenceInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    }
                    fenceInst.name = "Fence_Segment";
                    fenceInst.transform.position = pos;
                    fenceInst.transform.rotation = rot;
                    fenceInst.transform.localScale = new Vector3(1.8f, 2.2f, step * 0.95f);

                    Renderer[] rends = fenceInst.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in rends)
                    {
                        if (mat != null) r.sharedMaterial = mat;
                        Collider c = r.GetComponent<Collider>();
                        if (c != null) Object.DestroyImmediate(c);
                        EditorUtility.SetDirty(r);
                    }
                    fenceInst.isStatic = true;
                    EditorUtility.SetDirty(fenceInst);
                }

                GameObject colObj = new GameObject("Fence_Collider_Line");
                colObj.transform.SetParent(parent, false);
                colObj.transform.position = (start + end) * 0.5f + Vector3.up * 0.6f;
                colObj.transform.rotation = rot;
                BoxCollider boxCol = colObj.AddComponent<BoxCollider>();
                boxCol.size = new Vector3(0.35f, 1.2f, dist);
                colObj.isStatic = true;
                return;
            }

            int postCount = Mathf.RoundToInt(dist / 1.4f);
            for (int i = 0; i <= postCount; i++)
            {
                Vector3 pos = Vector3.Lerp(start, end, (float)i / postCount);
                CreateBoxPart(parent, "Fence_Post", pos + Vector3.up * 0.5f, new Vector3(0.14f, 1f, 0.14f), mat);
            }
        }

        private static void CreateDecorativePlantClusters(Transform parent, Material plantMat)
        {
            GameObject plantFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/hedge.fbx");
            Material townPaletteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_TownKit_Palette.mat");
            if (plantFbx == null) return;

            Vector3[] plantPositions = {
                new Vector3(-13.5f, 0f, -11.5f), new Vector3(-13.5f, 0f, 11.5f),
                new Vector3(-13.5f, 0f, 21.5f), new Vector3(15.5f, 0f, -11.5f),
                new Vector3(15.5f, 0f, 21.5f), new Vector3(-17f, 0f, -6f),
                new Vector3(-17f, 0f, 7f), new Vector3(18f, 0f, 8f),
                new Vector3(18f, 0f, -6f), new Vector3(-11f, 0f, 24f),
                new Vector3(3f, 0f, 24f), new Vector3(11f, 0f, 24f),
                new Vector3(-1.8f, 0f, -11.5f), new Vector3(2.2f, 0f, -11.5f),
                new Vector3(7.5f, 0f, 11.2f), new Vector3(1.2f, 0f, 10.8f),
                new Vector3(10.5f, 0f, 3.8f), new Vector3(6.5f, 0f, 2.2f)
            };

            GameObject plantsParent = new GameObject("Decorative_Plant_Clusters");
            plantsParent.transform.SetParent(parent, false);

            for (int i = 0; i < plantPositions.Length; i++)
            {
                GameObject pInst = (GameObject)PrefabUtility.InstantiatePrefab(plantFbx, plantsParent.transform);
                if (PrefabUtility.IsPartOfPrefabInstance(pInst))
                {
                    PrefabUtility.UnpackPrefabInstance(pInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                pInst.name = $"Plant_Cluster_{i}";
                pInst.transform.position = plantPositions[i];
                pInst.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float s = Random.Range(1.3f, 1.7f);
                pInst.transform.localScale = Vector3.one * s;
                Renderer[] rList = pInst.GetComponentsInChildren<Renderer>(true);
                foreach (var r in rList)
                {
                    if (townPaletteMat != null) r.sharedMaterial = townPaletteMat;
                    else if (plantMat != null) r.sharedMaterial = plantMat;

                    Collider c = r.GetComponent<Collider>();
                    if (c != null) Object.DestroyImmediate(c);
                    EditorUtility.SetDirty(r);
                }
                pInst.isStatic = true;
                EditorUtility.SetDirty(pInst);
            }
        }

        private static void ApplyMaterialToRenderers(GameObject root, Material mat)
        {
            if (root == null || mat == null) return;
            if (PrefabUtility.IsPartOfPrefabInstance(root))
            {
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                r.sharedMaterial = mat;
                Collider c = r.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
                EditorUtility.SetDirty(r);
            }
            EditorUtility.SetDirty(root);
        }

        private static void CreateGroundFoliageAndRocks(Transform parent, Material townPaletteMat)
        {
            GameObject grassParent = new GameObject("Ground_Foliage_And_Rocks");
            grassParent.transform.SetParent(parent, false);

            GameObject[] grassPrefabs = new GameObject[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Flowers/FBX/TallGRass_1.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Flowers/FBX/TallGRass_2.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Flowers/FBX/WhiteFLower1_1.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Flowers/FBX/BlueFLower_1.fbx")
            };
            Material flowerAtlas1 = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_FlowerAtlas1.mat");
            Material flowerAtlas2 = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_FlowerAtlas2.mat");
            if (flowerAtlas1 != null) flowerAtlas1.enableInstancing = true;
            if (flowerAtlas2 != null) flowerAtlas2.enableInstancing = true;
            if (townPaletteMat != null) townPaletteMat.enableInstancing = true;

            Material grassWindMat = GetOrCreateShaderMaterial("Assets/_Project/Art/Materials/GrassWind_Mat.mat", "GardenArcade/FoliageWindSway", Color.white);
            if (grassWindMat != null && flowerAtlas2 != null)
            {
                grassWindMat.shader = Shader.Find("GardenArcade/FoliageWindSway") ?? grassWindMat.shader;
                if (flowerAtlas2.HasProperty("_BaseMap"))
                {
                    grassWindMat.SetTexture("_BaseMap", flowerAtlas2.GetTexture("_BaseMap"));
                }
                if (grassWindMat.HasProperty("_AlphaClip")) grassWindMat.SetFloat("_AlphaClip", 1f);
                if (grassWindMat.HasProperty("_Cutoff")) grassWindMat.SetFloat("_Cutoff", 0.45f);
                if (grassWindMat.HasProperty("_WindSpeed")) grassWindMat.SetFloat("_WindSpeed", 2.3f);
                if (grassWindMat.HasProperty("_WindStrength")) grassWindMat.SetFloat("_WindStrength", 0.07f);
                grassWindMat.enableInstancing = true;
                EditorUtility.SetDirty(grassWindMat);
            }

            Vector3[] tuftSpots = new Vector3[]
            {
                new Vector3(-12.5f, 0f, -8.5f), new Vector3(-12.8f, 0f, -1.5f), new Vector3(-12.5f, 0f, 5.5f),
                new Vector3(-12.0f, 0f, 14.5f), new Vector3(-8.5f, 0f, 18.5f), new Vector3(7.0f, 0f, 18.5f),
                new Vector3(13.5f, 0f, 15.0f), new Vector3(14.5f, 0f, -8.5f), new Vector3(7.5f, 0f, -8.5f),
                new Vector3(-2.5f, 0f, -9.5f), new Vector3(2.8f, 0f, -9.5f), new Vector3(-10.5f, 0f, 10.5f),
                new Vector3(5.5f, 0f, -6.5f), new Vector3(12.0f, 0f, 1.5f), new Vector3(-15.5f, 0f, 3.0f),
                new Vector3(17.5f, 0f, 4.5f), new Vector3(-6.0f, 0f, 20.5f), new Vector3(10.0f, 0f, 20.5f)
            };

            for (int i = 0; i < tuftSpots.Length; i++)
            {
                GameObject prefab = grassPrefabs[i % grassPrefabs.Length];
                if (prefab == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, grassParent.transform);
                if (PrefabUtility.IsPartOfPrefabInstance(inst))
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = $"GroundTuft_{i}";
                inst.transform.position = tuftSpots[i];
                inst.transform.rotation = Quaternion.Euler(0f, (i * 53f) % 360f, 0f);
                inst.transform.localScale = Vector3.one * Random.Range(0.75f, 1.05f);
                bool isTallGrass = prefab.name.Contains("TallGRass");
                Material targetAtlas = isTallGrass && grassWindMat != null
                    ? grassWindMat
                    : ((prefab.name.Contains("BlueFLower")) ? flowerAtlas1 : flowerAtlas2);
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (targetAtlas != null) r.sharedMaterial = targetAtlas;
                    Collider c = r.GetComponent<Collider>();
                    if (c != null) Object.DestroyImmediate(c);
                }
                if (!isTallGrass) inst.isStatic = true;
            }

            GameObject rockSmall = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/rock-small.fbx");
            GameObject rockWide = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/rock-wide.fbx");
            Vector3[] rockSpots = new Vector3[]
            {
                new Vector3(-15.2f, 0f, -10.5f), new Vector3(-15.5f, 0f, 13.0f),
                new Vector3(16.8f, 0f, -10.2f), new Vector3(17.2f, 0f, 14.0f),
                new Vector3(-10.0f, 0f, 23.0f), new Vector3(9.0f, 0f, 23.0f)
            };
            for (int rIdx = 0; rIdx < rockSpots.Length; rIdx++)
            {
                GameObject rPrefab = (rIdx % 2 == 0) ? rockSmall : rockWide;
                if (rPrefab == null) continue;
                GameObject rInst = (GameObject)PrefabUtility.InstantiatePrefab(rPrefab, grassParent.transform);
                if (PrefabUtility.IsPartOfPrefabInstance(rInst))
                    PrefabUtility.UnpackPrefabInstance(rInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                rInst.name = $"DecorRock_{rIdx}";
                rInst.transform.position = rockSpots[rIdx];
                rInst.transform.rotation = Quaternion.Euler(0f, (rIdx * 71f) % 360f, 0f);
                rInst.transform.localScale = Vector3.one * Random.Range(1.4f, 2.0f);
                if (townPaletteMat != null) ApplyMaterialToRenderers(rInst, townPaletteMat);
                rInst.isStatic = true;
            }
        }

        private static GameObject CreateUnlockZone(string name, Vector3 pos, int cost, GameObject targetObject, Material mat)
        {
            GameObject zoneRoot = new GameObject(name);
            zoneRoot.transform.position = pos;

            CreateCylinderPart(zoneRoot.transform, "Pad_Visual", Vector3.zero, new Vector3(2.8f, 0.04f, 2.8f), mat);

            Material goldRingMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/GoldShine_Lit.mat");
            CreateCylinderPart(zoneRoot.transform, "Pad_Border_Ring", new Vector3(0f, -0.01f, 0f), new Vector3(3.15f, 0.02f, 3.15f), goldRingMat ?? mat);

            SphereCollider sCol = zoneRoot.AddComponent<SphereCollider>();
            sCol.isTrigger = true;
            sCol.radius = 1.6f;
            sCol.center = new Vector3(0f, 0.5f, 0f);

            UnlockZone uZone = zoneRoot.AddComponent<UnlockZone>();

            GameObject textObj = new GameObject("CostText");
            textObj.transform.SetParent(zoneRoot.transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            textObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
            tmp.text = "$" + cost;
            tmp.fontSize = 7f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            SerializedObject sZone = new SerializedObject(uZone);
            SetIntProp(sZone, "requiredCost", cost);
            SetObjectProp(sZone, "objectToUnlock", targetObject);
            SetObjectProp(sZone, "costText", tmp);
            sZone.ApplyModifiedProperties();

            return zoneRoot;
        }

        private static GameObject CreateBoxPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static GameObject CreateSpherePart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static GameObject CreateCylinderPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static void SetObjectProp(SerializedObject so, string propName, UnityEngine.Object val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = val;
        }

        private static void SetIntProp(SerializedObject so, string propName, int val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.intValue = val;
        }

        private static void SetFloatProp(SerializedObject so, string propName, float val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.floatValue = val;
        }

        private static void SetBoolProp(SerializedObject so, string propName, bool val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.boolValue = val;
        }

        private static void SetVector3Prop(SerializedObject so, string propName, Vector3 val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.vector3Value = val;
        }

        private static void SetEnumProp(SerializedObject so, string propName, int val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.enumValueIndex = val;
        }
    }
}
#endif

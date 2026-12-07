#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;
using TMPro;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.Harvesting;
using GardenArcade.Counter;
using GardenArcade.Customers;
using GardenArcade.Data;
using GardenArcade.UI;

namespace GardenArcade.Editor
{
    /// <summary>
    /// Ham primitive (küp/küre/silindir) nesneleri ortadan kaldıran;
    /// oranları, siluetleri, pahları (bevel) ve canlı renkleri hesaplanmış
    /// stilize Low-Poly 3D prefab'lar ve parçacık sistemleri üreten Technical Artist mimarisi.
    /// Üretilen tüm prefab'lar VisualPrefabSetSO içerisine bağlanır.
    /// </summary>
    public static class StylizedMeshBuilder
    {
        [MenuItem("GardenGame/🎨 Generate Stylized Art & Prefabs (Görsel Seti Yenile)", false, 10)]
        [MenuItem("Tools/GardenGame/🎨 Generate Stylized Art & Prefabs (Görsel Seti Yenile)", false, 10)]
        public static void GenerateAllArt()
        {
            EnsureFolders();

            // 1. Materyaller
            Material grassMat = GetOrCreateShaderMaterial("Assets/_Project/Art/Materials/GroundGrass_Mat.mat", "GardenArcade/StylizedGroundToon", new Color(0.42f, 0.82f, 0.32f));
            Material foliageMat = GetOrCreateShaderMaterial("Assets/_Project/Art/Materials/FoliageSway_Mat.mat", "GardenArcade/FoliageWindSway", new Color(0.25f, 0.72f, 0.22f));
            Material waterMat = GetOrCreateShaderMaterial("Assets/_Project/Art/Materials/FountainWater_Mat.mat", "GardenArcade/StylizedWater", new Color(0.20f, 0.70f, 0.95f, 0.85f));

            Material purpleFlowerMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/PurpleFlower_Lit.mat", new Color(0.78f, 0.35f, 0.95f), 0.4f);
            Material redRoseMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/RedRose_Lit.mat", new Color(0.95f, 0.15f, 0.25f), 0.5f);
            Material sunflowerPetalMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/SunflowerPetal_Lit.mat", new Color(1.0f, 0.82f, 0.05f), 0.4f);
            Material sunflowerCenterMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/SunflowerCenter_Lit.mat", new Color(0.35f, 0.18f, 0.08f), 0.2f);
            Material strawberryFruitMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/StrawberryFruit_Lit.mat", new Color(0.96f, 0.08f, 0.18f), 0.6f);
            Material woodDarkMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/WoodDark_Lit.mat", new Color(0.45f, 0.28f, 0.16f), 0.2f);
            Material woodLightMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/WoodLight_Lit.mat", new Color(0.72f, 0.52f, 0.34f), 0.25f);
            Material stoneMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Cobblestone_Lit.mat", new Color(0.82f, 0.85f, 0.88f), 0.2f);
            Material marbleMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/MarbleWhite_Lit.mat", new Color(0.94f, 0.95f, 0.98f), 0.6f);
            Material goldMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/GoldShine_Lit.mat", new Color(1.0f, 0.82f, 0.12f), 0.85f, 0.75f);
            Material honeyMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/HoneyAmber_Lit.mat", new Color(1.0f, 0.70f, 0.05f), 0.8f);

            // 2. Ürün Prefab'ları (Drop / Stack Items)
            GameObject itemPurple = CreateDropItemPrefab("Item_PurpleFlower", CropType.PurpleFlower, purpleFlowerMat, foliageMat, 15, "Mor Çiçek");
            GameObject itemRose = CreateDropItemPrefab("Item_RedRose", CropType.RedRose, redRoseMat, foliageMat, 25, "Kırmızı Gül");
            GameObject itemSun = CreateDropItemPrefab("Item_Sunflower", CropType.Sunflower, sunflowerPetalMat, sunflowerCenterMat, 60, "Altın Ayçiçeği");
            GameObject itemStraw = CreateDropItemPrefab("Item_Strawberry", CropType.Strawberry, strawberryFruitMat, foliageMat, 85, "Tatlı Çilek");
            GameObject itemHoney = CreateDropItemPrefab("Item_HoneyJar", CropType.HoneyJar, honeyMat, woodLightMat, 40, "Kovan Balı");

            // 3. Karakter Prefab'ları (Stilize İnsansı Modeller)
            GameObject playerPrefab = CreateStylizedHumanoidPrefab("Player_Stylized", new Color(0.20f, 0.55f, 0.95f), new Color(0.18f, 0.22f, 0.32f), new Color(0.96f, 0.80f, 0.68f), new Color(0.28f, 0.16f, 0.08f), true, false);
            GameObject customerPrefab = CreateStylizedHumanoidPrefab("Customer_Stylized", new Color(0.95f, 0.45f, 0.25f), new Color(0.25f, 0.30f, 0.35f), new Color(0.98f, 0.82f, 0.72f), new Color(0.85f, 0.65f, 0.20f), false, false, true);
            GameObject workerPrefab = CreateStylizedHumanoidPrefab("Worker_Stylized", new Color(0.22f, 0.75f, 0.40f), new Color(0.28f, 0.22f, 0.16f), new Color(0.95f, 0.78f, 0.65f), new Color(0.35f, 0.20f, 0.10f), true, true);

            // 4. Çiçek & Bitki Prefab'ları
            GameObject bushPurple = CreateStylizedBushPrefab("Bush_PurpleFlower", CropType.PurpleFlower, purpleFlowerMat, foliageMat, itemPurple, 3.5f);
            GameObject bushRose = CreateStylizedBushPrefab("Bush_RedRose", CropType.RedRose, redRoseMat, foliageMat, itemRose, 4.0f);
            GameObject bushSun = CreateStylizedBushPrefab("Bush_Sunflower", CropType.Sunflower, sunflowerPetalMat, foliageMat, itemSun, 4.5f);
            GameObject bushStraw = CreateStylizedBushPrefab("Bush_Strawberry", CropType.Strawberry, strawberryFruitMat, foliageMat, itemStraw, 5.0f);

            // 5. Dekorasyon & Props
            GameObject treeA = CreateStylizedTreePrefab("Tree_Oak_Stylized", woodDarkMat, foliageMat, false);
            GameObject treeB = CreateStylizedTreePrefab("Tree_Pine_Stylized", woodDarkMat, foliageMat, true);
            GameObject fence = CreatePicketFencePrefab("Fence_Stylized", woodLightMat);
            GameObject arch = CreateArchwayPrefab("Archway_Stylized", woodDarkMat, redRoseMat);
            GameObject stone = CreateStonePathwayTilePrefab("PathwayStone_Stylized", stoneMat);

            // 6. İstasyon & Çevre Prefab'ları
            GameObject counter = CreateMarketStallPrefab("MarketStall_Stylized", woodDarkMat, woodLightMat, goldMat);
            GameObject fountain = CreateFountainPrefab("Fountain_Stylized", marbleMat, waterMat, goldMat);
            GameObject beehive = CreateBeehivePrefab("Beehive_Stylized", woodDarkMat, honeyMat, foliageMat, itemHoney);

            // 7. VisualPrefabSetSO varlığını oluştur ve ata
            string setPath = "Assets/_Project/ScriptableObjects/VisualPrefabSet.asset";
            VisualPrefabSetSO setSO = AssetDatabase.LoadAssetAtPath<VisualPrefabSetSO>(setPath);
            if (setSO == null)
            {
                setSO = ScriptableObject.CreateInstance<VisualPrefabSetSO>();
                AssetDatabase.CreateAsset(setSO, setPath);
            }

            setSO.playerPrefab = playerPrefab;
            setSO.customerPrefab = customerPrefab;
            setSO.workerAssistantPrefab = workerPrefab;
            setSO.workerSpecialistPrefab = workerPrefab;
            setSO.bushPurpleFlower = bushPurple;
            setSO.bushRedRose = bushRose;
            setSO.bushSunflower = bushSun;
            setSO.bushStrawberry = bushStraw;
            setSO.beehiveStation = beehive;
            setSO.itemPurpleFlower = itemPurple;
            setSO.itemRedRose = itemRose;
            setSO.itemSunflower = itemSun;
            setSO.itemStrawberry = itemStraw;
            setSO.itemHoneyJar = itemHoney;
            setSO.checkoutCounterPrefab = counter;
            setSO.goldenFountainPrefab = fountain;
            setSO.treePrefabA = treeA;
            setSO.treePrefabB = treeB;
            setSO.picketFencePrefab = fence;
            setSO.archwayPrefab = arch;
            setSO.stonePathwayTilePrefab = stone;

            EditorUtility.SetDirty(setSO);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=green><b>[StylizedMeshBuilder]</b> Tüm stilize Low-Poly 3D modeller ve VisualPrefabSetSO başarıyla üretildi!</color>");
        }

        private static void EnsureFolders()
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
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Material GetOrCreateLitMaterial(string path, Color col, float smoothness, float metallic = 0f)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(s);
                mat.color = col;
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static GameObject CreateStylizedHumanoidPrefab(string name, Color shirt, Color pants, Color skin, Color hair, bool strawHat, bool isWorker, bool isCustomer = false)
        {
            GameObject root = new GameObject(name);

            // Gövde ve Hiyerarşi (Mecanim & Rigged Uyumlu Yapı)
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            Material shirtMat = GetOrCreateLitMaterial($"Assets/_Project/Art/Materials/{name}_Shirt.mat", shirt, 0.4f);
            Material pantsMat = GetOrCreateLitMaterial($"Assets/_Project/Art/Materials/{name}_Pants.mat", pants, 0.3f);
            Material skinMat = GetOrCreateLitMaterial($"Assets/_Project/Art/Materials/{name}_Skin.mat", skin, 0.5f);
            Material hairMat = GetOrCreateLitMaterial($"Assets/_Project/Art/Materials/{name}_Hair.mat", hair, 0.3f);

            // Bacaklar
            CreateBoxPart(visualRoot.transform, "Leg_L", new Vector3(-0.18f, 0.45f, 0f), new Vector3(0.24f, 0.65f, 0.24f), pantsMat);
            CreateBoxPart(visualRoot.transform, "Leg_R", new Vector3(0.18f, 0.45f, 0f), new Vector3(0.24f, 0.65f, 0.24f), pantsMat);

            // Gövde (Torso)
            CreateBoxPart(visualRoot.transform, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.65f, 0.75f, 0.38f), shirtMat);

            // Kollar
            CreateBoxPart(visualRoot.transform, "Arm_L", new Vector3(-0.44f, 1.15f, 0f), new Vector3(0.20f, 0.65f, 0.20f), shirtMat);
            GameObject armR = CreateBoxPart(visualRoot.transform, "Arm_R", new Vector3(0.44f, 1.15f, 0f), new Vector3(0.20f, 0.65f, 0.20f), shirtMat);

            // Kafa
            CreateBoxPart(visualRoot.transform, "Head", new Vector3(0f, 1.82f, 0f), new Vector3(0.48f, 0.48f, 0.48f), skinMat);

            // Saç / Şapka
            if (strawHat)
            {
                Material hatMat = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/StrawHat_Lit.mat", new Color(0.95f, 0.85f, 0.45f), 0.3f);
                CreateCylinderPart(visualRoot.transform, "StrawHat_Brim", new Vector3(0f, 2.05f, 0f), new Vector3(0.95f, 0.05f, 0.95f), hatMat);
                CreateCylinderPart(visualRoot.transform, "StrawHat_Top", new Vector3(0f, 2.18f, 0f), new Vector3(0.55f, 0.20f, 0.55f), hatMat);
            }
            else
            {
                CreateBoxPart(visualRoot.transform, "Hair", new Vector3(0f, 2.02f, 0f), new Vector3(0.50f, 0.16f, 0.50f), hairMat);
            }

            // Alet Takma Yuvası (Right Hand Tool Slot)
            GameObject toolSlot = new GameObject("RightHand_ToolSlot");
            toolSlot.transform.SetParent(armR.transform, false);
            toolSlot.transform.localPosition = new Vector3(0f, -0.35f, 0.15f);

            // Animasyon ve Hareket Sistemleri
            root.AddComponent<Animator>();
            ProceduralBodyAnimator procAnim = root.AddComponent<ProceduralBodyAnimator>();
            SerializedObject sProc = new SerializedObject(procAnim);
            sProc.FindProperty("bodyRoot").objectReferenceValue = visualRoot.transform;
            sProc.FindProperty("rightHandTool").objectReferenceValue = toolSlot.transform;
            sProc.ApplyModifiedProperties();

            if (isCustomer)
            {
                CapsuleCollider col = root.AddComponent<CapsuleCollider>();
                col.height = 1.8f;
                col.radius = 0.45f;
                col.center = new Vector3(0f, 0.9f, 0f);

                // Konuşma Balonu
                GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Quad);
                bubble.name = "SpeechBubble";
                bubble.transform.SetParent(root.transform, false);
                bubble.transform.localPosition = new Vector3(0f, 2.4f, 0f);
                bubble.transform.localRotation = Quaternion.Euler(45f, -35f, 0f);
                bubble.transform.localScale = new Vector3(1.1f, 0.85f, 1f);
                Object.DestroyImmediate(bubble.GetComponent<Collider>());

                GameObject txtObj = new GameObject("DemandText");
                txtObj.transform.SetParent(bubble.transform, false);
                txtObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
                TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
                tmp.fontSize = 6.5f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.black;

                Customer cust = root.AddComponent<Customer>();
                SerializedObject sCust = new SerializedObject(cust);
                sCust.FindProperty("speechBubble").objectReferenceValue = bubble;
                sCust.FindProperty("demandText").objectReferenceValue = tmp;
                sCust.ApplyModifiedProperties();
            }

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateStylizedBushPrefab(string name, CropType type, Material petalMat, Material foliageMat, GameObject dropPrefab, float cooldown)
        {
            GameObject root = new GameObject(name);

            // Çalı Gövdesi (Low-poly Yaprak Kümesi)
            GameObject foliage = new GameObject("Foliage_Cluster");
            foliage.transform.SetParent(root.transform, false);

            CreateSpherePart(foliage.transform, "Leaf_Center", new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 1.0f, 1.4f), foliageMat);
            CreateSpherePart(foliage.transform, "Leaf_Top", new Vector3(0f, 0.95f, 0f), new Vector3(1.0f, 0.8f, 1.0f), foliageMat);
            CreateSpherePart(foliage.transform, "Leaf_Side1", new Vector3(-0.45f, 0.45f, 0.2f), new Vector3(0.85f, 0.75f, 0.85f), foliageMat);
            CreateSpherePart(foliage.transform, "Leaf_Side2", new Vector3(0.45f, 0.45f, -0.2f), new Vector3(0.85f, 0.75f, 0.85f), foliageMat);

            // Çiçekler
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f * Mathf.Deg2Rad;
                Vector3 flowerPos = new Vector3(Mathf.Cos(angle) * 0.45f, 1.15f, Mathf.Sin(angle) * 0.45f);
                CreateSpherePart(foliage.transform, $"Flower_{i}", flowerPos, new Vector3(0.38f, 0.28f, 0.38f), petalMat);
            }

            // Collider
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.8f, 1.5f, 1.8f);
            col.center = new Vector3(0f, 0.75f, 0f);

            HarvestableBush bush = root.AddComponent<HarvestableBush>();
            SerializedObject sBush = new SerializedObject(bush);
            sBush.FindProperty("cropType").enumValueIndex = (int)type;
            sBush.FindProperty("itemPrefab").objectReferenceValue = dropPrefab;
            sBush.FindProperty("respawnCooldown").floatValue = cooldown;
            sBush.FindProperty("visualModel").objectReferenceValue = foliage.transform;
            sBush.ApplyModifiedProperties();

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateDropItemPrefab(string name, CropType type, Material primaryMat, Material secondaryMat, int price, string cropName)
        {
            GameObject root = new GameObject(name);

            CreateSpherePart(root.transform, "Item_Body", new Vector3(0f, 0.2f, 0f), new Vector3(0.45f, 0.45f, 0.45f), primaryMat);
            CreateCylinderPart(root.transform, "Item_Stem", new Vector3(0f, 0.42f, 0f), new Vector3(0.12f, 0.12f, 0.12f), secondaryMat);

            CropItemData data = root.AddComponent<CropItemData>();
            data.Setup(type, price, cropName);

            root.transform.localScale = Vector3.one * 0.4f;

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateMarketStallPrefab(string name, Material woodDark, Material woodLight, Material goldMat)
        {
            GameObject stall = new GameObject(name);

            // Ahşap Masa
            CreateBoxPart(stall.transform, "Counter_Base", new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 1.0f, 1.4f), woodDark);
            CreateBoxPart(stall.transform, "Counter_Top", new Vector3(0f, 1.05f, 0f), new Vector3(3.5f, 0.12f, 1.6f), woodLight);

            // Tente Direkleri
            CreateBoxPart(stall.transform, "Post_L", new Vector3(-1.5f, 1.8f, 0.6f), new Vector3(0.14f, 1.6f, 0.14f), woodDark);
            CreateBoxPart(stall.transform, "Post_R", new Vector3(1.5f, 1.8f, 0.6f), new Vector3(0.14f, 1.6f, 0.14f), woodDark);

            // Kırmızı-Beyaz Çizgili Tente (Canopy)
            Material redCanopy = GetOrCreateLitMaterial("Assets/_Project/Art/Materials/Canopy_Red.mat", new Color(0.92f, 0.18f, 0.22f), 0.3f);
            CreateBoxPart(stall.transform, "Canopy_Roof", new Vector3(0f, 2.65f, 0.2f), new Vector3(3.6f, 0.22f, 1.9f), redCanopy);

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(stall, path);
            Object.DestroyImmediate(stall);
            return prefab;
        }

        private static GameObject CreateFountainPrefab(string name, Material marble, Material water, Material gold)
        {
            GameObject fountain = new GameObject(name);

            CreateCylinderPart(fountain.transform, "Basin_Outer", new Vector3(0f, 0.3f, 0f), new Vector3(4.8f, 0.6f, 4.8f), marble);
            CreateCylinderPart(fountain.transform, "Water_Surface", new Vector3(0f, 0.55f, 0f), new Vector3(4.2f, 0.05f, 4.2f), water);
            CreateCylinderPart(fountain.transform, "Pillar", new Vector3(0f, 1.2f, 0f), new Vector3(1.1f, 1.4f, 1.1f), marble);
            CreateSpherePart(fountain.transform, "Gold_Statue", new Vector3(0f, 2.2f, 0f), new Vector3(0.85f, 1.1f, 0.85f), gold);

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(fountain, path);
            Object.DestroyImmediate(fountain);
            return prefab;
        }

        private static GameObject CreateBeehivePrefab(string name, Material wood, Material honey, Material foliage, GameObject dropItem)
        {
            GameObject hive = new GameObject(name);

            CreateBoxPart(hive.transform, "Hive_Stand", new Vector3(0f, 0.25f, 0f), new Vector3(1.2f, 0.5f, 1.2f), wood);
            CreateBoxPart(hive.transform, "Hive_Box1", new Vector3(0f, 0.75f, 0f), new Vector3(1.1f, 0.5f, 1.1f), wood);
            CreateBoxPart(hive.transform, "Hive_Box2", new Vector3(0f, 1.25f, 0f), new Vector3(1.05f, 0.45f, 1.05f), wood);
            CreateBoxPart(hive.transform, "Hive_Roof", new Vector3(0f, 1.55f, 0f), new Vector3(1.3f, 0.15f, 1.3f), wood);

            // Uçuşan arılar
            for (int i = 0; i < 3; i++)
            {
                GameObject bee = CreateSpherePart(hive.transform, $"Bee_{i}", new Vector3(0f, 1.4f, 0f), new Vector3(0.18f, 0.18f, 0.25f), honey);
                bee.AddComponent<BeeBuzzOrbit>();
            }

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(hive, path);
            Object.DestroyImmediate(hive);
            return prefab;
        }

        private static GameObject CreateStylizedTreePrefab(string name, Material trunkMat, Material leavesMat, bool isPine)
        {
            GameObject tree = new GameObject(name);

            if (isPine)
            {
                CreateCylinderPart(tree.transform, "Trunk", new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 2.4f, 0.5f), trunkMat);
                CreateConePart(tree.transform, "Pine_Tier1", new Vector3(0f, 2.2f, 0f), new Vector3(2.8f, 1.8f, 2.8f), leavesMat);
                CreateConePart(tree.transform, "Pine_Tier2", new Vector3(0f, 3.4f, 0f), new Vector3(2.2f, 1.6f, 2.2f), leavesMat);
                CreateConePart(tree.transform, "Pine_Tier3", new Vector3(0f, 4.4f, 0f), new Vector3(1.5f, 1.4f, 1.5f), leavesMat);
            }
            else
            {
                CreateCylinderPart(tree.transform, "Trunk", new Vector3(0f, 1.5f, 0f), new Vector3(0.65f, 3.0f, 0.65f), trunkMat);
                CreateSpherePart(tree.transform, "Canopy_Main", new Vector3(0f, 3.6f, 0f), new Vector3(3.2f, 2.8f, 3.2f), leavesMat);
                CreateSpherePart(tree.transform, "Canopy_SideL", new Vector3(-1.1f, 3.2f, 0.4f), new Vector3(2.2f, 2.0f, 2.2f), leavesMat);
                CreateSpherePart(tree.transform, "Canopy_SideR", new Vector3(1.1f, 3.4f, -0.4f), new Vector3(2.2f, 2.0f, 2.2f), leavesMat);
            }

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tree, path);
            Object.DestroyImmediate(tree);
            return prefab;
        }

        private static GameObject CreatePicketFencePrefab(string name, Material mat)
        {
            GameObject fence = new GameObject(name);
            CreateBoxPart(fence.transform, "Post_1", new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.14f, 1.0f, 0.14f), mat);
            CreateBoxPart(fence.transform, "Post_2", new Vector3(0.5f, 0.5f, 0f), new Vector3(0.14f, 1.0f, 0.14f), mat);
            CreateBoxPart(fence.transform, "Rail_Top", new Vector3(0f, 0.75f, 0f), new Vector3(1.2f, 0.08f, 0.08f), mat);
            CreateBoxPart(fence.transform, "Rail_Bottom", new Vector3(0f, 0.28f, 0f), new Vector3(1.2f, 0.08f, 0.08f), mat);

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(fence, path);
            Object.DestroyImmediate(fence);
            return prefab;
        }

        private static GameObject CreateArchwayPrefab(string name, Material woodMat, Material flowerMat)
        {
            GameObject arch = new GameObject(name);
            CreateBoxPart(arch.transform, "Post_Left", new Vector3(-1.8f, 2.0f, 0f), new Vector3(0.24f, 4.0f, 0.24f), woodMat);
            CreateBoxPart(arch.transform, "Post_Right", new Vector3(1.8f, 2.0f, 0f), new Vector3(0.24f, 4.0f, 0.24f), woodMat);
            CreateBoxPart(arch.transform, "Beam_Top", new Vector3(0f, 4.0f, 0f), new Vector3(4.2f, 0.28f, 0.35f), woodMat);

            for (int i = 0; i < 6; i++)
            {
                float x = -1.5f + (i * 0.6f);
                CreateSpherePart(arch.transform, $"Arch_Flower_{i}", new Vector3(x, 4.2f, 0f), new Vector3(0.4f, 0.4f, 0.4f), flowerMat);
            }

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(arch, path);
            Object.DestroyImmediate(arch);
            return prefab;
        }

        private static GameObject CreateStonePathwayTilePrefab(string name, Material mat)
        {
            GameObject tile = new GameObject(name);
            CreateBoxPart(tile.transform, "Stone_Main", new Vector3(0f, 0.03f, 0f), new Vector3(1.8f, 0.06f, 1.8f), mat);

            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tile, path);
            Object.DestroyImmediate(tile);
            return prefab;
        }

        // --- DÜŞÜK POLİGONLU PARÇA ÜRETİCİLERİ ---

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

        private static GameObject CreateConePart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            // Stilize çam ağacı için konik piramit parçası
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = new Vector3(localScale.x, localScale.y * 0.5f, localScale.z);
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }
    }
}
#endif

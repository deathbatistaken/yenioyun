#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using GardenArcade.Data;
using GardenArcade.Customers;
using GardenArcade.UI;
using TMPro;

namespace GardenArcade.Editor
{
    public static class AssetIntegrationPipeline
    {
        private const string MaterialsPath = "Assets/_Project/Art/Materials";
        private const string ToolsSOPath = "Assets/_Project/ScriptableObjects/Tools";
        private const string ToolsPrefabPath = "Assets/_Project/Prefabs/Tools";
        private const string PrefabsPath = "Assets/_Project/Prefabs";

        [MenuItem("GardenArcade/Assets/Process All New Assets & Materials")]
        public static void ProcessAllAssets()
        {
            Debug.Log("[AssetPipeline] Yeni asset ve materyal işleme süreci başlatıldı...");

            EnsureDirectories();
            FixTextureImportSettings();
            SetupAllMaterials();
            ConfigureModelImportSettings();
            SetupToolPrefabsAndData();
            SetupCustomerPrefabs();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AssetPipeline] Tüm materyaller, aletler ve karakterler başarıyla yapılandırıldı.");
        }

        private static void EnsureDirectories()
        {
            if (!Directory.Exists(MaterialsPath)) Directory.CreateDirectory(MaterialsPath);
            if (!Directory.Exists(ToolsSOPath)) Directory.CreateDirectory(ToolsSOPath);
            if (!Directory.Exists(ToolsPrefabPath)) Directory.CreateDirectory(ToolsPrefabPath);
            if (!Directory.Exists(PrefabsPath)) Directory.CreateDirectory(PrefabsPath);
        }

        private static void FixTextureImportSettings()
        {
            string[] normalMapPaths = new string[]
            {
                "Assets/_Project/Art/Meshes/Environment/Field/textures/Tranchée_champ_normal.png",
                "Assets/_Project/Art/Meshes/Environment/Gravel Road/textures/GravelMacro_normal.jpg",
                "Assets/_Project/Art/Meshes/Tools/textures/lambert2_Normal_DirectX.tga.png",
                "Assets/_Project/Art/Meshes/Characters/Farmers/textures/2_Peasant_Normal.png",
                "Assets/_Project/Art/Meshes/Characters/Farmers/textures/23_Peasant_Normal.png",
                "Assets/_Project/Art/Meshes/Characters/Farmers/textures/2_accessories_Normal.png",
                "Assets/_Project/Art/Meshes/Characters/Farmers/textures/23d_Peasant_farm_acs_Normal.png",
                "Assets/_Project/Art/Meshes/Characters/Farmers/textures/23_Tool_box_Normal.png",
                "Assets/_Project/Art/Meshes/Environment/Textures/platano-trunk_N.jpg",
                "Assets/_Project/Art/Meshes/Environment/Textures/treetop-platano_N.jpg",
                "Assets/_Project/Art/Meshes/Environment/Textures/leafs-platano_N.jpg"
            };

            foreach (var path in normalMapPaths)
            {
                if (File.Exists(path))
                {
                    TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.SaveAndReimport();
                    }
                }
            }
        }

        private static void SetupAllMaterials()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            // 1. Dirt Tranchee Champ (Tarla)
            CreateOrUpdateMaterial("M_Dirt_Tranchee_Champ", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Field/textures/Tranchée_champ_basecolor.png"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Field/textures/Tranchée_champ_normal.png"));
                mat.SetTexture("_OcclusionMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Field/textures/Tranchée_champ_ambientocclusion.png"));
                mat.SetTextureScale("_BaseMap", new Vector2(3.5f, 3.5f));
                mat.SetTextureScale("_BumpMap", new Vector2(3.5f, 3.5f));
                mat.color = new Color(0.88f, 0.78f, 0.66f, 1.0f);
                mat.SetColor("_BaseColor", new Color(0.88f, 0.78f, 0.66f, 1.0f));
                mat.SetFloat("_Smoothness", 0.05f);
                mat.SetFloat("_SpecularHighlights", 0f);
                mat.enableInstancing = true;
            });

            // 2. Gravel Road (Çakıl Yol)
            CreateOrUpdateMaterial("M_GravelRoad", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Gravel Road/textures/GravelMacro_basecolor.jpg"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Gravel Road/textures/GravelMacro_normal.jpg"));
                mat.SetTexture("_OcclusionMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Gravel Road/textures/GravelMacro_ambientOcclusion.jpg"));
                mat.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
                mat.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
                mat.color = new Color(0.76f, 0.72f, 0.66f, 1.0f);
                mat.SetColor("_BaseColor", new Color(0.76f, 0.72f, 0.66f, 1.0f));
                mat.SetFloat("_Smoothness", 0.05f);
                mat.SetFloat("_SpecularHighlights", 0f);
                mat.enableInstancing = true;
            });

            // 3. Fence Wood (Çit)
            CreateOrUpdateMaterial("M_FenceWood", litShader, mat =>
            {
                Texture2D fenceTex = LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Fence/source/WoodPlanksOld0242_7_S.jpg") ??
                                    LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Fence/textures/WoodPlanksOld0242_7_S.jpeg");
                mat.SetTexture("_BaseMap", fenceTex);
                mat.SetFloat("_Smoothness", 0.2f);
                mat.enableInstancing = true;
            });

            // 4. Town Kit Palette
            CreateOrUpdateMaterial("M_TownKit_Palette", litShader, mat =>
            {
                Texture2D colormap = LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format/Textures/colormap.png") ??
                                     LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Town Kit/Models/Textures/palette.png");
                mat.SetTexture("_BaseMap", colormap);
                mat.SetFloat("_Smoothness", 0.25f);
                mat.enableInstancing = true;
            });

            // 5. Tools: Spade (Kürek)
            CreateOrUpdateMaterial("M_Tool_Spade", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Tools/textures/lambert2_Base_color.tga.png"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Tools/textures/lambert2_Normal_DirectX.tga.png"));
                mat.SetTexture("_MetallicGlossMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Tools/textures/lambert2_Metallic.tga.png"));
                mat.SetFloat("_Smoothness", 0.45f);
                mat.enableInstancing = true;
            });

            // 6. Tools: Viking Axe (Balta)
            CreateOrUpdateMaterial("M_Tool_Axe", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Tools/textures/047120a3228550a0787051607b657a61.jpg"));
                mat.SetFloat("_Smoothness", 0.4f);
                mat.enableInstancing = true;
            });

            // 7. Spiderman
            CreateOrUpdateMaterial("M_Spiderman", litShader, mat =>
            {
                Texture2D spideyTex = LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/textures/a33b0db2-a24c-4ea5-8c06-db48e4a773d2_glb_basecolor_0.jpeg") ??
                                      LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/textures/a33b0db2-a24c-4ea5-8c06-db48e4a773d2_baseColor.png");
                mat.SetTexture("_BaseMap", spideyTex);
                mat.SetFloat("_Smoothness", 0.35f);
                mat.enableInstancing = true;
            });

            // 8. Grass Tufts
            CreateOrUpdateMaterial("M_GrassTufts", litShader, mat =>
            {
                mat.color = new Color(0.38f, 0.76f, 0.24f, 1.0f);
                mat.SetFloat("_Smoothness", 0.1f);
                mat.enableInstancing = true;
            });

            // 9. Farmers (Peasants)
            CreateOrUpdateMaterial("M_Peasant_1", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/2_Peasant_BaseColor.png"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/2_Peasant_Normal.png"));
                mat.SetFloat("_Smoothness", 0.2f);
                mat.enableInstancing = true;
            });

            CreateOrUpdateMaterial("M_Peasant_2", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/23_Peasant_BaseColor.png"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/23_Peasant_Normal.png"));
                mat.SetFloat("_Smoothness", 0.2f);
                mat.enableInstancing = true;
            });

            CreateOrUpdateMaterial("M_Peasant_Accessories", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/2_accessories_BaseColor.png"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/2_accessories_Normal.png"));
                mat.SetFloat("_Smoothness", 0.25f);
                mat.enableInstancing = true;
            });

            CreateOrUpdateMaterial("M_Peasant_FarmAcs", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/23d_Peasant_farm_acs_BaseColor.png"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Characters/Farmers/textures/23d_Peasant_farm_acs_Normal.png"));
                mat.SetFloat("_Smoothness", 0.25f);
                mat.enableInstancing = true;
            });

            // 10. Trees: Platano Tree
            CreateOrUpdateMaterial("M_Platano_Trunk", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Textures/platano-trunk_C.jpg"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Textures/platano-trunk_N.jpg"));
                mat.SetFloat("_Smoothness", 0.15f);
                mat.enableInstancing = true;
            });

            CreateOrUpdateMaterial("M_Platano_Leafs", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Textures/leafs-platano_C.jpg"));
                mat.SetTexture("_BumpMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Textures/leafs-platano_N.jpg"));
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.5f);
                mat.SetFloat("_Cull", 0f); // Two-sided
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = 2450;
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.SetFloat("_Smoothness", 0.2f);
                mat.enableInstancing = true;
            });

            // 11. Hand painted plants
            CreateOrUpdateMaterial("M_HandPaintedPlants", litShader, mat =>
            {
                mat.SetTexture("_BaseMap", LoadAsset<Texture2D>("Assets/_Project/Art/Meshes/Environment/Textures/foliage_baked_BC.jpg"));
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.5f);
                mat.SetFloat("_Cull", 0f); // Two-sided
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = 2450;
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.SetFloat("_Smoothness", 0.2f);
                mat.enableInstancing = true;
            });
        }

        private static void CreateOrUpdateMaterial(string matName, Shader shader, System.Action<Material> configure)
        {
            string matPath = $"{MaterialsPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                else mat.color = Color.white;
                configure?.Invoke(mat);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                else mat.color = Color.white;
                configure?.Invoke(mat);
                EditorUtility.SetDirty(mat);
            }
        }

        private static T LoadAsset<T>(string path) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static void ConfigureModelImportSettings()
        {
            string[] modelPaths = new string[]
            {
                "Assets/_Project/Art/Meshes/Environment/Field/source/Dirt_tranchee_champ.fbx",
                "Assets/_Project/Art/Meshes/Environment/Fence/source/fence.obj",
                "Assets/_Project/Art/Meshes/Environment/grass/grass_mesh.obj",
                "Assets/_Project/Art/Meshes/Environment/Gravel Road/source/MaterialScene(Det4).fbx",
                "Assets/_Project/Art/Meshes/Tools/source/Spade3.fbx",
                "Assets/_Project/Art/Meshes/Tools/source/Fish1.obj",
                "Assets/_Project/Art/Meshes/Characters/Farmers/source/Farmers.fbx",
                "Assets/_Project/Art/Meshes/Characters/source/spiderman.obj",
                "Assets/_Project/Art/Meshes/Characters/maincharacter.fbx",
                "Assets/_Project/Art/Meshes/Environment/source/Hand painted plants.fbx"
            };

            foreach (var path in modelPaths)
            {
                if (File.Exists(path))
                {
                    ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (importer != null)
                    {
                        bool dirty = false;
                        if (!importer.isReadable)
                        {
                            importer.isReadable = true;
                            dirty = true;
                        }
                        if (dirty) importer.SaveAndReimport();
                    }
                }
            }

            // Town Kit modelleri için Palette materyali remapping
            Material townPalette = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_TownKit_Palette.mat");
            string townKitFolder = "Assets/_Project/Art/Meshes/Environment/Town Kit/Models/FBX format";
            if (townPalette != null && Directory.Exists(townKitFolder))
            {
                string[] townFbxs = Directory.GetFiles(townKitFolder, "*.fbx");
                foreach (var fbxPath in townFbxs)
                {
                    ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                    if (mi != null)
                    {
                        var id1 = new AssetImporter.SourceAssetIdentifier(typeof(Material), "colormap");
                        var id2 = new AssetImporter.SourceAssetIdentifier(typeof(Material), "Material");
                        mi.AddRemap(id1, townPalette);
                        mi.AddRemap(id2, townPalette);
                        mi.SaveAndReimport();
                    }
                }
            }
        }

        public static void SetupToolPrefabsAndData()
        {
            Material woodMat = LoadAsset<Material>("Assets/_Project/Art/Materials/WoodDark_Lit.mat");
            Material goldMat = LoadAsset<Material>("Assets/_Project/Art/Materials/GoldShine_Lit.mat");
            Material bladeMat = LoadAsset<Material>("Assets/_Project/Art/Materials/Cobblestone_Lit.mat") ?? woodMat;
            Material spadeMat = LoadAsset<Material>("Assets/_Project/Art/Materials/M_Tool_Spade.mat");
            Material axeMat = LoadAsset<Material>("Assets/_Project/Art/Materials/M_Tool_Axe.mat");

            // 1. Tool_Sickle (Rustik El Orağı - Tier 0, Ücretsiz)
            GameObject sickleGo = new GameObject("Tool_Sickle");
            
            // Ergonomik Ahşap Sap
            GameObject sShaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sShaft.name = "Handle";
            sShaft.transform.SetParent(sickleGo.transform, false);
            sShaft.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
            sShaft.transform.localPosition = Vector3.zero;
            if (woodMat != null) sShaft.GetComponent<Renderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(sShaft.GetComponent<Collider>());

            // Metal Bilezik (Ferrule)
            GameObject ferrule = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ferrule.name = "Ferrule";
            ferrule.transform.SetParent(sickleGo.transform, false);
            ferrule.transform.localScale = new Vector3(0.08f, 0.04f, 0.08f);
            ferrule.transform.localPosition = new Vector3(0f, 0.20f, 0f);
            if (goldMat != null) ferrule.GetComponent<Renderer>().sharedMaterial = goldMat;
            Object.DestroyImmediate(ferrule.GetComponent<Collider>());

            // Kavisli Hilal Orak Bıçağı
            GameObject bladeRoot = new GameObject("Sickle_Blade_Curved");
            bladeRoot.transform.SetParent(sickleGo.transform, false);
            bladeRoot.transform.localPosition = new Vector3(0f, 0.22f, 0f);

            for (int seg = 0; seg < 5; seg++)
            {
                float angle = seg * 32f * Mathf.Deg2Rad;
                float nx = Mathf.Sin(angle) * 0.22f;
                float ny = Mathf.Cos(angle) * 0.16f;
                GameObject bPart = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bPart.name = $"Blade_Seg_{seg}";
                bPart.transform.SetParent(bladeRoot.transform, false);
                bPart.transform.localPosition = new Vector3(nx, ny, 0f);
                bPart.transform.localRotation = Quaternion.Euler(0f, 0f, -seg * 26f);
                bPart.transform.localScale = new Vector3(0.035f, 0.12f, 0.02f);
                if (bladeMat != null) bPart.GetComponent<Renderer>().sharedMaterial = bladeMat;
                Object.DestroyImmediate(bPart.GetComponent<Collider>());
            }

            string sicklePrefabPath = $"{ToolsPrefabPath}/Tool_Sickle.prefab";
            GameObject sicklePrefab = PrefabUtility.SaveAsPrefabAsset(sickleGo, sicklePrefabPath);
            Object.DestroyImmediate(sickleGo);

            CreateOrUpdateToolSO("tool_sickle", ToolTier.HandSickle, 0, "Rustik El Orağı",
                "Temel bahçıvan orağı. Hafif ve kıvrak kesim.", 0, 2.2f, 0.12f, 1.0f, 1.0f,
                sicklePrefab, new Vector3(0.02f, 0.04f, 0.14f), new Vector3(65f, 15f, 0f), new Vector3(1.1f, 1.1f, 1.1f),
                UISpriteUtility.GetScytheIcon());

            // 2. Tool_Spade (Bahçıvan Küreği - Tier 1, $40)
            GameObject spadeSrc = LoadAsset<GameObject>("Assets/_Project/Art/Meshes/Tools/source/Spade3.fbx");
            GameObject spadeGo = new GameObject("Tool_Spade");
            if (spadeSrc != null)
            {
                GameObject meshInstance = Object.Instantiate(spadeSrc, spadeGo.transform);
                meshInstance.transform.localPosition = Vector3.zero;
                meshInstance.transform.localRotation = Quaternion.identity;
                meshInstance.transform.localScale = Vector3.one;
                Renderer[] rList = meshInstance.GetComponentsInChildren<Renderer>();
                foreach (var r in rList)
                {
                    r.sharedMaterial = spadeMat;
                    Collider c = r.GetComponent<Collider>();
                    if (c != null) Object.DestroyImmediate(c);
                }
            }
            string spadePrefabPath = $"{ToolsPrefabPath}/Tool_Spade.prefab";
            GameObject spadePrefab = PrefabUtility.SaveAsPrefabAsset(spadeGo, spadePrefabPath);
            Object.DestroyImmediate(spadeGo);

            CreateOrUpdateToolSO("tool_spade", ToolTier.Spade, 1, "Bahçıvan Küreği",
                "Çelik uçlu geniş kürek. Hasat hızını ve menzilini artırır (+25% Hız).", 40, 2.6f, 0.095f, 1.0f, 1.25f,
                spadePrefab, new Vector3(0.02f, 0.05f, 0.12f), new Vector3(75f, 0f, 0f), new Vector3(0.045f, 0.045f, 0.045f),
                UISpriteUtility.GetShovelIcon());

            // 3. Tool_Axe (Viking Hasat Baltası - Tier 2, $90)
            GameObject axeSrc = LoadAsset<GameObject>("Assets/_Project/Art/Meshes/Tools/source/Fish1.obj");
            GameObject axeGo = new GameObject("Tool_Axe");
            if (axeSrc != null)
            {
                GameObject meshInstance = Object.Instantiate(axeSrc, axeGo.transform);
                meshInstance.transform.localPosition = Vector3.zero;
                meshInstance.transform.localRotation = Quaternion.identity;
                meshInstance.transform.localScale = Vector3.one;
                Renderer[] rList = meshInstance.GetComponentsInChildren<Renderer>();
                foreach (var r in rList)
                {
                    r.sharedMaterial = axeMat;
                    Collider c = r.GetComponent<Collider>();
                    if (c != null) Object.DestroyImmediate(c);
                }
            }
            string axePrefabPath = $"{ToolsPrefabPath}/Tool_Axe.prefab";
            GameObject axePrefab = PrefabUtility.SaveAsPrefabAsset(axeGo, axePrefabPath);
            Object.DestroyImmediate(axeGo);

            CreateOrUpdateToolSO("tool_axe", ToolTier.VikingAxe, 2, "Viking Baltası",
                "Ağır ve keskin çelik hasat baltası (+50% Hız, 2 Kat Hasat Gücü).", 90, 3.0f, 0.08f, 2.0f, 1.5f,
                axePrefab, new Vector3(0.02f, 0.06f, 0.14f), new Vector3(80f, 0f, 0f), new Vector3(1.1f, 1.1f, 1.1f),
                UISpriteUtility.GetAxeIcon());

            // 4. Tool_GoldenScythe (Usta Altın Tırpanı - Tier 3, $180)
            GameObject goldScytheGo = new GameObject("Tool_GoldenScythe");
            GameObject gsShaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gsShaft.name = "Shaft";
            gsShaft.transform.SetParent(goldScytheGo.transform, false);
            gsShaft.transform.localScale = new Vector3(0.07f, 0.65f, 0.07f);
            gsShaft.transform.localPosition = Vector3.zero;
            if (woodMat != null) gsShaft.GetComponent<Renderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(gsShaft.GetComponent<Collider>());

            GameObject scytheBladeRoot = new GameObject("Scythe_Golden_Blade");
            scytheBladeRoot.transform.SetParent(goldScytheGo.transform, false);
            scytheBladeRoot.transform.localPosition = new Vector3(0f, 0.60f, 0f);

            for (int seg = 0; seg < 6; seg++)
            {
                float angle = seg * 22f * Mathf.Deg2Rad;
                float nx = Mathf.Sin(angle) * 0.42f;
                float ny = Mathf.Cos(angle) * 0.14f;
                GameObject bPart = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bPart.name = $"Scythe_Blade_{seg}";
                bPart.transform.SetParent(scytheBladeRoot.transform, false);
                bPart.transform.localPosition = new Vector3(nx + 0.06f, ny, 0f);
                bPart.transform.localRotation = Quaternion.Euler(0f, 0f, -seg * 20f);
                bPart.transform.localScale = new Vector3(0.045f, 0.18f, 0.025f);
                if (goldMat != null) bPart.GetComponent<Renderer>().sharedMaterial = goldMat;
                Object.DestroyImmediate(bPart.GetComponent<Collider>());
            }

            string goldPrefabPath = $"{ToolsPrefabPath}/Tool_GoldenScythe.prefab";
            GameObject goldPrefab = PrefabUtility.SaveAsPrefabAsset(goldScytheGo, goldPrefabPath);
            Object.DestroyImmediate(goldScytheGo);

            CreateOrUpdateToolSO("tool_golden_scythe", ToolTier.GoldenScythe, 3, "Usta Altın Tırpanı",
                "Saf altından dövülmüş efsanevi tırpan. Geniş biçme alanı ve satış bonusu.", 180, 3.4f, 0.065f, 2.0f, 1.8f,
                goldPrefab, new Vector3(0.02f, 0.06f, 0.14f), new Vector3(65f, 0f, 0f), new Vector3(1.1f, 1.1f, 1.1f),
                UISpriteUtility.GetScytheIcon());

            // 5. Tool_MotorMower (Motorlu Biçici - Tier 4, $350)
            GameObject mowerGo = new GameObject("Tool_MotorMower");
            GameObject mShaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mShaft.name = "Shaft";
            mShaft.transform.SetParent(mowerGo.transform, false);
            mShaft.transform.localScale = new Vector3(0.10f, 0.50f, 0.10f);
            if (woodMat != null) mShaft.GetComponent<Renderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(mShaft.GetComponent<Collider>());

            GameObject mBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mBody.name = "MotorBody";
            mBody.transform.SetParent(mShaft.transform, false);
            mBody.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            mBody.transform.localScale = new Vector3(2.5f, 1.2f, 2.5f);
            Material redMat = LoadAsset<Material>("Assets/_Project/Art/Materials/Canopy_Red.mat");
            if (redMat != null) mBody.GetComponent<Renderer>().sharedMaterial = redMat;
            Object.DestroyImmediate(mBody.GetComponent<Collider>());

            GameObject mBlade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mBlade.name = "RotaryBlade";
            mBlade.transform.SetParent(mShaft.transform, false);
            mBlade.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            mBlade.transform.localScale = new Vector3(4.8f, 0.15f, 4.8f);
            if (goldMat != null) mBlade.GetComponent<Renderer>().sharedMaterial = goldMat;
            Object.DestroyImmediate(mBlade.GetComponent<Collider>());

            string mowerPrefabPath = $"{ToolsPrefabPath}/Tool_MotorMower.prefab";
            GameObject mowerPrefab = PrefabUtility.SaveAsPrefabAsset(mowerGo, mowerPrefabPath);
            Object.DestroyImmediate(mowerGo);

            CreateOrUpdateToolSO("tool_motor_mower", ToolTier.MotorMower, 4, "Motorlu Biçici",
                "Endüstriyel motorlu döner bıçak sistemi. Tüm bahçeyi tek hamlede biçer.", 350, 4.0f, 0.05f, 3.0f, 2.2f,
                mowerPrefab, new Vector3(0.05f, 0.05f, 0.20f), new Vector3(65f, 0f, 0f), new Vector3(0.9f, 0.9f, 0.9f),
                UISpriteUtility.GetSpeedIcon());
        }

        private static void CreateOrUpdateToolSO(string toolId, ToolTier tier, int order, string name,
            string desc, int cost, float radius, float speed, float power, float bonus,
            GameObject prefab, Vector3 offsetPos, Vector3 offsetRot, Vector3 scale, Sprite icon)
        {
            string soPath = $"{ToolsSOPath}/{toolId}.asset";
            ToolDefinitionSO so = AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>(soPath);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<ToolDefinitionSO>();
                AssetDatabase.CreateAsset(so, soPath);
            }

            so.toolId = toolId;
            so.tier = tier;
            so.orderIndex = order;
            so.toolName = name;
            so.toolDescription = desc;
            so.unlockCost = cost;
            so.cutRadius = radius;
            so.swingSpeed = speed;
            so.harvestPower = power;
            so.damageMultiplier = power;
            so.bonusCashMultiplier = bonus;
            so.modelPrefab = prefab;
            so.handOffsetPosition = offsetPos;
            so.handOffsetRotation = offsetRot;
            so.handScale = scale;
            so.toolIcon = icon;

            EditorUtility.SetDirty(so);
        }

        public static void SetupCustomerPrefabs()
        {
            Material spidermanMat = LoadAsset<Material>("Assets/_Project/Art/Materials/M_Spiderman.mat");
            Material peasantMat = LoadAsset<Material>("Assets/_Project/Art/Materials/M_Peasant_1.mat");
            Material bubbleMat = LoadAsset<Material>("Assets/_Project/Art/Materials/SpeechBubble_White.mat") ??
                                 LoadAsset<Material>("Assets/Materials/SpeechBubble_White.mat");

            // 1. Spiderman Customer Prefab
            GameObject spiderSrc = LoadAsset<GameObject>("Assets/_Project/Art/Meshes/Characters/source/spiderman.obj");
            if (spiderSrc != null)
            {
                GameObject spideyGo = new GameObject("Customer_Spiderman");
                GameObject meshInst = Object.Instantiate(spiderSrc, spideyGo.transform);
                meshInst.name = "Spiderman_Mesh";
                meshInst.transform.localPosition = Vector3.zero;
                meshInst.transform.localRotation = Quaternion.identity;
                meshInst.transform.localScale = new Vector3(1.85f, 1.85f, 1.85f);

                Renderer[] rends = meshInst.GetComponentsInChildren<Renderer>();
                foreach (var r in rends) r.sharedMaterial = spidermanMat;

                CapsuleCollider col = spideyGo.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.92f, 0f);
                col.radius = 0.35f;
                col.height = 1.85f;

                Customer cust = spideyGo.AddComponent<Customer>();
                CreateCustomerSpeechBubble(spideyGo.transform, bubbleMat, cust);

                PrefabUtility.SaveAsPrefabAsset(spideyGo, $"{PrefabsPath}/Customer_Spiderman.prefab");
                Object.DestroyImmediate(spideyGo);
                Debug.Log("[AssetPipeline] Customer_Spiderman.prefab başarıyla oluşturuldu.");
            }

            // 2. Peasant Customer Prefab
            GameObject peasantSrc = LoadAsset<GameObject>("Assets/_Project/Art/Meshes/Characters/Farmers/source/Farmers.fbx");
            if (peasantSrc != null)
            {
                GameObject peasantGo = new GameObject("Customer_Peasant");
                GameObject meshInst = Object.Instantiate(peasantSrc, peasantGo.transform);
                meshInst.name = "Peasant_Mesh";
                meshInst.transform.localPosition = Vector3.zero;
                meshInst.transform.localRotation = Quaternion.identity;
                meshInst.transform.localScale = Vector3.one;

                Renderer[] rends = meshInst.GetComponentsInChildren<Renderer>();
                Material acsMat = LoadAsset<Material>("Assets/_Project/Art/Materials/M_Peasant_Accessories.mat");
                foreach (var r in rends)
                {
                    if (r.name.Contains("acs") || r.name.Contains("accessories")) r.sharedMaterial = acsMat;
                    else r.sharedMaterial = peasantMat;
                    Collider c = r.GetComponent<Collider>();
                    if (c != null) Object.DestroyImmediate(c);
                }

                CapsuleCollider col = peasantGo.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.95f, 0f);
                col.radius = 0.38f;
                col.height = 1.9f;

                Customer cust = peasantGo.AddComponent<Customer>();
                CreateCustomerSpeechBubble(peasantGo.transform, bubbleMat, cust);

                RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/GardenCharacterAnimator.controller");
                Animator[] pAnims = peasantGo.GetComponentsInChildren<Animator>(true);
                foreach (var a in pAnims)
                {
                    if (a != null)
                    {
                        if (animCtrl != null) a.runtimeAnimatorController = animCtrl;
                        a.applyRootMotion = false;
                        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(peasantGo, $"{PrefabsPath}/Customer_Peasant.prefab");
                Object.DestroyImmediate(peasantGo);
                Debug.Log("[AssetPipeline] Customer_Peasant.prefab başarıyla oluşturuldu.");
            }
        }

        private static void CreateCustomerSpeechBubble(Transform parent, Material bubbleMat, Customer customer)
        {
            GameObject bubbleRoot = new GameObject("SpeechBubble_Anchor");
            bubbleRoot.transform.SetParent(parent, false);
            bubbleRoot.transform.localPosition = new Vector3(0f, 2.3f, 0f);

            GameObject bubbleQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bubbleQuad.name = "Bubble_BG";
            bubbleQuad.transform.SetParent(bubbleRoot.transform, false);
            bubbleQuad.transform.localScale = new Vector3(1.2f, 0.75f, 1f);
            if (bubbleMat != null) bubbleQuad.GetComponent<Renderer>().sharedMaterial = bubbleMat;
            Object.DestroyImmediate(bubbleQuad.GetComponent<Collider>());

            GameObject textObj = new GameObject("Bubble_Text");
            textObj.transform.SetParent(bubbleRoot.transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
            tmp.text = "GÜL $15";
            tmp.fontSize = 2.4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.1f, 0.1f, 0.15f);

            SerializedObject sCust = new SerializedObject(customer);
            SerializedProperty pBubble = sCust.FindProperty("speechBubble");
            if (pBubble != null) pBubble.objectReferenceValue = bubbleRoot;
            SerializedProperty pText = sCust.FindProperty("demandText");
            if (pText != null) pText.objectReferenceValue = tmp;
            sCust.ApplyModifiedProperties();
        }
    }
}
#endif

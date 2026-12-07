using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

namespace GardenArcade.Harvesting
{
    /// <summary>
    /// Toplanan ürün nesneleri için sıfır GC tahsisli nesne havuzu (Object Pool).
    /// Instantiate/Destroy döngüsünü ortadan kaldırarak mobil kare hızını korur.
    /// </summary>
    public class CropItemPool : MonoBehaviour
    {
        public static CropItemPool Instance { get; private set; }

        private readonly Dictionary<CropType, Queue<GameObject>> poolsByType = new Dictionary<CropType, Queue<GameObject>>();
        private readonly Dictionary<GameObject, CropType> activeTypes = new Dictionary<GameObject, CropType>();
        private readonly Dictionary<GameObject, Vector3> prefabBaseScales = new Dictionary<GameObject, Vector3>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); }
        }

        public static CropItemPool GetOrCreate()
        {
            if (Instance != null) return Instance;
            CropItemPool existing = FindAnyObjectByType<CropItemPool>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Crop_Item_Pool");
            Instance = go.AddComponent<CropItemPool>();
            return Instance;
        }

        public GameObject SpawnItem(CropType cropType, GameObject prefab, Vector3 worldPos)
        {
            if (poolsByType.TryGetValue(cropType, out Queue<GameObject> queue))
            {
                while (queue.Count > 0)
                {
                    GameObject pooled = queue.Dequeue();
                    if (pooled != null)
                    {
                        pooled.transform.SetParent(null, false);
                        pooled.transform.position = worldPos;
                        pooled.transform.rotation = Quaternion.identity;
                        if (prefab != null && prefabBaseScales.TryGetValue(prefab, out Vector3 baseScale))
                        {
                            pooled.transform.localScale = baseScale;
                        }
                        pooled.SetActive(true);
                        activeTypes[pooled] = cropType;
                        return pooled;
                    }
                }
            }

            GameObject created;
            if (prefab != null)
            {
                if (!prefabBaseScales.ContainsKey(prefab))
                {
                    prefabBaseScales[prefab] = prefab.transform.localScale;
                }
                created = Instantiate(prefab, worldPos, Quaternion.identity);
            }
            else
            {
                created = CreateFallbackItem(cropType, worldPos);
            }

            activeTypes[created] = cropType;
            return created;
        }

        public void ReturnItem(GameObject itemObj)
        {
            if (itemObj == null) return;

            itemObj.transform.DOKill();
            itemObj.SetActive(false);
            itemObj.transform.SetParent(transform, false);

            if (!activeTypes.TryGetValue(itemObj, out CropType type))
            {
                CropItemData data = itemObj.GetComponent<CropItemData>() ?? itemObj.GetComponentInChildren<CropItemData>();
                type = data != null ? data.Type : CropType.PurpleFlower;
            }
            activeTypes.Remove(itemObj);

            if (!poolsByType.TryGetValue(type, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>(32);
                poolsByType[type] = queue;
            }
            queue.Enqueue(itemObj);
        }

        private GameObject CreateFallbackItem(CropType cropType, Vector3 spawnPos)
        {
            GameObject root = new GameObject($"CropItem_{cropType}");
            root.transform.position = spawnPos;

            GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Item_Stem";
            stem.transform.SetParent(root.transform, false);
            stem.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            stem.transform.localScale = new Vector3(0.08f, 0.16f, 0.08f);
            Destroy(stem.GetComponent<Collider>());

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Item_Body";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            head.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            Destroy(head.GetComponent<Collider>());

            Color c = cropType switch
            {
                CropType.PurpleFlower => new Color(0.65f, 0.25f, 0.95f),
                CropType.HoneyJar => new Color(1.0f, 0.8f, 0.1f),
                CropType.RedRose => new Color(0.95f, 0.15f, 0.25f),
                CropType.Sunflower => new Color(1.0f, 0.75f, 0.05f),
                CropType.Strawberry => new Color(0.9f, 0.1f, 0.3f),
                _ => Color.white
            };

            Renderer r = head.GetComponent<Renderer>();
            if (r != null)
            {
                Material m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                m.color = c;
                r.sharedMaterial = m;
            }

            CropItemData data = root.AddComponent<CropItemData>();
            data.Setup(cropType, 15, cropType.ToString());
            return root;
        }
    }
}


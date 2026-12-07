using System.Collections.Generic;
using UnityEngine;
using GardenArcade.Counter;
using GardenArcade.Harvesting;

namespace GardenArcade.Customers
{
    /// <summary>
    /// Sabit slot pozisyonlu, havuzlamalı (Object Pool), çakışmasız ve durum makinesiyle senkronize Müşteri Kuyruk Yöneticisi.
    /// Kasa slotu yalnızca ön müşteri Celebrate'i bitirip kasadan ayrılma hattına geçtiğinde boşaltılır;
    /// sıradaki müşteri öndeki müşteriyle asla çakışmaz.
    /// </summary>
    public class CustomerQueueManager : MonoBehaviour
    {
        public static CustomerQueueManager Instance { get; private set; }

        [Header("Referanslar")]
        [SerializeField] private CheckoutCounter counter;
        [SerializeField] private GameObject customerPrefab;
        [SerializeField] private List<GameObject> customerPrefabs = new List<GameObject>();
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform exitPoint;

        [Header("Kuyruk Slotları")]
        [SerializeField] private List<Transform> queuePositions = new List<Transform>();
        [SerializeField] private float spawnInterval = 3.5f;
        [SerializeField] private int maxQueueSize = 6;
        [SerializeField] private int maxActiveCustomers = 6;

        [Header("Görsel Çeşitlilik")]
        [SerializeField] private List<Material> shirtMaterials = new List<Material>();

        [Header("Otomatik Test & Hızlandırma")]
        [SerializeField] private bool autoStressTestMode = false;
        [SerializeField] private bool showDebugOverlay = false;

        private readonly List<Customer> activeCustomers = new List<Customer>();
        private readonly List<Customer> leavingCustomers = new List<Customer>();
        private readonly Dictionary<GameObject, Queue<Customer>> customerPool = new Dictionary<GameObject, Queue<Customer>>();
        private readonly List<CropType> availableCropsCache = new List<CropType>(5);

        private float spawnTimer = 0f;
        private int totalServedCount = 0;
        private int totalSpawnedCount = 0;
        private Vector3 intermediateExitWaypoint;

        public int TotalServedCount => totalServedCount;
        public int TotalSpawnedCount => totalSpawnedCount;
        public int CurrentQueueCount => activeCustomers.Count;
        public int TotalActiveCount => activeCustomers.Count + leavingCustomers.Count;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            CalculateIntermediateExitWaypoint();
        }

        private void Start()
        {
            CalculateIntermediateExitWaypoint();
        }

        private void CalculateIntermediateExitWaypoint()
        {
            if (queuePositions.Count > 0 && queuePositions[0] != null)
            {
                Vector3 registerPos = queuePositions[0].position;
                intermediateExitWaypoint = new Vector3(registerPos.x - 1.2f, 0f, -3.5f);
            }
            else
            {
                intermediateExitWaypoint = new Vector3(4.2f, 0f, -3.5f);
            }
        }

        private void Update()
        {
            HandleCustomerSpawning();
            MonitorRegisterCustomer();
        }

        private void HandleCustomerSpawning()
        {
            int effectiveCap = Mathf.Min(maxQueueSize, queuePositions.Count);
            if (maxActiveCustomers > 0) effectiveCap = Mathf.Min(effectiveCap, maxActiveCustomers);

            if (activeCustomers.Count >= effectiveCap) return;
            if (maxActiveCustomers > 0 && TotalActiveCount >= maxActiveCustomers) return;

            spawnTimer += Time.deltaTime;
            float interval = autoStressTestMode ? 1.0f : spawnInterval;

            if (spawnTimer >= interval)
            {
                spawnTimer = 0f;
                SpawnNewCustomer();
            }
        }

        private Customer GetOrCreatePooledCustomer(GameObject prefabToSpawn, Vector3 spawnPos)
        {
            if (customerPool.TryGetValue(prefabToSpawn, out Queue<Customer> pool))
            {
                while (pool.Count > 0)
                {
                    Customer pooled = pool.Dequeue();
                    if (pooled != null)
                    {
                        pooled.gameObject.SetActive(true);
                        pooled.ResetForPool(spawnPos);
                        return pooled;
                    }
                }
            }

            GameObject newObj = Instantiate(prefabToSpawn, new Vector3(spawnPos.x, 0f, spawnPos.z), Quaternion.identity);
            Customer customer = newObj.GetComponent<Customer>() ?? newObj.AddComponent<Customer>();
            customer.SourcePrefab = prefabToSpawn;
            return customer;
        }

        private void ReturnCustomerToPool(Customer customer)
        {
            if (customer == null) return;
            GameObject key = customer.SourcePrefab;
            if (key == null)
            {
                Destroy(customer.gameObject);
                return;
            }

            customer.gameObject.SetActive(false);
            if (!customerPool.TryGetValue(key, out Queue<Customer> pool))
            {
                pool = new Queue<Customer>();
                customerPool[key] = pool;
            }
            pool.Enqueue(customer);
        }

        private void SpawnNewCustomer()
        {
            GameObject prefabToSpawn = customerPrefab;
            if (customerPrefabs != null && customerPrefabs.Count > 0)
            {
                prefabToSpawn = customerPrefabs[Random.Range(0, customerPrefabs.Count)];
            }
            if (prefabToSpawn == null && customerPrefab != null) prefabToSpawn = customerPrefab;
            if (prefabToSpawn == null || spawnPoint == null) return;
            if (activeCustomers.Count >= queuePositions.Count || activeCustomers.Count >= maxQueueSize) return;
            if (maxActiveCustomers > 0 && TotalActiveCount >= maxActiveCustomers) return;

            Customer customer = GetOrCreatePooledCustomer(prefabToSpawn, spawnPoint.position);

            totalSpawnedCount++;
            customer.name = $"Customer_{totalSpawnedCount}";

            Vector3 finalExit = exitPoint != null ? exitPoint.position : new Vector3(14.0f, 0f, -4.0f);
            customer.SetExitRoute(finalExit, intermediateExitWaypoint);

            if (Random.value < 0.20f)
            {
                customer.MakeVIP();
            }

            if (shirtMaterials != null && shirtMaterials.Count > 0)
            {
                Renderer[] rends = customer.GetComponentsInChildren<Renderer>();
                Material chosenMat = shirtMaterials[Random.Range(0, shirtMaterials.Count)];
                foreach (var r in rends)
                {
                    if (r.gameObject.name.Contains("Shirt") || r.gameObject.name.Contains("Body") || r.gameObject.name.Contains("Torso"))
                    {
                        r.sharedMaterial = chosenMat;
                        break;
                    }
                }
            }

            availableCropsCache.Clear();
            availableCropsCache.Add(CropType.PurpleFlower);
            if (GardenArcade.World.ZoneManager.Instance != null)
            {
                if (GardenArcade.World.ZoneManager.Instance.IsZoneUnlocked("UnlockZone_Rose")) availableCropsCache.Add(CropType.RedRose);
                if (GardenArcade.World.ZoneManager.Instance.IsZoneUnlocked("UnlockZone_Beehive")) availableCropsCache.Add(CropType.HoneyJar);
                if (GardenArcade.World.ZoneManager.Instance.IsZoneUnlocked("UnlockZone_Sunflower")) availableCropsCache.Add(CropType.Sunflower);
                if (GardenArcade.World.ZoneManager.Instance.IsZoneUnlocked("UnlockZone_Strawberry")) availableCropsCache.Add(CropType.Strawberry);
            }
            CropType orderedCrop = availableCropsCache[Random.Range(0, availableCropsCache.Count)];
            int demand = Random.Range(2, 5);
            customer.SetupDesiredCrop(orderedCrop, demand);

            int assignedSlot = activeCustomers.Count;
            Customer ahead = assignedSlot > 0 ? activeCustomers[assignedSlot - 1] : null;
            customer.SetBlockingCustomerAhead(ahead);

            activeCustomers.Add(customer);

            customer.OnCustomerFinished += HandleCustomerFinished;
            customer.OnCustomerDespawned += HandleCustomerDespawned;
            customer.AssignToSlot(assignedSlot, queuePositions[assignedSlot].position);

            if (assignedSlot == 0 && counter != null)
            {
                counter.RegisterCustomer(customer);
            }
        }

        private void MonitorRegisterCustomer()
        {
            leavingCustomers.RemoveAll(c => c == null || !c.gameObject.activeInHierarchy || c.State == CustomerState.Despawn);

            bool queueChanged = false;
            for (int i = activeCustomers.Count - 1; i >= 0; i--)
            {
                Customer c = activeCustomers[i];
                if (c == null || !c.gameObject.activeInHierarchy || c.State == CustomerState.Despawn)
                {
                    activeCustomers.RemoveAt(i);
                    queueChanged = true;
                }
                else if (i > 0 && (c.IsOrderCompleted || c.State == CustomerState.Leaving))
                {
                    c.OnCustomerFinished -= HandleCustomerFinished;
                    activeCustomers.RemoveAt(i);
                    if (!leavingCustomers.Contains(c)) leavingCustomers.Add(c);
                    queueChanged = true;
                }
            }

            if (queueChanged)
            {
                if (activeCustomers.Count == 0 && counter != null)
                {
                    counter.ClearCustomer();
                }
                else
                {
                    ShiftQueueForward();
                }
            }

            if (activeCustomers.Count == 0) return;

            Customer frontCustomer = activeCustomers[0];
            if (frontCustomer == null)
            {
                activeCustomers.RemoveAt(0);
                ShiftQueueForward();
                return;
            }

            // Celebrate bitip Leaving aşamasına geçmeden ön müşteri kuyruktan çıkarılmaz;
            // ancak Leaving'e geçtiği anda kasa slotu hemen serbest bırakılır.
            if (frontCustomer.State == CustomerState.Leaving)
            {
                ProcessFrontCustomerDeparture(frontCustomer);
            }
        }

        private void HandleCustomerFinished(Customer customer)
        {
            if (customer == null) return;
            if (activeCustomers.Count > 0 && activeCustomers[0] == customer)
            {
                ProcessFrontCustomerDeparture(customer);
            }
            else if (activeCustomers.Remove(customer))
            {
                customer.OnCustomerFinished -= HandleCustomerFinished;
                if (!leavingCustomers.Contains(customer)) leavingCustomers.Add(customer);
                Vector3 finalExit = exitPoint != null ? exitPoint.position : new Vector3(14.0f, 0f, -4.0f);
                customer.StartLeaving(finalExit, intermediateExitWaypoint);
                ShiftQueueForward();
            }
        }

        private void HandleCustomerDespawned(Customer customer)
        {
            if (customer == null) return;

            customer.OnCustomerFinished -= HandleCustomerFinished;
            customer.OnCustomerDespawned -= HandleCustomerDespawned;
            leavingCustomers.Remove(customer);
            if (activeCustomers.Remove(customer))
            {
                ShiftQueueForward();
            }

            ReturnCustomerToPool(customer);
        }

        private void ProcessFrontCustomerDeparture(Customer frontCustomer)
        {
            if (activeCustomers.Count == 0 || activeCustomers[0] != frontCustomer) return;

            totalServedCount++;
            frontCustomer.OnCustomerFinished -= HandleCustomerFinished;
            activeCustomers.RemoveAt(0);
            if (!leavingCustomers.Contains(frontCustomer))
            {
                leavingCustomers.Add(frontCustomer);
            }

            if (counter != null)
            {
                counter.ClearCustomer();
            }

            Vector3 finalExit = exitPoint != null ? exitPoint.position : new Vector3(14.0f, 0f, -4.0f);
            frontCustomer.StartLeaving(finalExit, intermediateExitWaypoint);

            ShiftQueueForward();
        }

        private void ShiftQueueForward()
        {
            for (int i = 0; i < activeCustomers.Count; i++)
            {
                Customer c = activeCustomers[i];
                if (c != null && i < queuePositions.Count && queuePositions[i] != null)
                {
                    Customer ahead = i > 0 ? activeCustomers[i - 1] : null;
                    c.SetBlockingCustomerAhead(ahead);

                    if (c.SlotIndex != i || Vector3.Distance(c.transform.position, queuePositions[i].position) > 0.25f)
                    {
                        c.AssignToSlot(i, queuePositions[i].position);
                    }
                }
            }

            if (activeCustomers.Count > 0 && activeCustomers[0] != null && counter != null)
            {
                counter.RegisterCustomer(activeCustomers[0]);
            }
            else if (activeCustomers.Count == 0 && counter != null)
            {
                counter.ClearCustomer();
            }
        }

        public void EnableStressTestMode(bool enable)
        {
            autoStressTestMode = enable;
        }

        public void SetDebugOverlay(bool show)
        {
            showDebugOverlay = show;
        }

        private void OnGUI()
        {
            if (!showDebugOverlay) return;

            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.fontSize = 14;
            style.normal.textColor = Color.yellow;
            style.alignment = TextAnchor.UpperLeft;

            GUILayout.BeginArea(new Rect(10, 150, 280, 240), style);
            GUILayout.Label($"<b>[MÜŞTERİ KUYRUĞU DEBUG]</b>");
            GUILayout.Label($"Aktif Kuyruk: {activeCustomers.Count} / {maxQueueSize}");
            GUILayout.Label($"Hizmet Edilen: {totalServedCount}");
            GUILayout.Label($"Toplam Spawn: {totalSpawnedCount}");
            GUILayout.Space(5);

            for (int i = 0; i < activeCustomers.Count; i++)
            {
                Customer c = activeCustomers[i];
                if (c != null)
                {
                    GUILayout.Label($"Slot {i}: {c.name} | {c.State} (İhtiyaç: {c.RemainingItems})");
                }
            }
            GUILayout.EndArea();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using GardenArcade.Player;
using GardenArcade.Customers;
using GardenArcade.Core;
using GardenArcade.Harvesting;

namespace GardenArcade.Counter
{
    /// <summary>
    /// Satış masası ve kasa.
    /// Hem oyuncu hem de yardımcı işçi ürünleri tezgaha aktarabilir.
    /// Müşteri bekliyorken ürünler doğrudan müşteriye atılır; müşteri yokken masada estetik kule şeklinde stoklanır.
    /// Müşteri siparişi bittiğinde kasa slotu derhal boşa çıkar.
    /// </summary>
    public class CheckoutCounter : MonoBehaviour
    {
        [Header("Tezgah Ayarları")]
        [SerializeField] private Transform itemDropTarget;       // Ürünün masaya konacağı hedef nokta
        [SerializeField] private Transform moneySpawnPoint;      // Paraların birikeceği nokta
        [SerializeField] private GameObject moneyStackPrefab;    // Para prefabı
        [SerializeField] private float unloadInterval = 0.07f;   // Ürün boşaltma sıklığı
        [SerializeField] private int moneyPerItem = 15;          // Ürün başına kazanılan para
        [SerializeField] private int maxTableStock = 12;         // Masadaki maksimum ürün stoğu

        private readonly List<GameObject> tableStockItems = new List<GameObject>();
        private float unloadTimer = 0f;
        private float serveTimer = 0f;
        private Customer currentCustomer;

        public bool HasCustomerWaiting => currentCustomer != null 
            && !currentCustomer.IsOrderCompleted 
            && (currentCustomer.State == CustomerState.AtRegister || currentCustomer.State == CustomerState.Paying);

        public int StoredCount => tableStockItems.Count;
        public bool CanAcceptItems => HasCustomerWaiting || tableStockItems.Count < maxTableStock;

        public void RegisterCustomer(Customer customer)
        {
            currentCustomer = customer;
        }

        public void ClearCustomer()
        {
            currentCustomer = null;
        }

        private void Update()
        {
            // Eğer masada stok ürün varsa ve müşteri hazır bekliyorsa, stoktan müşteriye sat
            if (HasCustomerWaiting && tableStockItems.Count > 0)
            {
                serveTimer += Time.deltaTime;
                if (serveTimer >= 0.12f)
                {
                    serveTimer = 0f;
                    ServeCustomerFromTable();
                }
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Worker") || other.GetComponentInParent<PlayerController>() != null || other.GetComponentInParent<WorkerAI>() != null)
            {
                PlayerActionStateMachine sm = other.GetComponent<PlayerActionStateMachine>() ?? other.GetComponentInParent<PlayerActionStateMachine>();
                ItemStacker stacker = other.GetComponent<ItemStacker>() ?? other.GetComponentInParent<ItemStacker>();
                bool canUnload = stacker != null && stacker.CurrentCount > 0 && CanAcceptItems;
                if (sm != null) sm.SetSellingState(canUnload);

                if (canUnload)
                {
                    unloadTimer += Time.deltaTime;
                    if (unloadTimer >= unloadInterval)
                    {
                        unloadTimer = 0f;
                        TryUnloadFrom(stacker);
                    }
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerActionStateMachine sm = other.GetComponent<PlayerActionStateMachine>() ?? other.GetComponentInParent<PlayerActionStateMachine>();
            if (sm != null)
            {
                sm.SetSellingState(false);
            }
        }

        /// <summary>
        /// Hem tetikleyiciden hem de WorkerAI kodundan çağrılabilen güvenli boşaltma metodu.
        /// </summary>
        public bool TryUnloadFrom(ItemStacker stacker)
        {
            if (stacker == null || stacker.CurrentCount == 0) return false;
            if (!CanAcceptItems) return false;

            Transform item = stacker.PopItem();
            if (item == null) return false;

            item.SetParent(null);

            // Müşteri hazırsa doğrudan müşteriye teslim et
            if (HasCustomerWaiting)
            {
                DeliverDirectlyToCustomer(item, currentCustomer);
            }
            else
            {
                // Müşteri yoksa masanın üzerine düzenli katman şeklinde diz
                StoreItemOnTable(item);
            }

            return true;
        }

        private void DeliverDirectlyToCustomer(Transform item, Customer targetCustomer)
        {
            Vector3 customerPos = targetCustomer != null
                ? targetCustomer.transform.position + Vector3.up * 1f
                : (itemDropTarget != null ? itemDropTarget.position : transform.position + Vector3.up * 1f);

            CropItemData cropData = item.GetComponent<CropItemData>() ?? item.GetComponentInChildren<CropItemData>();
            int price = cropData != null ? cropData.Price : moneyPerItem;
            if (PlayerStatsRuntime.Instance != null)
            {
                price = Mathf.RoundToInt(price * PlayerStatsRuntime.Instance.IncomeMultiplier);
            }
            CropType cropType = cropData != null ? cropData.Type : CropType.PurpleFlower;
            if (targetCustomer != null && targetCustomer.IsVIP)
            {
                price = Mathf.RoundToInt(price * 2.2f);
            }

            item.DOJump(customerPos, 2.0f, 1, 0.22f)
                .SetEase(Ease.OutQuad)
                .SetLink(item.gameObject)
                .OnComplete(() =>
                {
                    if (CropItemPool.Instance != null)
                        CropItemPool.Instance.ReturnItem(item.gameObject);
                    else
                        Destroy(item.gameObject);

                    if (targetCustomer != null && !targetCustomer.IsOrderCompleted)
                    {
                        targetCustomer.ReceiveItem();
                        SpawnMoneyBills(price);
                        GameEvents.TriggerItemSold(cropType, 1, price);
                    }
                });
        }

        private void StoreItemOnTable(Transform item)
        {
            int index = tableStockItems.Count;
            tableStockItems.Add(item.gameObject);

            int layer = index / 4;
            int posInLayer = index % 4;
            float offsetX = ((posInLayer % 2) - 0.5f) * 0.45f;
            float offsetZ = ((posInLayer / 2) - 0.5f) * 0.45f;
            float offsetY = layer * 0.35f;

            Vector3 tableBasePos = itemDropTarget != null ? itemDropTarget.position : transform.position + Vector3.up * 1.2f;
            Vector3 finalPos = tableBasePos + new Vector3(offsetX, offsetY, offsetZ);

            item.DOJump(finalPos, 1.6f, 1, 0.22f)
                .SetEase(Ease.OutQuad)
                .SetLink(item.gameObject)
                .OnComplete(() =>
                {
                    if (item != null)
                    {
                        item.position = finalPos;
                        item.DOPunchScale(Vector3.one * 0.15f, 0.15f).SetLink(item.gameObject);
                    }
                });
        }

        private void ServeCustomerFromTable()
        {
            if (tableStockItems.Count == 0 || !HasCustomerWaiting) return;

            int lastIdx = tableStockItems.Count - 1;
            GameObject itemObj = tableStockItems[lastIdx];
            tableStockItems.RemoveAt(lastIdx);

            if (itemObj == null) return;

            CropItemData cropData = itemObj.GetComponent<CropItemData>() ?? itemObj.GetComponentInChildren<CropItemData>();
            int price = cropData != null ? cropData.Price : moneyPerItem;
            if (PlayerStatsRuntime.Instance != null)
            {
                price = Mathf.RoundToInt(price * PlayerStatsRuntime.Instance.IncomeMultiplier);
            }
            CropType cropType = cropData != null ? cropData.Type : CropType.PurpleFlower;
            Customer targetCustomer = currentCustomer;
            if (targetCustomer != null && targetCustomer.IsVIP)
            {
                price = Mathf.RoundToInt(price * 2.2f);
            }

            Vector3 customerPos = targetCustomer != null ? targetCustomer.transform.position + Vector3.up * 1f : transform.position;

            itemObj.transform.DOJump(customerPos, 1.8f, 1, 0.20f)
                .SetEase(Ease.OutQuad)
                .SetLink(itemObj)
                .OnComplete(() =>
                {
                    if (CropItemPool.Instance != null)
                        CropItemPool.Instance.ReturnItem(itemObj);
                    else
                        Destroy(itemObj);

                    if (targetCustomer != null && !targetCustomer.IsOrderCompleted)
                    {
                        targetCustomer.ReceiveItem();
                        SpawnMoneyBills(price);
                        GameEvents.TriggerItemSold(cropType, 1, price);
                    }
                });
        }

        public void SpawnMoneyBills(int amount)
        {
            Vector3 spawnBase = moneySpawnPoint != null ? moneySpawnPoint.position : transform.position + Vector3.up * 1.1f;
            Vector3 spawnPos = spawnBase + new Vector3(
                Random.Range(-0.25f, 0.25f),
                Random.Range(0f, 0.35f),
                Random.Range(-0.25f, 0.25f)
            );

            GameObject moneyObj;
            if (moneyStackPrefab != null)
            {
                moneyObj = Instantiate(moneyStackPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                moneyObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                moneyObj.name = "Cash_Banknote";
                moneyObj.transform.position = spawnPos;
                moneyObj.transform.localScale = new Vector3(0.32f, 0.05f, 0.18f);
                var col = moneyObj.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
                var r = moneyObj.GetComponent<Renderer>();
                if (r != null)
                {
                    var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    m.color = new Color(0.2f, 0.85f, 0.35f);
                    r.material = m;
                }
                moneyObj.AddComponent<CashPickup>();
            }

            CashPickup cashScript = moneyObj.GetComponent<CashPickup>();
            if (cashScript != null)
            {
                cashScript.SetValue(amount);
            }

            Vector3 origScale = moneyObj.transform.localScale;
            moneyObj.transform.localScale = origScale * 0.1f;
            moneyObj.transform.DOScale(origScale, 0.22f).SetEase(Ease.OutQuad).SetLink(moneyObj);
        }
    }
}

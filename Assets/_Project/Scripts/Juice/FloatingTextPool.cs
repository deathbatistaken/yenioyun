using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;
using GardenArcade.Core;
using GardenArcade.UI;

namespace GardenArcade.Juice
{
    /// <summary>
    /// Hasatta, satışta ve kombo vuruşlarında çıkan yüzen yazıların (+$15, +1, Combo x3)
    /// sıfır GC tahsisi ile çalışmasını sağlayan Object Pool sistemi.
    /// Kamera rotasyonunu birebir takip ederek aynalanmayı (ters yazıyı) %100 önler.
    /// </summary>
    public class FloatingTextPool : MonoBehaviour
    {
        public static FloatingTextPool Instance { get; private set; }

        [SerializeField] private int initialPoolSize = 25;
        private readonly Queue<GameObject> poolQueue = new Queue<GameObject>();
        private Camera mainCamera;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            mainCamera = Camera.main;
            InitializePool();
        }

        private void OnEnable()
        {
            GameEvents.OnFloatingTextRequested += SpawnText;
        }

        private void OnDisable()
        {
            GameEvents.OnFloatingTextRequested -= SpawnText;
        }

        private void InitializePool()
        {
            for (int i = 0; i < initialPoolSize; i++)
            {
                GameObject obj = CreateFloatingTextObject();
                obj.SetActive(false);
                poolQueue.Enqueue(obj);
            }
        }

        private GameObject CreateFloatingTextObject()
        {
            GameObject obj = new GameObject("FloatingText_Item");
            obj.transform.SetParent(transform, false);

            TextMeshPro tmp = obj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 3.2f; // Ekranı kaplamayan, okunaklı optimal dünya boyutu
            tmp.fontStyle = FontStyles.Bold;
            tmp.isOverlay = false;

            return obj;
        }

        public void SpawnText(string text, Vector3 worldPosition, Color color)
        {
            // Eğer Market veya modal açıksa ekran kirliliğini önlemek için FloatingText üretme
            if (ShopPanelUI.Instance != null && ShopPanelUI.Instance.IsOpen)
            {
                return;
            }

            GameObject item = poolQueue.Count > 0 ? poolQueue.Dequeue() : CreateFloatingTextObject();
            item.SetActive(true);

            item.transform.position = worldPosition + Vector3.up * 0.4f;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null)
            {
                // Kameranın rotasyonuyla tam hizala (Aynalanma ve ters okunma olmaz)
                item.transform.rotation = mainCamera.transform.rotation;
            }

            TextMeshPro tmp = item.GetComponent<TextMeshPro>();
            tmp.text = text;
            tmp.color = color;
            tmp.alpha = 1f;
            item.transform.localScale = Vector3.zero;

            // Pop-up and float animation
            Sequence seq = DOTween.Sequence();
            seq.SetLink(item);
            seq.Append(item.transform.DOScale(Vector3.one * 0.95f, 0.14f).SetEase(Ease.OutBack));
            seq.Join(item.transform.DOMoveY(worldPosition.y + 1.4f, 0.55f).SetEase(Ease.OutSine));
            seq.Insert(0.35f, tmp.DOFade(0f, 0.20f));
            seq.OnComplete(() =>
            {
                item.SetActive(false);
                poolQueue.Enqueue(item);
            });
        }
    }
}

using UnityEngine;
using TMPro;
using DG.Tweening;
using GardenArcade.Player;

namespace GardenArcade.Core
{
    /// <summary>
    /// Masada veya yerde biriken yeşil banknot destesi (Cash).
    /// Oyuncu yaklaştığında (3 metre) manyetik olarak oyuncuya doğru uçar ve parayı cüzdana ekler.
    /// </summary>
    public class CashPickup : MonoBehaviour
    {
        [Header("Para Değeri")]
        [SerializeField] private int value = 15;
        [SerializeField] private float magnetRange = 3.5f;
        [SerializeField] private float flySpeed = 12f;

        private Transform playerTransform;
        private bool isAttracted = false;
        private bool isCollected = false;

        public int Value => value;
        public void SetValue(int v) { value = v; }

        private void Start()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;


        }

        private void Update()
        {
            if (isCollected) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            if (playerTransform != null && !isAttracted)
            {
                float dist = Vector3.Distance(transform.position, playerTransform.position);
                if (dist <= magnetRange)
                {
                    CollectCash();
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isCollected) return;

            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null)
            {
                CollectCash();
            }
        }

        public void CollectCash()
        {
            if (isCollected) return;
            isCollected = true;
            isAttracted = true;

            transform.DOKill();

            // Paranın masadan oyuncunun göğsüne doğru estetik şekilde uçması
            Vector3 targetPos = playerTransform != null ? playerTransform.position + Vector3.up * 1f : transform.position;
            float duration = Mathf.Clamp(Vector3.Distance(transform.position, targetPos) / flySpeed, 0.18f, 0.35f);

            transform.DOJump(targetPos, 1.2f, 1, duration)
                .SetEase(Ease.InQuad)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    if (EconomyManager.Instance != null)
                    {
                        EconomyManager.Instance.AddMoney(value);
                    }
                    GameEvents.TriggerCashCollected(value);
                    GameEvents.TriggerFloatingText($"+${value}", targetPos, new Color(0.2f, 1f, 0.35f));
                    Destroy(gameObject);
                });
        }
    }
}

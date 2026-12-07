using UnityEngine;
using DG.Tweening;
using GardenArcade.Harvesting;

namespace GardenArcade.Player
{
    /// <summary>
    /// Oyuncunun elindeki tırpan / orak / motorlu biçme aleti.
    /// Çiçeklere yaklaşıldığında savurma/kesme (Slash / Swing) animasyonu yapar,
    /// kesme efekti oluşturur ve çiçeği fiziksel olarak biçer.
    /// </summary>
    public class ToolTrimmer : MonoBehaviour
    {
        [Header("Kesme Ayarları")]
        [SerializeField] private Transform bladeTransform;         // Dönen veya savrulan kesici bıçak
        [SerializeField] private ParticleSystem cuttingParticle;    // Yaprak ve taç yaprak saçılma efekti
        [SerializeField] private float cutRadius = 2.2f;            // Kesme menzili (arcade hissiyatı için geniş)
        [SerializeField] private float swingSpeed = 0.12f;          // Savurma hızı

        private ItemStacker stacker;
        private PlayerController playerController;
        private bool isSwinging = false;
        private Quaternion initialLocalRot;
        private Vector3 initialLocalPos;

        private Animator animator;

        private void Awake()
        {
            initialLocalRot = transform.localRotation;
            initialLocalPos = transform.localPosition;
            stacker = GetComponentInParent<ItemStacker>();
            playerController = GetComponentInParent<PlayerController>();
            animator = GetComponentInParent<Animator>() ?? GetComponentInChildren<Animator>();
        }

        private void OnDisable()
        {
            isSwinging = false;
            transform.DOKill();
            transform.localPosition = initialLocalPos;
            transform.localRotation = initialLocalRot;
        }

        private void Update()
        {
            // Kesici bıçağın sürekli dönmesi (Motorlu tırpan efekti)
            if (bladeTransform != null)
            {
                bladeTransform.Rotate(Vector3.up, 720f * Time.deltaTime, Space.Self);
            }

            CheckForNearbyCrops();
        }

        private void CheckForNearbyCrops()
        {
            if (isSwinging) return;
            if (GetComponentInParent<HarvestSystem>() != null) return; // HarvestSystem tekil ve senkronize hasadı yönetir
            if (stacker != null && stacker.IsFull) return;

            // Kesici ucun ve aletin dünya pozisyonu
            Vector3 cutOrigin = bladeTransform != null ? bladeTransform.position : transform.position;

            // Menzildeki henüz biçilmemiş çalıları tara
            Collider[] hits = Physics.OverlapSphere(cutOrigin, cutRadius);
            foreach (var hit in hits)
            {
                HarvestableBush bush = hit.GetComponent<HarvestableBush>() ?? hit.GetComponentInParent<HarvestableBush>();
                if (bush != null && !bush.IsHarvested)
                {
                    PerformSlash(bush, cutOrigin);
                    break;
                }
            }
        }

        /// <summary>
        public bool IsSwinging => isSwinging;

        /// <summary>
        /// Dışarıdan biçme animasyonunu ve tekil hasadı başlatır.
        /// </summary>
        public void PerformSlash(HarvestableBush targetBush, Vector3 hitPoint, System.Action onImpact = null, System.Action onComplete = null, bool triggerCharacterAnimator = true)
        {
            if (isSwinging) return;
            isSwinging = true;

            if (animator == null)
            {
                animator = GetComponentInParent<Animator>() ?? GetComponentInChildren<Animator>();
            }

            // Savurma (Slash / Slice) animasyonu - karakter Animator'ı PlayerActionStateMachine tarafından yönetilir
            bool isHumanoid = (animator != null && animator.isHuman && animator.runtimeAnimatorController != null);
            Sequence slashSeq = DOTween.Sequence();

            if (isHumanoid)
            {
                // Humanoid animasyonda el kemiği doğal yay çizer; alete ekstra sarsıcı pozisyon/rotasyon kayması eklemeden kısa bekleme ile senkronize kal
                slashSeq.AppendInterval(swingSpeed);
            }
            else
            {
                // Prosedürel yedek hareket
                slashSeq.Append(transform.DOLocalRotate(new Vector3(45f, -65f, -30f), swingSpeed).SetEase(Ease.OutQuad));
                slashSeq.Join(transform.DOLocalMove(initialLocalPos + new Vector3(0.25f, -0.05f, 0.45f), swingSpeed));
                slashSeq.Append(transform.DOLocalRotate(initialLocalRot.eulerAngles, swingSpeed * 1.3f).SetEase(Ease.OutBack));
                slashSeq.Join(transform.DOLocalMove(initialLocalPos, swingSpeed * 1.3f));
            }

            slashSeq.AppendCallback(() =>
            {
                // Kesme anında parçacık saçılması
                if (cuttingParticle != null)
                {
                    cuttingParticle.transform.position = hitPoint;
                    cuttingParticle.Play();
                }

                // Çiçeği biç
                if (stacker == null)
                {
                    stacker = GetComponentInParent<ItemStacker>() ?? GetComponentInChildren<ItemStacker>();
                }

                if (targetBush != null && !targetBush.IsHarvested && stacker != null && !stacker.IsFull)
                {
                    targetBush.Harvest(stacker);
                }

                onImpact?.Invoke();
            });

            slashSeq.OnComplete(() =>
            {
                isSwinging = false;
                onComplete?.Invoke();
            });
        }

        public void PerformSlashVisual()
        {
            if (isSwinging) return;
            Vector3 cutOrigin = bladeTransform != null ? bladeTransform.position : transform.position;
            PerformSlash(null, cutOrigin);
        }

        public void SetCutRadius(float radius)
        {
            cutRadius = radius;
        }

        public void SetSwingSpeed(float speed)
        {
            swingSpeed = speed;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = bladeTransform != null ? bladeTransform.position : transform.position;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(origin, cutRadius);
        }
    }
}

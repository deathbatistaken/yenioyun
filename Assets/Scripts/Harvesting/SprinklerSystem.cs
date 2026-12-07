using UnityEngine;

namespace GardenArcade.Harvesting
{
    /// <summary>
    /// Bahçeyi sulayan otomatik fıskiye sistemi (Irrigation Sprinkler).
    /// Başlığı döner, su damlacıkları püskürtür ve etrafındaki tüm çalıların
    /// yeniden büyüme süresini %40 hızlandırır.
    /// </summary>
    public class SprinklerSystem : MonoBehaviour
    {
        [Header("Fıskiye Ayarları")]
        [SerializeField] private Transform rotatingHead;
        [SerializeField] private ParticleSystem waterSprayParticles;
        [SerializeField] private float irrigationRadius = 18f;
        [SerializeField] private float regrowSpeedMultiplier = 0.55f; // %45 daha hızlı büyüme
        [SerializeField] private float rotationSpeed = 160f;

        private void OnEnable()
        {
            ApplyIrrigationEffect();
        }

        private void Start()
        {
            ApplyIrrigationEffect();
        }

        private void Update()
        {
            if (rotatingHead != null)
            {
                rotatingHead.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
            }
        }

        public void ApplyIrrigationEffect()
        {
            HarvestableBush[] allBushes = Object.FindObjectsByType<HarvestableBush>(FindObjectsInactive.Include);
            foreach (var bush in allBushes)
            {
                if (Vector3.Distance(transform.position, bush.transform.position) <= irrigationRadius)
                {
                    bush.SetCooldownMultiplier(regrowSpeedMultiplier);
                }
            }

            if (waterSprayParticles != null && !waterSprayParticles.isPlaying)
            {
                waterSprayParticles.Play();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, irrigationRadius);
        }
    }
}

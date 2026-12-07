using UnityEngine;

namespace GardenArcade.Harvesting
{
    /// <summary>
    /// Kovan etrafında vızıldayarak dairesel uçan sevimli arı animasyonu.
    /// </summary>
    public class BeeBuzzOrbit : MonoBehaviour
    {
        [SerializeField] private float orbitRadius = 1.2f;
        [SerializeField] private float orbitSpeed = 2.5f;
        [SerializeField] private float heightBobSpeed = 5.0f;
        [SerializeField] private float heightBobAmount = 0.25f;

        private float angle = 0f;
        private Vector3 centerPos;

        private void Start()
        {
            centerPos = transform.localPosition;
            angle = Random.Range(0f, 360f);
        }

        private void Update()
        {
            angle += orbitSpeed * Time.deltaTime;
            float x = Mathf.Cos(angle) * orbitRadius;
            float z = Mathf.Sin(angle) * orbitRadius;
            float y = Mathf.Sin(Time.time * heightBobSpeed) * heightBobAmount;

            transform.localPosition = centerPos + new Vector3(x, y, z);
            transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
        }
    }
}

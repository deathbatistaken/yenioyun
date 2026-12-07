using UnityEngine;
using GardenArcade.Data;
using GardenArcade.Counter;
using GardenArcade.Player;
using GardenArcade.Juice;

namespace GardenArcade.Core
{
    /// <summary>
    /// Karakter odaklı, mobil cihazlar için optimize edilmiş izometrik kamera takip sistemi.
    /// Kamera hedefi animasyon kemiklerinden tamamen bağımsız, yumuşatılmış bir dünya noktasına (SmoothDamp) bağlanır.
    /// Ekran sarsıntısı (ShakeOffset) SmoothDamp geri besleme döngüsüne girmez; bu sayede farm sırasında sıfır sıçrama ve sıfır titreşim sağlar.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        [Header("Ayar Profili")]
        [SerializeField] private CameraSettingsSO settings;

        [Header("Hedef")]
        [SerializeField] private Transform target;

        private Camera cam;
        private Vector3 currentVelocity = Vector3.zero;
        private float currentFOVVelocity = 0f;
        private bool isFocusingOnUnlock = false;
        private Transform originalTarget;
        private CheckoutCounter nearbyCounter;

        private Vector3 smoothedLookTarget;
        private Vector3 lookTargetVelocity = Vector3.zero;
        private Vector3 baseRigPosition;
        private bool hasInitializedRig = false;
        private float currentDistance;
        private float targetDistance;
        private Coroutine focusCoroutine;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }

            cam = GetComponent<Camera>();
            if (target != null) originalTarget = target;
            FindPlayerTarget();
            FindNearbyCounter();
            EnsureSingleActiveCamera();
        }

        private void OnDisable()
        {
            isFocusingOnUnlock = false;
            focusCoroutine = null;
        }

        private void Start()
        {
            FindPlayerTarget();
            FindNearbyCounter();
            InitializeRigImmediate();
        }

        private void EnsureSingleActiveCamera()
        {
            Camera[] allCams = FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
            for (int i = 0; i < allCams.Length; i++)
            {
                if (allCams[i] != null && allCams[i] != cam && allCams[i].CompareTag("MainCamera"))
                {
                    allCams[i].enabled = false;
                }
            }
        }

        private void InitializeRigImmediate()
        {
            if (target == null) return;

            originalTarget = target;
            Vector3 initialLook = target.position + Vector3.up * GetTargetHeight();
            smoothedLookTarget = initialLook;
            currentVelocity = Vector3.zero;
            lookTargetVelocity = Vector3.zero;

            currentDistance = GetCurrentDistance();
            Vector3 initialOffset = CalculateCameraOffset(GetAspectMultiplier(), currentDistance);
            baseRigPosition = initialLook + initialOffset;
            hasInitializedRig = true;

            transform.position = baseRigPosition;
            transform.rotation = Quaternion.LookRotation(initialLook - baseRigPosition);
        }

        private void FindPlayerTarget()
        {
            if (target != null && target.gameObject.activeInHierarchy)
            {
                if (originalTarget == null) originalTarget = target;
                return;
            }
            target = null;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) player = pc.gameObject;
            }
            if (player != null)
            {
                target = player.transform;
                originalTarget = target;
            }
        }

        private void FindNearbyCounter()
        {
            if (nearbyCounter == null)
            {
                nearbyCounter = FindAnyObjectByType<CheckoutCounter>();
            }
        }

        private float GetTargetHeight() => settings != null ? settings.targetHeightOffset : 1.1f;
        private float GetSmoothSpeed() => settings != null ? settings.smoothSpeed : 0.14f;

        private float? forcedAspect = null;
        public void SetForcedAspect(float? aspect) => forcedAspect = aspect;

        private float GetAspectMultiplier()
        {
            if (settings == null) return 1.0f;

            float aspect = forcedAspect.HasValue ? forcedAspect.Value : (float)Screen.width / Mathf.Max(1, Screen.height);

            if (aspect <= 0.65f)
            {
                return settings.portraitDistanceMultiplier;
            }
            else if (aspect >= 1.5f)
            {
                return settings.landscapeDistanceMultiplier;
            }
            else
            {
                return settings.tabletDistanceMultiplier;
            }
        }

        private float GetTargetFOV()
        {
            if (settings == null || cam == null) return 42f;

            float aspect = forcedAspect.HasValue ? forcedAspect.Value : (float)Screen.width / Mathf.Max(1, Screen.height);

            if (aspect <= 0.65f) return settings.portraitFOV;
            if (aspect >= 1.5f) return settings.landscapeFOV;
            return settings.tabletFOV;
        }

        public void UpdatePositionImmediate(float? customAspect = null)
        {
            forcedAspect = customAspect;
            if (cam == null) cam = GetComponent<Camera>();
            FindPlayerTarget();
            FindNearbyCounter();
            if (target == null) return;

            cam.fieldOfView = GetTargetFOV();
            InitializeRigImmediate();
        }

        private float GetCurrentDistance()
        {
            float baseDist = settings != null ? settings.baseDistance : 9.2f;
            return baseDist * GetAspectMultiplier();
        }

        private Vector3 CalculateCameraOffset(float aspectMult, float distance)
        {
            float pitch = settings != null ? settings.pitchAngle : 50.0f;
            float yaw = settings != null ? settings.yawAngle : -45.0f;

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            return rotation * new Vector3(0f, 0f, -distance);
        }

        private void LateUpdate()
        {
            if (isFocusingOnUnlock) return;

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                FindPlayerTarget();
                if (target == null) return;
            }

            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);

            // 1. Kemiklerden bağımsız, sabit karakter kök pozisyonu + bağlamsal kasa odaklanması
            Vector3 rawTargetPos = target.position + Vector3.up * GetTargetHeight();
            if (!hasInitializedRig)
            {
                InitializeRigImmediate();
            }

            if (nearbyCounter != null && settings != null && settings.interactionFocusWeight > 0.01f)
            {
                float distToCounter = Vector3.Distance(target.position, nearbyCounter.transform.position);
                if (distToCounter < settings.interactionFocusRadius)
                {
                    float factor = 1.0f - (distToCounter / settings.interactionFocusRadius);
                    float weight = factor * settings.interactionFocusWeight;
                    Vector3 counterCenter = nearbyCounter.transform.position + Vector3.up * GetTargetHeight();
                    rawTargetPos = Vector3.Lerp(rawTargetPos, counterCenter, weight);
                }
            }

            float smoothTime = Mathf.Max(0.05f, GetSmoothSpeed());
            smoothedLookTarget = Vector3.SmoothDamp(smoothedLookTarget, rawTargetPos, ref lookTargetVelocity, smoothTime, Mathf.Infinity, dt);

            // 2. Dinamik Mesafe & FOV Uyarlaması
            targetDistance = GetCurrentDistance();
            currentDistance = Mathf.Lerp(currentDistance > 0f ? currentDistance : targetDistance, targetDistance, dt * 8f);

            float fovPunch = CameraJuice.Instance != null ? CameraJuice.Instance.FOVPunchOffset : 0f;
            float targetFOV = GetTargetFOV() + fovPunch;
            if (cam != null && Mathf.Abs(cam.fieldOfView - targetFOV) > 0.02f)
            {
                cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, targetFOV, ref currentFOVVelocity, 0.12f, Mathf.Infinity, dt);
            }

            Vector3 offset = CalculateCameraOffset(GetAspectMultiplier(), currentDistance);
            Vector3 desiredPosition = smoothedLookTarget + offset;

            // 3. Engel / Duvar Kapanmasını Önleme (Occlusion Handling)
            if (settings != null && settings.enableOcclusionHandling)
            {
                Vector3 rayDir = desiredPosition - smoothedLookTarget;
                float rayDist = rayDir.magnitude;
                if (rayDist > 1.2f)
                {
                    Ray ray = new Ray(smoothedLookTarget, rayDir.normalized);
                    if (Physics.SphereCast(ray, settings.occlusionSphereRadius, out RaycastHit hit, rayDist))
                    {
                        if (!hit.collider.isTrigger && !hit.collider.CompareTag("Player") && (target == null || !hit.collider.transform.IsChildOf(target)) && hit.distance > 1.2f)
                        {
                            float safeDist = Mathf.Max(settings.minDistance, hit.distance - 0.2f);
                            desiredPosition = smoothedLookTarget + rayDir.normalized * safeDist;
                        }
                    }
                }
            }

            // 4. Ana Kamera Rig Pozisyonunu SmoothDamp ile hesapla (ShakeOffset buraya KARIŞMAZ)
            baseRigPosition = Vector3.SmoothDamp(baseRigPosition, desiredPosition, ref currentVelocity, smoothTime, Mathf.Infinity, dt);

            Vector3 shakeOffset = (CameraJuice.Instance != null && CameraJuice.Instance.ShakeOffset.sqrMagnitude > 0.0001f)
                ? CameraJuice.Instance.ShakeOffset
                : Vector3.zero;

            transform.position = baseRigPosition + shakeOffset;

            Vector3 lookVector = smoothedLookTarget - baseRigPosition;
            if (lookVector.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(lookVector);
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                smoothedLookTarget = target.position + Vector3.up * GetTargetHeight();
                lookTargetVelocity = Vector3.zero;
            }
        }

        public void FocusOnZoneUnlock(Transform zoneTarget, System.Action onCompleted = null)
        {
            if (zoneTarget == null) return;
            if (focusCoroutine != null)
            {
                StopCoroutine(focusCoroutine);
                isFocusingOnUnlock = false;
            }
            focusCoroutine = StartCoroutine(FocusRoutine(zoneTarget, onCompleted));
        }

        private System.Collections.IEnumerator FocusRoutine(Transform zoneTarget, System.Action onCompleted)
        {
            isFocusingOnUnlock = true;
            Vector3 focusOffset = settings != null ? settings.unlockFocusOffset : new Vector3(6.5f, 11.5f, -6.5f);
            float targetFOV = settings != null ? settings.unlockFocusFOV : 48f;
            float initialFOV = cam != null ? cam.fieldOfView : 42f;

            Vector3 startPos = baseRigPosition;
            Vector3 zonePos = zoneTarget != null ? zoneTarget.position : transform.position;
            Vector3 endPos = zonePos + focusOffset;
            float elapsed = 0f;
            float transition = settings != null ? settings.focusTransitionTime : 0.6f;

            while (elapsed < transition)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / transition);
                if (zoneTarget != null) zonePos = zoneTarget.position;
                endPos = zonePos + focusOffset;
                baseRigPosition = Vector3.Lerp(startPos, endPos, t);
                transform.position = baseRigPosition;
                if (cam != null) cam.fieldOfView = Mathf.Lerp(initialFOV, targetFOV, t);
                Vector3 lookTarget = zonePos + Vector3.up * GetTargetHeight();
                transform.rotation = Quaternion.LookRotation(lookTarget - baseRigPosition);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(settings != null ? settings.focusHoldTime : 1.2f);

            elapsed = 0f;
            startPos = baseRigPosition;
            Transform backTarget = originalTarget != null ? originalTarget : target;

            while (elapsed < transition)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / transition);
                Vector3 playerLook = (backTarget != null ? backTarget.position : Vector3.zero) + Vector3.up * GetTargetHeight();
                Vector3 playerDesiredPos = playerLook + CalculateCameraOffset(GetAspectMultiplier(), GetCurrentDistance());
                baseRigPosition = Vector3.Lerp(startPos, playerDesiredPos, t);
                transform.position = baseRigPosition;
                if (cam != null) cam.fieldOfView = Mathf.Lerp(targetFOV, initialFOV, t);
                transform.rotation = Quaternion.LookRotation(playerLook - baseRigPosition);
                yield return null;
            }

            currentVelocity = Vector3.zero;
            lookTargetVelocity = Vector3.zero;
            isFocusingOnUnlock = false;
            focusCoroutine = null;
            onCompleted?.Invoke();
        }
    }
}

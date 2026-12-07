using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using GardenArcade.Data;

namespace GardenArcade.Player
{
    /// <summary>
    /// Humanoid karakterler için dinamik el tutuş (Grip) ve hasat savurma (Slash) kontrolcüsü.
    /// LateUpdate aşamasında parmak eklemlerini alet sapı etrafında doğal yumruk pozisyonuna büker (Grip),
    /// aletin eldeki pozisyon/açısını dengeler ve biçme anında akıcı, kesintisiz bir yay savurması uygular.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public class HumanoidToolGrip : MonoBehaviour
    {
        [Header("Tutuş Gücü")]
        [Range(0f, 1f)]
        [SerializeField] private float gripWeight = 1.0f;
        [SerializeField] private bool autoCurlFingers = true;

        [Header("Parmak Bükülme Açıları")]
        [SerializeField] private float fingerCurlAngle = 55f;
        [SerializeField] private float thumbCurlAngle = 35f;

        [Header("Savurma Hızı")]
        [SerializeField] private float slashDuration = 0.16f;

        private Transform handR;
        private readonly List<Transform> fingerBones = new List<Transform>();
        private readonly List<Transform> thumbBones = new List<Transform>();

        private Transform activeToolTransform;
        private Quaternion toolBaseLocalRot;
        private Vector3 toolBaseLocalPos;

        private float slashProgress = 0f;
        private bool isSlashing = false;
        private Tween slashTween;

        private void Awake()
        {
            FindHandAndBones();
        }

        private void Start()
        {
            FindHandAndBones();
        }

        public void FindHandAndBones()
        {
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman)
            {
                handR = anim.GetBoneTransform(HumanBodyBones.RightHand);
            }

            if (handR == null)
            {
                handR = FindChildRecursive(transform, "hand_r", "mixamorig:RightHand", "RightHand", "Hand_R");
            }

            if (handR == null) return;

            fingerBones.Clear();
            thumbBones.Clear();

            // Parmak kemiklerini tara ve kaydet
            Transform[] allBones = handR.GetComponentsInChildren<Transform>(true);
            foreach (var b in allBones)
            {
                if (b == handR) continue;
                string n = b.name.ToLowerInvariant();

                if (n.Contains("thumb"))
                {
                    if (n.Contains("01") || n.Contains("02") || n.Contains("03"))
                    {
                        thumbBones.Add(b);
                    }
                }
                else if (n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky"))
                {
                    if (n.Contains("01") || n.Contains("02") || n.Contains("03"))
                    {
                        fingerBones.Add(b);
                    }
                }
            }
        }

        public void SetActiveTool(Transform toolTransform, Vector3 localPos, Quaternion localRot)
        {
            activeToolTransform = toolTransform;
            toolBaseLocalPos = localPos;
            toolBaseLocalRot = localRot;
        }

        /// <summary>
        /// Hasat anında çağrılır: alet yay çizerek biçme hamlesi yapar.
        /// Karakterin bacak hareketini dondurmaz, koşarken dahi kusursuz çalışır.
        /// </summary>
        public void TriggerSlash()
        {
            if (slashTween != null && slashTween.IsActive())
            {
                slashTween.Kill();
            }

            isSlashing = true;
            slashProgress = 0f;

            slashTween = DOTween.To(() => slashProgress, x => slashProgress = x, 1f, slashDuration)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    isSlashing = false;
                    slashProgress = 0f;
                    if (activeToolTransform != null)
                    {
                        activeToolTransform.localRotation = toolBaseLocalRot;
                        activeToolTransform.localPosition = toolBaseLocalPos;
                    }
                });
        }

        private void OnDisable()
        {
            if (slashTween != null && slashTween.IsActive())
            {
                slashTween.Kill();
            }
            isSlashing = false;
            slashProgress = 0f;
            if (activeToolTransform != null)
            {
                activeToolTransform.localRotation = toolBaseLocalRot;
                activeToolTransform.localPosition = toolBaseLocalPos;
            }
        }

        private void LateUpdate()
        {
            if (handR == null) return;

            // 1. Parmakları alet sapı etrafında bükerek gerçekçi yumruk tutuşu sağla
            if (autoCurlFingers && gripWeight > 0.01f)
            {
                ApplyFingerCurl();
            }

            // 2. Savurma anında aletin ve bileğin ileri doğru kesme açısını uygula
            if (isSlashing && activeToolTransform != null)
            {
                ApplySlashMotion();
            }
        }

        private void ApplyFingerCurl()
        {
            float curl = fingerCurlAngle * gripWeight;
            float thumbCurl = thumbCurlAngle * gripWeight;

            // Dört parmağın eklemlerini içe doğru kapat
            for (int i = 0; i < fingerBones.Count; i++)
            {
                Transform fb = fingerBones[i];
                if (fb != null)
                {
                    // Mixamo / Humanoid kemiklerinde parmak bükülme ekseni local Z veya X'tir
                    fb.localRotation *= Quaternion.Euler(0f, 0f, curl * 0.45f);
                }
            }

            // Başparmağı sapı kavrayacak şekilde çapraz kapat
            for (int i = 0; i < thumbBones.Count; i++)
            {
                Transform tb = thumbBones[i];
                if (tb != null)
                {
                    tb.localRotation *= Quaternion.Euler(thumbCurl * 0.35f, 0f, thumbCurl * 0.45f);
                }
            }
        }

        private void ApplySlashMotion()
        {
            // Sinüs eğrisiyle akıcı darbe ve geri dönüş (0 -> 1 -> 0)
            float swing = Mathf.Sin(slashProgress * Mathf.PI);

            // Yay hareketi: Alet öne ve aşağı doğru 45 derece savrulur, sonra orijinal tutuşuna döner
            Quaternion slashOffset = Quaternion.Euler(swing * 45f, -swing * 25f, swing * 15f);
            activeToolTransform.localRotation = toolBaseLocalRot * slashOffset;

            Vector3 posOffset = new Vector3(swing * 0.04f, -swing * 0.02f, swing * 0.08f);
            activeToolTransform.localPosition = toolBaseLocalPos + posOffset;
        }

        private Transform FindChildRecursive(Transform parent, params string[] targets)
        {
            foreach (var t in targets)
            {
                if (parent.name.Equals(t, System.StringComparison.OrdinalIgnoreCase)) return parent;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform f = FindChildRecursive(parent.GetChild(i), targets);
                if (f != null) return f;
            }

            return null;
        }
    }
}

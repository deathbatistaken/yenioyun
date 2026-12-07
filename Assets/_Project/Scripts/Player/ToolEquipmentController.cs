using System.Collections.Generic;
using UnityEngine;
using GardenArcade.Data;
using GardenArcade.Core;
using GardenArcade.Harvesting;

namespace GardenArcade.Player
{
    /// <summary>
    /// Oyuncunun el aletlerini (orak, kürek, balta, tırpan) yöneten,
    /// humanoid el kemiğine bağlayan, satın alma ve kuşanma işlemlerini kaydeden kontrolcü.
    /// </summary>
    public class ToolEquipmentController : MonoBehaviour
    {
        public static ToolEquipmentController Instance { get; private set; }

        public static event System.Action<ToolDefinitionSO> OnToolEquipped;
        public static event System.Action<ToolDefinitionSO> OnToolUnlocked;

        [Header("Tanımlı Aletler (ScriptableObjects)")]
        [SerializeField] private List<ToolDefinitionSO> tools = new List<ToolDefinitionSO>();

        [Header("El Kemik Bağlantısı")]
        [SerializeField] private Transform handSlotOverride;
        private Transform activeHandSlot;
        private GameObject currentEquippedModel;
        private ToolDefinitionSO currentTool;

        private Animator animator;
        private ToolTrimmer trimmer;
        private HarvestSystem harvestSystem;

        public ToolDefinitionSO CurrentTool => currentTool;
        public IReadOnlyList<ToolDefinitionSO> Tools => tools;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }

            animator = ResolveValidAnimator();
            trimmer = GetComponentInChildren<ToolTrimmer>();
            harvestSystem = GetComponent<HarvestSystem>() ?? GetComponentInChildren<HarvestSystem>();

            SetupHandSlot();
        }

        private Animator ResolveValidAnimator()
        {
            Animator[] anims = GetComponentsInChildren<Animator>(true);
            foreach (var a in anims)
            {
                if (a != null && a.isHuman && a.runtimeAnimatorController != null) return a;
            }
            foreach (var a in anims)
            {
                if (a != null && a.avatar != null) return a;
            }
            return GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            // Tanımlı aletleri sırala (orderIndex)
            tools.Sort((a, b) => a.orderIndex.CompareTo(b.orderIndex));

            // İlk temel alet daima açıktır
            if (tools.Count > 0)
            {
                PlayerPrefs.SetInt("Tool_Unlocked_" + tools[0].toolId, 1);
            }

            // Kayıtlı kuşanılmış aleti yükle
            string savedToolId = PlayerPrefs.GetString("EquippedToolId", tools.Count > 0 ? tools[0].toolId : "");
            ToolDefinitionSO toolToEquip = tools.Find(t => t.toolId == savedToolId);
            if (toolToEquip == null && tools.Count > 0) toolToEquip = tools[0];

            if (toolToEquip != null)
            {
                EquipTool(toolToEquip, false);
            }
        }

        public void SetToolsList(List<ToolDefinitionSO> toolDefinitions)
        {
            tools = new List<ToolDefinitionSO>(toolDefinitions);
            tools.Sort((a, b) => a.orderIndex.CompareTo(b.orderIndex));
        }

        private void SetupHandSlot()
        {
            if (handSlotOverride != null)
            {
                activeHandSlot = handSlotOverride;
                return;
            }

            Transform handBone = null;
            if (animator == null) animator = ResolveValidAnimator();

            if (animator != null && animator.isHuman)
            {
                handBone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }

            if (handBone == null)
            {
                handBone = FindChildExact(transform, "hand_r", "mixamorig:RightHand", "mixamorig1:RightHand", "RightHand", "Hand_R", "hand.r");
            }

            // Sahnedeki veya prefab içindeki eski rogue Mower_Tool veya kopya Tool_Equipment_Slot objelerini temizle
            CleanUpOldMowerTools(transform);

            if (handBone != null)
            {
                // Birden fazla Tool_Equipment_Slot biriktiyse temizle, tek temiz soket bırak
                for (int i = handBone.childCount - 1; i >= 0; i--)
                {
                    Transform c = handBone.GetChild(i);
                    if (c.name.Equals("Tool_Equipment_Slot", System.StringComparison.OrdinalIgnoreCase))
                    {
                        SafeDestroy(c.gameObject);
                    }
                }

                GameObject slotObj = new GameObject("Tool_Equipment_Slot");
                slotObj.transform.SetParent(handBone, false);
                slotObj.transform.localPosition = Vector3.zero;
                slotObj.transform.localRotation = Quaternion.identity;
                slotObj.transform.localScale = Vector3.one;
                activeHandSlot = slotObj.transform;
            }
            else
            {
                // Fallback: oyuncu el yüksekliği
                GameObject slotObj = new GameObject("Tool_Equipment_Slot_Root");
                slotObj.transform.SetParent(transform, false);
                slotObj.transform.localPosition = new Vector3(0.28f, 0.85f, 0.22f);
                activeHandSlot = slotObj.transform;
            }
        }

        private void CleanUpOldMowerTools(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                if (child.name.Equals("Mower_Tool", System.StringComparison.OrdinalIgnoreCase) ||
                    child.name.Equals("Tool_Equipment_Slot_Root", System.StringComparison.OrdinalIgnoreCase) ||
                    child.CompareTag("ToolBlade"))
                {
                    SafeDestroy(child.gameObject);
                }
                else
                {
                    CleanUpOldMowerTools(child);
                }
            }
        }

        private Transform FindChildExact(Transform parent, params string[] targetNames)
        {
            foreach (var target in targetNames)
            {
                if (parent.name.Equals(target, System.StringComparison.OrdinalIgnoreCase))
                {
                    return parent;
                }
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildExact(parent.GetChild(i), targetNames);
                if (found != null) return found;
            }

            return null;
        }

        public bool IsToolUnlocked(string toolId)
        {
            if (tools.Count > 0 && tools[0].toolId == toolId) return true;
            return PlayerPrefs.GetInt("Tool_Unlocked_" + toolId, 0) == 1;
        }

        public bool TryBuyTool(ToolDefinitionSO tool)
        {
            if (tool == null) return false;
            if (IsToolUnlocked(tool.toolId))
            {
                EquipTool(tool, true);
                return true;
            }

            if (EconomyManager.Instance != null && EconomyManager.Instance.SpendMoney(tool.unlockCost))
            {
                PlayerPrefs.SetInt("Tool_Unlocked_" + tool.toolId, 1);
                PlayerPrefs.Save();
                OnToolUnlocked?.Invoke(tool);
                EquipTool(tool, true);
                return true;
            }

            return false;
        }

        public void EquipTool(ToolDefinitionSO tool, bool saveToPrefs = true)
        {
            if (tool == null) return;
            currentTool = tool;

            if (activeHandSlot == null) SetupHandSlot();

            // Eski modeli temizle
            if (currentEquippedModel != null)
            {
                SafeDestroy(currentEquippedModel);
                currentEquippedModel = null;
            }

            // Ayrıca eski alet objeleri varsa gizle/kaldır
            if (activeHandSlot != null)
            {
                for (int i = activeHandSlot.childCount - 1; i >= 0; i--)
                {
                    SafeDestroy(activeHandSlot.GetChild(i).gameObject);
                }
            }

            // Yeni modeli instantiate et
            if (tool.modelPrefab != null && activeHandSlot != null)
            {
                currentEquippedModel = Instantiate(tool.modelPrefab, activeHandSlot, false);
                currentEquippedModel.name = $"Equipped_{tool.toolName}";
                currentEquippedModel.transform.localPosition = tool.handOffsetPosition;
                currentEquippedModel.transform.localRotation = Quaternion.Euler(tool.handOffsetRotation);
                currentEquippedModel.transform.localScale = tool.handScale;

                // Modeldeki collider'ları kaldır (oyuncu hareketini engellemesin)
                Collider[] cols = currentEquippedModel.GetComponentsInChildren<Collider>();
                foreach (var c in cols) SafeDestroy(c);
            }

            // ProceduralBodyAnimator ile el aletini senkronize et
            var procAnim = GetComponent<ProceduralBodyAnimator>() ?? GetComponentInChildren<ProceduralBodyAnimator>();
            if (procAnim != null && activeHandSlot != null)
            {
                procAnim.SetRightHandTool(activeHandSlot);
            }

            // HumanoidToolGrip ile parmak tutuşunu ve dinamik hasat savurmasını bağla
            var toolGrip = GetComponent<HumanoidToolGrip>() ?? GetComponentInChildren<HumanoidToolGrip>();
            if (toolGrip == null) toolGrip = gameObject.AddComponent<HumanoidToolGrip>();
            if (currentEquippedModel != null)
            {
                toolGrip.SetActiveTool(currentEquippedModel.transform, tool.handOffsetPosition, Quaternion.Euler(tool.handOffsetRotation));
            }

            // ToolTrimmer ve HarvestSystem mekanik parametrelerini güncelle
            if (trimmer == null) trimmer = GetComponentInChildren<ToolTrimmer>();
            if (trimmer != null)
            {
                trimmer.SetCutRadius(tool.cutRadius);
                trimmer.SetSwingSpeed(tool.swingSpeed);
            }

            if (harvestSystem == null) harvestSystem = GetComponent<HarvestSystem>() ?? GetComponentInChildren<HarvestSystem>();
            if (harvestSystem != null)
            {
                harvestSystem.CutRadius = tool.cutRadius;
            }

            if (PlayerStatsRuntime.Instance != null)
            {
                PlayerStatsRuntime.Instance.SetCurrentTool(tool);
            }

            if (saveToPrefs)
            {
                PlayerPrefs.SetString("EquippedToolId", tool.toolId);
                PlayerPrefs.Save();
            }

            OnToolEquipped?.Invoke(tool);
            Debug.Log($"[ToolEquipment] Alet Kuşanıldı: {tool.toolName} (Radius: {tool.cutRadius}m, Swing: {tool.swingSpeed}s)");
        }



        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}

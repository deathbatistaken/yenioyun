#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using GardenArcade.UI;

namespace GardenArcade.Editor
{
    public static class SceneInspector
    {
        [MenuItem("Tools/Inspect UI Hierarchy")]
        public static void InspectUI()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[Inspector] Canvas not found!");
                return;
            }

            Debug.Log($"[Inspector] Found Canvas: {canvas.name}, renderMode: {canvas.renderMode}, size: {canvas.GetComponent<RectTransform>().rect}");
            
            ShopPanelUI sInclude = Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            ShopPanelUI sExclude = Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Exclude);
            Debug.Log($"[InspectorTest] Shop lookup - IncludeInactive: {(sInclude != null ? sInclude.name : "null")}, ExcludeInactive: {(sExclude != null ? sExclude.name : "null")}");

            PrintHierarchyRecursive(canvas.transform, 0);
        }

        private static void PrintHierarchyRecursive(Transform t, int depth)
        {
            string indent = new string('-', depth * 2);
            RectTransform rt = t.GetComponent<RectTransform>();
            string rectInfo = rt != null ? $"Rect: {rt.rect}, anchoredPos: {rt.anchoredPosition}, sizeDelta: {rt.sizeDelta}" : "No RectTransform";
            bool active = t.gameObject.activeSelf;
            Component[] comps = t.GetComponents<Component>();
            string compList = string.Join(", ", System.Array.ConvertAll(comps, c => c != null ? c.GetType().Name : "null"));
            Debug.Log($"[Inspector] {indent} {t.name} (Active: {active}, Comps: [{compList}]) | {rectInfo}");

            for (int i = 0; i < t.childCount; i++)
            {
                PrintHierarchyRecursive(t.GetChild(i), depth + 1);
            }
        }
    }
}
#endif

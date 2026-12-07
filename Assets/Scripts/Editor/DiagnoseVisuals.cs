#if UNITY_EDITOR
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace GardenArcade.Editor
{
    public static class DiagnoseVisuals
    {
        [MenuItem("GardenGame/🔬 Diagnose Visual Bleach Issue")]
        public static void RunDiagnostic()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainGame.unity", OpenSceneMode.Single);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== DIAGNOSTIC VISUAL BLEACH REPORT ===");

            // 1. Camera
            Camera cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                var uad = cam.GetComponent<UniversalAdditionalCameraData>();
                sb.AppendLine($"[Camera] name={cam.name}, clearFlags={cam.clearFlags}, bg={cam.backgroundColor}, allowHDR={cam.allowHDR}");
                if (uad != null)
                {
                    sb.AppendLine($"  UAD: renderPostProcessing={uad.renderPostProcessing}, volumeLayerMask={uad.volumeLayerMask.value}");
                }
            }

            // 2. Lights
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            sb.AppendLine($"[Lights] Found {lights.Length} lights:");
            foreach (var l in lights)
            {
                sb.AppendLine($"  - Light '{l.name}': type={l.type}, intensity={l.intensity}, color={l.color}, enabled={l.enabled}, activeInHierarchy={l.gameObject.activeInHierarchy}");
            }

            // 3. RenderSettings
            sb.AppendLine($"[RenderSettings] ambientMode={RenderSettings.ambientMode}, skyColor={RenderSettings.ambientSkyColor}, equatorColor={RenderSettings.ambientEquatorColor}, groundColor={RenderSettings.ambientGroundColor}, ambientIntensity={RenderSettings.ambientIntensity}");

            // 4. Volumes
            Volume[] volumes = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include);
            sb.AppendLine($"[Volumes] Found {volumes.Length} volumes:");
            foreach (var v in volumes)
            {
                sb.AppendLine($"  - Volume '{v.name}': isGlobal={v.isGlobal}, weight={v.weight}, profile={(v.sharedProfile != null ? v.sharedProfile.name : "null")}");
                if (v.sharedProfile != null)
                {
                    foreach (var comp in v.sharedProfile.components)
                    {
                        sb.AppendLine($"    * Component: {comp.name} (active: {comp.active})");
                        if (comp is Bloom bloom)
                        {
                            sb.AppendLine($"      Bloom: active={bloom.active}, intensity={bloom.intensity.value}, threshold={bloom.threshold.value}, scatter={bloom.scatter.value}");
                        }
                        if (comp is Tonemapping tone)
                        {
                            sb.AppendLine($"      Tonemapping: active={tone.active}, mode={tone.mode.value}");
                        }
                    }
                }
            }

            // 5. Player Visual Parts
            GameObject player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
            if (player != null)
            {
                sb.AppendLine($"[Player] name={player.name}, pos={player.transform.position}");
                Renderer[] rends = player.GetComponentsInChildren<Renderer>(true);
                sb.AppendLine($"  Found {rends.Length} renderers in Player:");
                foreach (var r in rends)
                {
                    Material m = r.sharedMaterial;
                    if (m != null)
                    {
                        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.color : Color.magenta);
                        sb.AppendLine($"    * '{r.name}': mat='{m.name}', shader='{m.shader.name}', _BaseColor={c}");
                    }
                    else
                    {
                        sb.AppendLine($"    * '{r.name}': mat=NULL");
                    }
                }
            }
            else
            {
                sb.AppendLine("[Player] NOT FOUND!");
            }

            // 6. Ground & Road
            GameObject ground = GameObject.Find("Ground");
            if (ground != null)
            {
                Renderer gr = ground.GetComponent<Renderer>();
                Material gm = gr != null ? gr.sharedMaterial : null;
                sb.AppendLine($"[Ground] mat={(gm != null ? gm.name : "null")}, shader={(gm != null ? gm.shader.name : "null")}, tex={(gm != null && gm.mainTexture != null ? gm.mainTexture.name : "none")}");
            }

            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            foreach (var t in allTransforms)
            {
                GameObject o = t.gameObject;
                if (o.name.Contains("Road") || o.name.Contains("Gravel"))
                {
                    Renderer rr = o.GetComponent<Renderer>();
                    Material rm = rr != null ? rr.sharedMaterial : null;
                    Color rc = rm != null && rm.HasProperty("_BaseColor") ? rm.GetColor("_BaseColor") : Color.white;
                    sb.AppendLine($"[Road] '{o.name}': mat={(rm != null ? rm.name : "null")}, shader={(rm != null ? rm.shader.name : "null")}, _BaseColor={rc}, tex={(rm != null && rm.mainTexture != null ? rm.mainTexture.name : "none")}");
                }
            }

            Debug.Log(sb.ToString());
            System.IO.File.WriteAllText("visual_diagnostic.txt", sb.ToString());
        }
    }
}
#endif

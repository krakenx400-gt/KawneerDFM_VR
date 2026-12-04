#if KAWNEER_READY
using System.Collections;
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Head-locked red "you got hit" vignette and fade-to-black, drawn on a quad in front of the XR camera.</summary>
    public class ScreenFX : MonoBehaviour
    {
        public Material material;          // uses Kawneer/ScreenFX
        public float distance = 0.12f;
        public float size = 0.5f;

        Transform quad;
        Material mat;
        float vignette, fade;
        static readonly int VigId = Shader.PropertyToID("_Vignette");
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        public static ScreenFX Instance { get; private set; }

        void Awake()
        {
            Instance = this;
        }

        void EnsureQuad()
        {
            if (quad != null) return;
            var cam = Camera.main != null ? Camera.main.transform : transform;
            var go = new GameObject("ScreenFX_Quad");
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(0, 0, distance);
            go.transform.localRotation = Quaternion.identity;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshGen.Quad(size, size);
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mat = material != null ? new Material(material) : new Material(Shader.Find("Kawneer/ScreenFX"));
            mr.sharedMaterial = mat;
            quad = go.transform;
            Apply();
        }

        void Start() { EnsureQuad(); }

        void Apply()
        {
            if (mat == null) return;
            mat.SetFloat(VigId, vignette);
            mat.SetFloat(FadeId, fade);
            if (quad != null) quad.gameObject.SetActive(vignette > 0.001f || fade > 0.001f);
        }

        /// <summary>Red pulse on the edges of the view, like taking a hit in a video game.</summary>
        public IEnumerator HitFlash(float duration = 1.4f, int pulses = 2)
        {
            EnsureQuad();
            float t = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                float p = t / duration;
                float wave = Mathf.Abs(Mathf.Sin(p * Mathf.PI * pulses));
                vignette = wave * (1f - 0.35f * p);
                Apply();
                yield return null;
            }
            vignette = 0; Apply();
        }

        public IEnumerator FadeTo(float target, float duration)
        {
            EnsureQuad();
            float start = fade, t = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                fade = Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, t / duration));
                Apply();
                yield return null;
            }
            fade = target; Apply();
        }

        public void SetVignette(float v) { EnsureQuad(); vignette = v; Apply(); }
    }
}

#endif

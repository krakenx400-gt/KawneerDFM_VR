#if KAWNEER_READY
using UnityEngine;
using UnityEngine.UI;

namespace Kawneer.DFM
{
    /// <summary>Glow highlight for one hole on a door (fill + outline ring + soft halo, optional number label and "uncut" plug).</summary>
    public class HoleMarker : MonoBehaviour
    {
        public enum State { Off, PulseBlue, Green, Red, RedFlash, Orange, Hint }

        public HoleDef hole;
        public State state = State.Off;

        public static readonly Color BlueGlow = new Color(0.15f, 0.55f, 1f, 1f);
        public static readonly Color GreenGlow = new Color(0.1f, 1f, 0.35f, 1f);
        public static readonly Color RedGlow = new Color(1f, 0.12f, 0.1f, 1f);
        public static readonly Color OrangeGlow = new Color(1f, 0.6f, 0.1f, 1f);

        Renderer fill, ring, halo;
        Material fillMat, ringMat, haloMat;
        GameObject plug;
        Transform label;
        Text labelText;
        float stateTime;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        public static HoleMarker Create(Transform doorRoot, HoleDef h, bool withPlug, bool withLabel)
        {
            var go = new GameObject("HoleMarker_" + h.index);
            go.transform.SetParent(doorRoot, false);
            Vector3 axis = h.axis.normalized;
            Vector3 up = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
            go.transform.localPosition = h.position + axis * 0.0006f;
            go.transform.localRotation = Quaternion.LookRotation(-axis, up);   // meshes face local -Z == hole axis
            var m = go.AddComponent<HoleMarker>();
            m.hole = h;
            m.Build(withPlug, withLabel);
            m.SetState(State.Off);
            return m;
        }

        void Build(bool withPlug, bool withLabel)
        {
            var assets = KawneerAssets.Instance;
            Material baseAlpha = assets != null && assets.glowAlpha != null ? assets.glowAlpha : new Material(Shader.Find("Kawneer/Glow"));
            Material baseAdd = assets != null && assets.glowAdditive != null ? assets.glowAdditive : baseAlpha;

            fillMat = new Material(baseAlpha);
            ringMat = new Material(baseAlpha);
            haloMat = new Material(baseAdd);

            fill = MakePart("Fill", MeshGen.Stadium(hole.width * 1.02f, hole.length * 1.02f), fillMat, 0f);
            ring = MakePart("Ring", MeshGen.StadiumRing(hole.width * 1.05f, hole.length * 1.05f, Mathf.Max(0.0025f, hole.width * 0.25f)), ringMat, 0.0002f);
            float hs = Mathf.Max(0.07f, Mathf.Max(hole.width, hole.length) * 3.2f);
            halo = MakePart("Halo", MeshGen.Quad(hs, hs), haloMat, 0.0004f);

            if (withPlug)
            {
                var pm = assets != null ? assets.plugMaterial : null;
                plug = new GameObject("UncutPlug");
                plug.transform.SetParent(transform, false);
                plug.transform.localPosition = new Vector3(0, 0, -0.0002f);
                plug.AddComponent<MeshFilter>().sharedMesh = MeshGen.Stadium(hole.width * 1.08f, hole.length * 1.08f);
                var r = plug.AddComponent<MeshRenderer>();
                r.sharedMaterial = pm;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            if (withLabel)
            {
                var lgo = new GameObject("NumberLabel");
                lgo.transform.SetParent(transform.parent, false);
                Vector3 axis = hole.axis.normalized;
                Vector3 side = Mathf.Abs(axis.y) > 0.9f ? new Vector3(0, 0.07f, -0.03f)
                                                        : new Vector3(Mathf.Sign(hole.position.x) * 0.075f, 0, -0.02f);
                lgo.transform.localPosition = hole.position + side;
                label = lgo.transform;
                labelText = UIFactory.CreateWorldLabel("Label", label, hole.index.ToString(), 90, Color.white, new Vector2(120, 120), 0.0005f,
                    assets != null ? assets.roundedSprite : null, new Color(0.08f, 0.35f, 0.85f, 0.95f));
                label.gameObject.SetActive(false);
            }
        }

        Renderer MakePart(string name, Mesh mesh, Material mat, float lift)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 0, -lift);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        public void SetPlugVisible(bool on) { if (plug != null) plug.SetActive(on); }
        public void SetLabelVisible(bool on) { if (label != null) label.gameObject.SetActive(on); }

        public void SetState(State s)
        {
            state = s;
            stateTime = 0;
            bool on = s != State.Off;
            if (fill) fill.enabled = on;
            if (ring) ring.enabled = on;
            if (halo) halo.enabled = on;
            if (label != null && labelText != null)
            {
                var bg = label.GetComponentInChildren<Image>();
                if (bg != null) bg.color = s == State.Green ? new Color(0.1f, 0.6f, 0.25f, 0.95f) : s == State.Red || s == State.RedFlash ? new Color(0.75f, 0.12f, 0.1f, 0.95f) : new Color(0.08f, 0.35f, 0.85f, 0.95f);
            }
            UpdateVisual();
        }

        void Update()
        {
            if (state == State.Off) return;
            stateTime += Time.deltaTime;
            UpdateVisual();
            if (label != null && label.gameObject.activeSelf && Camera.main != null)
            {
                Vector3 toCam = label.position - Camera.main.transform.position;
                if (toCam.sqrMagnitude > 1e-4f) label.rotation = Quaternion.LookRotation(toCam, Vector3.up);
            }
        }

        void UpdateVisual()
        {
            Color c; float intensity = 1f, haloScale = 1f, fillAlpha = 0.9f;
            float t = stateTime;
            switch (state)
            {
                case State.PulseBlue:
                    c = BlueGlow;
                    float p = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f * 1.1f);
                    intensity = 0.8f + 0.9f * p; haloScale = 0.8f + 0.5f * p; fillAlpha = 0.55f + 0.4f * p;
                    break;
                case State.Green: c = GreenGlow; intensity = 1.3f; haloScale = 0.9f; break;
                case State.Red: c = RedGlow; intensity = 1.4f; break;
                case State.RedFlash:
                    c = RedGlow;
                    float f = (Mathf.Repeat(t, 0.3f) < 0.15f) ? 1f : 0.15f;
                    intensity = 0.4f + 1.6f * f; haloScale = 0.8f + 0.6f * f; fillAlpha = 0.3f + 0.65f * f;
                    break;
                case State.Orange:
                    c = OrangeGlow; float q = 0.5f + 0.5f * Mathf.Sin(t * 12f); intensity = 1f + 0.6f * q; break;
                case State.Hint: c = new Color(0.6f, 0.8f, 1f, 1f); intensity = 0.6f; haloScale = 0.6f; fillAlpha = 0.35f; break;
                default: return;
            }
            SetMat(fillMat, new Color(c.r, c.g, c.b, fillAlpha), intensity);
            SetMat(ringMat, new Color(c.r, c.g, c.b, 1f), intensity * 1.2f);
            SetMat(haloMat, new Color(c.r, c.g, c.b, 0.9f), intensity * 0.9f);
            if (halo) halo.transform.localScale = Vector3.one * haloScale;
        }

        static void SetMat(Material m, Color c, float intensity)
        {
            if (m == null) return;
            m.SetColor(ColorId, c);
            m.SetFloat(IntensityId, intensity);
        }
    }
}

#endif

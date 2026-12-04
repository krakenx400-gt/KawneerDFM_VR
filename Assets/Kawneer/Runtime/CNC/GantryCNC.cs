#if KAWNEER_READY
using System.Collections;
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>3-axis gantry CNC: bridge moves along machine X, carriage along machine Z, ram (spindle) along machine Y.
    /// The spindle always points straight down - that is the whole point of the lesson.</summary>
    public class GantryCNC : MonoBehaviour
    {
        [Header("Moving parts (children of this transform, axis-aligned)")]
        public Transform bridge;      // moves in local X
        public Transform carriage;    // child of bridge, moves in local Z
        public Transform ram;         // child of carriage, moves in local Y
        public Transform toolTip;     // child of ram, at the very end of the cutter
        public Transform spindleRotor;

        [Header("Travel limits for the TOOL TIP in machine-local coordinates")]
        public Vector2 xLimits = new Vector2(-1.7f, 1.7f);
        public Vector2 zLimits = new Vector2(-0.9f, 0.9f);
        public Vector2 yLimits = new Vector2(0.86f, 1.35f);

        [Header("Feedback")]
        public AudioSource spindleAudio;  // looping spindle / servo sound (3D)
        public AudioSource cutAudio;      // looping cutting sound (3D)
        public AudioSource alarmAudio;    // one-shot
        public ParticleSystem chips;
        public LineRenderer laser;        // shows the spindle axis: always vertical
        public Renderer lampGreen, lampYellow, lampRed;
        public Light workLight;

        public float rapidSpeed = 0.55f;  // m/s (sped up for the demo)
        public bool SpindleOn { get; private set; }
        public bool Cutting { get; private set; }

        float rpm;
        float targetSpindleVolume;
        Vector3 home;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            home = TipLocal();
            SetLamp(lampYellow, true, new Color(1f, 0.8f, 0.1f));
            SetLamp(lampGreen, false, new Color(0.1f, 1f, 0.2f));
            SetLamp(lampRed, false, new Color(1f, 0.1f, 0.1f));
            if (laser != null) laser.enabled = false;
            if (chips != null) { var em = chips.emission; em.enabled = false; }
        }

        public Vector3 TipLocal() => transform.InverseTransformPoint(toolTip.position);
        public Vector3 HomeLocal => home;

        /// <summary>Instantly place the tool tip at a machine-local position (clamped to travel).</summary>
        public void SetTipLocal(Vector3 target)
        {
            target.x = Mathf.Clamp(target.x, xLimits.x, xLimits.y);
            target.z = Mathf.Clamp(target.z, zLimits.x, zLimits.y);
            target.y = Mathf.Clamp(target.y, yLimits.x, yLimits.y);
            Vector3 d = target - TipLocal();
            bridge.localPosition += new Vector3(d.x, 0, 0);
            carriage.localPosition += new Vector3(0, 0, d.z);
            ram.localPosition += new Vector3(0, d.y, 0);
        }

        public IEnumerator MoveTipWorld(Vector3 world, float speed) => MoveTipLocal(transform.InverseTransformPoint(world), speed);

        public IEnumerator MoveTipLocal(Vector3 target, float speed)
        {
            Vector3 start = TipLocal();
            float dist = Vector3.Distance(start, target);
            if (dist < 1e-5f) yield break;
            float dur = dist / Mathf.Max(0.001f, speed);
            float t = 0;
            while (t < dur)
            {
                t += Time.deltaTime;
                // gentle accel/decel like a real servo
                float s = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / dur));
                SetTipLocal(Vector3.Lerp(start, target, s));
                yield return null;
            }
            SetTipLocal(target);
        }

        public IEnumerator GoHome(float speed = -1)
        {
            if (speed <= 0) speed = rapidSpeed;
            Vector3 cur = TipLocal();
            yield return MoveTipLocal(new Vector3(cur.x, home.y, cur.z), speed);
            yield return MoveTipLocal(home, speed);
        }

        public void SetSpindle(bool on)
        {
            SpindleOn = on;
            targetSpindleVolume = on ? 0.55f : 0f;
            if (on && spindleAudio != null && !spindleAudio.isPlaying) { spindleAudio.volume = 0f; spindleAudio.Play(); }
            SetLamp(lampGreen, on, new Color(0.1f, 1f, 0.2f));
            SetLamp(lampYellow, !on, new Color(1f, 0.8f, 0.1f));
            if (laser != null) laser.enabled = on;
            if (workLight != null) workLight.enabled = on;
        }

        public void SetCutting(bool on)
        {
            Cutting = on;
            if (cutAudio != null)
            {
                if (on && !cutAudio.isPlaying) cutAudio.Play();
                if (!on && cutAudio.isPlaying) cutAudio.Stop();
            }
            if (chips != null) { var em = chips.emission; em.enabled = on; }
        }

        public void Alarm(bool on)
        {
            SetLamp(lampRed, on, new Color(1f, 0.1f, 0.1f));
            if (on && alarmAudio != null) alarmAudio.Play();
        }

        void Update()
        {
            float wantRpm = SpindleOn ? 2400f : 0f;
            rpm = Mathf.MoveTowards(rpm, wantRpm, 1800f * Time.deltaTime);
            if (spindleRotor != null) spindleRotor.Rotate(0, rpm * 6f * Time.deltaTime, 0, Space.Self);

            if (spindleAudio != null)
            {
                float vol = targetSpindleVolume * (Cutting ? 1.15f : 1f);
                spindleAudio.volume = Mathf.MoveTowards(spindleAudio.volume, vol, Time.deltaTime * 0.8f);
                spindleAudio.pitch = 0.55f + 0.45f * (rpm / 2400f) - (Cutting ? 0.04f : 0f);
                if (!SpindleOn && spindleAudio.volume <= 0.001f && spindleAudio.isPlaying) spindleAudio.Stop();
            }

            if (laser != null && laser.enabled && toolTip != null)
            {
                Vector3 a = toolTip.position;
                Vector3 b = new Vector3(a.x, transform.TransformPoint(new Vector3(0, yLimits.x - 0.01f, 0)).y, a.z);
                laser.positionCount = 2;
                laser.SetPosition(0, a);
                laser.SetPosition(1, b);
            }
        }

        static void SetLamp(Renderer r, bool on, Color c)
        {
            if (r == null) return;
            var m = r.material;   // instance
            m.SetColor(ColorId, on ? c : c * 0.18f);
            if (m.HasProperty(EmissionId))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor(EmissionId, on ? c * 2.2f : Color.black);
            }
        }
    }
}

#endif

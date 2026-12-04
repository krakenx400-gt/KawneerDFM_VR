#if KAWNEER_READY
using UnityEditor;
using UnityEngine;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Builds a stylised large-format 3-axis gantry CNC router/mill out of primitives.
    /// Machine frame: X = long axis (bridge travel), Z = across (carriage travel), Y = up (spindle travel).
    /// Bed top is at y = 0.85 m; the bed is 3.6 m x 1.9 m so the full 2.4 m door fits.</summary>
    public static class KawneerCNCBuilder
    {
        public const float BedTop = 0.85f;
        public const float ParallelHeight = 0.03f;          // door sits on 30 mm parallels
        public const float RamX = -0.36f;                    // tool is this far in -X from the bridge center
        public const float TipBelowRam = 0.415f;             // tool tip below the ram pivot
        public const float HomeTipY = 1.25f;

        public static Material paint, accent, dark, steel, tslot, rubber, lampG, lampY, lampR, screenGlow, aluminum;

        static void Mats()
        {
            paint = KawneerAssetFactory.LitMat("CNC_Paint", new Color(0.86f, 0.87f, 0.88f), 0.1f, 0.55f);
            accent = KawneerAssetFactory.LitMat("CNC_Accent", new Color(0.95f, 0.45f, 0.08f), 0.1f, 0.6f);
            dark = KawneerAssetFactory.LitMat("CNC_Dark", new Color(0.12f, 0.13f, 0.14f), 0.3f, 0.45f);
            steel = KawneerAssetFactory.LitMat("CNC_Steel", new Color(0.62f, 0.64f, 0.66f), 0.75f, 0.7f);
            tslot = KawneerAssetFactory.LitMat("CNC_TSlot", new Color(0.05f, 0.05f, 0.06f), 0.2f, 0.3f);
            rubber = KawneerAssetFactory.LitMat("CNC_Rubber", new Color(0.03f, 0.03f, 0.03f), 0f, 0.2f);
            lampG = KawneerAssetFactory.LitMat("CNC_LampGreen", new Color(0.1f, 0.6f, 0.15f), 0f, 0.8f, Color.black);
            lampY = KawneerAssetFactory.LitMat("CNC_LampYellow", new Color(0.7f, 0.55f, 0.05f), 0f, 0.8f, Color.black);
            lampR = KawneerAssetFactory.LitMat("CNC_LampRed", new Color(0.6f, 0.08f, 0.06f), 0f, 0.8f, Color.black);
            screenGlow = KawneerAssetFactory.LitMat("CNC_ScreenGlow", new Color(0.05f, 0.2f, 0.35f), 0f, 0.9f, new Color(0.1f, 0.5f, 0.9f) * 0.8f);
        }

        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material m, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>Cylinder along local Y (or rotated with 'euler').</summary>
        public static GameObject Cyl(string name, Transform parent, Vector3 localPos, float diameter, float height, Material m, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        public static GantryCNC Build(Transform parent, Vector3 position, Material glowLaser, Material chipsMat)
        {
            Mats();
            var root = new GameObject("CNC_Gantry_3Axis").transform;
            root.SetParent(parent, false);
            root.position = position;

            // ---------------- base frame + bed (static)
            var frame = new GameObject("Frame").transform; frame.SetParent(root, false);
            foreach (float z in new[] { -1.10f, 1.10f })
            {
                Box("SideBeam", frame, new Vector3(0, 0.70f, z), new Vector3(4.2f, 0.24f, 0.22f), paint);
                Box("AccentStripe", frame, new Vector3(0, 0.70f, z + Mathf.Sign(z) * 0.112f), new Vector3(4.0f, 0.05f, 0.005f), accent);
                Box("LinearRail", frame, new Vector3(0, 0.84f, z), new Vector3(4.1f, 0.035f, 0.045f), steel);
                Box("GearRack", frame, new Vector3(0, 0.83f, z + Mathf.Sign(z) * 0.06f), new Vector3(4.1f, 0.03f, 0.015f), dark);
                foreach (float x in new[] { -1.95f, 0f, 1.95f })
                {
                    Box("Leg", frame, new Vector3(x, 0.30f, z), new Vector3(0.18f, 0.60f, 0.18f), paint);
                    Box("Foot", frame, new Vector3(x, 0.02f, z), new Vector3(0.26f, 0.04f, 0.26f), rubber);
                }
            }
            foreach (float x in new[] { -2.05f, 2.05f })
                Box("EndBeam", frame, new Vector3(x, 0.70f, 0), new Vector3(0.18f, 0.22f, 2.4f), paint);
            for (int i = -3; i <= 3; i++)
                Box("BedSupport", frame, new Vector3(i * 0.55f, 0.74f, 0), new Vector3(0.08f, 0.10f, 2.0f), dark);
            Box("BedPlate", frame, new Vector3(0, BedTop - 0.03f, 0), new Vector3(3.6f, 0.06f, 1.9f), steel, true);
            for (int i = 0; i < 9; i++)
                Box("TSlot", frame, new Vector3(0, BedTop + 0.0005f, -0.8f + i * 0.2f), new Vector3(3.58f, 0.002f, 0.018f), tslot);

            // ---------------- moving bridge (X)
            var bridge = new GameObject("Bridge_X").transform; bridge.SetParent(root, false);
            bridge.localPosition = new Vector3(-1.2f, 0, 0);
            foreach (float z in new[] { -1.10f, 1.10f })
            {
                Box("Upright", bridge, new Vector3(0, 1.275f, z), new Vector3(0.30f, 0.85f, 0.14f), paint);
                Box("UprightAccent", bridge, new Vector3(-0.151f, 1.275f, z), new Vector3(0.004f, 0.6f, 0.08f), accent);
                Box("BearingBlock", bridge, new Vector3(0, 0.88f, z), new Vector3(0.34f, 0.07f, 0.12f), dark);
                Box("X_Servo", bridge, new Vector3(0.05f, 1.0f, z + Mathf.Sign(z) * 0.14f), new Vector3(0.13f, 0.13f, 0.16f), dark);
            }
            Box("CrossBeam", bridge, new Vector3(0, 1.62f, 0), new Vector3(0.28f, 0.32f, 2.50f), paint);
            Box("CrossBeamAccent", bridge, new Vector3(0.141f, 1.62f, 0), new Vector3(0.004f, 0.06f, 2.3f), accent);
            Box("Z_RailTop", bridge, new Vector3(-0.155f, 1.72f, 0), new Vector3(0.03f, 0.03f, 2.4f), steel);
            Box("Z_RailBottom", bridge, new Vector3(-0.155f, 1.52f, 0), new Vector3(0.03f, 0.03f, 2.4f), steel);
            Box("DragChain", bridge, new Vector3(0, 1.815f, 0), new Vector3(0.09f, 0.07f, 2.3f), rubber);
            Box("Y_Servo", bridge, new Vector3(0, 1.62f, 1.33f), new Vector3(0.16f, 0.16f, 0.18f), dark);

            // ---------------- carriage (Z across the bridge)
            var carriage = new GameObject("Carriage_Z").transform; carriage.SetParent(bridge, false);
            carriage.localPosition = Vector3.zero;
            Box("CarriagePlate", carriage, new Vector3(-0.19f, 1.62f, 0), new Vector3(0.05f, 0.42f, 0.34f), steel);
            Box("CarriageBody", carriage, new Vector3(-0.27f, 1.62f, 0), new Vector3(0.12f, 0.40f, 0.30f), paint);
            Box("CarriageAccent", carriage, new Vector3(-0.331f, 1.62f, 0), new Vector3(0.004f, 0.3f, 0.06f), accent);

            // ---------------- ram + spindle (vertical, Y). Pivot so that tool tip = pivot - TipBelowRam
            var ram = new GameObject("Ram_Y").transform; ram.SetParent(carriage, false);
            ram.localPosition = new Vector3(RamX, HomeTipY + TipBelowRam, 0);
            Box("RamBox", ram, new Vector3(0, 0.375f, 0), new Vector3(0.14f, 0.75f, 0.14f), paint);
            Box("Z_Servo", ram, new Vector3(0, 0.83f, 0), new Vector3(0.12f, 0.16f, 0.12f), dark);
            Box("RamAccent", ram, new Vector3(-0.071f, 0.5f, 0), new Vector3(0.004f, 0.4f, 0.05f), accent);
            Cyl("SpindleMotor", ram, new Vector3(0, -0.13f, 0), 0.16f, 0.26f, dark);
            Cyl("SpindleFins", ram, new Vector3(0, -0.05f, 0), 0.172f, 0.06f, steel);
            Cyl("SpindleNose", ram, new Vector3(0, -0.29f, 0), 0.08f, 0.06f, steel);
            Cyl("LED_Ring", ram, new Vector3(0, -0.262f, 0), 0.12f, 0.008f, screenGlow);
            var rotor = new GameObject("SpindleRotor").transform; rotor.SetParent(ram, false);
            rotor.localPosition = new Vector3(0, -0.32f, 0);
            Cyl("ColletNut", rotor, new Vector3(0, -0.015f, 0), 0.045f, 0.03f, steel);
            Cyl("ToolShank", rotor, new Vector3(0, -0.045f, 0), 0.008f, 0.03f, steel);
            Cyl("ToolFlutes", rotor, new Vector3(0, -0.0775f, 0), 0.0065f, 0.035f, KawneerAssetFactory.LitMat("CNC_Carbide", new Color(0.35f, 0.36f, 0.4f), 0.9f, 0.85f));
            Box("FluteMark", rotor, new Vector3(0.0033f, -0.0775f, 0), new Vector3(0.001f, 0.034f, 0.0015f), accent);
            var tip = new GameObject("ToolTip").transform; tip.SetParent(rotor, false);
            tip.localPosition = new Vector3(0, -0.095f, 0);

            var work = new GameObject("WorkLight").AddComponent<Light>();
            work.transform.SetParent(ram, false);
            work.transform.localPosition = new Vector3(0, -0.27f, 0);
            work.transform.localRotation = Quaternion.Euler(90, 0, 0);
            work.type = LightType.Spot; work.range = 1.4f; work.spotAngle = 70; work.intensity = 2.5f;
            work.color = new Color(0.85f, 0.93f, 1f); work.shadows = LightShadows.None; work.enabled = false;

            // ---------------- status light tower + control cabinet
            var tower = new GameObject("StatusTower").transform; tower.SetParent(root, false);
            tower.localPosition = new Vector3(2.05f, 0.82f, 1.05f);   // back-right corner: never blocks the screen
            Cyl("Post", tower, new Vector3(0, 0.25f, 0), 0.03f, 0.5f, dark);
            var r = Cyl("LampRed", tower, new Vector3(0, 0.75f, 0), 0.07f, 0.07f, lampR).GetComponent<Renderer>();
            var y = Cyl("LampYellow", tower, new Vector3(0, 0.67f, 0), 0.07f, 0.07f, lampY).GetComponent<Renderer>();
            var g = Cyl("LampGreen", tower, new Vector3(0, 0.59f, 0), 0.07f, 0.07f, lampG).GetComponent<Renderer>();
            Cyl("Cap", tower, new Vector3(0, 0.80f, 0), 0.072f, 0.02f, dark);

            var cab = new GameObject("ControlCabinet").transform; cab.SetParent(root, false);
            cab.localPosition = new Vector3(-2.55f, 0, -1.25f);
            cab.localRotation = Quaternion.Euler(0, 20, 0);
            Box("Cabinet", cab, new Vector3(0, 0.9f, 0), new Vector3(0.6f, 1.8f, 0.45f), paint, true);
            Box("CabinetDoorLine", cab, new Vector3(0, 0.9f, -0.226f), new Vector3(0.005f, 1.7f, 0.004f), dark);
            Box("HMI", cab, new Vector3(0, 1.45f, -0.228f), new Vector3(0.36f, 0.24f, 0.01f), screenGlow);
            Cyl("E-Stop", cab, new Vector3(0.18f, 1.18f, -0.235f), 0.06f, 0.03f, lampR, new Vector3(90, 0, 0));
            Cyl("StartBtn", cab, new Vector3(-0.18f, 1.18f, -0.235f), 0.045f, 0.02f, lampG, new Vector3(90, 0, 0));

            // ---------------- component
            var cnc = root.gameObject.AddComponent<GantryCNC>();
            cnc.bridge = bridge; cnc.carriage = carriage; cnc.ram = ram; cnc.toolTip = tip; cnc.spindleRotor = rotor;
            cnc.lampGreen = g; cnc.lampYellow = y; cnc.lampRed = r; cnc.workLight = work;
            cnc.yLimits = new Vector2(BedTop + 0.01f, 1.40f);

            // audio on the spindle
            cnc.spindleAudio = MakeAudio(ram.gameObject, KawneerAssetFactory.Clip("cnc_spindle_loop.wav"), true, 0.0f);
            cnc.cutAudio = MakeAudio(rotor.gameObject, KawneerAssetFactory.Clip("cnc_cutting_loop.wav"), true, 0.55f);
            cnc.alarmAudio = MakeAudio(tower.gameObject, KawneerAssetFactory.Clip("cnc_alarm.wav"), false, 0.6f);

            // laser showing the spindle axis
            var laserGo = new GameObject("SpindleAxisLaser");
            laserGo.transform.SetParent(root, false);
            var lr = laserGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = 2; lr.widthMultiplier = 0.0035f;
            lr.sharedMaterial = glowLaser; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false; lr.enabled = false;
            cnc.laser = lr;

            // chips
            var chipsGo = new GameObject("Chips");
            chipsGo.transform.SetParent(tip, false);
            chipsGo.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = chipsGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.002f, 0.006f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.86f, 0.9f), new Color(0.6f, 0.62f, 0.66f));
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.playOnAwake = true;
            var em = ps.emission; em.rateOverTime = 140f; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 65f; sh.radius = 0.004f;
            var pr = chipsGo.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = chipsMat; pr.renderMode = ParticleSystemRenderMode.Billboard;
            cnc.chips = ps;

            return cnc;
        }

        static AudioSource MakeAudio(GameObject go, AudioClip clip, bool loop, float volume)
        {
            var a = go.AddComponent<AudioSource>();
            a.clip = clip; a.loop = loop; a.playOnAwake = false; a.volume = volume;
            a.spatialBlend = 1f; a.minDistance = 1.5f; a.maxDistance = 25f; a.rolloffMode = AudioRolloffMode.Linear;
            a.dopplerLevel = 0f;
            return a;
        }

        /// <summary>Simple yellow safety rail along the sides and back of the machine (front left open for the user).</summary>
        public static void SafetyRail(Transform root)
        {
            var yel = KawneerAssetFactory.LitMat("Safety_Yellow", new Color(0.95f, 0.78f, 0.05f), 0.1f, 0.5f);
            var rail = new GameObject("SafetyRail").transform; rail.SetParent(root, false);
            // back
            for (float x = -2.4f; x <= 2.41f; x += 1.2f) Cyl("Post", rail, new Vector3(x, 0.5f, 1.65f), 0.05f, 1.0f, yel);
            Cyl("RailBack", rail, new Vector3(0, 0.95f, 1.65f), 0.04f, 4.8f, yel, new Vector3(0, 0, 90));
            Cyl("RailBackLow", rail, new Vector3(0, 0.5f, 1.65f), 0.035f, 4.8f, yel, new Vector3(0, 0, 90));
            // sides
            foreach (float x in new[] { -2.4f, 2.4f })
            {
                Cyl("PostFront", rail, new Vector3(x, 0.5f, -0.6f), 0.05f, 1.0f, yel);
                Cyl("RailSide", rail, new Vector3(x, 0.95f, 0.525f), 0.04f, 2.25f, yel, new Vector3(90, 0, 0));
                Cyl("RailSideLow", rail, new Vector3(x, 0.5f, 0.525f), 0.035f, 2.25f, yel, new Vector3(90, 0, 0));
            }
        }
    }
}
#endif

#if KAWNEER_READY
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Builds the whole training scene: factory hall, Zone 1 (gantry CNC + door lying flat + instruction screen),
    /// Zone 2 (life-size upright door + quiz screens), XR rig, managers. Re-run any time from Kawneer > Rebuild Scene.</summary>
    public static class KawneerSceneBuilder
    {
        // World layout (meters)
        public static readonly Vector3 MachineCenter = new Vector3(-3.5f, 0f, 6.2f);
        public static readonly Vector3 QuizDoorBase = new Vector3(5.5f, 0f, 6.6f);

        public static void BuildScene()
        {
            KawneerSetup.EnsureFolder("Assets/Kawneer/Scenes");
            KawneerSetup.EnsureFolder(KawneerAssetFactory.Gen);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------------------------------------------------------- shared assets
            var rounded = KawneerAssetFactory.RoundedSprite();
            var radial = KawneerAssetFactory.RadialTexture();
            var glowAlpha = KawneerAssetFactory.GlowMat("Glow_Alpha", new Color(0.2f, 0.6f, 1f, 0.9f), 1f, false);
            var glowAdd = KawneerAssetFactory.GlowMat("Glow_Additive", new Color(0.2f, 0.6f, 1f, 0.9f), 1f, true, radial);
            var laserMat = KawneerAssetFactory.GlowMat("Glow_Laser", new Color(0.2f, 1f, 0.35f, 0.85f), 1.2f, false);
            var padRing = KawneerAssetFactory.GlowMat("Glow_PadRing", new Color(0.15f, 0.75f, 1f, 0.9f), 1.1f, false);
            var aluminum = KawneerAssetFactory.LitMat("Door_Aluminum_Anodized", new Color(0.80f, 0.81f, 0.83f), 0.55f, 0.5f);
            var trim = KawneerAssetFactory.LitMat("Door_Trim_Polymer", new Color(0.13f, 0.13f, 0.14f), 0.05f, 0.35f);
            var standMat = KawneerAssetFactory.LitMat("Stand_DarkSteel", new Color(0.2f, 0.21f, 0.23f), 0.6f, 0.45f);
            var padMat = KawneerAssetFactory.LitMat("Pad_Base", new Color(0.08f, 0.1f, 0.13f), 0.2f, 0.6f);
            var chips = KawneerAssetFactory.ParticleMat("Chips_Aluminum", new Color(0.85f, 0.87f, 0.9f, 1f));
            var fxMat = KawneerAssetFactory.ScreenFXMat();
            var doorMeshes = KawneerAssetFactory.DoorMeshes();

            // ---------------------------------------------------------------- managers
            var managers = new GameObject("--- Managers ---").transform;
            var assets = managers.gameObject.AddComponent<KawneerAssets>();
            assets.glowAlpha = glowAlpha; assets.glowAdditive = glowAdd; assets.plugMaterial = aluminum;
            assets.screenFX = fxMat; assets.roundedSprite = rounded;

            var sound = managers.gameObject.AddComponent<SoundBank>();
            sound.source = managers.gameObject.AddComponent<AudioSource>();
            sound.source.playOnAwake = false; sound.source.spatialBlend = 0f;
            sound.click = KawneerAssetFactory.Clip("ui_click.wav");
            sound.correct = KawneerAssetFactory.Clip("correct_pling.wav");
            sound.success = KawneerAssetFactory.Clip("ding_success.wav");
            sound.wrong = KawneerAssetFactory.Clip("donk_wrong.wav");
            sound.whoosh = KawneerAssetFactory.Clip("teleport_whoosh.wav");
            sound.intro = KawneerAssetFactory.Clip("intro_chime.wav");

            // ---------------------------------------------------------------- environment + light
            var world = new GameObject("--- World ---").transform;
            KawneerEnvironmentBuilder.Build(world);
            SetupLighting(world);

            // ---------------------------------------------------------------- ZONE 1: CNC
            var zone1 = new GameObject("Zone1_CNC").transform; zone1.SetParent(world, false);
            var cnc = KawneerCNCBuilder.Build(zone1, MachineCenter, laserMat, chips);
            KawneerCNCBuilder.SafetyRail(cnc.transform);

            float faceY = KawneerCNCBuilder.BedTop + KawneerCNCBuilder.ParallelHeight + DoorHoleData.DoorDepth;
            var door1 = CreateDoor("Door_LyingFlat_FaceUp", zone1, doorMeshes, aluminum, trim,
                new Vector3(MachineCenter.x - DoorHoleData.DoorHeight * 0.5f, faceY, MachineCenter.z),
                Quaternion.LookRotation(Vector3.down, Vector3.right), true);
            // parallels + clamps holding the door on the bed
            foreach (float dx in new[] { -1.0f, -0.35f, 0.35f, 1.0f })
                foreach (float dz in new[] { -0.45f, 0.45f })
                    KawneerCNCBuilder.Box("Parallel", zone1, new Vector3(MachineCenter.x + dx, KawneerCNCBuilder.BedTop + KawneerCNCBuilder.ParallelHeight * 0.5f, MachineCenter.z + dz),
                        new Vector3(0.07f, KawneerCNCBuilder.ParallelHeight, 0.07f), KawneerCNCBuilder.steel);
            foreach (float dx in new[] { -0.8f, 0.8f })
                foreach (float s in new[] { -1f, 1f })
                {
                    float z = MachineCenter.z + s * (DoorHoleData.DoorWidth * 0.5f + 0.025f);
                    KawneerCNCBuilder.Box("ClampBody", zone1, new Vector3(MachineCenter.x + dx, faceY - 0.01f, z), new Vector3(0.05f, 0.05f, 0.05f), KawneerCNCBuilder.accent);
                    KawneerCNCBuilder.Box("ClampArm", zone1, new Vector3(MachineCenter.x + dx, faceY + 0.012f, z - s * 0.03f), new Vector3(0.03f, 0.012f, 0.09f), KawneerCNCBuilder.dark);
                }

            var anchor1 = CreateAnchor("Zone1_TeleportPad", zone1, new Vector3(MachineCenter.x + 0.2f, 0, MachineCenter.z - 2.6f), 18f, padMat, padRing, "ZONE 1  -  CNC MILL", rounded);
            var area1 = anchor1.gameObject.AddComponent<ZoneArea>();
            area1.shape = ZoneArea.Shape.Circle; area1.radius = 0.9f;

            Vector3 eye1 = anchor1.position + Vector3.up * 1.6f;
            var screen1Pos = new Vector3(MachineCenter.x + 2.0f, 1.55f, MachineCenter.z - 1.0f);
            var screen1 = CreateScreenOnStand("Zone1_InstructionScreen", zone1, screen1Pos, eye1, new Vector2(1400, 900), 0.001f, rounded, standMat);

            var capCanvas = UIFactory.CreateWorldLabel("MachineCaption", zone1, "", 110, new Color(1f, 0.93f, 0.6f), new Vector2(2400, 200), 0.001f, rounded, new Color(0.04f, 0.05f, 0.07f, 0.85f));
            var capRoot = capCanvas.canvas.transform;
            capRoot.position = new Vector3(MachineCenter.x, 2.55f, MachineCenter.z - 1.0f);
            capRoot.rotation = FaceAway(capRoot.position, eye1);

            var plate = UIFactory.CreateWorldLabel("MachineNamePlate", cnc.transform, "3-AXIS GANTRY CNC  |  SPINDLE: VERTICAL ONLY", 46, Color.white, new Vector2(1500, 90), 0.001f, rounded, new Color(0.9f, 0.42f, 0.06f, 1f));
            plate.canvas.transform.localPosition = new Vector3(0, 0.70f, -1.215f);
            plate.canvas.transform.localRotation = Quaternion.identity;

            var mill = zone1.gameObject.AddComponent<MillDemo>();
            mill.cnc = cnc; mill.door = door1; mill.screen = screen1; mill.machineCaption = capCanvas;

            var z1Light = new GameObject("Zone1_Light").AddComponent<Light>();
            z1Light.transform.SetParent(zone1, false);
            z1Light.transform.position = MachineCenter + new Vector3(0, 3.6f, -1.2f);
            z1Light.type = LightType.Point; z1Light.range = 7f; z1Light.intensity = 1.6f; z1Light.color = new Color(1f, 0.97f, 0.92f);

            // ---------------------------------------------------------------- ZONE 2: QUIZ
            var zone2 = new GameObject("Zone2_Quiz").transform; zone2.SetParent(world, false);
            const float plinth = 0.03f;
            KawneerCNCBuilder.Box("Plinth", zone2, QuizDoorBase + new Vector3(0, plinth * 0.5f, 0.03f), new Vector3(1.5f, plinth, 0.55f), standMat);
            foreach (float s in new[] { -1f, 1f })
            {
                float x = QuizDoorBase.x + s * (DoorHoleData.DoorWidth * 0.5f + 0.03f);
                KawneerCNCBuilder.Box("StandPost", zone2, new Vector3(x, 0.65f, QuizDoorBase.z + 0.05f), new Vector3(0.05f, 1.3f, 0.06f), standMat);
                KawneerCNCBuilder.Box("StandFoot", zone2, new Vector3(x, 0.02f + plinth, QuizDoorBase.z + 0.05f), new Vector3(0.07f, 0.04f, 0.5f), standMat);
                KawneerCNCBuilder.Box("StandBrace", zone2, new Vector3(x, 0.35f, QuizDoorBase.z + 0.2f), new Vector3(0.03f, 0.03f, 0.42f), standMat).transform.localRotation = Quaternion.Euler(-50, 0, 0);
            }
            var door2 = CreateDoor("Door_Upright_FaceFront", zone2, doorMeshes, aluminum, trim,
                QuizDoorBase + new Vector3(0, plinth, 0), Quaternion.identity, false);

            var anchor2 = CreateAnchor("Zone2_TeleportPad", zone2, QuizDoorBase + new Vector3(0, 0, -1.6f), 0f, padMat, padRing, "ZONE 2  -  DFM TEST", rounded);
            var area2 = anchor2.gameObject.AddComponent<ZoneArea>();
            var doorCenter = new GameObject("QuizDoor_BaseCenter").transform; doorCenter.SetParent(zone2, false);
            doorCenter.position = QuizDoorBase;
            area2.shape = ZoneArea.Shape.FrontHalfCircle; area2.center = doorCenter;
            area2.radius = 2.4f; area2.minFrontDistance = 0.28f; area2.frontDirection = Vector3.back;
            // visible boundary line on the floor (half circle)
            CreateBoundaryArc(zone2, QuizDoorBase, 2.4f, 0.28f, padRing);

            Vector3 eye2 = anchor2.position + Vector3.up * 1.6f;
            var screen2Holder = Holder("Zone2_QuizScreen", zone2, QuizDoorBase + new Vector3(0, 1.45f, 1.5f), Quaternion.identity);
            var screen2 = UIFactory.CreateInfoScreen("Zone2_QuizScreen_BehindDoor", screen2Holder, new Vector2(1100, 760), rounded, 0.001f);
            CreateStand(zone2, screen2Holder.position, 0.76f * 0.5f, standMat);

            var lecternBase = QuizDoorBase + new Vector3(1.1f, 0, -1.05f);
            var lecternPos = lecternBase + new Vector3(0, 1.12f, 0);
            var lecternHolder = Holder("Zone2_AnswerLectern_Panel", zone2, lecternPos, FaceAway(lecternPos, eye2) * Quaternion.Euler(30, 0, 0));
            var lectern = UIFactory.CreateInfoScreen("Zone2_AnswerLectern", lecternHolder, new Vector2(1100, 760), rounded, 0.00055f);
            KawneerCNCBuilder.Cyl("LecternPole", zone2, lecternBase + new Vector3(0, 0.5f, 0.03f), 0.06f, 1.0f, standMat);
            KawneerCNCBuilder.Cyl("LecternBase", zone2, lecternBase + new Vector3(0, 0.01f, 0.03f), 0.4f, 0.02f, standMat);

            var quiz = zone2.gameObject.AddComponent<QuizController>();
            quiz.door = door2; quiz.screen = screen2; quiz.lectern = lectern;

            var z2Light = new GameObject("Zone2_Light").AddComponent<Light>();
            z2Light.transform.SetParent(zone2, false);
            z2Light.transform.position = QuizDoorBase + new Vector3(0.3f, 2.9f, -1.3f);
            z2Light.type = LightType.Point; z2Light.range = 6f; z2Light.intensity = 1.5f; z2Light.color = new Color(1f, 0.98f, 0.95f);

            // ---------------------------------------------------------------- XR rig
            var xr = new GameObject("--- XR ---").transform;
            var rig = KawneerRigBuilder.Build(xr, anchor1.position, anchor1.rotation, out Camera cam);
            KawneerRigBuilder.BuildEventSystem(xr);
            KawneerRigBuilder.AddSimulator(xr);
            var boundary = rig.AddComponent<ZoneBoundary>();
            boundary.head = cam != null ? cam.transform : null;
            boundary.currentArea = area1;
            var tele = rig.AddComponent<RigTeleporter>();
            tele.rigRoot = rig.transform; tele.head = cam != null ? cam.transform : null;
            tele.whoosh = rig.AddComponent<AudioSource>();
            tele.whoosh.clip = sound.whoosh; tele.whoosh.playOnAwake = false; tele.whoosh.spatialBlend = 0f; tele.whoosh.volume = 0.7f;
            var fx = rig.AddComponent<ScreenFX>();
            fx.material = fxMat;

            foreach (var c in new[] { screen1.canvas, screen2.canvas, lectern.canvas }) c.worldCamera = cam;

            // ---------------------------------------------------------------- flow
            var flow = managers.gameObject.AddComponent<GameFlow>();
            flow.zone1Anchor = anchor1; flow.zone1Screen = screen1; flow.millDemo = mill;
            flow.zone2Anchor = anchor2; flow.quiz = quiz; flow.teleporter = tele;
            var dbg = managers.gameObject.AddComponent<DebugKeyboard>();
            dbg.flow = flow; dbg.rigRoot = rig.transform;

            // preview text so the scene looks right in the editor before pressing Play
            screen1.Show("Welcome", "Hello, welcome to our project\n<size=78><b>Kawneer DFM Training</b></size>\n\nDesigned by\n<b>Alex Lin, Caleb Messer, and Shiho Nakamura</b>", "Start", null);
            screen2.Show("DFM Quiz", "Finish the CNC demo first.");
            lectern.Show("DFM Quiz", "Finish the CNC demo first.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, KawneerSetup.ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(KawneerSetup.ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Kawneer] Scene built: " + KawneerSetup.ScenePath +
                      "\n  Door size (m): " + doorMeshes[0].bounds.size.ToString("F4") +
                      "\n  Zone 1 door face height: " + faceY.ToString("F3") + " m;  Zone 2 door top: " + (plinth + DoorHoleData.DoorHeight).ToString("F3") + " m");
        }

        // ---------------------------------------------------------------- helpers
        static Quaternion FaceAway(Vector3 from, Vector3 viewer)
        {
            Vector3 d = from - viewer; d.y = 0;
            if (d.sqrMagnitude < 1e-6f) d = Vector3.forward;
            return Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        /// <summary>Empty parent that carries the world position/rotation; the canvas sits at its local origin.</summary>
        static Transform Holder(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var h = new GameObject(name).transform;
            h.SetParent(parent, false);
            h.SetPositionAndRotation(pos, rot);
            return h;
        }

        static DoorHoles CreateDoor(string name, Transform parent, Mesh[] meshes, Material alu, Material trim, Vector3 pos, Quaternion rot, bool zone1)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            for (int i = 0; i < meshes.Length; i++)
            {
                var part = new GameObject(i == 0 ? "Aluminum_Extrusions" : "Glazing_Beads_Gaskets");
                part.transform.SetParent(root.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                var r = part.AddComponent<MeshRenderer>();
                r.sharedMaterial = i == 0 ? alu : trim;
            }
            var holes = root.AddComponent<DoorHoles>();
            holes.createPlugs = zone1;
            holes.createLabels = !zone1;
            return holes;
        }

        static Transform CreateAnchor(string name, Transform parent, Vector3 pos, float yaw, Material baseMat, Material ringMat, string label, Sprite rounded)
        {
            var a = new GameObject(name).transform;
            a.SetParent(parent, false);
            a.position = pos;
            a.rotation = Quaternion.Euler(0, yaw, 0);
            KawneerCNCBuilder.Cyl("PadBase", a, new Vector3(0, 0.005f, 0), 1.3f, 0.01f, baseMat);
            var ring = new GameObject("PadRing");
            ring.transform.SetParent(a, false);
            ring.transform.localPosition = new Vector3(0, 0.012f, 0);
            ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
            ring.AddComponent<MeshFilter>().sharedMesh = SaveMesh(MeshGen.StadiumRing(1.2f, 1.2f, 0.035f, 48), "PadRing");
            ring.AddComponent<MeshRenderer>().sharedMaterial = ringMat;
            var txt = UIFactory.CreateWorldLabel("PadLabel", a, label, 70, new Color(0.75f, 0.92f, 1f), new Vector2(1000, 110), 0.001f, null, null);
            var t = txt.canvas.transform;
            t.localPosition = new Vector3(0, 0.015f, 0.85f);
            t.localRotation = Quaternion.Euler(90, 0, 0);
            return a;
        }

        static void CreateBoundaryArc(Transform parent, Vector3 center, float radius, float minFront, Material mat)
        {
            var go = new GameObject("Zone2_BoundaryArc");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.widthMultiplier = 0.03f; lr.sharedMaterial = mat;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            const int n = 64;
            float a0 = Mathf.Asin(Mathf.Clamp01(minFront / radius));
            lr.positionCount = n + 1;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(Mathf.PI + a0, 2 * Mathf.PI - a0, i / (float)n);
                lr.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, 0.01f, Mathf.Sin(a) * radius));
            }
        }

        static InfoScreen CreateScreenOnStand(string name, Transform parent, Vector3 pos, Vector3 viewer, Vector2 px, float scale, Sprite rounded, Material standMat)
        {
            var holder = Holder(name + "_Holder", parent, pos, FaceAway(pos, viewer));
            var s = UIFactory.CreateInfoScreen(name, holder, px, rounded, scale);
            CreateStand(parent, pos, px.y * scale * 0.5f, standMat);
            return s;
        }

        static void CreateStand(Transform parent, Vector3 screenCenter, float halfHeight, Material m)
        {
            float bottom = screenCenter.y - halfHeight;
            var basePos = new Vector3(screenCenter.x, 0, screenCenter.z);
            KawneerCNCBuilder.Cyl("ScreenPole", parent, basePos + new Vector3(0, bottom * 0.5f + 0.02f, 0), 0.07f, bottom + 0.06f, m);
            KawneerCNCBuilder.Cyl("ScreenBase", parent, basePos + new Vector3(0, 0.015f, 0), 0.55f, 0.03f, m);
        }

        static Mesh SaveMesh(Mesh m, string name)
        {
            string path = KawneerAssetFactory.Gen + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void SetupLighting(Transform parent)
        {
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.transform.SetParent(parent, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            sun.intensity = 1.05f;
            sun.color = new Color(1f, 0.97f, 0.92f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.80f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.62f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.36f, 0.36f);
            RenderSettings.fog = false;
            var sky = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }
    }
}
#endif

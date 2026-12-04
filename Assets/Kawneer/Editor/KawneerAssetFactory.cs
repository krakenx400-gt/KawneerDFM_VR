#if KAWNEER_READY
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Creates/loads the generated assets: materials, door meshes (from the STEP conversion), UI sprite, glow textures.</summary>
    public static class KawneerAssetFactory
    {
        public const string Gen = "Assets/Kawneer/Generated";
        public const string MatDir = Gen + "/Materials";
        public const string DoorBytes = "Assets/Kawneer/CAD/door_mesh.bytes";
        public const string AudioDir = "Assets/Kawneer/Audio";

        static Shader lit;
        static Shader Lit
        {
            get
            {
                if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) lit = Shader.Find("Standard");
                return lit;
            }
        }

        // ---------------------------------------------------------------- materials
        public static Material LitMat(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            KawneerSetup.EnsureFolder(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Lit) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Lit;
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material GlowMat(string name, Color color, float intensity, bool additive, Texture tex = null, bool alwaysOnTop = false)
        {
            KawneerSetup.EnsureFolder(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var shader = Shader.Find("Kawneer/Glow");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_Color", color);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZTest", alwaysOnTop ? (float)CompareFunction.Always : (float)CompareFunction.LessEqual);
            if (tex != null) m.SetTexture("_MainTex", tex);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material ScreenFXMat()
        {
            string path = MatDir + "/ScreenFX.mat";
            var shader = Shader.Find("Kawneer/ScreenFX");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = "ScreenFX" }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_VigColor", new Color(0.9f, 0.02f, 0.02f, 1f));
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material ParticleMat(string name, Color c)
        {
            string path = MatDir + "/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- textures / sprites
        public static Texture2D SavePNG(Texture2D tex, string path, bool sprite, Vector4 border)
        {
            KawneerSetup.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = !sprite;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            if (sprite)
            {
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = border;
                imp.spritePixelsPerUnit = 100;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(s);
            }
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Sprite RoundedSprite()
        {
            string path = Gen + "/UI_RoundedRect.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;
            const int S = 128, R = 40;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(R - d + 0.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            SavePNG(tex, path, true, new Vector4(R + 2, R + 2, R + 2, R + 2));
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Texture2D RadialTexture()
        {
            string path = Gen + "/RadialGlow.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            return SavePNG(MeshGen.RadialTexture(128, 2.0f), path, false, Vector4.zero);
        }

        public static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + file);

        // ---------------------------------------------------------------- door meshes
        /// <summary>Reads the converted STEP mesh (meters, door-local frame) and returns [aluminum, trim] meshes saved as assets.</summary>
        public static Mesh[] DoorMeshes()
        {
            string aluPath = Gen + "/Door_Aluminum.asset", trimPath = Gen + "/Door_Trim.asset";
            var alu = AssetDatabase.LoadAssetAtPath<Mesh>(aluPath);
            var trim = AssetDatabase.LoadAssetAtPath<Mesh>(trimPath);
            if (alu != null && trim != null) return new[] { alu, trim };

            var bytes = File.ReadAllBytes(DoorBytes);
            var aV = new List<Vector3>(); var aN = new List<Vector3>(); var aT = new List<int>();
            var tV = new List<Vector3>(); var tN = new List<Vector3>(); var tT = new List<int>();
            using (var br = new BinaryReader(new MemoryStream(bytes)))
            {
                var magic = new string(br.ReadChars(4));
                if (magic != "KDM1") throw new IOException("door_mesh.bytes: bad header " + magic);
                int parts = br.ReadInt32();
                for (int p = 0; p < parts; p++)
                {
                    int nl = br.ReadInt32(); br.ReadBytes(nl);
                    bool extrusion = br.ReadByte() == 1;
                    int nv = br.ReadInt32(), nt = br.ReadInt32();
                    var V = extrusion ? aV : tV; var N = extrusion ? aN : tN; var T = extrusion ? aT : tT;
                    int off = V.Count;
                    for (int i = 0; i < nv; i++) V.Add(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
                    for (int i = 0; i < nv; i++) N.Add(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
                    for (int i = 0; i < nt * 3; i++) T.Add(off + (int)br.ReadUInt32());
                }
            }
            KawneerSetup.EnsureFolder(Gen);
            alu = BuildMesh("Door_Aluminum", aV, aN, aT);
            trim = BuildMesh("Door_Trim", tV, tN, tT);
            AssetDatabase.CreateAsset(alu, aluPath);
            AssetDatabase.CreateAsset(trim, trimPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kawneer] Door mesh: " + alu.bounds.size.ToString("F4") + " m (expected 1.1827 x 2.4019 x 0.0572)");
            return new[] { alu, trim };
        }

        static Mesh BuildMesh(string name, List<Vector3> v, List<Vector3> n, List<int> t)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            bool goodNormals = true;
            foreach (var nn in n) if (nn.sqrMagnitude < 0.5f) { goodNormals = false; break; }
            m.SetTriangles(t, 0);
            if (goodNormals) m.SetNormals(n); else m.RecalculateNormals();
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }
    }
}
#endif

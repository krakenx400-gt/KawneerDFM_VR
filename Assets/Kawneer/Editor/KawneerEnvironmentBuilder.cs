#if KAWNEER_READY
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Lays out a factory hall from the professor's XFactory assets (floor, walls, ceiling, lamps, racks, pallets...).
    /// Everything is placed by its renderer bounds so it works no matter where each prefab's pivot is.
    /// Falls back to simple primitives if an XFactory prefab is missing.</summary>
    public static class KawneerEnvironmentBuilder
    {
        public const float MinX = -15f, MaxX = 15f, MinZ = -5f, MaxZ = 15f;
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        public static GameObject FindPrefab(string name)
        {
            if (cache.TryGetValue(name, out var p) && p != null) return p;
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/XFactory" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                {
                    p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    cache[name] = p;
                    return p;
                }
            }
            return null;
        }

        public static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Instantiate prefab, rotate by yaw, then move it so its bounds are centered at (x,z) and its bottom (or top) is at y.</summary>
        public static GameObject Place(string prefab, Transform parent, float x, float z, float yaw, float y = 0f, bool alignTop = false)
        {
            var pf = FindPrefab(prefab);
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var b = WorldBounds(go);
            var off = new Vector3(x - b.center.x, (alignTop ? y - b.max.y : y - b.min.y), z - b.center.z);
            go.transform.position += off;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;   // Quest: keep realtime lights to a minimum
            return go;
        }

        /// <summary>XFactory walls are single-sided: rotate a wall 180 degrees if its visible side faces away from the room.</summary>
        static GameObject FaceInward(GameObject go, Vector3 roomCenter)
        {
            if (go == null) return null;
            Vector3 sum = Vector3.zero;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (m == null) continue;
                var v = m.vertices; var t = m.triangles;
                var tr = mf.transform;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 a = tr.TransformPoint(v[t[i]]), b = tr.TransformPoint(v[t[i + 1]]), c = tr.TransformPoint(v[t[i + 2]]);
                    sum += Vector3.Cross(b - a, c - a);   // area-weighted world normal
                }
            }
            var bounds = WorldBounds(go);
            Vector3 toCenter = roomCenter - bounds.center; toCenter.y = 0;
            Vector3 n = sum; n.y = 0;
            if (n.sqrMagnitude > 1e-8f && Vector3.Dot(n, toCenter) < 0)
                go.transform.RotateAround(bounds.center, Vector3.up, 180f);
            return go;
        }

        /// <summary>Flip a single-sided panel upside down (around X) if its visible side does not face 'up'.</summary>
        static GameObject FaceUp(GameObject go)
        {
            if (go == null) return null;
            Vector3 sum = Vector3.zero;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (m == null) continue;
                var v = m.vertices; var t = m.triangles; var tr = mf.transform;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 a = tr.TransformPoint(v[t[i]]), b = tr.TransformPoint(v[t[i + 1]]), c = tr.TransformPoint(v[t[i + 2]]);
                    sum += Vector3.Cross(b - a, c - a);
                }
            }
            if (sum.y < 0)
            {
                var b0 = WorldBounds(go);
                go.transform.RotateAround(b0.center, Vector3.right, 180f);
            }
            return go;
        }

        static void NoShadows(GameObject go)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void Build(Transform root)
        {
            cache.Clear();
            var env = new GameObject("Environment_XFactory").transform;
            env.SetParent(root, false);

            // ---------------- floor
            bool haveFloor = false;
            var probe = Place("Floor_01_10m_Prefab_01", env, 0, 0, 0);
            if (probe != null)
            {
                var b = WorldBounds(probe);
                float sx = Mathf.Max(1f, b.size.x), sz = Mathf.Max(1f, b.size.z);
                Object.DestroyImmediate(probe);
                for (float x = MinX + sx / 2; x < MaxX; x += sx)
                    for (float z = MinZ + sz / 2; z < MaxZ; z += sz)
                    {
                        var t = Place("Floor_01_10m_Prefab_01", env, x, z, 0, 0f, true);
                        if (t != null) { t.isStatic = true; t.name = "Floor"; }
                    }
                haveFloor = true;
            }
            if (!haveFloor)
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.name = "Floor"; floor.transform.SetParent(env, false);
                floor.transform.position = new Vector3((MinX + MaxX) / 2, 0, (MinZ + MaxZ) / 2);
                floor.transform.localScale = new Vector3((MaxX - MinX) / 10f, 1, (MaxZ - MinZ) / 10f);
                floor.GetComponent<Renderer>().sharedMaterial = KawneerAssetFactory.LitMat("Floor_Concrete", new Color(0.45f, 0.46f, 0.47f), 0f, 0.35f);
            }
            // walk-on collider (the rig never falls through)
            var col = new GameObject("FloorCollider").AddComponent<BoxCollider>();
            col.transform.SetParent(env, false);
            col.center = new Vector3(0, -0.05f, 5); col.size = new Vector3(60, 0.1f, 60);

            // ---------------- walls + ceiling
            float wallH = 7f;
            Vector3 room = new Vector3((MinX + MaxX) / 2, 0, (MinZ + MaxZ) / 2);
            var wprobe = Place("Wall_01_10m_Prefab_01", env, 0, 0, 0);
            if (wprobe != null)
            {
                var b = WorldBounds(wprobe);
                bool alongX = b.size.x >= b.size.z;
                float len = alongX ? b.size.x : b.size.z;
                float thick = alongX ? b.size.z : b.size.x;
                wallH = b.size.y;
                Object.DestroyImmediate(wprobe);
                float yawX = alongX ? 0 : 90;      // yaw that makes the wall run along world X
                float yawZ = yawX + 90;
                // two rows of the same solid wall panel on every side => ~10 m tall hall, no open doorway
                for (int row = 0; row < 2; row++)
                {
                    float y0 = row * wallH;
                    for (float x = MinX + len / 2; x < MaxX; x += len)
                    {
                        NoShadows(FaceInward(Place("Wall_01_10m_Prefab_01", env, x, MaxZ + thick / 2, yawX, y0), room));
                        NoShadows(FaceInward(Place("Wall_01_10m_Prefab_01", env, x, MinZ - thick / 2, yawX + 180, y0), room));
                    }
                    for (float z = MinZ + len / 2; z < MaxZ; z += len)
                    {
                        NoShadows(FaceInward(Place("Wall_01_10m_Prefab_01", env, MinX - thick / 2, z, yawZ, y0), room));
                        NoShadows(FaceInward(Place("Wall_01_10m_Prefab_01", env, MaxX + thick / 2, z, yawZ + 180, y0), room));
                    }
                }
                wallH *= 2f;
            }
            else
            {
                var wm = KawneerAssetFactory.LitMat("Wall_Fallback", new Color(0.7f, 0.72f, 0.74f), 0f, 0.2f);
                KawneerCNCBuilder.Box("WallN", env, new Vector3(0, wallH / 2, MaxZ), new Vector3(MaxX - MinX, wallH, 0.2f), wm);
                KawneerCNCBuilder.Box("WallS", env, new Vector3(0, wallH / 2, MinZ), new Vector3(MaxX - MinX, wallH, 0.2f), wm);
                KawneerCNCBuilder.Box("WallW", env, new Vector3(MinX, wallH / 2, 5), new Vector3(0.2f, wallH, MaxZ - MinZ), wm);
                KawneerCNCBuilder.Box("WallE", env, new Vector3(MaxX, wallH / 2, 5), new Vector3(0.2f, wallH, MaxZ - MinZ), wm);
            }

            var cprobe = Place("Ceiling_01_10m_Prefab_01", env, 0, 0, 0);
            if (cprobe != null)
            {
                var b = WorldBounds(cprobe);
                float sx = Mathf.Max(1f, b.size.x), sz = Mathf.Max(1f, b.size.z);
                Object.DestroyImmediate(cprobe);
                for (float x = MinX + sx / 2; x < MaxX; x += sx)
                    for (float z = MinZ + sz / 2; z < MaxZ; z += sz)
                        NoShadows(Place("Ceiling_01_10m_Prefab_01", env, x, z, 0, wallH));

                // Roof: the same panels flipped to face up, sitting just above the ceiling, so the hall is closed from outside too
                var roof = new GameObject("Roof").transform; roof.SetParent(env, false);
                float roofY = wallH + Mathf.Max(0.05f, b.size.y) + 0.02f;
                for (float x = MinX + sx / 2; x < MaxX; x += sx)
                    for (float z = MinZ + sz / 2; z < MaxZ; z += sz)
                    {
                        var r = FaceUp(Place("Ceiling_01_10m_Prefab_01", roof, x, z, 0, roofY));
                        if (r == null) continue;
                        var rb = WorldBounds(r);
                        r.transform.position += new Vector3(x - rb.center.x, roofY - rb.min.y, z - rb.center.z);
                        r.name = "RoofPanel";
                        NoShadows(r);
                    }
                // roof edge trim over the walls
                var trimMat = KawneerAssetFactory.LitMat("Roof_Trim", new Color(0.55f, 0.57f, 0.6f), 0.4f, 0.4f);
                float ry = roofY + 0.15f;
                KawneerCNCBuilder.Box("RoofTrimN", roof, new Vector3(room.x, ry, MaxZ + 0.3f), new Vector3(MaxX - MinX + 1.2f, 0.3f, 0.6f), trimMat);
                KawneerCNCBuilder.Box("RoofTrimS", roof, new Vector3(room.x, ry, MinZ - 0.3f), new Vector3(MaxX - MinX + 1.2f, 0.3f, 0.6f), trimMat);
                KawneerCNCBuilder.Box("RoofTrimW", roof, new Vector3(MinX - 0.3f, ry, room.z), new Vector3(0.6f, 0.3f, MaxZ - MinZ + 1.2f), trimMat);
                KawneerCNCBuilder.Box("RoofTrimE", roof, new Vector3(MaxX + 0.3f, ry, room.z), new Vector3(0.6f, 0.3f, MaxZ - MinZ + 1.2f), trimMat);
                foreach (var rr in roof.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // lamp rows under the ceiling
            foreach (float x in new[] { -8f, 0f, 8f })
            {
                var lamp = Place("Lamp_Beam_01_20m_Prefab_01", env, x, 5f, 0f, wallH - 0.05f, true);
                if (lamp != null)
                {
                    var lb = WorldBounds(lamp);
                    if (lb.size.x > lb.size.z) { Object.DestroyImmediate(lamp); lamp = Place("Lamp_Beam_01_20m_Prefab_01", env, x, 5f, 90f, wallH - 0.05f, true); }
                    NoShadows(lamp);
                }
            }

            // ceiling lights (real lights; the XFactory lamp models are only decoration)
            var lights = new GameObject("CeilingLights").transform; lights.SetParent(env, false);
            foreach (float x in new[] { -7.5f, 7.5f })
                foreach (float z in new[] { 1.5f, 10f })
                {
                    var l = new GameObject("CeilingLight").AddComponent<Light>();
                    l.transform.SetParent(lights, false);
                    l.transform.position = new Vector3(x, wallH - 2.5f, z);
                    l.type = LightType.Point; l.range = 16f; l.intensity = 3.2f;
                    l.color = new Color(1f, 0.97f, 0.9f); l.shadows = LightShadows.None;
                }

            // columns and beams
            foreach (float x in new[] { -10f, 10f })
                foreach (float z in new[] { 0f, 10f })
                {
                    var pole = Place("Pole_01_Prefab_01", env, x, z, 0);
                    if (pole != null)
                    {
                        var pb = WorldBounds(pole);
                        if (pb.size.y > 0.1f) pole.transform.localScale = new Vector3(1f, wallH / pb.size.y, 1f);
                        pb = WorldBounds(pole);
                        pole.transform.position += new Vector3(0, -pb.min.y, 0);
                        pole.isStatic = true;
                    }
                }

            // ---------------- props (kept away from the two training zones: x -6..8, z 2..10)
            BuildRackRow(env);
            Place("Pallet_01a_Prefab_01", env, -12.5f, 3f, 10);
            Place("Box_01a_Stack_Prefab_01", env, -12.5f, 3f, 10, 0.15f);
            Place("Pallet_01a_Prefab_01", env, -12.6f, 5.6f, -5);
            Place("Box_Long_01a_Stack_Prefab_01", env, -12.6f, 5.6f, -5, 0.15f);
            Place("Pallet_01a_Prefab_01", env, -12.4f, 8.2f, 3);
            Place("Pallet_Truck_01a_Prefab_01", env, -10.4f, 10.5f, 35);
            Place("Barrel_01a_Prefab_01", env, 13.2f, 1.2f, 0);
            Place("Barrel_01a_Prefab_01", env, 13.8f, 1.9f, 40);
            Place("Barrel_01a_Prefab_01", env, 13.1f, 2.6f, 80);
            Place("Cable_Drum_01a_Prefab_01", env, 12.8f, 10.5f, 20);
            Place("Pallet_01a_Prefab_01", env, 12.6f, 6.5f, 0);
            Place("Box_01a_Stack_Prefab_01", env, 12.6f, 6.5f, 0, 0.15f);
            Place("Fire_Closet_01_Prefab_01", env, -9.4f, 0.4f, 90);
            Place("Fire_Extinguisher_01_Prefab_01", env, -9.6f, 1.4f, 90);
            Place("Fire_Extinguisher_01_Prefab_01", env, 9.6f, 1.4f, -90);

            // floor stripes: walkway between the zones
            foreach (float x in new[] { -7f, 9.5f })
            {
                var s = Place("Decal_Stripe_02_10m_Prefab_01", env, x, 6f, 90f, 0.002f);
                if (s != null) { var sb = WorldBounds(s); if (sb.size.x > sb.size.z) { Object.DestroyImmediate(s); Place("Decal_Stripe_02_10m_Prefab_01", env, x, 6f, 0f, 0.002f); } }
            }
            Place("Decal_Warning_02_Prefab_01", env, -3.5f, 9.3f, 0, 0.002f);

            // ambience
            var amb = new GameObject("FactoryAmbience").AddComponent<AudioSource>();
            amb.transform.SetParent(env, false);
            amb.clip = FindClip("ambiance");
            amb.loop = true; amb.playOnAwake = true; amb.volume = 0.18f; amb.spatialBlend = 0f;
        }

        // ------------------------------------------------------------------ back-wall rack row, stocked with props
        static readonly string[] PalletLoads =
        {
            "Box_01a_Prefab_01", "Box_01a_Prefab_02", "Box_Large_01a_Prefab_01", "Box_Large_01a_Prefab_02",
            "Box_Small_01a_Stack_Prefab_01", "Box_01b_Stack_Prefab_01", "Box_01a_Stack_Prefab_01",
            "Box_Long_01a_Prefab_01", "Box_Long_02a_Prefab_01", "Bag_01a_Stack_Prefab_01",
        };
        static readonly string[] FloorItems =
        {
            "Barrel_01a_Prefab_01", "Barrel_01a_Prefab_02", "Beer_Keg_01a_Prefab_01", "Cable_Drum_01b_Prefab_01",
            "Bag_01a_Prefab_01", "Bag_02a_Prefab_01", "Box_Small_01a_Prefab_01",
        };

        static void BuildRackRow(Transform env)
        {
            var row = new GameObject("BackWall_Racks").transform; row.SetParent(env, false);
            var probe = Place("Rack_01a_Prefab_01", row, 0, 0, 0);
            if (probe == null) return;
            var pb = WorldBounds(probe);
            float yaw = pb.size.z > pb.size.x ? 90f : 0f;
            Object.DestroyImmediate(probe);
            probe = Place("Rack_01a_Prefab_01", row, 0, 0, yaw);
            pb = WorldBounds(probe);
            float w = pb.size.x, d = pb.size.z;
            Object.DestroyImmediate(probe);

            float z = MaxZ - d / 2f - 0.35f;
            var racks = new System.Collections.Generic.List<GameObject>();
            for (float x = MinX + 0.6f + w / 2f; x + w / 2f <= MaxX - 0.6f; x += w + 0.05f)
            {
                var r = Place("Rack_01a_Prefab_01", row, x, z, yaw);
                if (r != null) { r.isStatic = true; racks.Add(r); }
            }

            // temporary colliders so we can find the shelf/beam heights by raycasting
            var temp = new System.Collections.Generic.List<Component>();
            foreach (var r in racks)
                foreach (var mf in r.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null)
                    {
                        // the prefab's own collider is a simplified hull without the middle shelves, so use the render mesh
                        var holder = new GameObject("TempShelfCollider");
                        holder.transform.SetParent(mf.transform, false);
                        var mc = holder.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(holder.transform);
                    }
            Physics.SyncTransforms();

            var rng = new System.Random(8803);
            var stock = new GameObject("RackStock").transform; stock.SetParent(row, false);
            foreach (var r in racks)
            {
                var b = WorldBounds(r);
                var levels = FindShelfLevels(r, b);
                int bays = Mathf.Max(1, Mathf.RoundToInt(b.size.x / 1.35f));
                float bayW = b.size.x / bays;
                for (int li = 0; li < levels.Count; li++)
                {
                    float y = levels[li];
                    float clearance = (li + 1 < levels.Count ? levels[li + 1] - 0.12f : b.max.y + 0.6f) - y;
                    if (clearance < 0.35f) continue;
                    for (int bi = 0; bi < bays; bi++)
                    {
                        float cx = b.min.x + bayW * (bi + 0.5f);
                        if (rng.NextDouble() < 0.12) continue;   // a few empty spots look more real
                        StockBay(stock, rng, cx, b.center.z, y, Mathf.Min(clearance, 1.6f), bayW - 0.15f, b.size.z - 0.05f, li == 0);
                    }
                }
            }
            foreach (var c in temp) if (c != null) Object.DestroyImmediate(c.gameObject);
            foreach (var t in stock.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }

        static System.Collections.Generic.List<float> FindShelfLevels(GameObject rack, Bounds b)
        {
            var ys = new System.Collections.Generic.List<float>();
            var cols = new System.Collections.Generic.HashSet<Collider>();
            foreach (var c in rack.GetComponentsInChildren<Collider>()) if (c.gameObject.name == "TempShelfCollider") cols.Add(c);
            for (int ix = 1; ix <= 5; ix++)
                for (int iz = 0; iz <= 8; iz++)
                {
                    // march down: a ray reports only one hit per collider, so restart just below every hit
                    var o = new Vector3(Mathf.Lerp(b.min.x, b.max.x, ix / 6f), b.max.y + 1f, Mathf.Lerp(b.min.z + 0.02f, b.max.z - 0.02f, iz / 8f));
                    for (int guard = 0; guard < 40 && o.y > b.min.y; guard++)
                    {
                        RaycastHit best = default; bool found = false;
                        foreach (var h in Physics.RaycastAll(o, Vector3.down, o.y - b.min.y + 0.1f))
                            if (cols.Contains(h.collider) && (!found || h.distance < best.distance)) { best = h; found = true; }
                        if (!found) break;
                        if (best.normal.y > 0.6f) ys.Add(best.point.y);
                        o.y = best.point.y - 0.01f;
                    }
                }
            ys.Sort();
            var levels = new System.Collections.Generic.List<float> { 0f };   // floor bay
            foreach (var y in ys)
            {
                if (y < 0.25f || y > b.max.y - 0.25f) continue;              // ignore feet and the very top
                if (y - levels[levels.Count - 1] > 0.3f) levels.Add(y);
                else if (levels.Count > 1) levels[levels.Count - 1] = Mathf.Max(levels[levels.Count - 1], y);
            }
            if (levels.Count == 1)   // no colliders hit: fall back to evenly spaced levels
                for (int i = 1; i <= 3; i++) levels.Add(b.size.y * i / 4f);
            return levels;
        }

        static GameObject TryFit(string prefab, Transform parent, float x, float z, float yaw, float y, float maxH, float maxW, float maxD)
        {
            var go = Place(prefab, parent, x, z, yaw, y);
            if (go == null) return null;
            var b = WorldBounds(go);
            if (b.size.y > maxH || b.size.x > maxW || b.size.z > maxD) { Object.DestroyImmediate(go); return null; }
            return go;
        }

        static void StockBay(Transform parent, System.Random rng, float x, float z, float y, float clearance, float bayW, float bayD, bool floor)
        {
            float jitter = (float)(rng.NextDouble() - 0.5) * 6f;
            double roll = rng.NextDouble();
            if (floor && roll < 0.35)
            {
                // loose items on the floor bay: barrels, kegs, drums, bags
                int n = 1 + rng.Next(3);
                for (int i = 0; i < n; i++)
                {
                    float ox = (i - (n - 1) / 2f) * (bayW / Mathf.Max(n, 1));
                    TryFit(FloorItems[rng.Next(FloorItems.Length)], parent, x + ox, z, (float)rng.NextDouble() * 360f, y, clearance, bayW / n + 0.05f, bayD);
                }
                return;
            }
            // pallet + load
            var pallet = TryFit(rng.NextDouble() < 0.5 ? "Pallet_01a_Prefab_01" : "Pallet_01a_Prefab_02", parent, x, z, jitter, y, clearance, bayW, bayD)
                      ?? TryFit("Pallet_01a_Prefab_01", parent, x, z, 90f + jitter, y, clearance, bayW, bayD);
            float top = y;
            if (pallet != null) top = WorldBounds(pallet).max.y;
            float room = clearance - (top - y);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                var load = TryFit(PalletLoads[rng.Next(PalletLoads.Length)], parent, x, z, jitter + (rng.NextDouble() < 0.5 ? 0 : 90), top, room, bayW, bayD);
                if (load != null) return;
            }
        }

        static AudioClip FindClip(string name)
        {
            foreach (var g in AssetDatabase.FindAssets(name + " t:AudioClip", new[] { "Assets/XFactory" }))
                return AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g));
            return null;
        }
    }
}
#endif

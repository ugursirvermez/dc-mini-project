// Assets/_Project/Scripts/Runtime/Scenario/RoomModel.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DC.Runtime {
    /// <summary>
    /// Walkability model of the room, built from RENDERER BOUNDS — the hand-placed decor has
    /// no colliders at all, so physics cannot tell us where the furniture is. Everything that
    /// stands in the walk band (0.25–1.9 m) is rasterised into an occupancy grid around the
    /// learner; a clearance field then answers "does a 0.35 m-wide person fit here?" and A*
    /// answers "walk me a genuinely clear path there" — around desks, not through them.
    ///
    /// Rebuilt every scenario start, so moving the decor by hand needs no code change.
    /// </summary>
    public class RoomModel {
        public const float Cell = 0.2f;    // grid resolution
        const float Span = 9f;             // metres modelled around the learner (each side)
        const float BandMin = 0.25f;       // below this is floor/rug — walkable
        const float BandMax = 1.9f;        // above this is ceiling/lights — walkable under
        const int Big = 1 << 20;

        float originX, originZ;
        int w, h;
        float[] clearance;                 // metres of free space around each cell

        /// <param name="learner">Blocked out as a disc: the learner has no renderer and lives in
        /// the hub scene, so without this A* would happily route a character through their body.</param>
        public static RoomModel Build(Scene scene, Vector3 centre, Transform ignore, float learnerRadius = 0.3f) {
            var m = new RoomModel();
            m.w = m.h = Mathf.CeilToInt(Span * 2f / Cell);
            m.originX = centre.x - Span;
            m.originZ = centre.z - Span;

            var blocked = new bool[m.w * m.h];
            foreach (var root in scene.GetRootGameObjects()) {
                if (!root.activeInHierarchy) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>()) {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    if (ignore != null && r.transform.IsChildOf(ignore)) continue;
                    var b = r.bounds;
                    if (b.max.y < BandMin || b.min.y > BandMax) continue;   // floor / ceiling
                    m.Stamp(blocked, b);
                }
            }
            if (learnerRadius > 0f) m.StampDisc(blocked, centre, learnerRadius);
            m.BuildClearance(blocked);
            return m;
        }

        // ------------------------------------------------------------------ queries

        /// <summary>Metres of clearance at a point; 0 outside the modelled area.</summary>
        public float ClearanceAt(Vector3 p) {
            int x = CellX(p.x), z = CellZ(p.z);
            return InGrid(x, z) ? clearance[z * w + x] : 0f;
        }

        public bool IsFree(Vector3 p, float radius) => ClearanceAt(p) >= radius;

        public bool LineClear(Vector3 a, Vector3 b, float radius) {
            float dist = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / (Cell * 0.5f)));
            for (int i = 0; i <= steps; i++)
                if (ClearanceAt(Vector3.Lerp(a, b, (float)i / steps)) < radius) return false;
            return true;
        }

        /// <summary>Genuinely nearest point (Euclidean) with the requested clearance. Rings are
        /// Chebyshev, so a hit on ring r can still be beaten by a closer cell on ring r+1 —
        /// keep scanning until no further ring could improve on the best found.</summary>
        public bool TryNearestFree(Vector3 p, float radius, float maxDist, out Vector3 result) {
            result = p;
            if (IsFree(p, radius)) return true;
            int cx = CellX(p.x), cz = CellZ(p.z);
            int maxR = Mathf.CeilToInt(maxDist / Cell);
            float best = float.MaxValue;
            bool found = false;

            for (int r = 1; r <= maxR; r++) {
                if (found && (r - 1) * Cell > best) break;      // no cell further out can win
                for (int dz = -r; dz <= r; dz++) {
                    int stepX = (Mathf.Abs(dz) == r) ? 1 : 2 * r;   // only the ring, not the disc
                    for (int dx = -r; dx <= r; dx += stepX) {
                        int x = cx + dx, z = cz + dz;
                        if (!InGrid(x, z) || clearance[z * w + x] < radius) continue;
                        var c = CellCentre(x, z);
                        float d = (new Vector2(c.x, c.z) - new Vector2(p.x, p.z)).sqrMagnitude;
                        if (d >= best * best) continue;
                        best = Mathf.Sqrt(d); result = c; found = true;
                    }
                }
            }
            return found;
        }

        /// <summary>A* over cells with enough clearance. Returns smoothed world waypoints
        /// (first = from, last = to), or null when no clear route exists.</summary>
        public List<Vector3> FindPath(Vector3 from, Vector3 to, float radius) {
            int sx = CellX(from.x), sz = CellZ(from.z), tx = CellX(to.x), tz = CellZ(to.z);
            if (!InGrid(sx, sz) || !InGrid(tx, tz)) return null;
            if (clearance[sz * w + sx] < radius || clearance[tz * w + tx] < radius) return null;

            int n = w * h, start = sz * w + sx, goal = tz * w + tx;
            var g = new float[n];
            var f = new float[n];
            var came = new int[n];
            var closed = new bool[n];
            for (int i = 0; i < n; i++) { g[i] = float.MaxValue; came[i] = -1; }
            g[start] = 0f; f[start] = Heuristic(sx, sz, tx, tz);
            var open = new List<int> { start };
            int budget = 6000;   // backstop: an unreachable goal must not stall the scene load

            while (open.Count > 0) {
                if (--budget < 0) return null;
                int bi = 0;
                for (int i = 1; i < open.Count; i++) if (f[open[i]] < f[open[bi]]) bi = i;
                int cur = open[bi];
                open.RemoveAt(bi);
                if (cur == goal) return Smooth(Reconstruct(came, cur), from, to, radius);
                if (closed[cur]) continue;
                closed[cur] = true;

                int cxx = cur % w, czz = cur / w;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++) {
                        if (dx == 0 && dz == 0) continue;
                        int x = cxx + dx, z = czz + dz;
                        if (!InGrid(x, z)) continue;
                        int ni = z * w + x;
                        if (closed[ni] || clearance[ni] < radius) continue;
                        // no corner-cutting past a blocked diagonal
                        if (dx != 0 && dz != 0 &&
                            (clearance[czz * w + x] < radius || clearance[z * w + cxx] < radius)) continue;
                        float step = (dx != 0 && dz != 0) ? 1.41421f : 1f;
                        float ng = g[cur] + step;
                        if (ng >= g[ni]) continue;
                        came[ni] = cur; g[ni] = ng;
                        f[ni] = ng + Heuristic(x, z, tx, tz);
                        open.Add(ni);
                    }
            }
            return null;
        }

        // ------------------------------------------------------------------ internals

        void StampDisc(bool[] blocked, Vector3 centre, float radius) {
            int cx = CellX(centre.x), cz = CellZ(centre.z);
            int r = Mathf.CeilToInt(radius / Cell);
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++) {
                    int x = cx + dx, z = cz + dz;
                    if (!InGrid(x, z)) continue;
                    var c = CellCentre(x, z);
                    if ((new Vector2(c.x, c.z) - new Vector2(centre.x, centre.z)).sqrMagnitude <= radius * radius)
                        blocked[z * w + x] = true;
                }
        }

        void Stamp(bool[] blocked, Bounds b) {
            int x0 = Mathf.Max(0, CellX(b.min.x)), x1 = Mathf.Min(w - 1, CellX(b.max.x));
            int z0 = Mathf.Max(0, CellZ(b.min.z)), z1 = Mathf.Min(h - 1, CellZ(b.max.z));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    blocked[z * w + x] = true;
        }

        /// <summary>Two-pass 3-4 chamfer distance transform → metres of clearance per cell.
        /// Out-of-grid counts as far-away-free so the border never fakes an obstacle.</summary>
        void BuildClearance(bool[] blocked) {
            var d = new int[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = blocked[i] ? 0 : Big;

            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++) {
                    int i = z * w + x, best = d[i];
                    best = Mathf.Min(best, Dist(d, x - 1, z) + 3);
                    best = Mathf.Min(best, Dist(d, x, z - 1) + 3);
                    best = Mathf.Min(best, Dist(d, x - 1, z - 1) + 4);
                    best = Mathf.Min(best, Dist(d, x + 1, z - 1) + 4);
                    d[i] = best;
                }
            for (int z = h - 1; z >= 0; z--)
                for (int x = w - 1; x >= 0; x--) {
                    int i = z * w + x, best = d[i];
                    best = Mathf.Min(best, Dist(d, x + 1, z) + 3);
                    best = Mathf.Min(best, Dist(d, x, z + 1) + 3);
                    best = Mathf.Min(best, Dist(d, x + 1, z + 1) + 4);
                    best = Mathf.Min(best, Dist(d, x - 1, z + 1) + 4);
                    d[i] = best;
                }

            clearance = new float[w * h];
            for (int i = 0; i < d.Length; i++) clearance[i] = Mathf.Min(d[i] / 3f * Cell, 99f);
        }

        int Dist(int[] d, int x, int z) => InGrid(x, z) ? d[z * w + x] : Big;

        List<int> Reconstruct(int[] came, int cur) {
            var cells = new List<int>();
            while (cur != -1) { cells.Add(cur); cur = came[cur]; }
            cells.Reverse();
            return cells;
        }

        /// <summary>Drop every waypoint we can see past — turns a staircase of cells into
        /// two or three natural legs.</summary>
        List<Vector3> Smooth(List<int> cells, Vector3 from, Vector3 to, float radius) {
            var pts = new List<Vector3> { from };
            foreach (var c in cells) pts.Add(CellCentre(c % w, c / w));
            pts.Add(to);

            var result = new List<Vector3> { pts[0] };
            int i = 0;
            while (i < pts.Count - 1) {
                int j = pts.Count - 1;
                while (j > i + 1 && !LineClear(pts[i], pts[j], radius)) j--;
                result.Add(pts[j]);
                i = j;
            }
            return result;
        }

        static float Heuristic(int x, int z, int tx, int tz) {
            int dx = Mathf.Abs(x - tx), dz = Mathf.Abs(z - tz);
            return (dx + dz) + (1.41421f - 2f) * Mathf.Min(dx, dz);   // octile
        }

        bool InGrid(int x, int z) => x >= 0 && z >= 0 && x < w && z < h;
        int CellX(float x) => Mathf.FloorToInt((x - originX) / Cell);
        int CellZ(float z) => Mathf.FloorToInt((z - originZ) / Cell);
        Vector3 CellCentre(int x, int z) =>
            new Vector3(originX + (x + 0.5f) * Cell, 0f, originZ + (z + 0.5f) * Cell);
    }
}

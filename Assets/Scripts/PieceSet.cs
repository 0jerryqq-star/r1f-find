// 幾萬件料合併成小區塊來畫，手機才跑得動。近的畫真實形狀，遠的畫方塊。
using System;
using System.Collections.Generic;
using UnityEngine;

public class PieceSet
{
    public const byte HIDE = 255;
    public int n; public int[] tpl; public Vector3[] pos, ax, ay, az; public Color32[] col; public byte[] st;
    public int[] chunkOf;
    readonly Tpl[] T; readonly int subs; readonly float size; readonly int cap;
    public readonly List<Chunk> chunks = new List<Chunk>();
    readonly Dictionary<long, Chunk> open = new Dictionary<long, Chunk>();

    public class Chunk
    {
        public List<int> parts = new List<int>(); public Bounds b; public Mesh full, box; public int[] vb;
        public bool dirty, geo; public int[] fc, bc; public long key; public float dist;
    }

    static Vector3[] V = new Vector3[1 << 15]; static Color32[] C = new Color32[1 << 15]; static int[] I = new int[1 << 16];
    static readonly int[] BF = { 0,1,2,0,2,3, 4,6,5,4,7,6, 0,4,5,0,5,1, 1,5,6,1,6,2, 2,6,7,2,7,3, 3,7,4,3,4,0 };

    public PieceSet(int n, Tpl[] t, int subs, float size, int cap)
    {
        this.n = n; T = t; this.subs = subs; this.size = size; this.cap = cap;
        tpl = new int[n]; pos = new Vector3[n]; ax = new Vector3[n]; ay = new Vector3[n]; az = new Vector3[n];
        col = new Color32[n]; st = new byte[n]; chunkOf = new int[n];
        for (int i = 0; i < n; i++) chunkOf[i] = -1;
    }
    public Vector3 Half(int i) { return T[tpl[i]].half; }
    public Vector3 Ext(int i)
    {
        Vector3 h = Half(i), a = ax[i], b = ay[i], c = az[i];
        return new Vector3(Mathf.Abs(a.x) * h.x + Mathf.Abs(b.x) * h.y + Mathf.Abs(c.x) * h.z,
            Mathf.Abs(a.y) * h.x + Mathf.Abs(b.y) * h.y + Mathf.Abs(c.y) * h.z,
            Mathf.Abs(a.z) * h.x + Mathf.Abs(b.z) * h.y + Mathf.Abs(c.z) * h.z);
    }
    public Matrix4x4 Mat(int i) { return new Matrix4x4(ax[i], ay[i], az[i], new Vector4(pos[i].x, pos[i].y, pos[i].z, 1)); }

    public void Insert(int i)
    {
        long k = ((long)Mathf.FloorToInt(pos[i].x / size) << 32) ^ (uint)Mathf.FloorToInt(pos[i].z / size);
        Chunk c;
        if (!open.TryGetValue(k, out c) || c.parts.Count >= cap)
        { c = new Chunk { key = k, b = new Bounds(pos[i], Vector3.zero) }; open[k] = c; chunks.Add(c); }
        c.parts.Add(i); chunkOf[i] = chunks.IndexOfLast(c); c.geo = true;
        c.b.Encapsulate(new Bounds(pos[i], Ext(i) * 2));
    }
    public void Remove(int i) { var c = chunks[chunkOf[i]]; c.parts.Remove(i); c.geo = true; chunkOf[i] = -1; }
    public void Moved(int i) { var c = chunks[chunkOf[i]]; c.geo = true; c.b.Encapsulate(new Bounds(pos[i], Ext(i) * 2)); }
    public void Set(int i, byte s) { if (st[i] == s) return; st[i] = s; if (chunkOf[i] >= 0) chunks[chunkOf[i]].dirty = true; }

    static void Need(int v, int ix)
    {
        if (V.Length < v) { int m = Mathf.NextPowerOfTwo(v); V = new Vector3[m]; C = new Color32[m]; }
        if (I.Length < ix) I = new int[Mathf.NextPowerOfTwo(ix)];
    }
    static Mesh NewMesh(int subs)
    {
        var m = new Mesh(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.MarkDynamic(); m.subMeshCount = subs; return m;
    }

    void BuildFull(Chunk c)
    {
        int nv = 0; foreach (int i in c.parts) nv += T[tpl[i]].v.Length;
        Need(nv, 1); if (c.full == null) c.full = NewMesh(subs); else { c.full.Clear(); c.full.subMeshCount = subs; }
        c.vb = new int[c.parts.Count]; int o = 0;
        for (int k = 0; k < c.parts.Count; k++)
        {
            int i = c.parts[k]; var v = T[tpl[i]].v; c.vb[k] = o;
            Vector3 p = pos[i], a = ax[i], b = ay[i], d = az[i]; var cc = col[i];
            for (int j = 0; j < v.Length; j++, o++)
            {
                Vector3 q = v[j];
                V[o] = new Vector3(p.x + a.x * q.x + b.x * q.y + d.x * q.z, p.y + a.y * q.x + b.y * q.y + d.y * q.z, p.z + a.z * q.x + b.z * q.y + d.z * q.z);
                C[o] = cc;
            }
        }
        c.full.SetVertices(V, 0, nv); c.full.SetColors(C, 0, nv); IndexFull(c);
    }
    void IndexFull(Chunk c)
    {
        if (c.fc == null) c.fc = new int[subs];
        for (int s = 0; s < subs; s++)
        {
            int m = 0; foreach (int i in c.parts) if (st[i] == s) m += T[tpl[i]].f.Length;
            Need(1, m); int o = 0;
            for (int k = 0; k < c.parts.Count; k++)
            {
                int i = c.parts[k]; if (st[i] != s) continue;
                var f = T[tpl[i]].f; int b = c.vb[k]; for (int j = 0; j < f.Length; j++) I[o++] = b + f[j];
            }
            c.fc[s] = m; c.full.SetIndices(I, 0, m, MeshTopology.Triangles, s, false);
        }
        c.full.bounds = c.b;
    }
    bool Big(int i) { var h = Half(i); return Mathf.Max(h.x, Mathf.Max(h.y, h.z)) > 0.17f; }
    void BuildBox(Chunk c)
    {
        Need(c.parts.Count * 8, 1); if (c.box == null) c.box = NewMesh(subs); else { c.box.Clear(); c.box.subMeshCount = subs; }
        int o = 0;
        foreach (int i in c.parts)
        {
            Vector3 h = Half(i), a = ax[i] * h.x, b = ay[i] * h.y, d = az[i] * h.z, p = pos[i]; var cc = col[i];
            V[o] = p - a - b - d; V[o + 1] = p + a - b - d; V[o + 2] = p + a - b + d; V[o + 3] = p - a - b + d;
            V[o + 4] = p - a + b - d; V[o + 5] = p + a + b - d; V[o + 6] = p + a + b + d; V[o + 7] = p - a + b + d;
            for (int k = 0; k < 8; k++) C[o + k] = cc; o += 8;
        }
        c.box.SetVertices(V, 0, o); c.box.SetColors(C, 0, o); IndexBox(c);
    }
    void IndexBox(Chunk c)
    {
        if (c.bc == null) c.bc = new int[subs]; Need(1, c.parts.Count * 36);
        for (int s = 0; s < subs; s++)
        {
            int o = 0;
            for (int k = 0; k < c.parts.Count; k++)
            { int i = c.parts[k]; if (st[i] != s || !Big(i)) continue; for (int j = 0; j < 36; j++) I[o++] = k * 8 + BF[j]; }
            c.bc[s] = o; c.box.SetIndices(I, 0, o, MeshTopology.Triangles, s, false);
        }
        c.box.bounds = c.b;
    }

    // 每一格：更新網格並送去畫。mats[s] = 第 s 種狀態要用的材質（可以多個）
    public void Draw(Vector3 eye, float near, float far, Material[][] mats, int budget)
    {
        for (int q = 0; q < chunks.Count; q++)
        {
            var c = chunks[q]; if (c.parts.Count == 0) continue;
            c.dist = Mathf.Sqrt(c.b.SqrDistance(eye));
            if (c.dist > far) continue;
            bool hi = c.dist < near;
            if (c.geo) { if (c.full != null) BuildFull(c); if (c.box != null) BuildBox(c); c.geo = c.dirty = false; }
            else if (c.dirty) { if (c.full != null) IndexFull(c); if (c.box != null) IndexBox(c); c.dirty = false; }
            if (hi && c.full == null && (budget > 0 || c.dist < 3)) { BuildFull(c); budget--; }
            if (!hi && c.full != null && c.dist > near + 6) { UnityEngine.Object.Destroy(c.full); c.full = null; }
            bool useFull = hi && c.full != null;
            if (!useFull && c.box == null) BuildBox(c);
            var m = useFull ? c.full : c.box; var cnt = useFull ? c.fc : c.bc;
            for (int s = 0; s < subs; s++) if (cnt[s] > 0) foreach (var mt in mats[s]) Graphics.DrawMesh(m, Matrix4x4.identity, mt, 0, null, s, null, false, false);
        }
    }
    public void Dispose()
    { foreach (var c in chunks) { if (c.full != null) UnityEngine.Object.Destroy(c.full); if (c.box != null) UnityEngine.Object.Destroy(c.box); } chunks.Clear(); }

    // 射線打到哪一件
    public bool Hit(int i, Ray r, float grow, out float t)
    {
        t = 0; Vector3 h = Half(i) + Vector3.one * grow, d = pos[i] - r.origin; float lo = -1e9f, hi = 1e9f;
        for (int k = 0; k < 3; k++)
        {
            Vector3 a = k == 0 ? ax[i] : k == 1 ? ay[i] : az[i]; float e = Vector3.Dot(a, d), f = Vector3.Dot(a, r.direction), hh = h[k];
            if (Mathf.Abs(f) > 1e-6f)
            { float t1 = (e - hh) / f, t2 = (e + hh) / f; if (t1 > t2) { var x = t1; t1 = t2; t2 = x; } if (t1 > lo) lo = t1; if (t2 < hi) hi = t2; if (lo > hi) return false; }
            else if (Mathf.Abs(e) > hh) return false;
        }
        t = lo; return hi > 0;
    }
}
static class ListExt { public static int IndexOfLast<T>(this List<T> l, T x) where T : class { for (int i = l.Count - 1; i >= 0; i--) if (ReferenceEquals(l[i], x)) return i; return -1; } }

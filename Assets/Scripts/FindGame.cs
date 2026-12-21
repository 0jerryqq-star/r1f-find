// 鋁模找料王 — 13F 和 R1F 的料全部散在地上，找出來組成 R1F（棋傑二次反坎）
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public class FindGame : MonoBehaviour
{
    // ================= 想調手感改這裡 =================
    const float REACH = 5.5f;        // 手能撿、能裝的距離（公尺）
    const int CAP = 1;               // 一次最多搬幾件
    const float WALK = 4.6f, RUN = 8.5f;
    const float NEAR = 11f, FAR_G = 46f, FAR_T = 75f; // 多近畫細節、多遠還看得到
    // ==================================================

    [Serializable] public class RoomInfo { public string id; public int n; public int[] opt = new int[3]; public int saved; }
    [Serializable] public class CatInfo { public int need, done; }
    [Serializable] public class BagInfo { public string name, size; public int count, cat, left; }
    [Serializable]
    public class State
    {
        public string screen = "loading"; public float load; public RoomInfo[] rooms;
        public string room = ""; public int total, done, sec, ground;
        public CatInfo[] cats; public BagInfo[] bag; public int sel, filter = -1;
        public string action = "", aimTitle = "", aimSub = ""; public int aimKind; // 1 地上的料 2 要裝的位置 3 裝好的
        public bool guide; public float gAng, gDist; public string gText = "";
        public string toast = ""; public int toastId; public string sfx = ""; public int sfxId;
    }
    [Serializable] class Save { public int seed, sec; public string placed, gone; public int[] mvI; public float[] mvX, mvZ, mvR; public int[] bag; public float px, pz, yaw; public int done, nS, nP; }
    class Entry { public int spec; public List<int> idx = new List<int>(); }
    class Fly { public int tpl, slot; public Matrix4x4 from; public float t, dur; public Color c; public Vector3 to; }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void SF_Send(string json);
    [DllImport("__Internal")] static extern float SF_Axis(int i);
#else
    static void SF_Send(string json) { }
    static float SF_Axis(int i)
    {
        if (i == 0) return Input.GetAxisRaw("Horizontal"); if (i == 1) return Input.GetAxisRaw("Vertical");
        if (i == 2) return Input.GetMouseButton(1) ? Input.GetAxis("Mouse X") * 8 : 0; return Input.GetMouseButton(1) ? -Input.GetAxis("Mouse Y") * 8 : 0;
    }
#endif
    static readonly Color[] CAT = { new Color(.56f,.70f,.85f), new Color(.48f,.83f,.54f), new Color(.91f,.83f,.42f), new Color(.25f,.79f,.75f), new Color(.77f,.55f,1f), new Color(.88f,.48f,.37f), new Color(1f,.60f,.24f), new Color(1f,.48f,.30f), new Color(.93f,.72f,.40f) };
    const int KB = 3;                                  // K板：一開始就裝好，不算件數
    static bool Opt(int cat) { return cat >= 6; }      // 6 背楞 7 方通 8 鐵馬達：選配
    static bool Use(int cat, int mask) { return cat < 5 || (cat >= 6 && (mask >> (cat - 6) & 1) != 0); }

    Stage S; State ui = new State(); float uiT; string lastJson = "";
    Camera cam; Worker man; Material mPanel, mGround, mMan, mGhost, mMatch, mMatchX, mBeam, mFly; Mesh beam, quad;
    PieceSet G, T; Material[][] matG, matT;
    // 目前這一局
    bool playing, paused; string room = "ALL"; int mask, fixedN; int seed; float sec; int[] slotOf, looseOf;
    bool[] placed, gone; int[] specG, specT; int[] remain, needTot; float[] yaw; bool[] flip; Dictionary<int, bool> moved = new Dictionary<int, bool>();
    float[] hm; int hw, hh; Rect area; float lift; const float CELL = .1f;
    readonly List<Entry> bag = new List<Entry>(); int sel; readonly List<Fly> flies = new List<Fly>();
    Vector3 pos; float camYaw, camPitch = 12, face, speed; Vector3 camPos;
    int aimG = -1, aimT = -1, pinSpec = -1, guideG = -1, guideT = -1; bool guide = true; float guideTick, saveTick; int filter = -1; bool dirtySave;

    void Awake() { gameObject.name = "Game"; Application.targetFrameRate = 60; }

    IEnumerator Start()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput = false;
#endif
        var sky = new Color(.67f, .78f, .87f);
        var cg = new GameObject("Cam"); cam = cg.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = sky; cam.nearClipPlane = .12f; cam.farClipPlane = 160; cam.allowMSAA = true; cam.allowHDR = false;
        Shader.SetGlobalVector("_FogC", sky); Shader.SetGlobalVector("_FogP", new Vector4(22, 74, 0, 0));
        var sp = Resources.Load<Shader>("Panel"); var sg = Resources.Load<Shader>("Ghost");
        mPanel = new Material(sp); mGround = new Material(sp); mGround.SetFloat("_AO", 1); mMan = new Material(sp); mMan.SetFloat("_Cut", 0); mFly = new Material(sp); mFly.SetFloat("_Cut", 0);
        mGhost = Gh(sg, new Color(.12f, .50f, 1f, .27f), 0, 4, 3000); mMatch = Gh(sg, new Color(.25f, 1f, .40f, .58f), 1, 4, 3002); mMatchX = Gh(sg, new Color(.25f, 1f, .40f, .10f), 1, 5, 3001); mBeam = Gh(sg, new Color(1f, .82f, .15f, .40f), 1, 4, 3003);
        matG = new[] { new[] { mGround } }; matT = new[] { new[] { mPanel }, new[] { mGhost }, new[] { mMatchX, mMatch } };
        man = new Worker(mMan);
        quad = new Mesh { vertices = new[] { new Vector3(-150, 0, -150), new Vector3(150, 0, -150), new Vector3(150, 0, 150), new Vector3(-150, 0, 150) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; quad.RecalculateBounds();
        beam = Beam(); var fl = new GameObject("Floor"); fl.AddComponent<MeshFilter>().sharedMesh = quad; fl.AddComponent<MeshRenderer>().sharedMaterial = new Material(Resources.Load<Shader>("Floor")); fl.transform.position = new Vector3(29, 0, 13);
        yield return null;
        S = Stage.Load();
        yield return null;
        ui.screen = "menu"; FillMenu(); Push(true);
    }
    static Material Gh(Shader s, Color c, float pulse, float zt, int q) { var m = new Material(s); m.SetColor("_Tint", c); m.SetFloat("_Pulse", pulse); m.SetFloat("_ZT", zt); m.renderQueue = q; return m; }
    static Mesh Beam()
    {
        var v = new List<Vector3>(); var t = new List<int>(); var c = new List<Color>();
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.PI * .2f, b = (i + 1) * Mathf.PI * .2f; int o = v.Count;
            v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); v.Add(new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b))); v.Add(new Vector3(Mathf.Cos(b), 1, Mathf.Sin(b))); v.Add(new Vector3(Mathf.Cos(a), 1, Mathf.Sin(a)));
            for (int j = 0; j < 4; j++) c.Add(Color.white); t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
        }
        var m = new Mesh(); m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
    }

    string Key(string r, int m) { return "r1f_save2_" + r + "_" + m; }
    void FillMenu()
    {
        var l = new List<RoomInfo>(); var all = new RoomInfo { id = "ALL" }; l.Add(all);
        foreach (var r in S.rooms) l.Add(new RoomInfo { id = r });
        foreach (var s in S.slots) { if (s.cat == KB) continue; var q = l[s.room + 1]; if (Opt(s.cat)) { q.opt[s.cat - 6]++; all.opt[s.cat - 6]++; } else { q.n++; all.n++; } }
        l.RemoveAll(x => x.n == 0);
        foreach (var r in l) for (int m = 0; m < 8; m++) if (PlayerPrefs.HasKey(Key(r.id, m))) r.saved |= 1 << m;
        ui.rooms = l.ToArray();
    }

    // ================= 網頁按鈕送來的指令 =================
    public void Cmd(string c)
    {
        try
        {
            var p = c.Split(':');
            if (p[0] == "start") { var a = p[1].Split('|'); StopAllCoroutines(); StartCoroutine(Begin(a[0], int.Parse(a[1]), a[2] == "1")); return; }
            if (!playing) return;
            if (p[0] == "act") Act();
            else if (p[0] == "tap") { var a = p[1].Split(','); Tap(F(a[0]), F(a[1])); }
            else if (p[0] == "drop") Drop();
            else if (p[0] == "sel") { sel = Mathf.Clamp(int.Parse(p[1]), 0, Mathf.Max(0, bag.Count - 1)); guideTick = 0; }
            else if (p[0] == "guide") { guide = !guide; guideTick = 0; Toast(guide ? "導引：開" : "導引：關（自己找，比較刺激）"); }
            else if (p[0] == "filter") { filter = int.Parse(p[1]); States(); guideTick = 0; }
            else if (p[0] == "pause") { paused = p[1] == "1"; if (paused) SaveNow(); }
            else if (p[0] == "menu") { SaveNow(); playing = false; paused = false; Clear(); ui.screen = "menu"; FillMenu(); }
            else if (p[0] == "warp" && (guideT >= 0 || guideG >= 0)) { var t = guideT >= 0 ? T.pos[guideT] : G.pos[guideG]; pos = Inside(new Vector3(t.x, 0, t.z) - Quaternion.Euler(0, camYaw, 0) * Vector3.forward * 2.2f); pos.y = Ground(pos); }
            Push(true);
        }
        catch (Exception e) { Debug.LogException(e); }
    }
    static float F(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    void Toast(string s) { ui.toast = s; ui.toastId++; }
    void Sfx(string s) { ui.sfx = s; ui.sfxId++; }
    void Clear() { if (G != null) G.Dispose(); if (T != null) T.Dispose(); G = T = null; bag.Clear(); flies.Clear(); moved.Clear(); aimG = aimT = guideG = guideT = pinSpec = -1; sel = 0; }

    // ================= 開局：把料打散 =================
    uint rs; float Rnd() { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs & 0xFFFFFF) / 16777216f; }

    IEnumerator Begin(string rm, int mk, bool cont)
    {
        playing = paused = false; Clear(); room = rm; mask = mk; sec = 0; filter = -1; ui.screen = "loading"; ui.load = 0; Push(true); yield return null;
        Save sv = null;
        if (cont && PlayerPrefs.HasKey(Key(rm, mk))) { try { sv = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key(rm, mk))); } catch (Exception) { sv = null; } }
        int ri = Array.IndexOf(S.rooms, rm);
        var a = new List<int>(); for (int i = 0; i < S.slots.Length; i++) if ((ri < 0 || S.slots[i].room == ri) && Use(S.slots[i].cat, mk)) a.Add(i);
        slotOf = a.ToArray(); a.Clear();
        for (int i = 0; i < S.loose.Length; i++) if ((ri < 0 || S.loose[i].room == ri) && Use(S.specs[S.loose[i].spec].cat, mk)) a.Add(i);
        a.Sort((x, y) => { int cx = Opt(S.specs[S.loose[x].spec].cat) ? 1 : 0, cy = Opt(S.specs[S.loose[y].spec].cat) ? 1 : 0; return cx != cy ? cx - cy : x - y; }); // 大片的先丟，加固件在上面才看得到
        looseOf = a.ToArray(); int nT = slotOf.Length, nG = looseOf.Length;
        if (sv != null && (sv.nS != nT || sv.nP != nG)) sv = null;
        seed = sv != null ? sv.seed : UnityEngine.Random.Range(1, 1 << 30); rs = (uint)seed;
        placed = new bool[nT]; gone = new bool[nG]; specT = new int[nT]; specG = new int[nG]; yaw = new float[nG]; flip = new bool[nG];
        remain = new int[S.specs.Length]; needTot = new int[S.specs.Length];
        if (sv != null) { Unpack(sv.placed, placed); Unpack(sv.gone, gone); sec = sv.sec; }

        // 目標：R1F 完成的樣子。最低的 K 板在樓板下面，整層抬高讓它剛好在地面上
        fixedN = 0; T = new PieceSet(nT, S.tpl, 3, 4f, 260); lift = 0; var bb = new Bounds();
        for (int i = 0; i < nT; i++)
        {
            var s = S.slots[slotOf[i]]; T.tpl[i] = s.tpl; T.pos[i] = s.pos; T.ax[i] = s.ax; T.ay[i] = s.ay; T.az[i] = s.az; specT[i] = s.spec; T.col[i] = Tone(s.cat, i, .30f);
            var e = T.Ext(i); lift = Mathf.Max(lift, e.y - s.pos.y); if (i == 0) bb = new Bounds(s.pos, e * 2); else bb.Encapsulate(new Bounds(s.pos, e * 2));
            if (s.cat == KB) { placed[i] = true; fixedN++; continue; }
            needTot[s.spec]++; if (!placed[i]) remain[s.spec]++;
        }
        for (int i = 0; i < nT; i++) { T.pos[i].y += lift; T.st[i] = 1; T.Insert(i); }
        ui.load = .2f; Push(true); yield return null;

        // 場地大小：依料的總面積決定
        float foot = 0; for (int i = 0; i < nG; i++) { var h = S.tpl[S.specs[S.loose[looseOf[i]].spec].tpl].half; float mn = Mathf.Min(h.x, Mathf.Min(h.y, h.z)); foot += 4 * h.x * h.y * h.z / Mathf.Max(mn, .001f); }
        float w = bb.size.x + 6, d = bb.size.z + 6, want = foot * 1.12f; float gr = 0; while ((w + gr) * (d + gr) < want) gr += .5f; w += gr; d += gr;
        area = new Rect(bb.center.x - w / 2, bb.center.z - d / 2, w, d); hw = Mathf.CeilToInt(w / CELL) + 1; hh = Mathf.CeilToInt(d / CELL) + 1; hm = new float[hw * hh];
        Shader.SetGlobalVector("_Area", new Vector4(area.xMin, area.yMin, area.xMax, area.yMax));
        G = new PieceSet(nG, S.tpl, 1, 5f, 100000); var px = new Vector2[nG];
        for (int i = 0; i < nG; i++) { px[i] = new Vector2(area.xMin + .6f + Rnd() * (w - 1.2f), area.yMin + .6f + Rnd() * (d - 1.2f)); yaw[i] = Rnd() * 360; flip[i] = Rnd() < .5f; }
        if (sv != null && sv.mvI != null) for (int k = 0; k < sv.mvI.Length; k++) { int i = sv.mvI[k]; px[i] = new Vector2(sv.mvX[k], sv.mvZ[k]); yaw[i] = sv.mvR[k]; moved[i] = true; }
        for (int i = 0; i < nG; i++)
        {
            var l = S.loose[looseOf[i]]; var sp = S.specs[l.spec]; specG[i] = l.spec; G.tpl[i] = sp.tpl; G.col[i] = Tone(sp.cat, i * 7 + 3, .42f);
            G.pos[i] = new Vector3(px[i].x, 0, px[i].y); Lay(i); G.st[i] = 0; if (gone[i]) continue;
            Rest(i); G.Insert(i); if (i % 4000 == 3999) { ui.load = .2f + .75f * i / nG; Push(true); yield return null; }
        }
        if (sv != null && sv.bag != null) foreach (int i in sv.bag) ToBag(i);
        pos = sv != null ? new Vector3(sv.px, 0, sv.pz) : new Vector3(bb.center.x, 0, area.yMin + 2.5f); camYaw = sv != null ? sv.yaw : 0; face = camYaw; camPitch = 14; pos.y = Ground(pos); camPos = Vector3.zero;
        States(); guideTick = 0; playing = true; ui.screen = "play"; ui.room = rm;
        if (sv == null) Toast("找到能用的料，搬去半透明的位置裝起來！"); Push(true);
    }
    static Color32 Tone(int cat, int i, float gray)
    {
        float j = .86f + .22f * ((i * 2654435761L >> 8 & 255) / 255f); var c = Color.Lerp(CAT[cat], new Color(.74f, .76f, .78f), gray) * j; c.a = 1; return c;
    }
    // 平放：最薄的方向朝上
    void Lay(int i)
    {
        var h = G.Half(i); Vector3 x, y, z; // 模型的三個軸，躺平後各自朝哪
        if (h.y <= h.x && h.y <= h.z) { x = Vector3.right; y = Vector3.up; z = Vector3.forward; }
        else if (h.x <= h.z) { x = Vector3.up; y = Vector3.forward; z = Vector3.right; }
        else { x = Vector3.right; z = Vector3.up; y = -Vector3.forward; }
        if (flip[i]) { var q = Quaternion.Euler(180, 0, 0); x = q * x; y = q * y; z = q * z; }
        var r = Quaternion.Euler(0, yaw[i], 0); G.ax[i] = r * x; G.ay[i] = r * y; G.az[i] = r * z;
    }
    // 走訪一件料蓋到的地面格子
    delegate void CellFn(int k);
    void Cells(int i, CellFn fn)
    {
        var h = G.Half(i); Vector3 u = Vector3.zero, v = Vector3.zero; float hu = 0, hv = 0; int n = 0;
        for (int k = 0; k < 3; k++) { var a = k == 0 ? G.ax[i] : k == 1 ? G.ay[i] : G.az[i]; if (Mathf.Abs(a.y) > .5f) continue; if (n++ == 0) { u = a; hu = h[k]; } else { v = a; hv = h[k]; } }
        hu = Mathf.Max(hu, .055f); hv = Mathf.Max(hv, .055f); var p = G.pos[i];
        float ex = Mathf.Abs(u.x) * hu + Mathf.Abs(v.x) * hv, ez = Mathf.Abs(u.z) * hu + Mathf.Abs(v.z) * hv;
        int x0 = Mathf.Max(0, (int)((p.x - ex - area.xMin) / CELL)), x1 = Mathf.Min(hw - 1, (int)((p.x + ex - area.xMin) / CELL)), z0 = Mathf.Max(0, (int)((p.z - ez - area.yMin) / CELL)), z1 = Mathf.Min(hh - 1, (int)((p.z + ez - area.yMin) / CELL));
        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            { float dx = area.xMin + (x + .5f) * CELL - p.x, dz = area.yMin + (z + .5f) * CELL - p.z; if (Mathf.Abs(dx * u.x + dz * u.z) <= hu && Mathf.Abs(dx * v.x + dz * v.z) <= hv) fn(z * hw + x); }
    }
    float tmpH;
    void Rest(int i)
    {
        tmpH = 0; Cells(i, k => { if (hm[k] > tmpH) tmpH = hm[k]; }); float e = G.Ext(i).y; G.pos[i].y = tmpH + e; float top = tmpH + e * 2;
        Cells(i, k => { hm[k] = top; });
    }
    // 抽走一件之後，附近上面的料會掉下來
    readonly List<int> near = new List<int>();
    void Settle(Vector3 at, float rad)
    {
        Near(G, at, rad + 4f, near); near.Sort((a, b) => (G.pos[a].y - G.Ext(a).y).CompareTo(G.pos[b].y - G.Ext(b).y));
        int R = Mathf.CeilToInt((rad + .3f) / CELL), cx = (int)((at.x - area.xMin) / CELL), cz = (int)((at.z - area.yMin) / CELL);
        for (int z = Mathf.Max(0, cz - R); z <= Mathf.Min(hh - 1, cz + R); z++) for (int x = Mathf.Max(0, cx - R); x <= Mathf.Min(hw - 1, cx + R); x++) hm[z * hw + x] = 0;
        foreach (int i in near)
        {
            float e = G.Ext(i).y, bot = G.pos[i].y - e; bool inside = new Vector2(G.pos[i].x - at.x, G.pos[i].z - at.z).magnitude < rad + 2.5f;
            tmpH = 0; Cells(i, k => { if (hm[k] < bot + .001f && hm[k] > tmpH) tmpH = hm[k]; });
            if (inside && bot - tmpH > .004f) { G.pos[i].y = tmpH + e; G.Moved(i); bot = tmpH; }
            float top = bot + e * 2; Cells(i, k => { if (top > hm[k]) hm[k] = top; });
        }
    }
    static void Near(PieceSet s, Vector3 at, float r, List<int> o)
    {
        o.Clear(); foreach (var c in s.chunks) { var q = new Vector3(at.x, Mathf.Clamp(at.y, c.b.min.y, c.b.max.y), at.z); if (c.b.SqrDistance(q) > r * r) continue; foreach (int i in c.parts) o.Add(i); }
    }
    float Ground(Vector3 p)
    {
        if (hm == null) return 0; float m = 0; int n = 0; int cx = (int)((p.x - area.xMin) / CELL), cz = (int)((p.z - area.yMin) / CELL);
        for (int z = cz - 2; z <= cz + 2; z++) for (int x = cx - 2; x <= cx + 2; x++) { if (x >= 0 && z >= 0 && x < hw && z < hh) m += hm[z * hw + x]; n++; }
        return m / n;
    }
    Vector3 Inside(Vector3 p) { p.x = Mathf.Clamp(p.x, area.xMin - 4, area.xMax + 4); p.z = Mathf.Clamp(p.z, area.yMin - 4, area.yMax + 4); return p; }

    // ================= 背包、撿、裝 =================
    int BagCount() { int n = 0; foreach (var e in bag) n += e.idx.Count; return n; }
    Entry Has(int spec) { foreach (var e in bag) if (e.spec == spec) return e; return null; }
    void ToBag(int i) { var e = Has(specG[i]); if (e == null) { e = new Entry { spec = specG[i] }; bag.Add(e); } e.idx.Add(i); }
    void States()
    {
        for (int i = 0; i < T.n; i++)
        {
            byte s; if (placed[i]) s = 0; else if (Has(specT[i]) != null) s = 2; else if (filter >= 0 && S.slots[slotOf[i]].cat != filter) s = PieceSet.HIDE; else s = 1;
            foreach (var f in flies) if (f.slot == i) s = PieceSet.HIDE; T.Set(i, s);
        }
    }
    void PickUp(int g)
    {
        if (BagCount() >= CAP) { Toast("手上已經有一件，先裝上或丟下"); Sfx("no"); return; }
        int sp = specG[g]; Vector3 at = G.pos[g];
        flies.Add(new Fly { tpl = G.tpl[g], slot = -1, from = G.Mat(g), dur = .28f, c = G.col[g] }); gone[g] = true; G.Remove(g); ToBag(g);
        Settle(at, G.Half(g).magnitude + .2f);
        sel = bag.IndexOf(Has(sp)); if (pinSpec == sp) pinSpec = -1; States(); guideTick = 0; dirtySave = true; Sfx("pick");
        if (remain[sp] <= 0) Toast("這件 R1F 用不到喔，可以丟下");
    }
    void PlaceAt(int t)
    {
        int sp = specT[t]; var e = Has(sp); if (e == null) return;
        int g = e.idx[e.idx.Count - 1]; e.idx.RemoveAt(e.idx.Count - 1); placed[t] = true; remain[sp]--; moved.Remove(g);
        flies.Add(new Fly { tpl = T.tpl[t], slot = t, from = Carry(T.tpl[t]), dur = .30f, c = T.col[t] });
        if (e.idx.Count == 0) { bag.Remove(e); sel = Mathf.Clamp(sel, 0, Mathf.Max(0, bag.Count - 1)); }
        States(); guideTick = 0; dirtySave = true; Sfx("place"); if (remain[sp] == 0) Toast("這個規格全部裝完！");
        if (Done() == T.n - fixedN) StartCoroutine(Win());
    }
    IEnumerator Win() { yield return new WaitForSeconds(.8f); SaveNow(); ui.screen = "win"; Sfx("win"); Push(true); }
    int Done() { int n = 0; foreach (bool b in placed) if (b) n++; return n - fixedN; }
    void Drop()
    {
        if (bag.Count == 0) return; var e = bag[sel]; Vector3 f = Quaternion.Euler(0, face, 0) * Vector3.forward; int k = 0;
        foreach (int g in e.idx)
        {
            var p = pos + f * 1.6f + new Vector3((Rnd() - .5f), 0, (Rnd() - .5f)) * Mathf.Min(1.4f, .15f * k++); p.x = Mathf.Clamp(p.x, area.xMin + .3f, area.xMax - .3f); p.z = Mathf.Clamp(p.z, area.yMin + .3f, area.yMax - .3f); p.y = 0;
            G.pos[g] = p; yaw[g] = Rnd() * 360; Lay(g); gone[g] = false; moved[g] = true; Rest(g); G.st[g] = 0; G.Insert(g);
        }
        bag.RemoveAt(sel); sel = Mathf.Clamp(sel, 0, Mathf.Max(0, bag.Count - 1)); States(); guideTick = 0; dirtySave = true; Sfx("drop");
    }
    int BestSlot(Vector3 from, float max, bool selOnly)
    {
        int b = -1; float bd = max * max; int want = selOnly && bag.Count > 0 ? bag[sel].spec : -1;
        for (int i = 0; i < T.n; i++) if (!placed[i] && (want >= 0 ? specT[i] == want : Has(specT[i]) != null)) { float d = (T.pos[i] - from).sqrMagnitude; if (d < bd) { bd = d; b = i; } }
        return b;
    }
    int ActSlot()
    {
        if (bag.Count == 0) return -1; if (aimT >= 0 && T.st[aimT] == 2) return aimT;
        var c = pos + Vector3.up * 1.2f; int s = BestSlot(c, REACH, true); return s >= 0 ? s : BestSlot(c, REACH, false);
    }
    void Act()
    {
        if (aimT >= 0 && T.st[aimT] == 2) { PlaceAt(aimT); return; }
        if (aimG >= 0 && bag.Count < CAP) { PickUp(aimG); return; }
        int s = ActSlot(); if (s >= 0) { PlaceAt(s); return; }
        if (aimT >= 0 && !placed[aimT]) { Pin(aimT); return; }
        Toast(bag.Count > 0 ? "這裡沒有可以裝的位置" : "對準地上的料再撿"); Sfx("no");
    }
    void Pin(int t) { pinSpec = specT[t]; guide = true; guideTick = 0; Toast("去找：" + Title(pinSpec)); Sfx("tick"); }
    void Tap(float x, float y)
    {
        if (paused || ui.screen != "play") return; int g, t; Aim(cam.ViewportPointToRay(new Vector3(x, y, 0)), out g, out t);
        if (t >= 0 && T.st[t] == 2) PlaceAt(t); else if (g >= 0) PickUp(g); else if (t >= 0 && !placed[t]) Pin(t);
    }
    void Aim(Ray r, out int g, out int t)
    {
        g = t = -1; float skip = Vector3.Dot(pos + Vector3.up * 1.2f - r.origin, r.direction) * .75f, bg = 1e9f, bt = 1e9f; var c = pos + Vector3.up; bool match = false;
        Near(G, pos, REACH, near); float k;
        foreach (int i in near) { bool small = Opt(S.specs[specG[i]].cat); if (G.Hit(i, r, small ? .05f : .01f, out k) && k > skip) { if (small) k -= .12f; if (k < bg && (r.GetPoint(k) - c).sqrMagnitude < REACH * REACH) { bg = k; g = i; } } }
        Near(T, pos, REACH, near);
        foreach (int i in near)
        {
            if (T.st[i] == PieceSet.HIDE || !T.Hit(i, r, .02f, out k) || k < skip || (r.GetPoint(k) - c).sqrMagnitude > (REACH + .8f) * (REACH + .8f)) continue; bool m = T.st[i] == 2;
            if ((m && !match) || (m == match && k < bt)) { bt = k; t = i; match = m; }
        }
        if (g >= 0 && t >= 0 && !match) { if (bg < bt + .6f) t = -1; else g = -1; } else if (match && g >= 0) g = -1;
    }
    string Title(int sp) { var s = S.specs[sp]; return s.size.Contains(s.name) ? s.size : s.size + " " + s.name; }

    // ================= 每一格 =================
    Matrix4x4 Carry(int tpl)
    {
        var h = S.tpl[tpl].half; Quaternion q = Quaternion.identity; if (h.x >= h.y && h.x >= h.z) q = Quaternion.Euler(0, 90, 0); else if (h.y >= h.z) q = Quaternion.Euler(90, 0, 0);
        var e = q * h; bool flat = Mathf.Abs(e.x) > Mathf.Abs(e.y); if (flat) q = Quaternion.Euler(0, 0, 90) * q; float hx = flat ? Mathf.Abs(e.y) : Mathf.Abs(e.x), hy = flat ? Mathf.Abs(e.x) : Mathf.Abs(e.y);
        return man.body.localToWorldMatrix * Matrix4x4.TRS(new Vector3(.30f + hx, .52f + Mathf.Min(hy, .30f) * .4f, .10f), q, Vector3.one);
    }
    static Matrix4x4 Mix(Matrix4x4 a, Matrix4x4 b, float t)
    {
        var p = Vector3.Lerp(a.GetColumn(3), b.GetColumn(3), t); p.y += Mathf.Sin(t * Mathf.PI) * .35f; var m = new Matrix4x4();
        for (int i = 0; i < 3; i++) m.SetColumn(i, Vector4.Lerp(a.GetColumn(i), b.GetColumn(i), t)); m.SetColumn(3, new Vector4(p.x, p.y, p.z, 1)); return m;
    }
    MaterialPropertyBlock mpb;
    void DrawTint(int tpl, Matrix4x4 m, Color c) { if (mpb == null) mpb = new MaterialPropertyBlock(); mpb.SetColor("_Tint", c); Graphics.DrawMesh(S.tpl[tpl].GetMesh(), m, mFly, 0, null, 0, mpb, false, false); }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        float mx = SF_Axis(0), my = SF_Axis(1), lx = SF_Axis(2), ly = SF_Axis(3);
        if (T == null || G == null || (ui.screen != "play" && ui.screen != "win")) { MenuCam(); Push(false); return; }
        if (!paused && ui.screen == "play") sec += dt; else mx = my = lx = ly = 0;
        // 鏡頭、走路
        camYaw += lx; camPitch = Mathf.Clamp(camPitch + ly, -62, 72); var fw = Quaternion.Euler(0, camYaw, 0);
        var mv = new Vector3(mx, 0, my); if (mv.magnitude > 1) mv.Normalize(); float tgt = mv.magnitude < .08f ? 0 : mv.magnitude > .92f ? RUN : WALK * Mathf.Max(.35f, mv.magnitude);
        speed = Mathf.MoveTowards(speed, tgt, dt * 26); if (tgt > 0) { var d = fw * mv; face = Mathf.MoveTowardsAngle(face, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 720); pos += d.normalized * speed * dt; }
        else if (bag.Count > 0 || Mathf.Abs(Mathf.DeltaAngle(face, camYaw)) > 80) face = Mathf.MoveTowardsAngle(face, camYaw, dt * 240);
        pos = Inside(pos); pos.y = Mathf.Lerp(pos.y, Ground(pos), 1 - Mathf.Exp(-9 * dt));
        man.root.gameObject.SetActive(true); man.root.position = pos; man.root.rotation = Quaternion.Euler(0, face, 0); man.Tick(dt, tgt > 0 ? speed : 0, bag.Count > 0, camPitch);
        bool tall = cam.aspect < 1; cam.fieldOfView = tall ? 66 : 52; var rot = Quaternion.Euler(camPitch, camYaw, 0); var piv = pos + Vector3.up * 1.62f;
        var want = piv + rot * new Vector3(tall ? .42f : .62f, .12f, -2.15f); want.y = Mathf.Max(want.y, pos.y + .25f); camPos = camPos == Vector3.zero ? want : Vector3.Lerp(camPos, want, 1 - Mathf.Exp(-22 * dt));
        cam.transform.SetPositionAndRotation(camPos, rot); Shader.SetGlobalVector("_Head", piv + rot * new Vector3(tall ? .22f : .3f, -.15f, 0));

        Aim(cam.ViewportPointToRay(new Vector3(.5f, .5f, 0)), out aimG, out aimT);
        // 導引的料就在腳邊、又沒對準別的有用的料時，直接當成對準它
        if (guide && bag.Count == 0 && guideG >= 0 && !gone[guideG] && aimT < 0 && (aimG < 0 || remain[specG[aimG]] <= 0) && new Vector2(G.pos[guideG].x - pos.x, G.pos[guideG].z - pos.z).magnitude < 2.3f) aimG = guideG;
        if ((guideTick -= dt) <= 0) { guideTick = .6f; Guide(); }
        // 畫
        T.Draw(camPos, NEAR + 2, FAR_T, matT, 2); G.Draw(camPos, NEAR, FAR_G, matG, 2);
        for (int i = flies.Count - 1; i >= 0; i--)
        {
            var f = flies[i]; f.t += dt / f.dur; float k = Mathf.SmoothStep(0, 1, f.t); DrawTint(f.tpl, Mix(f.from, f.slot >= 0 ? T.Mat(f.slot) : Carry(f.tpl), k), f.c);
            if (f.t >= 1) { flies.RemoveAt(i); if (f.slot >= 0) T.Set(f.slot, 0); }
        }
        if (bag.Count > 0) { sel = Mathf.Clamp(sel, 0, bag.Count - 1); var sp = S.specs[bag[sel].spec]; DrawTint(sp.tpl, Carry(sp.tpl), Tone(sp.cat, 5, .3f)); }
        if (ui.screen == "play")
        {
            if (aimT >= 0 && T.st[aimT] == 2) aimG = -1;
            if (aimG >= 0 && bag.Count < CAP) { var m = G.Mat(aimG); Graphics.DrawMesh(S.tpl[G.tpl[aimG]].GetMesh(), m * Matrix4x4.Scale(Vector3.one * 1.015f), mBeam, 0, null, 0, null, false, false); }
            if (guide && ui.gDist > 1.5f) { var at = guideT >= 0 ? T.pos[guideT] : guideG >= 0 ? G.pos[guideG] : Vector3.zero; if (guideT >= 0 || guideG >= 0) Graphics.DrawMesh(beam, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(.045f, 14, .045f)), mBeam, 0, null, 0, null, false, false); }
        }
        if ((saveTick += dt) > 12) { saveTick = 0; if (dirtySave) SaveNow(); }
        Push(false);
    }
    void MenuCam()
    {
        if (cam == null) return; float a = Time.time * 6; cam.fieldOfView = 55; man.root.position = Vector3.zero; man.root.rotation = Quaternion.Euler(0, 180, 0); man.Tick(Time.deltaTime, 0, false, 0); Shader.SetGlobalVector("_Head", new Vector4(0, 1.5f, 0, 0));
        // 直的手機：人站在畫面上方；橫的：人站左邊，選單才不會蓋到
        bool tall = cam.aspect < 1; float sw = Mathf.Sin(a * .03f) * 14; var orbit = Quaternion.Euler(0, sw, 0); var at = orbit * new Vector3(0, tall ? 1.35f : 1.05f, tall ? -7.2f : -4.2f);
        cam.transform.SetPositionAndRotation(at, Quaternion.Euler(tall ? 23 : 3, sw + (tall ? 0 : 30), 0));
    }

    void Guide()
    {
        guideG = guideT = -1; if (!guide) return; var me = pos + Vector3.up;
        if (bag.Count > 0) { guideT = BestSlot(me, 999, true); if (guideT < 0) guideT = BestSlot(me, 999, false); return; }
        // 找地上最近、還用得到的料。有點選位置就找那個規格
        bool[] want = null; if (filter >= 0) { want = new bool[S.specs.Length]; for (int i = 0; i < T.n; i++) if (!placed[i] && S.slots[slotOf[i]].cat == filter) want[specT[i]] = true; }
        float bd = 1e12f; if (pinSpec >= 0 && remain[pinSpec] <= 0) pinSpec = -1;
        for (int i = 0; i < G.n; i++)
        {
            if (gone[i]) continue; int s = specG[i]; if (pinSpec >= 0 ? s != pinSpec : (remain[s] <= 0 || (want != null && !want[s]))) continue;
            float d = (G.pos[i] - me).sqrMagnitude; if (d < bd) { bd = d; guideG = i; }
        }
    }

    // ================= 送畫面資料給網頁 =================
    void Push(bool now)
    {
        if (!now && (uiT -= Time.unscaledDeltaTime) > 0) return; uiT = .1f;
        if (T != null && G != null && playing)
        {
            ui.total = T.n - fixedN; ui.sec = (int)sec; ui.filter = filter; ui.sel = sel; ui.guide = guide; ui.cats = new CatInfo[9];
            for (int i = 0; i < 9; i++) ui.cats[i] = new CatInfo(); int dn = 0;
            for (int i = 0; i < T.n; i++) { int ct = S.slots[slotOf[i]].cat; if (ct == KB) continue; var c = ui.cats[ct]; c.need++; if (placed[i]) { c.done++; dn++; } }
            ui.done = dn; int gr = 0; for (int i = 0; i < gone.Length; i++) if (!gone[i]) gr++; ui.ground = gr;
            ui.bag = new BagInfo[bag.Count]; for (int i = 0; i < bag.Count; i++) { var s = S.specs[bag[i].spec]; ui.bag[i] = new BagInfo { name = s.name, size = s.size, cat = s.cat, count = bag[i].idx.Count, left = remain[bag[i].spec] }; }
            ui.aimKind = 0; ui.aimTitle = ui.aimSub = "";
            bool m = aimT >= 0 && T.st[aimT] == 2;
            if (aimT >= 0 && (m || aimG < 0)) { var s = S.slots[slotOf[aimT]]; ui.aimKind = placed[aimT] ? 3 : 2; ui.aimTitle = Title(s.spec); ui.aimSub = Code(s.code) + (placed[aimT] ? "已裝好" : m ? "你手上有這件，可以裝！" : "點一下 → 幫你找這件"); }
            else if (aimG >= 0) { var l = S.loose[looseOf[aimG]]; ui.aimKind = 1; ui.aimTitle = Title(l.spec); ui.aimSub = Code(l.code) + (remain[l.spec] > 0 ? "R1F 還缺 " + remain[l.spec] + " 件" : needTot[l.spec] > 0 ? "這規格已經裝完了" : "R1F 用不到"); }
            ui.action = m ? "裝上" : aimG >= 0 && bag.Count < CAP ? "撿起" : ActSlot() >= 0 ? "裝上" : aimT >= 0 && !placed[aimT] ? "找這件" : "";
            ui.gDist = -1; if (guide && (guideG >= 0 || guideT >= 0)) { var d = (guideT >= 0 ? T.pos[guideT] : G.pos[guideG]) - pos; ui.gDist = Mathf.Round(new Vector2(d.x, d.z).magnitude); ui.gAng = Mathf.Round(Mathf.DeltaAngle(camYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)); ui.gText = guideT >= 0 ? "裝這裡" : pinSpec >= 0 ? "你要的料" : "可用的料"; }
        }
        var js = JsonUtility.ToJson(ui); if (js == lastJson) return; lastJson = js; SF_Send(js); ui.toast = ""; ui.sfx = "";
    }
    string Code(int c) { return c > 0 ? "編號 " + S.codes[c] + "・" : ""; }

    // ================= 存檔 =================
    static string Pack(bool[] b) { var o = new byte[(b.Length + 7) / 8]; for (int i = 0; i < b.Length; i++) if (b[i]) o[i >> 3] |= (byte)(1 << (i & 7)); return Convert.ToBase64String(o); }
    static void Unpack(string s, bool[] b) { var o = Convert.FromBase64String(s); for (int i = 0; i < b.Length; i++) b[i] = (o[i >> 3] >> (i & 7) & 1) != 0; }
    void SaveNow()
    {
        if (!playing || G == null) return; dirtySave = false; int n = Done(); var k = Key(room, mask);
        if (n == T.n - fixedN) { PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); return; }
        var sv = new Save { seed = seed, sec = (int)sec, placed = Pack(placed), gone = Pack(gone), px = pos.x, pz = pos.z, yaw = camYaw, done = n, nS = T.n, nP = G.n };
        var mi = new List<int>(); foreach (var q in moved) if (!gone[q.Key]) mi.Add(q.Key); sv.mvI = mi.ToArray(); sv.mvX = new float[mi.Count]; sv.mvZ = new float[mi.Count]; sv.mvR = new float[mi.Count];
        for (int i = 0; i < mi.Count; i++) { sv.mvX[i] = G.pos[mi[i]].x; sv.mvZ[i] = G.pos[mi[i]].z; sv.mvR[i] = yaw[mi[i]]; }
        var bl = new List<int>(); foreach (var e in bag) bl.AddRange(e.idx); sv.bag = bl.ToArray();
        PlayerPrefs.SetString(k, JsonUtility.ToJson(sv)); PlayerPrefs.Save();
    }
    void OnApplicationPause(bool p) { if (p) SaveNow(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { new GameObject("Game").AddComponent<FindGame>(); }
}

// 讀取模型資料（stage.bytes，由 13F / R1F 的 BIM 模型轉出來的）
using System;
using System.IO;
using System.Text;
using UnityEngine;

public class Tpl { public Vector3[] v; public ushort[] f; public Vector3 half; Mesh mesh; 
    public Mesh GetMesh()
    {
        if (mesh != null) return mesh;
        mesh = new Mesh();
        var c = new Color32[v.Length]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255);
        mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(f, 0); mesh.RecalculateBounds();
        return mesh;
    }
}
public class Spec { public string name, size; public int cat, tpl; }
public struct Slot { public ushort tpl, spec; public byte room, cat; public int code; public Vector3 pos, ax, ay, az; }
public struct Loose { public ushort spec; public byte room, floor; public int code; }

public class Stage
{
    public Tpl[] tpl; public Spec[] specs; public string[] rooms, codes; public Slot[] slots; public Loose[] loose;

    public static Stage Load()
    {
        var ta = Resources.Load<TextAsset>("stage");
        var r = new BinaryReader(new MemoryStream(ta.bytes), Encoding.UTF8);
        if (r.ReadInt32() != 0x31463152) throw new Exception("stage 檔案格式錯誤");
        var s = new Stage();
        s.tpl = new Tpl[r.ReadInt32()];
        for (int i = 0; i < s.tpl.Length; i++)
        {
            int nv = r.ReadUInt16(), nf = r.ReadUInt16();
            var sv = new short[nv * 3]; Buffer.BlockCopy(r.ReadBytes(nv * 6), 0, sv, 0, nv * 6);
            var t = new Tpl { v = new Vector3[nv], f = new ushort[nf * 3] };
            Buffer.BlockCopy(r.ReadBytes(nf * 6), 0, t.f, 0, nf * 6);
            Vector3 h = Vector3.zero;
            for (int k = 0; k < nv; k++)
            {
                // BIM 是 Z 朝上，Unity 是 Y 朝上
                var p = new Vector3(sv[k * 3], sv[k * 3 + 2], sv[k * 3 + 1]) * 0.0005f;
                t.v[k] = p; h = Vector3.Max(h, new Vector3(Mathf.Abs(p.x), Mathf.Abs(p.y), Mathf.Abs(p.z)));
            }
            t.half = h; s.tpl[i] = t;
        }
        s.specs = new Spec[r.ReadInt32()];
        for (int i = 0; i < s.specs.Length; i++)
            s.specs[i] = new Spec { name = r.ReadString(), size = r.ReadString(), cat = r.ReadByte(), tpl = r.ReadUInt16() };
        s.rooms = new string[r.ReadInt32()]; for (int i = 0; i < s.rooms.Length; i++) s.rooms[i] = r.ReadString();
        s.codes = new string[r.ReadInt32()]; for (int i = 0; i < s.codes.Length; i++) s.codes[i] = r.ReadString();
        s.slots = new Slot[r.ReadInt32()];
        for (int i = 0; i < s.slots.Length; i++)
        {
            var q = new Slot { tpl = r.ReadUInt16(), spec = r.ReadUInt16(), room = r.ReadByte(), cat = r.ReadByte(), code = r.ReadInt32() };
            q.ax = V(r); q.az = V(r); q.ay = V(r); q.pos = V(r);
            s.slots[i] = q;
        }
        s.loose = new Loose[r.ReadInt32()];
        for (int i = 0; i < s.loose.Length; i++)
            s.loose[i] = new Loose { spec = r.ReadUInt16(), room = r.ReadByte(), floor = r.ReadByte(), code = r.ReadInt32() };
        return s;
    }
    static Vector3 V(BinaryReader r) { float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(); return new Vector3(x, z, y); }
}

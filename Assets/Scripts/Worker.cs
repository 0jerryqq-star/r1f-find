// 主角：戴安全帽、穿反光背心的師傅（全部用程式捏的低面數模型）
using System.Collections.Generic;
using UnityEngine;

public class Worker
{
    public Transform root, body, armL, armR, foreL, foreR, legL, legR, shinL, shinR, head;
    readonly Material mat; float phase, blend;

    static Mesh Lathe(float[] y, float[] r, float sx, float sz, Color[] c, int seg = 12)
    {
        var v = new List<Vector3>(); var k = new List<Color>(); var t = new List<int>();
        for (int i = 0; i + 1 < y.Length; i++)
            for (int s = 0; s < seg; s++)
            {
                float a = s * Mathf.PI * 2 / seg, b = (s + 1) * Mathf.PI * 2 / seg; int o = v.Count;
                v.Add(new Vector3(Mathf.Cos(a) * r[i] * sx, y[i], Mathf.Sin(a) * r[i] * sz)); v.Add(new Vector3(Mathf.Cos(b) * r[i] * sx, y[i], Mathf.Sin(b) * r[i] * sz));
                v.Add(new Vector3(Mathf.Cos(b) * r[i + 1] * sx, y[i + 1], Mathf.Sin(b) * r[i + 1] * sz)); v.Add(new Vector3(Mathf.Cos(a) * r[i + 1] * sx, y[i + 1], Mathf.Sin(a) * r[i + 1] * sz));
                for (int j = 0; j < 4; j++) k.Add(c[Mathf.Min(i, c.Length - 1)]);
                t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
        var m = new Mesh(); m.SetVertices(v); m.SetColors(k); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
    }
    static Mesh Box(Vector3 s, Color c)
    {
        var m = new Mesh(); var v = new Vector3[8]; var k = new Color[8];
        for (int i = 0; i < 8; i++) { v[i] = new Vector3(((i + 1) / 2 % 2 == 1 ? .5f : -.5f) * s.x, (i > 3 ? .5f : -.5f) * s.y, (i % 4 > 1 ? .5f : -.5f) * s.z); k[i] = c; }
        m.vertices = v; m.colors = k; m.triangles = new[] { 0,1,2,0,2,3, 4,6,5,4,7,6, 0,4,5,0,5,1, 1,5,6,1,6,2, 2,6,7,2,7,3, 3,7,4,3,4,0 }; m.RecalculateBounds(); return m;
    }
    Transform Node(string n, Transform p, Vector3 at, Mesh m = null)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = at;
        if (m != null) { g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; }
        return g.transform;
    }

    public Worker(Material m, Color? v = null, Color? ht = null, Color? j = null)
    {
        mat = m;
        Color vest = v ?? new Color(1f, .42f, .08f), tape = new Color(.93f, .95f, .8f), jean = j ?? new Color(.16f, .22f, .36f), skin = new Color(.80f, .58f, .43f),
              shirt = new Color(.30f, .34f, .40f), boot = new Color(.20f, .15f, .11f), hat = ht ?? new Color(1f, .82f, .12f), glove = new Color(.85f, .85f, .80f), belt = new Color(.35f, .22f, .12f);
        root = new GameObject("Worker").transform;
        body = Node("body", root, new Vector3(0, .90f, 0));
        Node("torso", body, Vector3.zero, Lathe(new[] { -.04f, 0f, .06f, .07f, .20f, .25f, .38f, .43f, .53f, .59f }, new[] { .0f, .165f, .17f, .172f, .175f, .18f, .20f, .20f, .17f, .06f }, 1.05f, .66f,
            new[] { jean, belt, vest, vest, tape, vest, tape, vest, vest }));
        Node("pouch", body, new Vector3(.19f, -.03f, 0), Box(new Vector3(.08f, .17f, .15f), belt));
        Node("hammer", body, new Vector3(-.20f, -.10f, .02f), Box(new Vector3(.03f, .30f, .04f), new Color(.6f, .6f, .65f)));
        head = Node("head", body, new Vector3(0, .60f, 0));
        Node("neck", head, Vector3.zero, Lathe(new[] { -.03f, .06f }, new[] { .055f, .05f }, 1, 1, new[] { skin }, 8));
        Node("face", head, new Vector3(0, .13f, .005f), Lathe(new[] { -.11f, -.08f, 0f, .07f, .11f }, new[] { .03f, .078f, .10f, .09f, .0f }, .92f, 1.05f, new[] { skin }));
        Node("hat", head, new Vector3(0, .165f, 0), Lathe(new[] { 0f, .012f, .013f, .07f, .115f, .135f }, new[] { .15f, .152f, .122f, .115f, .07f, 0f }, .97f, 1.1f, new[] { hat, hat, hat, hat, hat }, 14));
        Node("brim", head, new Vector3(0, .172f, .135f), Box(new Vector3(.16f, .014f, .09f), hat));
        Node("ridge", head, new Vector3(0, .272f, -.01f), Box(new Vector3(.035f, .05f, .17f), hat));
        for (int s = -1; s <= 1; s += 2)
        {
            var arm = Node("arm", body, new Vector3(s * .225f, .48f, 0), Lathe(new[] { .05f, .02f, -.14f, -.28f, -.29f }, new[] { 0f, .062f, .055f, .045f, 0f }, 1, 1, new[] { shirt }, 8));
            var fore = Node("fore", arm, new Vector3(0, -.27f, 0), Lathe(new[] { .03f, 0f, -.19f, -.20f, -.27f, -.31f }, new[] { 0f, .046f, .037f, .046f, .046f, 0f }, 1, 1, new[] { shirt, skin, glove, glove, glove }, 8));
            var leg = Node("leg", body, new Vector3(s * .095f, -.02f, 0), Lathe(new[] { .06f, .0f, -.40f, -.42f }, new[] { .05f, .092f, .066f, 0f }, 1, 1, new[] { jean }, 9));
            var shin = Node("shin", leg, new Vector3(0, -.41f, 0), Lathe(new[] { .04f, 0f, -.28f, -.29f, -.40f }, new[] { 0f, .066f, .055f, .064f, .064f }, 1, 1, new[] { jean, jean, boot }, 9));
            Node("boot", shin, new Vector3(0, -.425f, .045f), Box(new Vector3(.115f, .09f, .27f), boot));
            if (s < 0) { armL = arm; foreL = fore; legL = leg; shinL = shin; } else { armR = arm; foreR = fore; legR = leg; shinR = shin; }
        }
    }

    public void Tick(float dt, float speed, bool carry, float pitch)
    {
        blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 3f), dt * 5); phase += dt * (4.5f + speed * 1.5f) * (blend > .02f ? 1 : 0);
        float s = Mathf.Sin(phase) * blend, a = 38f;
        legL.localRotation = Quaternion.Euler(-s * a, 0, 0); legR.localRotation = Quaternion.Euler(s * a, 0, 0);
        shinL.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Cos(phase)) * 48 * blend, 0, 0); shinR.localRotation = Quaternion.Euler(Mathf.Max(0, -Mathf.Cos(phase)) * 48 * blend, 0, 0);
        armL.localRotation = Quaternion.Euler(s * a * .8f, 0, -6); foreL.localRotation = Quaternion.Euler(-18 - 14 * blend, 0, 0);
        if (carry) { armR.localRotation = Quaternion.Euler(-62, 0, 12); foreR.localRotation = Quaternion.Euler(-98, 0, 0); }
        else { armR.localRotation = Quaternion.Euler(-s * a * .8f, 0, 6); foreR.localRotation = Quaternion.Euler(-18 - 14 * blend, 0, 0); }
        body.localPosition = new Vector3(0, .90f + Mathf.Abs(Mathf.Cos(phase)) * .035f * blend, 0);
        body.localRotation = Quaternion.Euler(6 * blend, s * 5, 0); head.localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -35, 30) * .6f, 0, 0);
    }
}

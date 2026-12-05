using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Turtle Rush > Track Items: vytvoří modely herních prvků (jahoda = zrychlení, bahno = zpomalení,
/// kutálející se poleno, cílová brána) a rozmístí je po trati. Vše jedním tlačítkem.
/// </summary>
public class TrackItemsBuilder : EditorWindow
{
    float fruitSpacing = 150f;
    float mudSpacing = 230f;
    float startClear = 60f;
    bool logs = true;

    const string Dir = "Assets/_TurtleRush/Models/Items";
    const string NM = "Assets/_TurtleRush/Models/Nature/Materials/";

    [MenuItem("Turtle Rush/Track Items")]
    static void Open() => GetWindow<TrackItemsBuilder>("Track Items");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Vytvoří modely a rozmístí po trati: jahody (zrychlení), bahno (zpomalení), spawner kutálejících se polen a cílovou bránu. Opakované spuštění staré prvky nahradí.", MessageType.Info);
        fruitSpacing = EditorGUILayout.FloatField("Rozestup jahod (m)", fruitSpacing);
        mudSpacing = EditorGUILayout.FloatField("Rozestup bahna (m)", mudSpacing);
        startClear = EditorGUILayout.FloatField("Volno za startem (m)", startClear);
        logs = EditorGUILayout.Toggle("Kutálející se polena", logs);
        GUILayout.Space(6);
        if (GUILayout.Button("Vytvořit a rozmístit vše", GUILayout.Height(30))) BuildAll();
    }

    // =====================================================================================
    void BuildAll()
    {
        var tb = FindFirstObjectByType<TrackBuilder>();
        if (tb == null) { Debug.LogError("Ve scéně není TrackBuilder (TrackSpline)."); return; }
        if (!TrackGenerator.Prepare(tb, out TrackInfo info, out SplineContainer spline, out List<TrackGenerator.Sample> s)) return;
        EnsureFolder(Dir);

        Material fx = FxMaterial();
        GameObject fruit = BuildStrawberry(fx);
        GameObject mud = BuildMud(fx);
        GameObject log = BuildLog();

        string rootName = info.trackId + "_Items";
        var old = GameObject.Find(rootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(root, "Track Items");

        int n = s.Count;
        float spacing = tb.sampleSpacing;
        float hw = tb.roadWidth / 2f;
        bool NearBridge(int idx)
        {
            int r = Mathf.RoundToInt(15f / spacing);
            for (int k = -r; k <= r; k += 2) if (s[((idx + k) % n + n) % n].bridge) return true;
            return false;
        }

        // jahody: řada 3 kusů napříč cestou
        var fruits = new GameObject("Fruits"); fruits.transform.SetParent(root.transform);
        var fruitIdx = new List<int>();
        for (float d = startClear; d < n * spacing - 30f; d += fruitSpacing)
        {
            int i = Mathf.RoundToInt(d / spacing) % n;
            if (NearBridge(i)) { d += 20f - fruitSpacing; continue; }
            fruitIdx.Add(i);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(fruit, fruits.transform);
            go.transform.SetPositionAndRotation(s[i].pos + Vector3.up * 0.15f, Quaternion.LookRotation(s[i].fwd));
            go.GetComponent<FruitBoost>().laneSpacing = hw * 0.55f;
        }

        // bahno: střídavě vlevo a vpravo, mimo jahody a mosty
        var muds = new GameObject("Mud"); muds.transform.SetParent(root.transform);
        int sideSign = 1;
        for (float d = startClear + fruitSpacing * 0.5f; d < n * spacing - 30f; d += mudSpacing)
        {
            int i = Mathf.RoundToInt(d / spacing) % n;
            if (NearBridge(i)) { d += 20f - mudSpacing; continue; }
            bool close = false;
            foreach (int f in fruitIdx) if (Mathf.Abs(f - i) * spacing < 25f) close = true;
            if (close) { d += 25f - mudSpacing; continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(mud, muds.transform);
            go.transform.SetPositionAndRotation(s[i].pos + s[i].right * sideSign * hw * 0.45f + Vector3.up * 0.01f,
                                                Quaternion.LookRotation(s[i].fwd) * Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f));
            sideSign = -sideSign;
        }

        // polena
        if (logs)
        {
            var sp = new GameObject("LogSpawner");
            sp.transform.SetParent(root.transform);
            var ls = sp.AddComponent<LogSpawner>();
            ls.spline = spline; ls.info = info; ls.logPrefab = log; ls.fxMaterial = fx;
            ls.roadHalfWidth = hw;
        }

        // cíl
        BuildFinishGate(tb, info, s[0], root.transform);

        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log($"Prvky na trati: {fruitIdx.Count} jahod, {muds.transform.childCount} louží, polena {(logs ? "zapnuta" : "vypnuta")}, cílová brána.");
    }

    // =====================================================================================
    // JAHODA
    GameObject BuildStrawberry(Material fx)
    {
        Random.InitState(5);
        var meshes = new List<Mesh>();

        // tvar: zaoblená špička dole, širší nahoře
        float H = 0.55f;
        var prof = new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0.03f), new Vector2(0.13f, 0.09f), new Vector2(0.19f, 0.17f), new Vector2(0.235f, 0.27f),
                           new Vector2(0.255f, 0.36f), new Vector2(0.245f, 0.44f), new Vector2(0.2f, 0.5f), new Vector2(0.12f, 0.535f), new Vector2(0f, H) };
        Mesh body = Lathe(prof, 32, H); body.name = "Strawberry"; meshes.Add(body);
        Mesh leaves = Star(7, 0.2f, 0.07f, H - 0.015f, 0.05f); leaves.name = "StrawberryLeaves"; meshes.Add(leaves);
        Mesh stem = Lathe(new[] { new Vector2(0.025f, H - 0.02f), new Vector2(0.02f, H + 0.06f), new Vector2(0f, H + 0.07f) }, 10, 1f); stem.name = "Stem"; meshes.Add(stem);

        // textura: červená s jadérky
        int sz = 256;
        var col = new Color[sz * sz]; var h = new float[sz, sz];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz, v = y / (float)sz;
                float gu = u * 14f, gv = v * 9f;
                int row = Mathf.FloorToInt(gv);
                float cu = (Mathf.Floor(gu + (row % 2) * 0.5f) + 0.5f - (row % 2) * 0.5f), cv = row + 0.5f;
                float dx = (gu - cu) / 14f * 2.2f * 14f / 9f, dy = gv - cv;
                float dSeed = Mathf.Sqrt(dx * dx * 0.6f + dy * dy) * 2.2f;
                float seed = 1f - Mathf.SmoothStep(0.18f, 0.28f, dSeed);
                float dimple = 1f - Mathf.SmoothStep(0.2f, 0.45f, dSeed);
                Color red = Color.Lerp(new Color(0.55f, 0.03f, 0.05f), new Color(0.95f, 0.12f, 0.1f), Mathf.Clamp01(0.3f + v * 0.8f));
                red = Color.Lerp(red, new Color(0.45f, 0.02f, 0.04f), dimple * 0.35f);
                if (v > 0.93f) red = Color.Lerp(red, new Color(0.95f, 0.75f, 0.6f), (v - 0.93f) * 8f);
                Color c = Color.Lerp(red, new Color(1f, 0.85f, 0.35f), seed);
                c.a = 1f; col[y * sz + x] = c;
                h[y, x] = -dimple * 0.6f + seed * 0.4f;
            }
        Texture2D tCol = SaveTex(col, sz, "Strawberry_Color", false);
        Texture2D tNrm = SaveTex(NormalFromHeight(h, sz, 3f), sz, "Strawberry_Normal", true);
        Material mBerry = Mat("M_Strawberry", Color.white, tCol, tNrm, 0.65f);
        mBerry.EnableKeyword("_EMISSION");
        mBerry.SetColor("_EmissionColor", new Color(0.35f, 0.04f, 0.04f));
        Material mLeaf = Mat("M_StrawberryLeaf", new Color(0.25f, 0.6f, 0.18f), null, null, 0.3f);
        mLeaf.SetFloat("_Cull", 0f);

        SaveMeshes(meshes, "Strawberry_Meshes");

        var root = new GameObject("Strawberry");
        var trig = root.AddComponent<SphereCollider>();
        trig.isTrigger = true; trig.radius = 0.7f; trig.center = new Vector3(0f, 0.45f, 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        visual.localPosition = new Vector3(0f, 0.42f, 0f);
        visual.localScale = Vector3.one * 0.9f;
        var bodyGo = MeshObj("Body", visual, body, mBerry);
        bodyGo.transform.localPosition = new Vector3(0f, -H * 0.5f, 0f);
        MeshObj("Leaves", bodyGo.transform, leaves, mLeaf);
        MeshObj("Stem", bodyGo.transform, stem, mLeaf);
        var fb = root.AddComponent<FruitBoost>();
        fb.visual = visual; fb.fxMaterial = fx;
        return SavePrefab(root, "Strawberry");
    }

    // =====================================================================================
    // BAHNO
    GameObject BuildMud(Material fx)
    {
        Random.InitState(9);
        float R = 2.3f;
        int seg = 48;
        // prstence: (poměr poloměru, výška) – mokrá hladina, vyvýšený okraj z vysychajícího bahna, napojení na zem
        Vector2[] rings = { new Vector2(0.72f, 0.06f), new Vector2(0.86f, 0.09f), new Vector2(1f, 0.0f) };
        var v = new List<Vector3> { new Vector3(0f, 0.06f, 0f) };
        var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        var tri = new List<int>();
        float o1 = Random.value * 10f, o2 = Random.value * 10f;
        int rc = rings.Length;
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float rr = R * (1f + 0.18f * (Mathf.PerlinNoise(Mathf.Cos(a) + o1, Mathf.Sin(a) + o2) - 0.5f) * 2f);
            float rx = rr * 0.8f, rz = rr * 1.15f;
            foreach (Vector2 ring in rings)
            {
                v.Add(new Vector3(Mathf.Cos(a) * rx * ring.x, ring.y, Mathf.Sin(a) * rz * ring.x));
                uv.Add(new Vector2(Mathf.Cos(a) * ring.x * 0.5f + 0.5f, Mathf.Sin(a) * ring.x * 0.5f + 0.5f));
            }
        }
        for (int i = 0; i < seg; i++)
        {
            int cur = 1 + i * rc, nxt = 1 + (i + 1) * rc;
            tri.AddRange(new[] { 0, nxt, cur });
            for (int k = 0; k < rc - 1; k++)
                tri.AddRange(new[] { cur + k, nxt + k, cur + k + 1, cur + k + 1, nxt + k, nxt + k + 1 });
        }
        var mesh = new Mesh { name = "Mud" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        Mesh bubble = Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.95f, 0.3f), new Vector2(0.7f, 0.7f), new Vector2(0.35f, 0.93f), new Vector2(0f, 1f) }, 12, 1f);
        bubble.name = "MudBubble";
        SaveMeshes(new List<Mesh> { mesh, bubble }, "Mud_Meshes");

        // textura: tmavá lesklá mokrá hladina s vlnkami, světlejší matný popraskaný okraj
        // (alfa = hladkost: mokré se leskne, okraj ne)
        int sz = 256;
        var col = new Color[sz * sz]; var h = new float[sz, sz];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz, w = y / (float)sz;
                float n = Mathf.PerlinNoise(u * 8f, w * 8f) * 0.6f + Mathf.PerlinNoise(u * 25f + 5f, w * 25f) * 0.4f;
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (w - 0.5f) * (w - 0.5f)) * 2f;
                float wet = 1f - Mathf.SmoothStep(0.66f, 0.76f, r + (n - 0.5f) * 0.08f);
                float ripple = Mathf.Sin(r * 60f + n * 6f) * 0.5f + 0.5f;
                Color wetC = Color.Lerp(new Color(0.07f, 0.045f, 0.025f), new Color(0.16f, 0.1f, 0.06f), n * 0.7f + ripple * 0.15f);
                float crack = Mathf.Abs(Mathf.PerlinNoise(u * 30f, w * 30f) - 0.5f) < 0.03f ? 1f : 0f;
                Color dryC = Color.Lerp(new Color(0.36f, 0.25f, 0.15f), new Color(0.5f, 0.38f, 0.24f), n);
                dryC = Color.Lerp(dryC, new Color(0.2f, 0.13f, 0.08f), crack * 0.7f);
                Color c = Color.Lerp(dryC, wetC, wet);
                c.a = Mathf.Lerp(0.2f, 0.95f, wet);
                col[y * sz + x] = c;
                h[y, x] = wet * ripple * 0.15f + (1f - wet) * (n - crack * 0.5f);
            }
        Material m = Mat("M_Mud", Color.white, SaveTex(col, sz, "Mud_Color", false), SaveTex(NormalFromHeight(h, sz, 2.5f), sz, "Mud_Normal", true), 1f);
        m.SetFloat("_SmoothnessTextureChannel", 1f);
        m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        Material mb = Mat("M_MudBubble", new Color(0.1f, 0.07f, 0.04f), null, null, 0.95f);

        var root = new GameObject("MudPuddle");
        MeshObj("Visual", root.transform, mesh, m);
        var bubbles = new List<Transform>();
        for (int i = 0; i < 4; i++)
        {
            var b = MeshObj("Bubble", root.transform, bubble, mb);
            b.transform.localPosition = new Vector3(Random.Range(-0.9f, 0.9f), 0.05f, Random.Range(-1.3f, 1.3f));
            b.transform.localScale = Vector3.zero;
            bubbles.Add(b.transform);
        }
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(R * 1.5f, 2f, R * 2.1f);
        box.center = new Vector3(0f, 1f, 0f);
        var mp = root.AddComponent<MudPuddle>();
        mp.fxMaterial = fx;
        mp.bubbles = bubbles.ToArray();
        return SavePrefab(root, "MudPuddle");
    }

    // =====================================================================================
    // POLENO
    GameObject BuildLog()
    {
        float L = 2.2f, R = 0.32f;
        // plášť: lathe podél osy Y, pak otočit na osu X
        var prof = new List<Vector2>();
        for (int i = 0; i <= 10; i++) prof.Add(new Vector2(R * (1f + 0.04f * Mathf.Sin(i * 1.7f)), -L / 2f + L * i / 10f));
        Mesh side = Lathe(prof.ToArray(), 20, 1.5f);
        Mesh caps = LogCaps(R, L, 20);
        var rotX = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f));
        side = Transform(side, rotX); side.name = "LogSide";
        caps = Transform(caps, rotX); caps.name = "LogCaps";
        SaveMeshes(new List<Mesh> { side, caps }, "Log_Meshes");

        Material bark = AssetDatabase.LoadAssetAtPath<Material>(NM + "M_Bark_NormalTree.mat");
        if (bark == null) bark = Mat("M_LogBark", new Color(0.35f, 0.24f, 0.14f), null, null, 0.2f);
        int sz = 256; var col = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz - 0.5f, w = y / (float)sz - 0.5f;
                float r = Mathf.Sqrt(u * u + w * w) * 2f;
                float rings = Mathf.Sin(r * 38f + Mathf.PerlinNoise(u * 6f, w * 6f) * 4f) * 0.5f + 0.5f;
                Color c = Color.Lerp(new Color(0.72f, 0.55f, 0.33f), new Color(0.55f, 0.38f, 0.2f), rings * 0.7f);
                if (r > 0.86f) c = new Color(0.3f, 0.2f, 0.12f);
                c.a = 1f; col[y * sz + x] = c;
            }
        Material end = Mat("M_LogEnd", Color.white, SaveTex(col, sz, "LogEnd_Color", false), null, 0.15f);

        var root = new GameObject("RollingLog");
        MeshObj("Side", root.transform, side, bark);
        MeshObj("Caps", root.transform, caps, end);
        var cap = root.AddComponent<CapsuleCollider>();
        cap.direction = 0; cap.radius = R; cap.height = L;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        var rl = root.AddComponent<RollingLog>();
        rl.radius = R;
        return SavePrefab(root, "RollingLog");
    }

    static Mesh LogCaps(float R, float L, int seg)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int e = -1; e <= 1; e += 2)
        {
            int c = v.Count;
            v.Add(new Vector3(0f, e * L / 2f, 0f)); uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Sin(a) * R * 1.02f, e * L / 2f, Mathf.Cos(a) * R * 1.02f));
                uv.Add(new Vector2(Mathf.Sin(a) * 0.5f + 0.5f, Mathf.Cos(a) * 0.5f + 0.5f));
            }
            for (int i = 0; i < seg; i++)
                if (e > 0) tri.AddRange(new[] { c, c + 1 + i, c + 2 + i });
                else tri.AddRange(new[] { c, c + 2 + i, c + 1 + i });
        }
        var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // =====================================================================================
    // CÍLOVÁ BRÁNA
    void BuildFinishGate(TrackBuilder tb, TrackInfo info, TrackGenerator.Sample s0, Transform parent)
    {
        Material bark = AssetDatabase.LoadAssetAtPath<Material>(NM + "M_Bark_NormalTree.mat");
        if (bark == null) bark = Mat("M_LogBark", new Color(0.35f, 0.24f, 0.14f), null, null, 0.2f);

        // šachovnice
        int w = 256, hgt = 64; var col = new Color[w * hgt];
        for (int y = 0; y < hgt; y++)
            for (int x = 0; x < w; x++)
            {
                bool black = ((x / 32) + (y / 32)) % 2 == 0;
                col[y * w + x] = black ? new Color(0.06f, 0.06f, 0.06f) : new Color(0.96f, 0.96f, 0.93f);
            }
        var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, true); tex.SetPixels(col); tex.Apply();
        string path = $"{Dir}/Checker.png"; File.WriteAllBytes(path, tex.EncodeToPNG()); DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.filterMode = FilterMode.Point; imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
        Texture2D checker = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        Material mBanner = Mat("M_Checker", Color.white, checker, null, 0.2f);
        mBanner.SetFloat("_Cull", 0f);
        Material mFlag = Mat("M_Flag", new Color(0.9f, 0.2f, 0.15f), null, null, 0.3f);
        mFlag.SetFloat("_Cull", 0f);

        float half = tb.roadWidth / 2f + 1.3f;
        float postH = 4.6f;
        var gate = new GameObject("FinishGate").transform;
        gate.SetParent(parent);
        gate.SetPositionAndRotation(s0.pos, Quaternion.LookRotation(s0.fwd));

        Mesh post = Lathe(new[] { new Vector2(0.24f, 0f), new Vector2(0.22f, postH * 0.5f), new Vector2(0.2f, postH), new Vector2(0f, postH + 0.05f) }, 16, 2f);
        post.name = "GatePost";
        Mesh beam = Transform(Lathe(new[] { new Vector2(0f, -half - 0.4f), new Vector2(0.17f, -half - 0.38f), new Vector2(0.17f, half + 0.38f), new Vector2(0f, half + 0.4f) }, 14, 4f),
                              Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f)));
        beam.name = "GateBeam";
        Mesh banner = Quad(half * 2f - 0.8f, 1.1f, 6f, 1f); banner.name = "GateBanner";
        Mesh ground = FlatQuad(tb.roadWidth + 1f, 1.4f, (tb.roadWidth + 1f) / 1.4f * 0.5f, 1f); ground.name = "FinishGround";
        Mesh flag = Flag(0.9f, 0.55f); flag.name = "GateFlag";
        SaveMeshes(new List<Mesh> { post, beam, banner, ground, flag }, "FinishGate_Meshes");

        for (int sd = -1; sd <= 1; sd += 2)
        {
            var p = MeshObj(sd < 0 ? "Post_L" : "Post_R", gate, post, bark);
            p.transform.localPosition = new Vector3(sd * half, -0.3f, 0f);
            var cc = p.AddComponent<CapsuleCollider>();
            cc.radius = 0.25f; cc.height = postH; cc.center = new Vector3(0f, postH / 2f, 0f);
            p.layer = TrackGenerator.Layer("Wall");
            var f = MeshObj("Flag", p.transform, flag, mFlag);
            f.transform.localPosition = new Vector3(0f, postH - 0.1f, 0f);
            f.transform.localRotation = Quaternion.Euler(0f, sd < 0 ? 180f : 0f, 0f);
        }
        var b = MeshObj("Beam", gate, beam, bark);
        b.transform.localPosition = new Vector3(0f, postH - 0.45f, 0f);
        var bn = MeshObj("Banner", gate, banner, mBanner);
        bn.transform.localPosition = new Vector3(0f, postH - 1.25f, 0f);
        var g = MeshObj("FinishGround", gate, ground, mBanner);
        g.transform.localPosition = new Vector3(0f, 0.03f, 0f);

        // starou bílou čáru schovat
        var line = GameObject.Find("FinishLine");
        if (line != null) { Undo.RecordObject(line, "Hide line"); line.SetActive(false); }
    }

    // =====================================================================================
    // pomocné funkce
    static Mesh Lathe(Vector2[] prof, int seg, float uScale)
    {
        // prof: (poloměr, výška) od spodu nahoru
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float total = 0f; var acc = new float[prof.Length];
        for (int i = 1; i < prof.Length; i++) { total += Vector2.Distance(prof[i], prof[i - 1]); acc[i] = total; }
        for (int i = 0; i < prof.Length; i++)
        {
            Vector2 a = prof[Mathf.Max(0, i - 1)], b = prof[Mathf.Min(prof.Length - 1, i + 1)];
            float dr = b.x - a.x, dy = b.y - a.y;
            Vector2 nn = new Vector2(dy, -dr).normalized;
            for (int j = 0; j <= seg; j++)
            {
                float ph = j / (float)seg * Mathf.PI * 2f;
                float sx = Mathf.Sin(ph), cz = Mathf.Cos(ph);
                v.Add(new Vector3(sx * prof[i].x, prof[i].y, cz * prof[i].x));
                n.Add(new Vector3(sx * nn.x, nn.y, cz * nn.x).normalized);
                uv.Add(new Vector2(j / (float)seg * uScale, total > 0f ? acc[i] / total : 0f));
            }
        }
        for (int i = 0; i < prof.Length - 1; i++)
            for (int j = 0; j < seg; j++)
            {
                int a = i * (seg + 1) + j, b = a + seg + 1;
                tri.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
        var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    static Mesh Star(int lobes, float radius, float inner, float y, float droop)
    {
        var v = new List<Vector3> { new Vector3(0f, y + 0.01f, 0f) }; var tri = new List<int>();
        int seg = lobes * 8;
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float r = inner + (radius - inner) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * lobes / 2f)), 0.6f);
            v.Add(new Vector3(Mathf.Sin(a) * r, y - droop * (r / radius) * (r / radius), Mathf.Cos(a) * r));
        }
        for (int i = 1; i <= seg; i++) { tri.AddRange(new[] { 0, i, i + 1 }); }
        var m = new Mesh(); m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static Mesh Quad(float w, float h, float u, float vv)
    {
        var m = new Mesh();
        m.SetVertices(new List<Vector3> { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0) });
        m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(u, 0), new Vector2(0, vv), new Vector2(u, vv) });
        m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static Mesh FlatQuad(float w, float d, float u, float vv)
    {
        var m = new Mesh();
        m.SetVertices(new List<Vector3> { new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0, -d / 2), new Vector3(-w / 2, 0, d / 2), new Vector3(w / 2, 0, d / 2) });
        m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(u, 0), new Vector2(0, vv), new Vector2(u, vv) });
        m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static Mesh Flag(float w, float h)
    {
        var m = new Mesh();
        m.SetVertices(new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, h, 0), new Vector3(w, h * 0.55f, 0.05f) });
        m.SetTriangles(new[] { 0, 1, 2 }, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static Mesh Transform(Mesh src, Matrix4x4 mat)
    {
        var m = new Mesh();
        m.CombineMeshes(new[] { new CombineInstance { mesh = src, transform = mat } }, true, true);
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    static GameObject MeshObj(string n, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void SaveMeshes(List<Mesh> meshes, string name)
    {
        string path = $"{Dir}/{name}.asset";
        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(meshes[0], path);
        for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], path);
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        string path = $"{Dir}/{name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        DestroyImmediate(go);
        return prefab;
    }

    static Texture2D SaveTex(Color[] px, int size, string name, bool normal)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.SetPixels(px); tex.Apply();
        return SaveTex(tex, name, normal);
    }

    static Texture2D SaveTex(Texture2D tex, int size, string name, bool normal) => SaveTex(tex, name, normal);

    static Texture2D SaveTex(Texture2D tex, string name, bool normal)
    {
        string path = $"{Dir}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D NormalFromHeight(float[,] h, int size, float strength)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float l = h[y, (x - 1 + size) % size], r = h[y, (x + 1) % size];
                float d = h[(y - 1 + size) % size, x], u = h[(y + 1) % size, x];
                Vector3 n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    static Material Mat(string n, Color color, Texture2D albedo, Texture2D normal, float smooth)
    {
        string path = $"{Dir}/{n}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", albedo);
        m.SetTexture("_BumpMap", normal);
        if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material FxMaterial()
    {
        string path = $"{Dir}/M_FX.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;

        // měkké kolečko
        int sz = 64; var px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(sz / 2f, sz / 2f)) / (sz / 2f);
                float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.5f, 1f, d));
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); tex.SetPixels(px); tex.Apply();
        string tp = $"{Dir}/FX_Dot.png"; File.WriteAllBytes(tp, tex.EncodeToPNG()); DestroyImmediate(tex);
        AssetDatabase.ImportAsset(tp);
        var imp = (TextureImporter)AssetImporter.GetAtPath(tp); imp.alphaIsTransparency = true; imp.SaveAndReimport();

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        m = new Material(sh);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}

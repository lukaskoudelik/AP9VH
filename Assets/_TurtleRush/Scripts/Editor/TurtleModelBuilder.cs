using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Turtle Rush > Turtle Model Builder: vygeneruje stylizovaný model želvy (krunýř se štítky, tělo, krk, hlava
/// s očima, 4 nohy s drápy, ocásek) včetně textur a materiálů, uloží ho jako prefab a umí ho nasadit
/// na vybranou želvu (s TurtleController) i s procedurální animací (TurtleAnimator).
/// Model: +Z = dopředu, chodidla na y = 0, délka ~1,7 m.
/// </summary>
public class TurtleModelBuilder : EditorWindow
{
    string modelName = "Turtle_Green";
    Color shellLight = new Color(0.55f, 0.48f, 0.26f);
    Color shellDark = new Color(0.24f, 0.2f, 0.1f);
    Color skinLight = new Color(0.52f, 0.66f, 0.32f);
    Color skinDark = new Color(0.26f, 0.36f, 0.16f);
    Color plastron = new Color(0.86f, 0.78f, 0.52f);
    int seed = 1;
    string shape = "Classic";
    // parametry tvaru
    Vector3 shellR = new Vector3(0.58f, 0.36f, 0.72f);
    float shellFlare = 0.07f, headScale = 1f, legScale = 1f, rootScale = 1f;
    bool knobs;
    int style; // 0 klasická, 1 malá (hladší, puntíky), 2 silná (hrubý hrbolatý pancíř)
    static readonly string[] Shapes = { "Classic", "Small", "Strong" };

    const string Root = "Assets/_TurtleRush/Models/Turtle";

    [MenuItem("Turtle Rush/Turtle Model Builder")]
    static void Open() => GetWindow<TurtleModelBuilder>("Turtle Model");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("1) Nastavte barvy a název.  2) Vytvořit model.  3) Vyberte želvu (kořen s TurtleController, ideálně v otevřeném prefabu) a Nasadit.", MessageType.Info);
        modelName = EditorGUILayout.TextField("Název", modelName);
        GUILayout.Label("Krunýř", EditorStyles.boldLabel);
        shellLight = EditorGUILayout.ColorField("Světlá", shellLight);
        shellDark = EditorGUILayout.ColorField("Tmavá", shellDark);
        plastron = EditorGUILayout.ColorField("Břišní štít", plastron);
        GUILayout.Label("Kůže", EditorStyles.boldLabel);
        skinLight = EditorGUILayout.ColorField("Světlá", skinLight);
        skinDark = EditorGUILayout.ColorField("Tmavá", skinDark);
        seed = EditorGUILayout.IntField("Vzor (seed)", seed);
        int si = Mathf.Max(0, System.Array.IndexOf(Shapes, shape));
        si = EditorGUILayout.Popup("Tvar", si, new[] { "Klasická", "Malá", "Silná" });
        shape = Shapes[si];

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Zelená")) ApplyPreset("Green");
        if (GUILayout.Button("Pouštní")) ApplyPreset("Desert");
        if (GUILayout.Button("Tmavá")) ApplyPreset("Dark");
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        if (GUILayout.Button("Vytvořit model", GUILayout.Height(28))) Build();
        GUI.enabled = Selection.activeGameObject != null;
        if (GUILayout.Button("Nasadit na vybranou želvu", GUILayout.Height(28))) Deploy(Selection.activeGameObject);
        GUI.enabled = true;
    }

    void ApplyShape(string key)
    {
        shape = key;
        switch (key)
        {
            case "Small":  shellR = new Vector3(0.55f, 0.42f, 0.62f); shellFlare = 0.04f; headScale = 1.22f; legScale = 0.9f;  rootScale = 0.8f;  knobs = false; style = 1; break;
            case "Strong": shellR = new Vector3(0.66f, 0.44f, 0.8f);  shellFlare = 0.1f;  headScale = 1.12f; legScale = 1.3f;  rootScale = 1.15f; knobs = true;  style = 2; break;
            default:       shellR = new Vector3(0.58f, 0.36f, 0.72f); shellFlare = 0.07f; headScale = 1f;    legScale = 1f;    rootScale = 1f;    knobs = false; style = 0; break;
        }
    }

    void ApplyPreset(string key)
    {
        switch (key)
        {
            case "Desert": Preset("Turtle_Desert", new Color(0.82f, 0.6f, 0.3f), new Color(0.45f, 0.27f, 0.1f), new Color(0.75f, 0.66f, 0.45f), new Color(0.45f, 0.38f, 0.22f)); seed = 2; break;
            case "Dark": Preset("Turtle_Dark", new Color(0.3f, 0.34f, 0.32f), new Color(0.1f, 0.12f, 0.11f), new Color(0.42f, 0.5f, 0.38f), new Color(0.18f, 0.24f, 0.16f)); seed = 3; break;
            default: Preset("Turtle_Green", new Color(0.55f, 0.48f, 0.26f), new Color(0.24f, 0.2f, 0.1f), new Color(0.52f, 0.66f, 0.32f), new Color(0.26f, 0.36f, 0.16f)); seed = 1; break;
        }
    }

    /// <summary>Vrátí prefab modelu předvolby (Green / Desert / Dark); pokud ještě neexistuje, vytvoří ho.</summary>
    public static GameObject EnsurePreset(string key) => EnsureModel("Classic", key);

    /// <summary>Model daného tvaru (Classic / Small / Strong) a skinu (Green / Desert / Dark). Když chybí, vytvoří ho.</summary>
    public static GameObject EnsureModel(string shapeKey, string skinKey, bool rebuild = false)
    {
        var b = CreateInstance<TurtleModelBuilder>();
        b.ApplyPreset(skinKey);
        b.ApplyShape(shapeKey);
        if (shapeKey == "Strong")
        {
            b.shellDark *= 0.7f;
            b.shellLight = Color.Lerp(b.shellLight, new Color(0.62f, 0.4f, 0.24f), 0.35f);
            b.skinDark *= 0.8f;
        }
        b.modelName = $"Turtle_{shapeKey}_{skinKey}";
        if (rebuild) { b.Build(); var built = AssetDatabase.LoadAssetAtPath<GameObject>(b.PrefabPath); DestroyImmediate(b); return built; }
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(b.PrefabPath);
        if (existing == null) { b.Build(); existing = AssetDatabase.LoadAssetAtPath<GameObject>(b.PrefabPath); }
        DestroyImmediate(b);
        return existing;
    }

    void Preset(string n, Color sl, Color sd, Color kl, Color kd)
    { modelName = n; shellLight = sl; shellDark = sd; skinLight = kl; skinDark = kd; }

    // =====================================================================================
    string Dir => $"{Root}/{modelName}";
    string PrefabPath => $"{Root}/{modelName}.prefab";

    void Build()
    {
        EnsureFolder(Root); EnsureFolder(Dir);

        // --- textury ---
        Random.InitState(seed);
        var (shellCol, shellNrm) = ShellTextures(512);
        var (skinCol, skinNrm) = SkinTextures(256);
        Texture2D tShell = SaveTex(shellCol, "Shell_Color", false, TextureWrapMode.Clamp);
        Texture2D tShellN = SaveTex(shellNrm, "Shell_Normal", true, TextureWrapMode.Clamp);
        Texture2D tSkin = SaveTex(skinCol, "Skin_Color", false, TextureWrapMode.Repeat);
        Texture2D tSkinN = SaveTex(skinNrm, "Skin_Normal", true, TextureWrapMode.Repeat);

        // --- materiály ---
        Material mShell = Mat("M_Shell", Color.white, tShell, tShellN, 0.4f, Vector2.one);
        Material mSkin = Mat("M_Skin", Color.white, tSkin, tSkinN, 0.25f, new Vector2(3f, 3f));
        Material mPlastron = Mat("M_Plastron", plastron, null, tSkinN, 0.3f, new Vector2(2f, 2f));
        Material mClaw = Mat("M_Claw", new Color(0.85f, 0.8f, 0.68f), null, null, 0.5f, Vector2.one);
        Material mEye = Mat("M_Eye", new Color(0.03f, 0.03f, 0.03f), null, null, 0.95f, Vector2.one);
        Material mEyeWhite = Mat("M_EyeShine", Color.white, null, null, 0.9f, Vector2.one);
        mEyeWhite.EnableKeyword("_EMISSION");
        mEyeWhite.SetColor("_EmissionColor", Color.white * 0.6f);

        var meshes = new List<Mesh>();
        Mesh M(Mesh m, string n) { m.name = n; meshes.Add(m); return m; }

        // --- hierarchie ---
        var root = new GameObject(modelName);
        var rig = root.AddComponent<TurtleRig>();
        float kx = shellR.x / 0.58f, kz = shellR.z / 0.72f;

        // celé tělo pod "Scale" uzlem – velikost postavy (malá/silná)
        var scaleNode = Node("Scale", root.transform, Vector3.zero);
        scaleNode.localScale = Vector3.one * rootScale;
        var body = Node("Body", scaleNode, new Vector3(0f, 0f, 0f));
        rig.body = body;

        // krunýř (kopule s rozšířeným okrajem) + břišní štít + měkké tělo mezi nimi
        Part("Shell", body, Vector3.zero, M(Ellipsoid(shellR, new Vector3(0f, 0.2f, 0f), 40, 20, 0f, 0.56f, true, shellFlare), "Shell"), mShell);
        Part("Plastron", body, Vector3.zero, M(Ellipsoid(new Vector3(0.5f * kx, 0.07f, 0.64f * kz), new Vector3(0f, 0.17f, 0f), 32, 10, 0.5f, 1f, false), "Plastron"), mPlastron);
        Part("SoftBody", body, Vector3.zero, M(Ellipsoid(new Vector3(0.5f * kx, 0.12f, 0.64f * kz), new Vector3(0f, 0.2f, 0f), 28, 12, 0f, 1f, false), "SoftBody"), mSkin);

        // krk a hlava
        // hrboly na krunýři silné želvy
        if (knobs)
        {
            Material mKnob = Mat("M_Knob", Color.Lerp(shellDark, shellLight, 0.35f), null, null, 0.35f, Vector2.one);
            var knobPos = new List<Vector2>();
            foreach (float z in new[] { -0.66f, -0.44f, -0.22f, 0f, 0.22f, 0.44f, 0.66f }) knobPos.Add(new Vector2(0f, z));
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -0.55f, -0.27f, 0f, 0.27f, 0.55f }) knobPos.Add(new Vector2(0.5f * sx, z));
                foreach (float z in new[] { -0.4f, -0.13f, 0.13f, 0.4f }) knobPos.Add(new Vector2(0.82f * sx, z));
            }
            Mesh knob = M(Ellipsoid(new Vector3(0.08f, 0.15f, 0.1f), Vector3.zero, 12, 8, 0f, 0.55f, false), "Knob");
            foreach (Vector2 k in knobPos)
            {
                float x = k.x * shellR.x, z = k.y * shellR.z;
                float h = Mathf.Sqrt(Mathf.Max(0f, 1f - (x * x) / (shellR.x * shellR.x) - (z * z) / (shellR.z * shellR.z)));
                Vector3 pos = new Vector3(x, 0.2f + shellR.y * h - 0.02f, z);
                Vector3 n = new Vector3(x / (shellR.x * shellR.x), (pos.y - 0.2f) / (shellR.y * shellR.y), z / (shellR.z * shellR.z)).normalized;
                var kn = Node("Knob", body, pos);
                kn.localRotation = Quaternion.FromToRotation(Vector3.up, n);
                kn.gameObject.AddComponent<MeshFilter>().sharedMesh = knob;
                kn.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mKnob;
            }
        }

        var neck = Node("Neck", body, new Vector3(0f, 0.25f, 0.52f * kz));
        rig.neck = neck;
        Part("NeckMesh", neck, Vector3.zero, M(Ellipsoid(new Vector3(0.12f, 0.12f, 0.24f), new Vector3(0f, 0.02f, 0.12f), 20, 12, 0f, 1f, false), "Neck"), mSkin);
        var head = Node("Head", neck, new Vector3(0f, 0.07f, 0.3f));
        rig.head = head;
        head.localScale = Vector3.one * headScale;
        Part("HeadMesh", head, Vector3.zero, M(Combine(
            (Ellipsoid(new Vector3(0.16f, 0.14f, 0.2f), new Vector3(0f, 0.02f, 0.06f), 24, 14, 0f, 1f, false), Matrix4x4.identity),
            (Ellipsoid(new Vector3(0.12f, 0.09f, 0.12f), new Vector3(0f, -0.01f, 0.17f), 20, 10, 0f, 1f, false), Matrix4x4.identity)), "Head"), mSkin);
        for (int s = -1; s <= 1; s += 2)
        {
            var eye = Node(s < 0 ? "Eye_L" : "Eye_R", head, new Vector3(0.105f * s, 0.07f, 0.14f));
            Part("Pupil", eye, Vector3.zero, M(Ellipsoid(Vector3.one * 0.042f, Vector3.zero, 16, 10, 0f, 1f, false), "Eye"), mEye);
            Part("Shine", eye, new Vector3(0.012f * s, 0.018f, 0.03f), M(Ellipsoid(Vector3.one * 0.012f, Vector3.zero, 8, 6, 0f, 1f, false), "EyeShine"), mEyeWhite);
            rig.eyes[s < 0 ? 0 : 1] = eye;
            Part("Nostril", head, new Vector3(0.03f * s, 0.035f, 0.285f), M(Ellipsoid(Vector3.one * 0.01f, Vector3.zero, 6, 4, 0f, 1f, false), "Nostril"), mEye);
        }
        // úsměv – tenká tmavá linka
        Part("Mouth", head, Vector3.zero, M(Ellipsoid(new Vector3(0.1f, 0.006f, 0.08f), new Vector3(0f, -0.035f, 0.2f), 16, 4, 0.45f, 0.75f, false), "Mouth"), mEye);

        // nohy (pivot v kyčli, chodidlo na zemi)
        Vector3[] hips = { new Vector3(-0.4f * kx, 0.2f, 0.36f * kz), new Vector3(0.4f * kx, 0.2f, 0.36f * kz), new Vector3(-0.38f * kx, 0.2f, -0.38f * kz), new Vector3(0.38f * kx, 0.2f, -0.38f * kz) };
        string[] legNames = { "Leg_FL", "Leg_FR", "Leg_BL", "Leg_BR" };
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float side = i % 2 == 0 ? -1f : 1f;
            var leg = Node(legNames[i], body, hips[i]);
            rig.legs[i] = leg;
            leg.localScale = new Vector3(legScale, 1f, legScale);
            float out_ = 0.14f * side;
            var upper = Ellipsoid(new Vector3(0.11f, 0.15f, 0.11f), new Vector3(out_ * 0.5f, -0.06f, 0f), 16, 10, 0f, 1f, false);
            var foot = Ellipsoid(new Vector3(front ? 0.13f : 0.12f, 0.055f, front ? 0.17f : 0.14f), new Vector3(out_, -0.16f, front ? 0.05f : 0.02f), 16, 8, 0f, 1f, false);
            Part("LegMesh", leg, Vector3.zero, M(Combine((upper, Matrix4x4.identity), (foot, Matrix4x4.identity)), "Leg_" + i), mSkin);
            for (int c = -1; c <= 1; c++)
            {
                Vector3 cp = new Vector3(out_ + c * 0.055f, -0.18f, (front ? 0.05f : 0.02f) + (front ? 0.16f : 0.13f) - Mathf.Abs(c) * 0.02f);
                Part("Claw", leg, Vector3.zero, M(Ellipsoid(new Vector3(0.022f, 0.02f, 0.035f), cp, 8, 6, 0f, 1f, false), "Claw"), mClaw);
            }
        }

        // ocásek
        var tail = Node("Tail", body, new Vector3(0f, 0.18f, -0.62f * kz));
        rig.tail = tail;
        Part("TailMesh", tail, Vector3.zero, M(Ellipsoid(new Vector3(0.06f, 0.05f, 0.16f), new Vector3(0f, -0.02f, -0.1f), 12, 8, 0f, 1f, false), "Tail"), mSkin);

        // --- uložení sítí do jednoho assetu ---
        string meshPath = $"{Dir}/{modelName}_Meshes.asset";
        if (AssetDatabase.LoadAssetAtPath<Object>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(meshes[0], meshPath);
        for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], meshPath);
        AssetDatabase.SaveAssets();

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        DestroyImmediate(root);
        AssetDatabase.Refresh();
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        Debug.Log($"Model želvy uložen: {PrefabPath}");
    }

    void Deploy(GameObject target)
    {
        var ctrl = target.GetComponentInParent<TurtleController>();
        if (ctrl == null) { Debug.LogError("Vyberte želvu (objekt s TurtleController)."); return; }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) { Debug.LogError("Model zatím neexistuje – nejdřív Vytvořit model."); return; }
        GameObject t = ctrl.gameObject;

        // starý vizuál (potomci s renderery a bez collideru) vypnout, nic se nemaže
        var children = new List<Transform>();
        foreach (Transform child in t.transform) children.Add(child);
        foreach (Transform child in children)
        {
            if (child.GetComponentInChildren<TurtleRig>(true) != null) { Undo.DestroyObjectImmediate(child.gameObject); continue; }
            bool visual = child.GetComponentInChildren<Renderer>(true) != null && child.GetComponentInChildren<Collider>(true) == null;
            if (visual && child.gameObject.activeSelf)
            {
                Undo.RecordObject(child.gameObject, "Hide old visual");
                child.gameObject.SetActive(false);
                if (!child.name.StartsWith("_Old")) child.name = "_OldVisual_" + child.name;
            }
        }

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, t.transform);
        Undo.RegisterCreatedObjectUndo(model, "Turtle model");
        // chodidla na spodní okraj collideru
        float bottom = 0f;
        var col = t.GetComponent<Collider>();
        if (col is CapsuleCollider cap)
            bottom = cap.center.y - (cap.direction == 1 ? cap.height / 2f : cap.radius);
        else if (col is BoxCollider box)
            bottom = box.center.y - box.size.y / 2f;
        else if (col is SphereCollider sph)
            bottom = sph.center.y - sph.radius;
        else if (col != null)
            bottom = t.transform.InverseTransformPoint(col.bounds.min).y;
        model.transform.localPosition = new Vector3(0f, bottom, 0f);
        model.transform.localRotation = Quaternion.identity;

        var anim = t.GetComponent<TurtleAnimator>();
        if (anim == null) anim = Undo.AddComponent<TurtleAnimator>(t);
        Undo.RecordObject(anim, "Rig");
        anim.rig = model.GetComponent<TurtleRig>();
        EditorUtility.SetDirty(t);
        Debug.Log($"Model {modelName} nasazen na {t.name}.");
    }

    // =====================================================================================
    // pomocné funkce – hierarchie
    static Transform Node(string n, Transform parent, Vector3 pos)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    static void Part(string n, Transform parent, Vector3 pos, Mesh mesh, Material mat)
    {
        var t = Node(n, parent, pos);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        if (n == "Claw" || n == "Pupil" || n == "Shine" || n == "Nostril" || n == "Mouth" || n == "TailMesh")
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // elipsoid (nebo jeho výseč): polární úhel 0 = vršek, 1 = spodek; planarUV = mapování shora (krunýř)
    static Mesh Ellipsoid(Vector3 r, Vector3 c, int seg, int rings, float polarStart, float polarEnd, bool planarUV, float rimFlare = 0f)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= rings; i++)
        {
            float t = (float)i / rings;
            float th = Mathf.Lerp(polarStart, polarEnd, t) * Mathf.PI;
            float sy = Mathf.Cos(th), sr = Mathf.Sin(th);
            float flare = 1f + rimFlare * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 0.56f, th / Mathf.PI));
            for (int j = 0; j <= seg; j++)
            {
                float ph = (float)j / seg * Mathf.PI * 2f;
                Vector3 u = new Vector3(Mathf.Sin(ph) * sr, sy, Mathf.Cos(ph) * sr);
                Vector3 p = new Vector3(u.x * r.x * flare, u.y * r.y, u.z * r.z * flare);
                v.Add(p + c);
                n.Add(new Vector3(u.x / r.x, u.y / r.y, u.z / r.z).normalized);
                uv.Add(planarUV
                    ? new Vector2(p.x / (r.x * (1f + rimFlare)) * 0.5f + 0.5f, p.z / (r.z * (1f + rimFlare)) * 0.5f + 0.5f)
                    : new Vector2((float)j / seg, 1f - t));
            }
        }
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < seg; j++)
            {
                int a = i * (seg + 1) + j, b = a + seg + 1;
                tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        var m = new Mesh();
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    static Mesh Combine(params (Mesh mesh, Matrix4x4 m)[] parts)
    {
        var ci = new CombineInstance[parts.Length];
        for (int i = 0; i < parts.Length; i++) ci[i] = new CombineInstance { mesh = parts[i].mesh, transform = parts[i].m };
        var res = new Mesh();
        res.CombineMeshes(ci, true, true);
        res.RecalculateTangents(); res.RecalculateBounds();
        return res;
    }

    // =====================================================================================
    // textury
    (Texture2D, Texture2D) ShellTextures(int size)
    {
        // středy štítků: 5 hřbetních, 2 × 4 žeberní (v souřadnicích -1..1 shora)
        var seeds = new List<Vector2>();
        if (style == 2)
        {
            foreach (float z in new[] { -0.66f, -0.44f, -0.22f, 0f, 0.22f, 0.44f, 0.66f }) seeds.Add(new Vector2(0f, z));
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -0.55f, -0.27f, 0f, 0.27f, 0.55f }) seeds.Add(new Vector2(0.33f * s, z));
                foreach (float z in new[] { -0.4f, -0.13f, 0.13f, 0.4f }) seeds.Add(new Vector2(0.62f * s, z));
            }
            for (int i = 0; i < seeds.Count; i++) seeds[i] += Random.insideUnitCircle * 0.06f;
        }
        else
        {
            foreach (float z in new[] { -0.62f, -0.32f, 0f, 0.32f, 0.62f }) seeds.Add(new Vector2(0f, z));
            foreach (float s in new[] { -1f, 1f })
                foreach (float z in new[] { -0.5f, -0.17f, 0.17f, 0.5f }) seeds.Add(new Vector2(0.42f * s, z * 1.05f));
            for (int i = 0; i < seeds.Count; i++) seeds[i] += Random.insideUnitCircle * 0.03f;
        }
        int nearest = 0;
        var tint = new float[seeds.Count + 40];
        for (int i = 0; i < tint.Length; i++) tint[i] = Random.value;

        var h = new float[size, size];
        var col = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x / (size - 1f) * 2f - 1f, pz = y / (size - 1f) * 2f - 1f;
                float r = Mathf.Sqrt(px * px + pz * pz);
                float edge, d1; int id;
                if (r > 0.83f)
                {
                    // okrajové štítky
                    float ang = (Mathf.Atan2(pz, px) / (Mathf.PI * 2f) + 1f) * 26f;
                    float fr = ang - Mathf.Floor(ang);
                    id = seeds.Count + (int)Mathf.Floor(ang) % 26;
                    edge = Mathf.Min(Mathf.Min(fr, 1f - fr) * 0.25f, (r - 0.83f) * 1.2f);
                    d1 = Mathf.Abs(fr - 0.5f) * 0.3f;
                }
                else
                {
                    float b1 = float.MaxValue, b2 = float.MaxValue; id = 0;
                    var q = new Vector2(px, pz);
                    for (int i = 0; i < seeds.Count; i++)
                    {
                        float d = Vector2.Distance(q, seeds[i]);
                        if (d < b1) { b2 = b1; b1 = d; id = i; } else if (d < b2) b2 = d;
                    }
                    edge = Mathf.Min((b2 - b1) * 0.5f, (0.83f - r) * 1.2f);
                    d1 = b1;
                    nearest = id;
                }
                float groove = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / (style == 2 ? 0.05f : 0.03f)));
                float rings = Mathf.Sin(d1 * 95f) * 0.5f + 0.5f;
                float noise = Mathf.PerlinNoise(px * 9f + seed, pz * 9f) * 0.5f + Mathf.PerlinNoise(px * 30f, pz * 30f + seed) * 0.5f;
                float height = groove * (0.75f + 0.25f * Mathf.Clamp01(1f - d1 * 2.5f)) + rings * 0.03f * groove;
                float spokes = 0f, moss = 0f, spots = 0f;
                if (style == 2 && r <= 0.83f)
                {
                    // hrubý pancíř: paprskovité rýhy od středu každého štítku, vyvýšený střed a lišejník
                    Vector2 dv = new Vector2(px, pz) - seeds[nearest];
                    float ang = Mathf.Atan2(dv.y, dv.x);
                    spokes = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 4f + nearest)), 6f) * Mathf.Clamp01(d1 * 6f);
                    height += Mathf.Clamp01(1f - d1 * 5f) * 0.6f - spokes * 0.3f;
                    moss = Mathf.Clamp01((Mathf.PerlinNoise(px * 14f + 7f, pz * 14f) - 0.62f) * 5f);
                }
                if (style == 1 && r <= 0.83f)
                {
                    // malá želva: světlé puntíky ve štítcích
                    spots = Mathf.Clamp01((Mathf.PerlinNoise(px * 22f + seed, pz * 22f) - 0.66f) * 6f) * groove;
                }
                h[y, x] = height;

                float t = Mathf.Clamp01(0.35f + tint[id] * 0.4f + (1f - Mathf.Clamp01(d1 * 3f)) * 0.25f);
                Color c = Color.Lerp(shellDark, shellLight, t);
                c = Color.Lerp(c, shellDark, (1f - rings) * 0.12f);
                c *= 0.85f + noise * 0.3f;
                c = Color.Lerp(shellDark * 0.5f, c, 0.25f + 0.75f * groove);
                if (style == 2)
                {
                    c = Color.Lerp(c, shellDark * 0.55f, spokes * 0.5f);
                    c = Color.Lerp(c, shellLight * 1.15f, Mathf.Clamp01(1f - d1 * 6f) * 0.5f);   // světlé vyvýšené středy
                    c = Color.Lerp(c, new Color(0.45f, 0.52f, 0.36f), moss * 0.55f);             // lišejník
                }
                if (style == 1) c = Color.Lerp(c, Color.Lerp(shellLight, new Color(1f, 0.92f, 0.6f), 0.5f), spots * 0.8f);
                c.a = 1f;
                col[y * size + x] = c;
            }
        var tc = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tc.SetPixels(col); tc.Apply();
        return (tc, NormalFromHeight(h, size, 6f));
    }

    (Texture2D, Texture2D) SkinTextures(int size)
    {
        // šupiny: voronoi na opakovatelné mřížce
        int cells = style == 2 ? 8 : style == 1 ? 18 : 14;
        var pts = new Vector2[cells, cells];
        var tint = new float[cells, cells];
        for (int i = 0; i < cells; i++) for (int j = 0; j < cells; j++) { pts[i, j] = new Vector2(Random.value, Random.value); tint[i, j] = Random.value; }
        var h = new float[size, size];
        var col = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size * cells, v = (float)y / size * cells;
                int cx = (int)u, cy = (int)v;
                float b1 = 9f, b2 = 9f; int bi = 0, bj = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int gx = cx + dx, gy = cy + dy;
                        int wx = (gx % cells + cells) % cells, wy = (gy % cells + cells) % cells;
                        Vector2 sp = new Vector2(gx + pts[wx, wy].x, gy + pts[wx, wy].y);
                        float d = Vector2.Distance(new Vector2(u, v), sp);
                        if (d < b1) { b2 = b1; b1 = d; bi = wx; bj = wy; } else if (d < b2) b2 = d;
                    }
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((b2 - b1) / 0.12f));
                h[y, x] = edge * (1f - b1 * 0.4f);
                float n = Mathf.PerlinNoise(u * 0.7f + seed, v * 0.7f);
                Color c = Color.Lerp(skinDark, skinLight, 0.35f + tint[bi, bj] * 0.35f + n * 0.3f);
                c = Color.Lerp(skinDark * 0.6f, c, 0.35f + 0.65f * edge);
                c.a = 1f;
                col[y * size + x] = c;
            }
        var tc = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tc.SetPixels(col); tc.Apply();
        return (tc, NormalFromHeight(h, size, 4f));
    }

    static Texture2D NormalFromHeight(float[,] h, int size, float strength)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float l = h[y, Mathf.Max(0, x - 1)], r = h[y, Mathf.Min(size - 1, x + 1)];
                float d = h[Mathf.Max(0, y - 1), x], u = h[Mathf.Min(size - 1, y + 1), x];
                Vector3 n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    Texture2D SaveTex(Texture2D tex, string n, bool normal, TextureWrapMode wrap)
    {
        string path = $"{Dir}/{modelName}_{n}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.wrapMode = wrap;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    Material Mat(string n, Color color, Texture2D albedo, Texture2D normal, float smooth, Vector2 tiling)
    {
        string path = $"{Dir}/{n}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTexture("_BumpMap", normal);
        if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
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

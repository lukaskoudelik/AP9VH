using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.UI;

/// <summary>
/// Jednoduchá minimapa: tvar trati, značka cíle a tečky všech želv (hráč je žlutý a větší).
/// Vloží se do UI panelu (RaceUIFactory) a trať si najde sama.
/// </summary>
public class MiniMap : MonoBehaviour
{
    public int textureSize = 512;
    [Range(0f, 0.3f)] public float padding = 0.1f;
    public float inset = 16f;
    public Color trackColor = new Color(1f, 0.97f, 0.9f, 0.95f);
    public Color outlineColor = new Color(0.02f, 0.06f, 0.03f, 0.7f);

    RectTransform area;
    Vector2 worldMin;
    float worldScale;    // px textury na metr
    Vector2 texOffset;
    readonly List<(Transform target, RectTransform marker)> markers = new List<(Transform, RectTransform)>();

    IEnumerator Start()
    {
        yield return null; // počkat, až RaceManager posbírá závodníky
        List<Vector3> pts = TrackPoints();
        if (pts.Count < 3) yield break;
        BuildMap(pts);
        BuildMarkers();
    }

    List<Vector3> TrackPoints()
    {
        var pts = new List<Vector3>();
        TrackInfo info = FindFirstObjectByType<TrackInfo>();
        SplineContainer spline = info != null ? info.GetComponent<SplineContainer>() : null;
        if (spline != null)
        {
            for (int i = 0; i < 400; i++) pts.Add((Vector3)spline.EvaluatePosition(i / 400f));
        }
        else
        {
            WaypointPath path = FindFirstObjectByType<WaypointPath>();
            if (path != null) for (int i = 0; i < path.Count; i++) pts.Add(path.GetPoint(i));
        }
        return pts;
    }

    void BuildMap(List<Vector3> pts)
    {
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector3 p in pts) { min = Vector2.Min(min, new Vector2(p.x, p.z)); max = Vector2.Max(max, new Vector2(p.x, p.z)); }
        Vector2 size = max - min;
        float usable = textureSize * (1f - 2f * padding);
        worldScale = usable / Mathf.Max(size.x, size.y);
        worldMin = min;
        texOffset = new Vector2((textureSize - size.x * worldScale) / 2f, (textureSize - size.y * worldScale) / 2f);

        // vykreslení čáry trati (obrys + vnitřek) razítkováním koleček
        int n = textureSize;
        var outer = new float[n * n];
        var inner = new float[n * n];
        Vector2 prev = ToTex(pts[0]);
        for (int i = 1; i <= pts.Count; i++)
        {
            Vector2 cur = ToTex(pts[i % pts.Count]);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(prev, cur)));
            for (int k = 0; k < steps; k++)
            {
                Vector2 c = Vector2.Lerp(prev, cur, k / (float)steps);
                Stamp(outer, c, 11f);
                Stamp(inner, c, 6f);
            }
            prev = cur;
        }
        var px = new Color32[n * n];
        for (int i = 0; i < px.Length; i++)
        {
            Color c = Color.Lerp(outlineColor, trackColor, inner[i]);
            c.a = Mathf.Max(outer[i] * outlineColor.a, inner[i] * trackColor.a);
            px[i] = c;
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        tex.SetPixels32(px);
        tex.Apply();

        area = UIKit.Rect(transform, "Map", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        UIKit.Stretch(area, inset);
        var img = area.gameObject.AddComponent<RawImage>();
        img.texture = tex;
        img.raycastTarget = false;

        // cíl: šachovnicový proužek kolmo na trať
        Vector3 dir = pts[1] - pts[0];
        float ang = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
        var finish = UIKit.Rect(area, "Finish", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToUI(pts[0]), new Vector2(8f, 26f));
        finish.localRotation = Quaternion.Euler(0f, 0f, ang);
        var fi = finish.gameObject.AddComponent<RawImage>();
        fi.texture = Checker();
        fi.uvRect = new Rect(0, 0, 1, 3);
        fi.raycastTarget = false;
    }

    void Stamp(float[] buf, Vector2 c, float r)
    {
        int n = textureSize;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r - 1)), x1 = Mathf.Min(n - 1, Mathf.CeilToInt(c.x + r + 1));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r - 1)), y1 = Mathf.Min(n - 1, Mathf.CeilToInt(c.y + r + 1));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float a = Mathf.Clamp01(r - d + 0.5f);
                int i = y * n + x;
                if (a > buf[i]) buf[i] = a;
            }
    }

    static Texture2D Checker()
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        t.SetPixels32(new[] { new Color32(20, 20, 20, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(20, 20, 20, 255) });
        t.Apply();
        return t;
    }

    Vector2 ToTex(Vector3 w) => new Vector2((w.x - worldMin.x) * worldScale + texOffset.x, (w.z - worldMin.y) * worldScale + texOffset.y);

    Vector2 ToUI(Vector3 w)
    {
        Vector2 t = ToTex(w) / textureSize - new Vector2(0.5f, 0.5f);
        Vector2 size = area.rect.size;
        return new Vector2(t.x * size.x, t.y * size.y);
    }

    void BuildMarkers()
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null) return;
        RectTransform playerMarker = null;
        foreach (RacerProgress r in rm.Racers)
        {
            if (r == null) continue;
            bool player = r.isPlayer;
            float size = player ? 22f : 15f;
            var ring = UIKit.Panel(area, "Marker_" + r.racerName, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                   new Vector2(size + 6f, size + 6f), new Color(0.02f, 0.05f, 0.03f, 0.85f), UIKit.Circle, false);
            UIKit.Panel(ring.transform, "Dot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                        new Vector2(size, size), player ? UIKit.Sun : RacerColor(r), UIKit.Circle, false);
            markers.Add((r.transform, ring.rectTransform));
            if (player) playerMarker = ring.rectTransform;
        }
        if (playerMarker != null) playerMarker.SetAsLastSibling(); // hráč vždy nahoře
    }

    static Color RacerColor(RacerProgress r)
    {
        TurtleRig rig = r.GetComponentInChildren<TurtleRig>();
        string n = rig != null ? rig.name : "";
        if (n.Contains("Desert")) return new Color(0.95f, 0.62f, 0.3f);
        if (n.Contains("Dark")) return new Color(0.55f, 0.6f, 0.58f);
        return new Color(0.45f, 0.8f, 0.4f);
    }

    void LateUpdate()
    {
        if (area == null) return;
        for (int i = 0; i < markers.Count; i++)
        {
            var (target, marker) = markers[i];
            if (target == null || marker == null) continue;
            marker.anchoredPosition = ToUI(target.position);
        }
    }
}

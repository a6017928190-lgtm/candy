using System;
using UnityEngine;

/// <summary>Procedural, editable pastel art kit. No paid assets or network downloads.</summary>
public static class SquishArt
{
    public static Material Mat(string label, Color tint, float gloss = .22f, string texture = null, bool glow = false)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");
        Material m = new Material(shader) { name = label };
        m.color = tint;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", .02f);
        if (!string.IsNullOrEmpty(texture))
        {
            Texture2D image = Resources.Load<Texture2D>("Textures/" + texture);
            if (image != null) { m.mainTexture = image; image.wrapMode = TextureWrapMode.Repeat; }
        }
        if (glow && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", tint * .5f);
        }
        return m;
    }

    public static GameObject Round(string name, Transform parent, Vector3 localPosition, Vector3 size, float radius, Material material, bool solid = false)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = MakeRoundedMesh(size, radius);
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (solid) { BoxCollider bc = go.AddComponent<BoxCollider>(); bc.size = size; }
        return go;
    }

    private static Mesh MakeRoundedMesh(Vector3 size, float radius)
    {
        int seg = 10;
        Vector3 half = size * .5f;
        float rr = Mathf.Min(radius, half.x * .95f, half.y * .95f, half.z * .95f);
        Vector3 core = new Vector3(Mathf.Max(.001f, half.x - rr), Mathf.Max(.001f, half.y - rr), Mathf.Max(.001f, half.z - rr));
        Vector3[] faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        Vector3[] axesU = { Vector3.forward, Vector3.back, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
        Vector3[] axesV = { Vector3.up, Vector3.up, Vector3.forward, Vector3.back, Vector3.up, Vector3.up };
        System.Collections.Generic.List<Vector3> verts = new System.Collections.Generic.List<Vector3>();
        System.Collections.Generic.List<Vector3> norms = new System.Collections.Generic.List<Vector3>();
        System.Collections.Generic.List<Vector2> uvs = new System.Collections.Generic.List<Vector2>();
        System.Collections.Generic.List<int> tris = new System.Collections.Generic.List<int>();
        for (int f = 0; f < faces.Length; f++)
        {
            Vector3 n = faces[f], u = axesU[f], v = axesV[f];
            int start = verts.Count;
            float uHalf = Mathf.Abs(Vector3.Dot(half, Abs(u)));
            float vHalf = Mathf.Abs(Vector3.Dot(half, Abs(v)));
            float nHalf = Mathf.Abs(Vector3.Dot(half, Abs(n)));
            for (int y = 0; y <= seg; y++)
            for (int x = 0; x <= seg; x++)
            {
                float fx = (float)x / seg, fy = (float)y / seg;
                Vector3 raw = n * nHalf + u * ((fx - .5f) * 2f * uHalf) + v * ((fy - .5f) * 2f * vHalf);
                Vector3 inner = new Vector3(Mathf.Clamp(raw.x, -core.x, core.x), Mathf.Clamp(raw.y, -core.y, core.y), Mathf.Clamp(raw.z, -core.z, core.z));
                Vector3 delta = raw - inner;
                Vector3 normal = delta.sqrMagnitude > .00001f ? delta.normalized : n;
                verts.Add(inner + normal * rr);
                norms.Add(normal);
                uvs.Add(new Vector2(fx * Mathf.Max(1, size.x / 2), fy * Mathf.Max(1, size.z / 2)));
            }
            bool flip = Vector3.Dot(Vector3.Cross(u, v), n) < 0f;
            for (int y = 0; y < seg; y++)
            for (int x = 0; x < seg; x++)
            {
                int a = start + y * (seg + 1) + x, b = a + 1, c = a + seg + 1, d = c + 1;
                if (!flip) { tris.Add(a); tris.Add(b); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(c); }
                else { tris.Add(a); tris.Add(d); tris.Add(b); tris.Add(a); tris.Add(c); tris.Add(d); }
            }
        }
        Mesh mesh = new Mesh { name = "Soft beveled block" };
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
    private static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

    public static GameObject Ball(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
    {
        GameObject o = GameObject.CreatePrimitive(PrimitiveType.Sphere); o.name = name;
        if (parent != null) o.transform.SetParent(parent, false);
        o.transform.localPosition = localPosition; o.transform.localScale = size;
        o.GetComponent<Renderer>().sharedMaterial = material;
        Collider temporary=o.GetComponent<Collider>();if(temporary!=null){temporary.enabled=false;UnityEngine.Object.Destroy(temporary);}
        return o;
    }
    public static GameObject Tube(string name, Transform parent, Vector3 localPosition, float radius, float height, Material material)
    {
        GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cylinder); o.name = name;
        if (parent != null) o.transform.SetParent(parent, false);
        o.transform.localPosition = localPosition; o.transform.localScale = new Vector3(radius * 2f, height * .5f, radius * 2f);
        o.GetComponent<Renderer>().sharedMaterial = material;
        // Keep the collider Unity creates for cylinder primitives in stripped player builds.
        CapsuleCollider temporary=o.GetComponent<CapsuleCollider>();if(temporary!=null){temporary.enabled=false;UnityEngine.Object.Destroy(temporary);}
        return o;
    }
    public static GameObject Ring(string name, Transform parent, Vector3 local, float radius, float thickness, Material mat)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        const int segments = 64, sides = 9;
        Vector3[] verts = new Vector3[(segments + 1) * (sides + 1)];
        Vector2[] uvs = new Vector2[verts.Length];
        int[] triangles = new int[segments * sides * 6];
        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            for (int j = 0; j <= sides; j++)
            {
                float b = j * Mathf.PI * 2f / sides;
                verts[i * (sides + 1) + j] = radial * (radius + Mathf.Cos(b) * thickness) + Vector3.forward * (Mathf.Sin(b) * thickness);
                uvs[i * (sides + 1) + j] = new Vector2((float)i / segments, (float)j / sides);
            }
        }
        int t = 0;
        for (int i = 0; i < segments; i++)
        for (int j = 0; j < sides; j++)
        {
            int a = i * (sides + 1) + j, b = a + 1, c = a + sides + 1, d = c + 1;
            triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
            triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
        }
        Mesh mesh = new Mesh { name = "Candy wheel ring" };
        mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = triangles; mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }
}


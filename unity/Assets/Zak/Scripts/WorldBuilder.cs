using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Zak
{
    /// <summary>Fabrique les formes et les matériaux du jeu par code (pas besoin de fichiers 3D pour l'instant).</summary>
    public static class WorldBuilder
    {
        static bool UsesSrp => GraphicsSettings.currentRenderPipeline != null;

        public static Material Opaque(Color c)
        {
            Shader sh = null;
            if (UsesSrp) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            return m;
        }

        /// <summary>Matériau sans lumière, avec transparence (traînée, colonnes d'air, ombre...).</summary>
        public static Material Transparent(Color c, Texture tex = null)
        {
            var m = new Material(Shader.Find("Sprites/Default")) { color = c };
            if (tex != null) m.mainTexture = tex;
            return m;
        }

        public static Texture2D Circle(int size = 128, bool ring = false)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + .5f - r) * (x + .5f - r) + (y + .5f - r) * (y + .5f - r));
                    float a = Mathf.Clamp01(r - d);
                    if (ring) a *= Mathf.Clamp01(d - r * 0.78f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        public static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        /// <summary>Le sol avec la colline de départ.</summary>
        public static Mesh Ground(float xMin, float xMax, float zMin, float zMax, float step)
        {
            int nx = Mathf.CeilToInt((xMax - xMin) / step) + 1, nz = Mathf.CeilToInt((zMax - zMin) / step) + 1;
            var v = new Vector3[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = xMin + i * step, z = zMin + j * step;
                    v[j * nx + i] = new Vector3(x, FlightPhysics.Ground(x, z), z);
                }
            var tri = new int[(nx - 1) * (nz - 1) * 6];
            int k = 0;
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    tri[k++] = a; tri[k++] = c; tri[k++] = b;
                    tri[k++] = b; tri[k++] = c; tri[k++] = d;
                }
            var m = new Mesh { name = "Sol" };
            if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32;
            m.vertices = v;
            m.triangles = tri;
            m.RecalculateNormals();
            return m;
        }

        public static Mesh Torus(float R, float r, int seg = 28, int side = 10)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tri = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= side; j++)
                {
                    float b = j * Mathf.PI * 2f / side;
                    var dir = c * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(c * R + dir * r);
                    n.Add(dir);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b = a + side + 1;
                    tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var m = new Mesh { name = "Anneau" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tri, 0);
            return m;
        }

        /// <summary>Un avion en papier simple (nez vers +z). Visible des deux côtés.</summary>
        public static Mesh PaperPlane()
        {
            Vector3 nose = new Vector3(0f, 0f, 0.45f), tail = new Vector3(0f, 0f, -0.25f);
            Vector3 lTip = new Vector3(-0.32f, 0.04f, -0.25f), rTip = new Vector3(0.32f, 0.04f, -0.25f);
            Vector3 keelN = new Vector3(0f, -0.03f, 0.3f), keelT = new Vector3(0f, -0.1f, -0.22f);
            var faces = new List<Vector3[]>
            {
                new[] { nose, tail, lTip },
                new[] { nose, rTip, tail },
                new[] { nose, keelN, keelT },
                new[] { nose, keelT, tail },
            };
            var v = new List<Vector3>();
            var tri = new List<int>();
            foreach (var f in faces)
            {
                int i = v.Count;
                v.AddRange(f);
                tri.AddRange(new[] { i, i + 1, i + 2 });
                i = v.Count;
                v.AddRange(new[] { f[0], f[2], f[1] });
                tri.AddRange(new[] { i, i + 1, i + 2 });
            }
            var m = new Mesh { name = "Avion" };
            m.SetVertices(v);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            return m;
        }

        public static GameObject Primitive(PrimitiveType type, Material mat, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        public static GameObject Label3D(string text, Vector3 pos, float size, Color color, Transform parent)
        {
            var go = new GameObject("Texte " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size / 10f;
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            return go;
        }
    }
}

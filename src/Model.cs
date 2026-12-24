using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CompanyPet
{
    /// <summary>
    /// The baked models (tools/blender): "pet" is the dog, "props" holds its cage, the kibble bag and the memory chip.
    /// Metres, Unity axes, front +Z, feet on y = 0.
    /// </summary>
    internal static class Model
    {
        sealed class Piece { public string Name, Parent; public Vector3 Place; public Mesh Mesh; }

        sealed class Set { public readonly List<Piece> Pieces = new List<Piece>(); public Material Paint; }

        static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>();
        static Shader shader;

        internal static Stream Stream(string file) => typeof(Plugin).Assembly.GetManifestResourceStream("CompanyPet." + file);

        static Shader Lit
        {
            get
            {
                if (shader) return shader;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shader = cube.GetComponent<Renderer>().sharedMaterial.shader;
                Object.DestroyImmediate(cube);
                return shader;
            }
        }

        static BinaryReader Open(string file) => new BinaryReader(new GZipStream(Stream(file) ?? throw new FileNotFoundException(file), CompressionMode.Decompress));

        static Set Load(string name)
        {
            if (sets.TryGetValue(name, out var set)) return set;
            set = new Set();
            using (var a = Open(name + "_atlas.bin.gz"))
            {
                if (Encoding.ASCII.GetString(a.ReadBytes(4)) != "TPA1") throw new InvalidDataException(name + " atlas");
                int size = a.ReadInt32();
                var bytes = a.ReadBytes(size * size * 3);
                var pixels = new Color32[size * size];
                for (int i = 0, j = 0; i < pixels.Length; i++) pixels[i] = new Color32(bytes[j++], bytes[j++], bytes[j++], 255);
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "CompanyPet." + name, hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                set.Paint = new Material(Lit) { mainTexture = texture, hideFlags = HideFlags.HideAndDontSave };
                Gloss(set.Paint, .4f);
            }
            using (var r = Open(name + "_mesh.bin.gz"))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "TPM1") throw new InvalidDataException(name + " mesh");
                string Word() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                int count = r.ReadInt32();
                for (int k = 0; k < count; k++)
                {
                    var piece = new Piece { Name = Word(), Parent = Word(), Place = V() };
                    int n = r.ReadInt32(), m = r.ReadInt32();
                    var pos = new Vector3[n];
                    var normals = new Vector3[n];
                    var uv = new Vector2[n];
                    var triangles = new int[m];
                    for (int i = 0; i < n; i++) { pos[i] = V(); normals[i] = V(); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                    for (int i = 0; i < m; i++) triangles[i] = r.ReadInt32();
                    var mesh = new Mesh { name = "CompanyPet." + piece.Name, hideFlags = HideFlags.HideAndDontSave, vertices = pos, normals = normals, uv = uv, triangles = triangles };
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    piece.Mesh = mesh;
                    set.Pieces.Add(piece);
                }
            }
            return sets[name] = set;
        }

        static void Gloss(Material m, float value) { if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", value); }

        internal static Transform Node(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>Builds a model, or only one of its top parts with what hangs on it.</summary>
        internal static Dictionary<string, Transform> Build(string name, Transform root, string only = null)
        {
            var set = Load(name);
            var made = new Dictionary<string, Transform>();
            foreach (var p in set.Pieces)
            {
                if (only != null && p.Name != only && !(p.Parent != "" && made.ContainsKey(p.Parent))) continue;
                var t = Node(p.Name, p.Parent == "" ? root : made[p.Parent], p.Place);
                t.gameObject.layer = root.gameObject.layer;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = set.Paint;
                made[p.Name] = t;
            }
            return made;
        }

        /// <summary>A copy of the paint with its own shine, for the eyes and the bulb.</summary>
        internal static Material Copy(string name, float gloss)
        {
            var m = new Material(Load(name).Paint) { hideFlags = HideFlags.HideAndDontSave };
            Gloss(m, gloss);
            return m;
        }
    }
}

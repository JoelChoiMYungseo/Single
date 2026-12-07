using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Reusable low-poly geometry for the Quest maps.</summary>
internal static class PortArt
{
    private const string MeshFolder = "Assets/Port/ArtMeshes";
    private static readonly Dictionary<PrimitiveType, Mesh> Primitives = new();

    internal readonly struct Part
    {
        public readonly PrimitiveType Shape;
        public readonly Vector3 Center;
        public readonly Vector3 Size;
        public readonly Quaternion Rotation;

        public Part(PrimitiveType shape, Vector3 center, Vector3 size, float tilt = 0, float yaw = 0, float pitch = 0)
        {
            Shape = shape;
            Center = center;
            Size = shape == PrimitiveType.Cylinder ? new Vector3(size.x, size.y * .5f, size.z) : size;
            Rotation = Quaternion.Euler(pitch, yaw, tilt);
        }
    }

    internal static Part Orb(float x, float y, float z, float w, float h, float d) =>
        new(PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(w, h, d));

    internal static Part Drum(float x, float y, float z, float w, float h, float d, float tilt = 0, float pitch = 0) =>
        new(PrimitiveType.Cylinder, new Vector3(x, y, z), new Vector3(w, h, d), tilt, pitch: pitch);

    internal static Part Slab(float x, float y, float z, float w, float h, float d, float yaw = 0) =>
        new(PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(w, h, d), yaw: yaw);

    internal static Part Disc(float x, float y, float z, float width, float depth, float height) =>
        new(PrimitiveType.Cylinder, new Vector3(x, y, z), new Vector3(width, depth, height), pitch: 90);

    internal static void Skin(GameObject target, string meshName, params Part[] parts)
    {
        // Keep the original renderer, transform, and collider for Luau and physics.
        target.GetComponent<MeshFilter>().sharedMesh = SaveMesh(meshName, parts);
    }

    internal static void SkinShaded(GameObject target, string meshName, params Part[] parts)
    {
        target.GetComponent<MeshFilter>().sharedMesh = SaveMesh(meshName, parts, shade: true);
    }

    internal static void Scenery(Transform parent, string name, Material material, List<Part> parts, bool shade = false)
    {
        if (parts.Count == 0) return;
        var decoration = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        decoration.transform.SetParent(parent, false);
        decoration.GetComponent<MeshFilter>().sharedMesh = SaveMesh(name, parts, shade);
        MeshRenderer renderer = decoration.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        GameObjectUtility.SetStaticEditorFlags(decoration, StaticEditorFlags.BatchingStatic);
    }

    private static Mesh SaveMesh(string name, IReadOnlyList<Part> parts, bool shade = false)
    {
        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Port", "ArtMeshes");
        var sources = new CombineInstance[parts.Count];
        for (int i = 0; i < parts.Count; i++)
        {
            Part part = parts[i];
            sources[i].mesh = ShapeMesh(part.Shape);
            sources[i].transform = Matrix4x4.TRS(part.Center, part.Rotation, part.Size);
        }
        var mesh = new Mesh { name = name };
        mesh.CombineMeshes(sources, true);
        if (shade) BakeDirectionalShade(mesh);
        string path = MeshFolder + "/" + name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        UnityEngine.Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    internal static void BakeDirectionalShade(Mesh mesh)
    {
        // Bake directional shading into vertex colors for unlit SDK materials.
        var light = new Vector3(-.5f, .85f, .55f).normalized;
        Vector3[] normals = mesh.normals;
        var colors = new Color32[normals.Length];
        for (int i = 0; i < normals.Length; i++)
        {
            float diffuse = Mathf.Max(0, Vector3.Dot(normals[i].normalized, light));
            byte value = (byte)(255 * (.48f + .52f * diffuse));
            colors[i] = new Color32(value, value, value, 255);
        }
        mesh.colors32 = colors;
    }

    private static Mesh ShapeMesh(PrimitiveType shape)
    {
        if (Primitives.TryGetValue(shape, out Mesh mesh) && mesh != null) return mesh;
        if (shape == PrimitiveType.Sphere)
        {
            mesh = MakeFacetedOrb();
        }
        else
        {
            GameObject primitive = GameObject.CreatePrimitive(shape);
            mesh = primitive.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(primitive);
        }
        Primitives[shape] = mesh;
        return mesh;
    }

    private static Mesh MakeFacetedOrb()
    {
        // An icosahedron gives rocks and character lobes a small, readable silhouette.
        float t = (1 + Mathf.Sqrt(5)) / 2;
        Vector3[] points =
        {
            new(-1,t,0), new(1,t,0), new(-1,-t,0), new(1,-t,0),
            new(0,-1,t), new(0,1,t), new(0,-1,-t), new(0,1,-t),
            new(t,0,-1), new(t,0,1), new(-t,0,-1), new(-t,0,1)
        };
        int[] faces =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4,
            11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        var vertices = new Vector3[faces.Length];
        var uvs = new Vector2[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            vertices[i] = points[faces[i]].normalized * .5f;
            uvs[i] = i % 3 == 0 ? Vector2.zero : i % 3 == 1 ? Vector2.right : Vector2.up;
            faces[i] = i;
        }
        var mesh = new Mesh { name = "Faceted Orb", vertices = vertices, uv = uvs, triangles = faces };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}


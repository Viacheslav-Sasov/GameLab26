using System.Collections.Generic;
using UnityEngine;

// One vertex-coloured mesh per moving part. All dimensions are in metres.
internal sealed class StudentMesh
{
    private readonly List<Vector3> vertices = new();
    private readonly List<Color32> colors = new();
    private readonly List<int> triangles = new();
    private const int Sides = 12;

    // Cross sections from bottom to top: height, half width, half depth, forward offset.
    public void Loft(Color color, params (float y, float width, float depth, float z)[] rings)
    {
        int start = vertices.Count;
        foreach (var ring in rings)
        {
            for (int i = 0; i < Sides; i++)
            {
                float angle = 2 * Mathf.PI * i / Sides;
                vertices.Add(new Vector3(ring.width * Mathf.Sin(angle), ring.y, ring.z + ring.depth * Mathf.Cos(angle)));
                colors.Add(color);
            }
        }
        Connect(start, rings.Length);
    }

    private void Connect(int start, int count)
    {
        int top = start + (count - 1) * Sides;
        for (int row = start; row < top; row += Sides)
        {
            for (int i = 0; i < Sides; i++)
            {
                int a = row + i;
                int b = row + (i + 1) % Sides;
                Triangle(a, b, b + Sides);
                Triangle(a, b + Sides, a + Sides);
            }
        }
        for (int i = 1; i < Sides - 1; i++)
        {
            Triangle(start, start + i + 1, start + i);
            Triangle(top, top + i, top + i + 1);
        }
    }

    private void Triangle(int a, int b, int c)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }

    public void Oval(Color color, Vector3 center, Vector3 radii, float roll = 0, float pitch = 0)
    {
        int start = vertices.Count;
        Quaternion rotation = Quaternion.Euler(pitch, 0, roll);
        for (int j = -3; j <= 3; j++)
        {
            float latitude = j * 0.49f;
            float radius = Mathf.Cos(latitude);
            for (int i = 0; i < Sides; i++)
            {
                float angle = 2 * Mathf.PI * i / Sides;
                Vector3 p = new(radius * Mathf.Sin(angle), Mathf.Sin(latitude), radius * Mathf.Cos(angle));
                vertices.Add(center + rotation * Vector3.Scale(radii, p));
                colors.Add(color);
            }
        }
        Connect(start, 7);
    }

    public void Bar(Color color, Vector3 from, Vector3 to, float radius)
    {
        int start = vertices.Count;
        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, to - from);
        for (int j = 0; j < 2; j++)
        {
            for (int i = 0; i < Sides; i++)
            {
                float a = i * 2 * Mathf.PI / Sides;
                Vector3 p = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                vertices.Add((j == 0 ? from : to) + rotation * (p * radius));
                colors.Add(color);
            }
        }
        Connect(start, 2);
    }

    public void Box(Color color, Vector3 center, Vector3 size)
    {
        int first = vertices.Count;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new((i & 1) - .5f, ((i >> 1) & 1) - .5f, ((i >> 2) & 1) - .5f);
            vertices.Add(center + Vector3.Scale(corner, size));
            colors.Add(color);
        }
        void Face(int a, int b, int c, int d)
        {
            Triangle(first + a, first + b, first + c);
            Triangle(first + a, first + c, first + d);
        }
        Face(0, 2, 3, 1);
        Face(4, 5, 7, 6);
        Face(0, 4, 6, 2);
        Face(1, 3, 7, 5);
        Face(2, 6, 7, 3);
        Face(0, 1, 5, 4);
    }

    public Mesh Finish(string name)
    {
        Mesh mesh = new() { name = name };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.UploadMeshData(true);
        vertices.Clear();
        triangles.Clear();
        colors.Clear();
        return mesh;
    }
}

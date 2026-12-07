using System.Collections.Generic;
using UnityEngine;

// Builds an invisible hemisphere (dome) collider that keeps the player inside the play area.
// Put it on an empty GameObject at the CENTER of your play area, at ground level.
// There is no renderer, so nothing is ever visible. Keep the object's scale at 1, 1, 1.
[RequireComponent(typeof(MeshCollider))]
public class InvisibleDome : MonoBehaviour
{
    [Header("Shape")]
    public float radius = 150f;      // how far the wall is from the center, and how tall the dome is
    public float skirtDepth = 50f;   // a straight wall continuing below the rim, so nobody slips out under it (lakes, valleys)
    [Range(8, 128)] public int segments = 48; // smoothness around the dome
    [Range(3, 64)] public int rings = 16;     // smoothness from the rim up to the top

    [Header("Behaviour")]
    public bool blockFromInside = true; // true = keeps the player INSIDE the dome

    void Awake()
    {
        Build();
    }

    [ContextMenu("Rebuild Collider")]
    public void Build()
    {
        List<float> ringRadii = new List<float>();
        List<float> ringHeights = new List<float>();

        // Optional straight wall below the rim
        if (skirtDepth > 0f)
        {
            ringRadii.Add(radius);
            ringHeights.Add(-skirtDepth);
        }

        // Rings going up the dome, from the rim (ground level) toward the top
        for (int r = 0; r < rings; r++)
        {
            float latitude = (r / (float)rings) * Mathf.PI * 0.5f;
            ringRadii.Add(Mathf.Cos(latitude) * radius);
            ringHeights.Add(Mathf.Sin(latitude) * radius);
        }

        int ringCount = ringRadii.Count;
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        for (int r = 0; r < ringCount; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                float angle = (s / (float)segments) * Mathf.PI * 2f;
                vertices.Add(new Vector3(
                    Mathf.Cos(angle) * ringRadii[r],
                    ringHeights[r],
                    Mathf.Sin(angle) * ringRadii[r]
                ));
            }
        }

        // One vertex at the very top
        int apex = vertices.Count;
        vertices.Add(new Vector3(0f, radius, 0f));

        // Quads between neighbouring rings
        for (int r = 0; r < ringCount - 1; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                int s2 = (s + 1) % segments;

                int a = r * segments + s;
                int b = r * segments + s2;
                int c = (r + 1) * segments + s;
                int d = (r + 1) * segments + s2;

                AddTriangle(triangles, a, c, b);
                AddTriangle(triangles, b, c, d);
            }
        }

        // Cap: a fan from the last ring up to the top vertex
        int lastRing = ringCount - 1;
        for (int s = 0; s < segments; s++)
        {
            int s2 = (s + 1) % segments;
            AddTriangle(triangles, lastRing * segments + s, apex, lastRing * segments + s2);
        }

        Mesh mesh = new Mesh();
        mesh.name = "InvisibleDome";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        MeshCollider col = GetComponent<MeshCollider>();
        col.convex = false;
        col.isTrigger = false;
        col.sharedMesh = null;
        col.sharedMesh = mesh;
    }

    // Triangles are given in "outward facing" order. Reversing them makes the dome block from the inside.
    void AddTriangle(List<int> list, int i0, int i1, int i2)
    {
        if (blockFromInside)
        {
            list.Add(i0);
            list.Add(i2);
            list.Add(i1);
        }
        else
        {
            list.Add(i0);
            list.Add(i1);
            list.Add(i2);
        }
    }

    // Shows the size when the object is selected (only the upper half, plus the skirt, is real)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
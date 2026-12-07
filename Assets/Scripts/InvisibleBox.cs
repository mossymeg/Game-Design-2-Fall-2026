using UnityEngine;

// Builds an invisible box (four walls, plus an optional ceiling and floor) that keeps the player inside.
// Put it on an empty GameObject at the CENTER of your play area, at ground level.
// There is no renderer, so nothing is ever visible. Keep the object's scale at 1, 1, 1.
// (Rotating the object rotates the whole box.)
public class InvisibleBox : MonoBehaviour
{
    [Header("Play area (the inside of the box)")]
    public Vector3 size = new Vector3(300f, 100f, 300f); // x = width, y = height above the ground, z = depth
    public float bottomExtension = 50f;                  // the walls continue this far below ground level (lakes, valleys)
    public float wallThickness = 5f;                     // thick walls can't be tunnelled through at high speed

    [Header("Optional")]
    public bool addCeiling = true;
    public bool addFloor = false;

    void Awake()
    {
        Build();
    }

    void Build()
    {
        float t = wallThickness;
        float wallHeight = size.y + bottomExtension;
        float wallCenterY = (size.y - bottomExtension) * 0.5f;

        // Left and right walls are longer so the corners overlap with no gaps
        Vector3 sideSize = new Vector3(t, wallHeight, size.z + 2f * t);
        Vector3 frontSize = new Vector3(size.x, wallHeight, t);

        AddWall("Wall +X", new Vector3(size.x * 0.5f + t * 0.5f, wallCenterY, 0f), sideSize);
        AddWall("Wall -X", new Vector3(-(size.x * 0.5f + t * 0.5f), wallCenterY, 0f), sideSize);
        AddWall("Wall +Z", new Vector3(0f, wallCenterY, size.z * 0.5f + t * 0.5f), frontSize);
        AddWall("Wall -Z", new Vector3(0f, wallCenterY, -(size.z * 0.5f + t * 0.5f)), frontSize);

        Vector3 capSize = new Vector3(size.x + 2f * t, t, size.z + 2f * t);

        if (addCeiling)
            AddWall("Ceiling", new Vector3(0f, size.y + t * 0.5f, 0f), capSize);

        if (addFloor)
            AddWall("Floor", new Vector3(0f, -bottomExtension - t * 0.5f, 0f), capSize);
    }

    void AddWall(string wallName, Vector3 localCenter, Vector3 colliderSize)
    {
        GameObject wall = new GameObject(wallName);
        wall.layer = gameObject.layer; // put this object on its own layer if you want to exclude it from the ground check
        wall.transform.SetParent(transform, false);
        wall.transform.localPosition = localCenter;

        BoxCollider box = wall.AddComponent<BoxCollider>();
        box.size = colliderSize;
    }

    // Shows the play area when the object is selected
    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);

        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        Gizmos.DrawWireCube(new Vector3(0f, -bottomExtension * 0.5f, 0f), new Vector3(size.x, bottomExtension, size.z));
    }
}
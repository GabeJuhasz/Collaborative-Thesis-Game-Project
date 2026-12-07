using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

// Author: Ruiqi Pi
// Purpose: Evenly scatter trees of random sizes, avoiding rivers and mountains and keeping tree bases above ground.
public class ForestScatter : MonoBehaviour
{
    [Header("Scene Objects")]
    public GameObject treeTemplate;
    public MeshFilter floor;
    public MeshFilter[] riverAndMountains;
    [Tooltip("Place objects on the floor mesh at their actual X/Z coordinates.")]
    public bool followFloorSurface;
    [Tooltip("On uneven ground, place each direct child separately. Use for groups of houses.")]
    public bool groundChildrenSeparately;

    [Header("Random Placement (1 unit = 1 metre)")]
    public int seed = 20261024;
    [Min(1)] public float cellSize = 30f;
    [Min(0)] public float minimumDistance = 18f;
    [Range(0.1f, 100f)] public float minimumHeight = 2f;
    [Range(0.1f, 100f)] public float maximumHeight = 12f;

#if UNITY_EDITOR
    [SerializeField, HideInInspector] GameObject generatedForest;

    const int AttemptsPerCell = 32;
    const int MaximumCells = 500000;
    const float BankGap = 5f;
    const float CanopyGap = 2f;

    struct TreeSpot
    {
        public Vector2 position;
        public float height, scale, radius, angle;
    }

    struct Triangle
    {
        public Vector3 a, b, c;
        public Vector2 min, max;
        public Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            this.a = a; this.b = b; this.c = c;
            min = Vector2.Min(XZ(a), Vector2.Min(XZ(b), XZ(c)));
            max = Vector2.Max(XZ(a), Vector2.Max(XZ(b), XZ(c)));
        }
    }

    // Each bucket holds only the nearby geometry or objects a candidate can touch.
    class SpatialGrid<T>
    {
        readonly float size;
        readonly Dictionary<Vector2Int, List<T>> buckets = new Dictionary<Vector2Int, List<T>>();
        readonly List<T> empty = new List<T>();

        public SpatialGrid(float size) { this.size = size; }

        Vector2Int Cell(Vector2 point) => Vector2Int.FloorToInt(point / size);

        public void Add(T item, Vector2 min, Vector2 max, float padding)
        {
            Vector2 extent = Vector2.one * padding;
            Vector2Int low = Cell(min - extent), high = Cell(max + extent);
            for (int x = low.x; x <= high.x; x++)
            for (int z = low.y; z <= high.y; z++)
            {
                var key = new Vector2Int(x, z);
                if (!buckets.TryGetValue(key, out var bucket)) buckets.Add(key, bucket = new List<T>());
                bucket.Add(item);
            }
        }

        public List<T> At(Vector2 point) => buckets.TryGetValue(Cell(point), out var bucket) ? bucket : empty;
    }

    [ContextMenu("Generate Forest")]
    public void GenerateTrees()
    {
        GameObject newForest = null;
        try
        {
            CheckSettings();
            List<Triangle> ground = ReadTriangles(floor);
            var blocked = new List<Triangle>();
            foreach (MeshFilter mesh in riverAndMountains) blocked.AddRange(ReadTriangles(mesh));
            List<Vector2[]> edges = GetFloorEdges(ground, out Bounds floorBounds);
            Bounds treeBounds = GetTreeBounds(treeTemplate);
            float bucketSize = Mathf.Max(32f, cellSize);
            var surface = new SpatialGrid<Triangle>(bucketSize);
            foreach (Triangle t in ground) surface.Add(t, t.min, t.max, 0);
            List<TreeSpot> spots = ChoosePositions(surface, blocked, edges, floorBounds, treeBounds, bucketSize);
            if (spots.Count == 0) throw new Exception("No valid positions found. Check the area and spacing.");

            newForest = new GameObject("Generated Forest");
            SceneManager.MoveGameObjectToScene(newForest, gameObject.scene);
            for (int i = 0; i < spots.Count; i++)
            {
                CheckCancel("Creating trees", i, spots.Count);
                TreeSpot spot = spots[i];
                GameObject tree = Instantiate(treeTemplate, newForest.transform);
                tree.name = "Tree " + (i + 1);
                tree.transform.position = new Vector3(spot.position.x, floorBounds.max.y, spot.position.y);
                tree.transform.rotation = Quaternion.AngleAxis(spot.angle, Vector3.up) * treeTemplate.transform.rotation;
                tree.transform.localScale = treeTemplate.transform.lossyScale * spot.scale;
                Bounds actual = GetTreeBounds(tree);
                if (actual.size.y > 100f || Mathf.Abs(actual.size.y - spot.height) > 0.01f)
                    throw new Exception("Tree height does not match the settings. This generation was cancelled.");
                if (followFloorSurface)
                {
                    SeatOnSurface(tree.transform, actual, surface);
                    if (groundChildrenSeparately)
                        foreach (Transform child in tree.transform)
                            if (child.gameObject.activeInHierarchy)
                                SeatOnSurface(child, GetTreeBounds(child.gameObject), surface);
                }
                else tree.transform.position += Vector3.up * (floorBounds.max.y + 0.01f - actual.min.y);
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Generate Forest");
            Undo.RegisterCreatedObjectUndo(newForest, "Generate Forest");
            Undo.RecordObject(this, "Remember Forest");
            generatedForest = newForest;
            newForest = null;
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Debug.Log("Generated " + spots.Count + " trees. Press Ctrl+Z to undo. The scene has not been saved.", this);
        }
        catch (Exception error) { Debug.LogWarning(error.Message, this); }
        finally
        {
            if (newForest != null) DestroyImmediate(newForest);
            EditorUtility.ClearProgressBar();
        }
    }

    [ContextMenu("Clear Generated Forest")]
    public void ClearTrees()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || !generatedForest) return;
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Clear Forest");
        GameObject oldForest = generatedForest;
        Undo.RecordObject(this, "Remember Forest");
        generatedForest = null;
        Undo.FlushUndoRecordObjects();
        Undo.DestroyObjectImmediate(oldForest);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    List<TreeSpot> ChoosePositions(SpatialGrid<Triangle> surface, List<Triangle> blocked,
        List<Vector2[]> edges, Bounds area, Bounds treeBounds, float bucketSize)
    {
        int columns = Mathf.CeilToInt(area.size.x / cellSize);
        int rows = Mathf.CeilToInt(area.size.z / cellSize);
        if ((long)columns * rows > MaximumCells)
            throw new Exception("More than " + MaximumCells + " cells. Increase cellSize.");
        var cells = new List<int>();
        for (int i = 0; i < columns * rows; i++) cells.Add(i);
        var random = new System.Random(seed);
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            int temporary = cells[i]; cells[i] = cells[j]; cells[j] = temporary;
        }

        var spots = new List<TreeSpot>();
        Vector2 sourcePosition = XZ(treeTemplate.transform.position);
        Vector2 halfSize = XZ(treeBounds.extents);
        Vector2 offset = XZ(treeBounds.center) - sourcePosition;
        float sourceRadius = new Vector2(Mathf.Abs(offset.x) + halfSize.x, Mathf.Abs(offset.y) + halfSize.y).magnitude;
        float maxRadius = sourceRadius * (maximumHeight / treeBounds.size.y);
        var boundaries = new SpatialGrid<Vector2[]>(bucketSize);
        foreach (var edge in edges)
            boundaries.Add(edge, Vector2.Min(edge[0], edge[1]), Vector2.Max(edge[0], edge[1]), maxRadius);
        var exclusions = new SpatialGrid<Triangle>(bucketSize);
        foreach (var t in blocked) exclusions.Add(t, t.min, t.max, maxRadius + BankGap);
        var neighbours = new SpatialGrid<TreeSpot>(bucketSize);
        for (int i = 0; i < cells.Count; i++)
        {
            CheckCancel("Choosing tree positions", i, cells.Count);
            int cell = cells[i];
            float left = area.min.x + cell % columns * cellSize;
            float bottom = area.min.z + cell / columns * cellSize;
            float height = RandomValue(random, minimumHeight, maximumHeight);
            float scale = height / treeBounds.size.y;
            float radius = sourceRadius * scale;
            for (int attempt = 0; attempt < AttemptsPerCell; attempt++)
            {
                Vector2 point = new Vector2(RandomValue(random, left, Mathf.Min(left + cellSize, area.max.x)),
                    RandomValue(random, bottom, Mathf.Min(bottom + cellSize, area.max.z)));
                if (!surface.At(point).Exists(t => InsideTriangle(point, t))) continue;
                if (boundaries.At(point).Exists(e => DistanceToEdge(point, e[0], e[1]) <= radius)) continue;
                if (exclusions.At(point).Exists(t => TouchesTriangle(point, t, radius + BankGap))) continue;
                if (TooClose(point, radius, sourcePosition, sourceRadius)) continue;
                if (neighbours.At(point).Exists(other => TooClose(point, radius, other.position, other.radius))) continue;
                var spot = new TreeSpot { position = point, height = height, scale = scale,
                    radius = radius, angle = RandomValue(random, 0f, 360f) };
                spots.Add(spot);
                neighbours.Add(spot, point, point, Mathf.Max(minimumDistance, maxRadius + radius + CanopyGap));
                break;
            }
        }
        Debug.Log("Found " + spots.Count + " positions; " + (cells.Count - spots.Count) + " cells have no valid position after sampling (river, mountain, edge, or spacing constraints).", this);
        return spots;
    }

    bool TooClose(Vector2 point, float radius, Vector2 other, float otherRadius)
    {
        float distance = Mathf.Max(minimumDistance, radius + otherRadius + CanopyGap);
        return Vector2.Distance(point, other) < distance;
    }

    void CheckSettings()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Generate trees in Edit Mode.");
        if (generatedForest) throw new Exception("Clear the previous forest before generating another one.");
        if (!gameObject.scene.IsValid() || EditorSceneManager.IsPreviewScene(gameObject.scene) || PrefabStageUtility.GetCurrentPrefabStage() != null)
            throw new Exception("Use this script in a regular scene, outside Prefab Mode.");
        if (!treeTemplate || !floor || riverAndMountains == null || riverAndMountains.Length == 0)
            throw new Exception("Assign the tree template, floor mesh, river meshes, and mountain meshes.");
        if (treeTemplate.scene != gameObject.scene || floor.gameObject.scene != gameObject.scene || treeTemplate.transform.parent || !treeTemplate.activeInHierarchy)
            throw new Exception("The template and floor must be in this scene. The template must be active and at the scene root, outside the terrain group.");
        if (treeTemplate.GetComponentsInChildren<MonoBehaviour>(true).Length > 0 || treeTemplate.GetComponentInChildren<Animator>(true) || treeTemplate.GetComponentInChildren<Rigidbody>(true))
            throw new Exception("Use a static tree template without MonoBehaviour scripts, an Animator, or a Rigidbody.");
        Vector3 scale = treeTemplate.transform.lossyScale;
        if (scale.x <= 0 || scale.y <= 0 || scale.z <= 0) throw new Exception("The template scale must be positive on every axis.");
        if (!Finite(cellSize) || !Finite(minimumDistance) || cellSize < 1 || minimumDistance < 0 ||
            !Finite(minimumHeight) || !Finite(maximumHeight) || minimumHeight <= 0 || maximumHeight < minimumHeight || maximumHeight > 100)
            throw new Exception("Use finite spacing and height values: cellSize >= 1, minimumDistance >= 0, and 0 < minimumHeight <= maximumHeight <= 100 metres.");
        foreach (MeshFilter mesh in riverAndMountains)
            if (!mesh || mesh == floor || mesh.gameObject.scene != gameObject.scene) throw new Exception("Exclusion meshes must be in this scene. Do not include empty entries or the floor mesh.");
    }

    static List<Triangle> ReadTriangles(MeshFilter mesh)
    {
        if (!mesh.sharedMesh || !mesh.sharedMesh.isReadable) throw new Exception(mesh.name + " has an unreadable mesh.");
        Vector3[] vertices = mesh.sharedMesh.vertices;
        for (int i = 0; i < vertices.Length; i++) vertices[i] = mesh.transform.TransformPoint(vertices[i]);
        int[] indices = mesh.sharedMesh.triangles;
        if (indices.Length == 0) throw new Exception(mesh.name + " has an empty mesh.");
        var triangles = new List<Triangle>();
        for (int i = 0; i < indices.Length; i += 3)
            triangles.Add(new Triangle(vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]]));
        return triangles;
    }

    static List<Vector2[]> GetFloorEdges(List<Triangle> ground, out Bounds area)
    {
        area = new Bounds(ground[0].a, Vector3.zero);
        foreach (Triangle t in ground) { area.Encapsulate(t.a); area.Encapsulate(t.b); area.Encapsulate(t.c); }
        ground.RemoveAll(t => Vector3.Cross(t.b - t.a, t.c - t.a).y <= 0.00001f);
        if (ground.Count == 0) throw new Exception("The floor mesh has no upward-facing surface.");
        // Shared triangle edges cancel in pairs. Only the outside contour is a placement boundary.
        var outer = new HashSet<(Vector2, Vector2)>();
        foreach (Triangle t in ground)
        {
            ToggleEdge(outer, XZ(t.a), XZ(t.b));
            ToggleEdge(outer, XZ(t.b), XZ(t.c));
            ToggleEdge(outer, XZ(t.c), XZ(t.a));
        }
        if (outer.Count == 0) throw new Exception("Could not identify the floor boundary.");
        var edges = new List<Vector2[]>(outer.Count);
        foreach (var (a, b) in outer) edges.Add(new[] { a, b });
        return edges;
    }

    static void ToggleEdge(HashSet<(Vector2, Vector2)> edges, Vector2 a, Vector2 b)
    {
        var key = (a.x < b.x || (a.x == b.x && a.y <= b.y)) ? (a, b) : (b, a);
        if (!edges.Add(key)) edges.Remove(key);
    }

    // Use the visible footprint: a template's pivot may be far outside the model.
    static void SeatOnSurface(Transform item, Bounds bounds, SpatialGrid<Triangle> surface)
    {
        Vector2 center = XZ(bounds.center);
        Vector2 half = XZ(bounds.extents) * 0.5f;
        float centerY = SurfaceHeight(surface, center);
        float lowY = centerY;
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            lowY = Mathf.Min(lowY, SurfaceHeight(surface, center + new Vector2(x * half.x, z * half.y)));

        // Seat the downhill side, but keep small houses visible on a steep dune.
        float baseY = Mathf.Max(lowY, centerY - 0.2f * bounds.size.y) - 0.02f;
        item.position += Vector3.up * (baseY - bounds.min.y);
    }

    static float SurfaceHeight(SpatialGrid<Triangle> surface, Vector2 point)
    {
        float highest = float.NegativeInfinity;
        foreach (Triangle t in surface.At(point))
        {
            if (!InsideTriangle(point, t)) continue;
            Vector2 ab = XZ(t.b - t.a), ac = XZ(t.c - t.a), ap = point - XZ(t.a);
            float area = Cross(ab, ac);
            float u = Cross(ap, ac) / area, v = Cross(ab, ap) / area;
            highest = Mathf.Max(highest, t.a.y + u * (t.b.y - t.a.y) + v * (t.c.y - t.a.y));
        }
        if (float.IsNegativeInfinity(highest)) throw new Exception("No floor surface under an object's footprint.");
        return highest;
    }

    static Bounds GetTreeBounds(GameObject tree)
    {
        bool found = false;
        Bounds bounds = default;
        foreach (Renderer renderer in tree.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (!(renderer is MeshRenderer)) throw new Exception("The template must use static MeshRenderer components.");
            if (!found) bounds = renderer.bounds;
            else bounds.Encapsulate(renderer.bounds);
            found = true;
        }
        if (!found || bounds.size.y < 0.001f) throw new Exception("The template has no valid rendered height.");
        return bounds;
    }

    static bool InsideTriangle(Vector2 point, Triangle t)
    {
        Vector2 a = XZ(t.a), b = XZ(t.b), c = XZ(t.c);
        if (Mathf.Abs(Cross(b - a, c - a)) < 0.00001f) return false;
        float ab = Cross(b - a, point - a), bc = Cross(c - b, point - b), ca = Cross(a - c, point - c);
        return (ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0);
    }

    static bool TouchesTriangle(Vector2 point, Triangle t, float radius)
    {
        if (point.x < t.min.x - radius || point.x > t.max.x + radius || point.y < t.min.y - radius || point.y > t.max.y + radius) return false;
        return InsideTriangle(point, t) || DistanceToEdge(point, XZ(t.a), XZ(t.b)) <= radius ||
            DistanceToEdge(point, XZ(t.b), XZ(t.c)) <= radius || DistanceToEdge(point, XZ(t.c), XZ(t.a)) <= radius;
    }

    static float DistanceToEdge(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 edge = b - a;
        float fraction = edge.sqrMagnitude < 0.000001f ? 0 : Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude);
        return Vector2.Distance(point, a + fraction * edge);
    }

    static void CheckCancel(string message, int current, int total)
    {
        if (current % 32 == 0 && EditorUtility.DisplayCancelableProgressBar("Forest Generation", message, (float)current / total))
            throw new OperationCanceledException("Cancelled. No new trees were kept.");
    }

    static Vector2 XZ(Vector3 point) => new Vector2(point.x, point.z);
    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    static float RandomValue(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
#endif
}

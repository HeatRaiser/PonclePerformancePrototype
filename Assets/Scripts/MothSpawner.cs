using UnityEngine;
using Unity.Collections;

public class MothSpawner
{
    [SerializeField] private float mothsPerSecond = 200f;

    private Vector2 mapCenter;
    private float halfWidth;
    private float halfHeight;
    private float diameterSquared;
    private float spawnAccumulator;

    public void Initialize(Vector2 center, float halfWidth, float halfHeight, float radius)
    {
        mapCenter = center;

        // Keep the spawn area within the map bounds to avoid spawning moths outside the playable area
        this.halfWidth = halfWidth - radius;
        this.halfHeight = halfHeight - radius;

        float diameter = radius * 2f;
        diameterSquared = diameter * diameter;

        spawnAccumulator = 0f;
    }

    public int GetSpawnCount(float deltaTime)
    {
        // Preserve fractional spawn attempts to ensure consistent spawn rates over time
        spawnAccumulator += mothsPerSecond * deltaTime;

        int count = (int)spawnAccumulator;
        spawnAccumulator -= count;

        return count;
    }

    public bool TryGetSpawnPosition(NativeArray<Vector2> positions, int activeCount, Vector2 playerCenter, float playerClearance, out Vector2 point)
    {
        point = RandomEdgePoint();

        if ((point - playerCenter).sqrMagnitude < playerClearance * playerClearance)
            return false;

        for (int i = 0; i < activeCount; i++)
        {
            if ((point - positions[i]).sqrMagnitude < diameterSquared)
                return false;
        }

        return true;
    }

    private Vector2 RandomEdgePoint()
    {
        // Weight edge selection by length to ensure uniform distribution along the perimeter of the spawn area
        bool horizontalEdge = Random.value < halfWidth / (halfWidth + halfHeight);
        float side = Random.value < 0.5f ? -1f : 1f;

        if (horizontalEdge)
            return mapCenter + new Vector2(Random.Range(-halfWidth, halfWidth), side * halfHeight);

        return mapCenter + new Vector2(side * halfWidth, Random.Range(-halfHeight, halfHeight));
    }
}

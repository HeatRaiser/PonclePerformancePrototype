using UnityEngine;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

[BurstCompile]
public struct MothSeparationJob : IJob
{
    public NativeArray<Vector2> positions;
    public SpatialGrid spatialGrid;

    public int activeCount;

    public float diameter;
    public float diameterSquared;

    public Vector2 playerCenter;
    public float playerClearance;

    private const float Epsilon = 0.0001f;

    public void Execute()
    {
        spatialGrid.Build(positions, activeCount);

        SeparateMoths();

        // Ensure moths remain outside the player's clearance area after separation
        KeepMothsOutsidePlayer(positions, activeCount, playerCenter, playerClearance);
    }

    private void SeparateMoths()
    {
        for (int i = 0; i < activeCount; i++)
        {
            Vector2Int cell = spatialGrid.GetCellCoordinates(positions[i]);

            for (int y = cell.y - 1; y <= cell.y + 1; y++)
            {
                for (int x = cell.x - 1; x <= cell.x + 1; x++)
                {
                    int j = spatialGrid.GetFirstMoth(x, y);

                    while (j != -1)
                    {
                        if (j > i)
                            ResolveOverlap(i, j);

                        j = spatialGrid.GetNextMoth(j);
                    }
                }
            }
        }
    }

    private void ResolveOverlap(int i, int j)
    {
        Vector2 offset = positions[j] - positions[i];
        float distanceSquared = offset.sqrMagnitude;

        if (distanceSquared >= diameterSquared)
            return;

        float distance = Mathf.Sqrt(distanceSquared);

        Vector2 direction = distance > Epsilon ? offset / distance : Vector2.right;

        float overlap = diameter - distance;
        Vector2 correction = direction * (overlap * 0.5f);

        positions[i] -= correction;
        positions[j] += correction;
    }

    public static void KeepMothsOutsidePlayer(NativeArray<Vector2> positions, int activeCount, Vector2 center, float playerClearance)
    {
        float clearanceSquared = playerClearance * playerClearance;

        for (int i = 0; i < activeCount; i++)
        {
            Vector2 offset = positions[i] - center;

            if (offset.sqrMagnitude >= clearanceSquared)
                continue;

            positions[i] = center + offset.normalized * playerClearance;
        }
    }
}

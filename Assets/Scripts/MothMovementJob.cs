using UnityEngine;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

[BurstCompile]
public struct MothMovementJob : IJobFor
{
    [ReadOnly]
    public NativeArray<Vector2> positions;

    [WriteOnly]
    public NativeArray<Vector2> nextPositions;

    [ReadOnly]
    public SpatialGrid spatialGrid;

    public Vector2 wandPosition;
    public Vector2 playerCenter;
    public Vector2 searchExtent;

    public float playerClearanceSquared;
    public float maxStep;
    public float diameter;
    public float searchDistanceSquared;
    
    private const float Epsilon = 0.0001f;
    private const float EpsilonSquared = Epsilon * Epsilon;

    public void Execute(int index)
    {
        Vector2 current = positions[index];

        // Preserve the current position in case no movement is possible
        nextPositions[index] = current;

        Vector2 toWand = wandPosition - current;

        float wandDistance = toWand.magnitude;

        if (wandDistance <= Epsilon)
            return;

        Vector2 direction = toWand / wandDistance;

        float step = Mathf.Min(maxStep, wandDistance);

        Vector2 desiredMovement = direction * step;

        Vector2 movement = CalculateMovement(index, current, desiredMovement);

        if (movement.sqrMagnitude < EpsilonSquared)
            return;

        Vector2 candidate = current + movement;

        if ((candidate - playerCenter).sqrMagnitude < playerClearanceSquared)
            return;

        nextPositions[index] = candidate;
    }

    private Vector2 CalculateMovement(int index, Vector2 current, Vector2 desiredMovement)
    {
        Vector2 movement = desiredMovement;

        // Search all cells within the search extent to find potential collisions with other moths
        Vector2Int minCell = spatialGrid.GetCellCoordinates(current - searchExtent);
        Vector2Int maxCell = spatialGrid.GetCellCoordinates(current + searchExtent);

        for (int y = minCell.y; y <= maxCell.y; y++)
        {
            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                int j = spatialGrid.GetFirstMoth(x, y);

                while (j != -1)
                {
                    if (j != index)
                    {
                        Vector2 offset = positions[j] - current;
                        float distanceSquared = offset.sqrMagnitude;

                        if (distanceSquared < searchDistanceSquared)
                            movement = SlideAgainstNeighbour(movement, offset, distanceSquared);
                    }

                    j = spatialGrid.GetNextMoth(j);
                }
            }
        }

        return movement;
    }

    private Vector2 SlideAgainstNeighbour(Vector2 movement, Vector2 offset, float distanceSquared)
    {
        if (distanceSquared < EpsilonSquared)
            return Vector2.zero;

        // A non-positive prjection means the moth is moving away from the neighbour, so no adjustment is needed
        float projection = Vector2.Dot(movement, offset);

        if (projection <= 0f)
            return movement;

        float distance = Mathf.Sqrt(distanceSquared);

        float approach = projection / distance;

        // Share the available space equally between the two moths to prevent overlap
        float availableSpace = Mathf.Max(0f, distance - diameter);
        float allowedApproach = availableSpace * 0.5f;

        if (approach <= allowedApproach)
            return movement;

        Vector2 normal = offset / distance;
        float excess = approach - allowedApproach;

        // Limit the movement along the normal direction to prevent overlap with the neighbour
        return movement - normal * excess;
    }
}
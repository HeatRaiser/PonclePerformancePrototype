using UnityEngine;
using Unity.Profiling;
using Unity.Collections;
using Unity.Jobs;

public class MothSwarm : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Moth mothPrefab;
    [SerializeField] private Transform wandTip;
    [SerializeField] private AvoidanceArea playerBody;

    [Header("Number of Moths")]
    [SerializeField] private int count = 3000;

    [Header("Animation")]
    [SerializeField] private MothAnimation mothAnimation = new();

    private Moth[] moths;
    private MothSpawner spawner = new();

    // Double buffered arrays for positions to avoid race conditions during movement updates
    private NativeArray<Vector2> positions;
    private NativeArray<Vector2> nextPositions;

    private SpatialGrid spatialGrid;

    private int activeCount;
    public int ActiveCount => activeCount;
    
    private float mothDiameter;
    private float mothRadius;

    private static readonly ProfilerMarker SeparationMarker = new ProfilerMarker("Moths.Separation");

    private static readonly ProfilerMarker MovementMarker = new ProfilerMarker("Moths.Movement");

    private static readonly ProfilerMarker TransformMarker = new ProfilerMarker("Moths.TransformSync");

    private static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("Moths.Spawning");

    private static readonly ProfilerMarker MovementJobMarker = new ProfilerMarker("Moths.MovementJob");

    private static readonly ProfilerMarker RotationMarker = new ProfilerMarker("Moths.Rotation");

    private static readonly ProfilerMarker AnimationMarker = new ProfilerMarker("Moths.Animation");

    private const int MovementBatchSize = 32;

    private void Start()
    {
        moths = new Moth[count];
        positions = new NativeArray<Vector2>(count, Allocator.Persistent);
        nextPositions = new NativeArray<Vector2>(count, Allocator.Persistent);

        mothRadius = mothPrefab.Radius;
        mothDiameter = mothRadius * 2f;

        Camera mainCamera = Camera.main;

        Vector2 mapCenter = mainCamera.transform.position;

        float halfHeight = mainCamera.orthographicSize;
        float halfWidth = halfHeight * mainCamera.aspect;

        Vector2 origin = mapCenter - new Vector2(halfWidth, halfHeight);

        spawner.Initialize(mapCenter, halfWidth, halfHeight, mothRadius);

        spatialGrid = new SpatialGrid(origin, halfWidth * 2f, halfHeight * 2f, mothDiameter, count);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        float maxStep = mothPrefab.MoveSpeed * deltaTime;

        Vector2 wandPosition = wandTip.position;
        Vector2 playerCenter = playerBody.Center;

        float playerClearance = playerBody.Radius + mothRadius;

        using (MovementMarker.Auto())
        {
            UpdateMovement(wandPosition, playerCenter, playerClearance, maxStep, deltaTime);
        }

        using (SeparationMarker.Auto())
        {
            ResolveSeparation(playerCenter, playerClearance);
        }

        using (TransformMarker.Auto())
        {
            SynchronizeTransforms();
        }

        using (AnimationMarker.Auto())
        {
            mothAnimation.Tick(moths, activeCount, deltaTime);
        }

        using (SpawnMarker.Auto())
        {
            UpdateSpawning(deltaTime, playerCenter, playerClearance);
        }
    }

    private void UpdateMovement(Vector2 wandPosition, Vector2 playerCenter, float playerClearance, float maxStep, float deltaTime)
    {
        // The player may have moved into the swarm since the previous frame
        MothSeparationJob.KeepMothsOutsidePlayer(positions, activeCount, playerCenter, playerClearance);
        spatialGrid.Build(positions, activeCount);

        // Both moths can move towards each other, so we need to search a distance equal to the moth diameter plus two steps to ensure they don't overlap
        float searchDistance = mothDiameter + maxStep * 2f;

        using (MovementJobMarker.Auto())
        {
            MothMovementJob job = new MothMovementJob
            {
                positions = positions,
                nextPositions = nextPositions,
                spatialGrid = spatialGrid,

                wandPosition = wandPosition,
                playerCenter = playerCenter,
                playerClearanceSquared = playerClearance * playerClearance,

                maxStep = maxStep,
                diameter = mothDiameter,

                searchDistanceSquared = searchDistance * searchDistance,
                searchExtent = Vector2.one * searchDistance
            };

            JobHandle handle = job.ScheduleParallelByRef(activeCount, MovementBatchSize, default);

            handle.Complete();
        }

        using (RotationMarker.Auto())
        {
            for (int i = 0; i < activeCount; i++)
            {
                Vector2 movement = nextPositions[i] - positions[i];

                moths[i].UpdateRotation(movement, maxStep, deltaTime);
            }
        }

        // Reuse the previous position buffer without copying to avoid unnecessary memory operations
        (positions, nextPositions) = (nextPositions, positions);
    }

    private void ResolveSeparation(Vector2 playerCenter, float playerClearance)
    {
        MothSeparationJob job = new MothSeparationJob
        {
            positions = positions,
            spatialGrid = spatialGrid,

            activeCount = activeCount,

            diameter = mothDiameter,
            diameterSquared = mothDiameter * mothDiameter,

            playerCenter = playerCenter,
            playerClearance = playerClearance
        };

        job.Run();
    }

    private void SynchronizeTransforms()
    {
        float z = transform.position.z;

        for (int i = 0; i < activeCount; i++)
        {
            Vector2 position = positions[i];

            moths[i].transform.position = new Vector3(position.x, position.y, z);
        }
    }

    private void UpdateSpawning(float deltaTime, Vector2 playerCenter, float playerClearance)
    {
        if (activeCount >= moths.Length)
            return;

        int spawnCount = spawner.GetSpawnCount(deltaTime);

        for (int i = 0; i < spawnCount && activeCount < moths.Length; i++)
        {
            if (!spawner.TryGetSpawnPosition(positions, activeCount, playerCenter, playerClearance, out Vector2 point))
                continue;

            Vector3 position = new Vector3(point.x, point.y, transform.position.z);

            moths[activeCount] = Instantiate(mothPrefab, position, Quaternion.identity);
            positions[activeCount] = point;

            activeCount++;
        }
    }

    private void OnDestroy()
    {
        if (positions.IsCreated)
            positions.Dispose();

        if (nextPositions.IsCreated)
            nextPositions.Dispose();

        spatialGrid.Dispose();
    }
}

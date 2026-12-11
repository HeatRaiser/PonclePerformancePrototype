using UnityEngine;
using System;
using Unity.Collections;

public struct SpatialGrid : IDisposable
{
    // Each cell stores the head of a linked list of moth indices, and each moth stores the index of the next moth in the same cell
    private NativeArray<int> cellHeads;
    private NativeArray<int> nextMoth;

    private int columns;
    private int rows;

    private float cellSize;
    private Vector2 origin;

    public SpatialGrid(Vector2 origin, float width, float height, float cellSize, int capacity)
    {
        this.cellSize = cellSize;
        this.origin = origin;

        columns = Mathf.CeilToInt(width / cellSize);
        rows = Mathf.CeilToInt(height / cellSize);

        cellHeads = new NativeArray<int>(columns * rows, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        nextMoth = new NativeArray<int>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

        Clear();
    }

    public Vector2Int GetCellCoordinates(Vector2 position)
    {
        int x = Mathf.FloorToInt((position.x - origin.x) / cellSize);
        int y = Mathf.FloorToInt((position.y - origin.y) / cellSize);

        x = Mathf.Clamp(x, 0, columns - 1);
        y = Mathf.Clamp(y, 0, rows - 1);

        return new Vector2Int(x, y);
    }

    private int GetCellIndex(int x, int y)
    {
        return y * columns + x;
    }

    public void Insert(int mothIndex, Vector2 position)
    {
        Vector2Int cellCoords = GetCellCoordinates(position);
        int cellIndex = GetCellIndex(cellCoords.x, cellCoords.y);

        // Insert the moth at the head of the linked list for the cell
        nextMoth[mothIndex] = cellHeads[cellIndex];
        cellHeads[cellIndex] = mothIndex;
    }

    private void Clear()
    {
        for (int i = 0; i < cellHeads.Length; i++)
            cellHeads[i] = -1;
    }

    public void Build(NativeArray<Vector2> positions, int activeCount)
    {
        Clear();

        for (int i = 0; i < activeCount; i++)
        {
            Insert(i, positions[i]);
        }
    }

    public int GetFirstMoth(int x, int y)
    {
        if (x < 0 || x >= columns || y < 0 || y >= rows)
            return -1;

        int cellIndex = GetCellIndex(x, y);
        return cellHeads[cellIndex];
    }

    public int GetNextMoth(int mothIndex)
    {
        return nextMoth[mothIndex];
    }

    public void Dispose()
    {
        if (cellHeads.IsCreated)
            cellHeads.Dispose();

        if (nextMoth.IsCreated)
            nextMoth.Dispose();
    }
}

using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public struct RaycastHit2D
{
    public bool Hit;
    public Vector2 Point;
    public float Distance;
    public LevelItem Item;
}

public sealed class SpatialGrid
{
    private const float CellSize = 120.0f;
    private const int MaxCells = 128;
    private readonly List<LevelItem>[] _cells = new List<LevelItem>[MaxCells];
    private readonly List<Rect2>[] _cellBoxes = new List<Rect2>[MaxCells];

    public SpatialGrid()
    {
        for (int i = 0; i < MaxCells; i++)
        {
            _cells[i] = new List<LevelItem>(16);
            _cellBoxes[i] = new List<Rect2>(16);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < MaxCells; i++)
        {
            _cells[i].Clear();
            _cellBoxes[i].Clear();
        }
    }

    private static int GetCellIndex(float x)
    {
        int idx = (int)(x / CellSize);
        if (idx < 0)
        {
            idx = 0;
        }
        else if (idx >= MaxCells)
        {
            idx = MaxCells - 1;
        }
        return idx;
    }

    public void Insert(LevelItem item, Rect2 bounds)
    {
        if (item == null)
        {
            return;
        }

        int minCell = GetCellIndex(bounds.Position.X);
        int maxCell = GetCellIndex(bounds.Position.X + bounds.Size.X);

        for (int c = minCell; c <= maxCell; c++)
        {
            _cells[c].Add(item);
            _cellBoxes[c].Add(bounds);
        }
    }

    public void Query(Rect2 queryBox, List<LevelItem> outResults)
    {
        if (outResults == null)
        {
            return;
        }

        int minCell = GetCellIndex(queryBox.Position.X);
        int maxCell = GetCellIndex(queryBox.Position.X + queryBox.Size.X);

        for (int c = minCell; c <= maxCell; c++)
        {
            List<LevelItem> cellItems = _cells[c];
            List<Rect2> cellBoxes = _cellBoxes[c];
            for (int i = 0; i < cellItems.Count; i++)
            {
                if (queryBox.Intersects(cellBoxes[i]))
                {
                    LevelItem item = cellItems[i];
                    if (!outResults.Contains(item))
                    {
                        outResults.Add(item);
                    }
                }
            }
        }
    }

    public bool Raycast(Vector2 origin, Vector2 direction, float maxDistance, out RaycastHit2D hit)
    {
        hit = default;
        Vector2 normDir = direction.Normalized();
        float stepSize = CellSize * 0.5f;
        float traveled = 0.0f;

        while (traveled <= maxDistance)
        {
            Vector2 samplePoint = origin + normDir * traveled;
            int cellIdx = GetCellIndex(samplePoint.X);

            List<LevelItem> cellItems = _cells[cellIdx];
            List<Rect2> cellBoxes = _cellBoxes[cellIdx];

            for (int i = 0; i < cellItems.Count; i++)
            {
                Rect2 box = cellBoxes[i];
                if (box.HasPoint(samplePoint))
                {
                    hit.Hit = true;
                    hit.Point = samplePoint;
                    hit.Distance = traveled;
                    hit.Item = cellItems[i];
                    return true;
                }
            }

            traveled += stepSize;
        }

        return false;
    }
}

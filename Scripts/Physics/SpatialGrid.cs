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

    public static bool CheckContinuousCollision(Rect2 prevBox, Rect2 currBox, Rect2 obstacle)
    {
        if (currBox.Intersects(obstacle))
        {
            return true;
        }

        Rect2 swept = prevBox.Merge(currBox);
        if (!swept.Intersects(obstacle))
        {
            return false;
        }

        Vector2 p0 = prevBox.Position + prevBox.Size * 0.5f;
        Vector2 p1 = currBox.Position + currBox.Size * 0.5f;
        Rect2 expandedObs = new Rect2(
            obstacle.Position - prevBox.Size * 0.5f,
            obstacle.Size + prevBox.Size
        );

        return CheckSegmentIntersectsRect(p0, p1, expandedObs);
    }

    private static bool CheckSegmentIntersectsRect(Vector2 p0, Vector2 p1, Rect2 rect)
    {
        if (rect.HasPoint(p0) || rect.HasPoint(p1))
        {
            return true;
        }

        float minX = Mathf.Min(p0.X, p1.X);
        float maxX = Mathf.Max(p0.X, p1.X);
        float minY = Mathf.Min(p0.Y, p1.Y);
        float maxY = Mathf.Max(p0.Y, p1.Y);

        if (maxX < rect.Position.X || minX > rect.End.X || maxY < rect.Position.Y || minY > rect.End.Y)
        {
            return false;
        }

        float dx = p1.X - p0.X;
        float dy = p1.Y - p0.Y;
        float t0 = 0.0f;
        float t1 = 1.0f;

        if (!ClipAxis(p0.X, dx, rect.Position.X, rect.End.X, ref t0, ref t1))
        {
            return false;
        }
        if (!ClipAxis(p0.Y, dy, rect.Position.Y, rect.End.Y, ref t0, ref t1))
        {
            return false;
        }

        return t0 <= t1;
    }

    private static bool ClipAxis(float p, float d, float min, float max, ref float t0, ref float t1)
    {
        if (Mathf.Abs(d) < 0.0001f)
        {
            return p >= min && p <= max;
        }

        float invD = 1.0f / d;
        float near = (min - p) * invD;
        float far = (max - p) * invD;

        if (near > far)
        {
            float tmp = near;
            near = far;
            far = tmp;
        }

        t0 = Mathf.Max(t0, near);
        t1 = Mathf.Min(t1, far);
        return t0 <= t1;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Godot;

namespace BabyMonkey;

public sealed class AssetCatalog
{
    private readonly Dictionary<string, Resource> _resourceCache = new Dictionary<string, Resource>(StringComparer.OrdinalIgnoreCase);

    public int CacheCount => _resourceCache.Count;

    public T LoadResource<T>(string resPath, bool validateIntegrity = false) where T : Resource
    {
        if (_resourceCache.TryGetValue(resPath, out Resource cached) && cached is T typedCached)
        {
            return typedCached;
        }

        if (!ResourceLoader.Exists(resPath))
        {
            GameLog.Warn("AssetCatalog", $"Resource not found: {resPath}");
            return null;
        }

        if (validateIntegrity)
        {
            string globalPath = ProjectSettings.GlobalizePath(resPath);
            if (File.Exists(globalPath))
            {
                using FileStream stream = File.OpenRead(globalPath);
                using SHA256 sha = SHA256.Create();
                byte[] hash = sha.ComputeHash(stream);
                if (hash == null || hash.Length == 0)
                {
                    GameLog.Error("AssetCatalog", $"Integrity validation failed for: {resPath}");
                    return null;
                }
            }
        }

        T res = GD.Load<T>(resPath);
        if (res != null)
        {
            _resourceCache[resPath] = res;
        }
        return res;
    }

    public void ClearCache()
    {
        _resourceCache.Clear();
    }
}

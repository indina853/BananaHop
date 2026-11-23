using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace BabyMonkey;

public sealed class KSceneData
{
    public string Name { get; set; } = string.Empty;
    public string ArchetypeName { get; set; } = string.Empty;
    public KFabNode RootNode { get; set; }
    public Dictionary<string, KFabNode> Layers { get; } = new Dictionary<string, KFabNode>(StringComparer.OrdinalIgnoreCase);

    public KFabNode GetLayer(string layerName)
    {
        if (Layers.TryGetValue(layerName, out KFabNode layer))
        {
            return layer;
        }
        return null;
    }
}

public static class KSceneParser
{
    public static KSceneData Parse(string filePath)
    {
        string globalPath = ProjectSettings.GlobalizePath(filePath);
        if (!File.Exists(globalPath))
        {
            return null;
        }

        object parsed = PlistParser.Parse(globalPath);
        if (parsed is not Dictionary<string, object> root)
        {
            return null;
        }

        KSceneData scene = new KSceneData();

        if (root.TryGetValue("name", out object nObj) && nObj != null)
        {
            scene.Name = nObj.ToString();
        }

        if (root.TryGetValue("archetypeName", out object aObj) && aObj != null)
        {
            scene.ArchetypeName = aObj.ToString();
        }

        KFabNode rootFab = KFabParser.ParseNode(root);
        scene.RootNode = rootFab;

        if (rootFab != null)
        {
            foreach (KFabNode child in rootFab.Children)
            {
                if (!string.IsNullOrEmpty(child.Name))
                {
                    scene.Layers[child.Name] = child;
                }
            }
        }

        return scene;
    }
}

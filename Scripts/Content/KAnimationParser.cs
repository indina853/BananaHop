using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace BabyMonkey;

public sealed class KAnimationData
{
    public string Name { get; set; } = string.Empty;
    public string ArchetypeName { get; set; } = string.Empty;
    public Dictionary<string, object> Behaviors { get; } = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> Tracks { get; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
}

public static class KAnimationParser
{
    public static KAnimationData Parse(string filePath)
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

        KAnimationData anim = new KAnimationData();

        if (root.TryGetValue("name", out object nObj) && nObj != null)
        {
            anim.Name = nObj.ToString();
        }

        if (root.TryGetValue("archetypeName", out object aObj) && aObj != null)
        {
            anim.ArchetypeName = aObj.ToString();
        }

        if (root.TryGetValue("behaviors", out object bObj) && bObj is Dictionary<string, object> bDict)
        {
            foreach (KeyValuePair<string, object> kv in bDict)
            {
                anim.Behaviors[kv.Key] = kv.Value;
                if (kv.Value is Dictionary<string, object> inner)
                {
                    if (inner.TryGetValue("frames", out object fObj) && fObj is List<object> fList)
                    {
                        List<string> frameNames = new List<string>(fList.Count);
                        foreach (object f in fList)
                        {
                            if (f != null)
                            {
                                frameNames.Add(f.ToString());
                            }
                        }
                        anim.Tracks[kv.Key] = frameNames;
                    }
                }
            }
        }

        return anim;
    }
}

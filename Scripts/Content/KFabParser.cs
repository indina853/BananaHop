using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Godot;

namespace BabyMonkey;

public sealed class KBehavior
{
    public string ClassName { get; set; } = string.Empty;
    public string ClassAlias { get; set; } = string.Empty;
    public Dictionary<string, object> Properties { get; } = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

    public string GetString(string key, string fallback = "")
    {
        if (Properties.TryGetValue(key, out object val) && val != null)
        {
            return val.ToString();
        }
        return fallback;
    }

    public float GetFloat(string key, float fallback = 0f)
    {
        if (Properties.TryGetValue(key, out object val) && val != null)
        {
            if (float.TryParse(val.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
            {
                return f;
            }
        }
        return fallback;
    }

    public int GetInt(string key, int fallback = 0)
    {
        if (Properties.TryGetValue(key, out object val) && val != null)
        {
            if (int.TryParse(val.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
            {
                return i;
            }
        }
        return fallback;
    }

    public bool GetBool(string key, bool fallback = false)
    {
        if (Properties.TryGetValue(key, out object val) && val != null)
        {
            try
            {
                return Convert.ToBoolean(val);
            }
            catch
            {
                return fallback;
            }
        }
        return fallback;
    }
}

public sealed class KFabNode
{
    public string Name { get; set; } = string.Empty;
    public string ArchetypeName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Dictionary<string, KBehavior> Behaviors { get; } = new Dictionary<string, KBehavior>(StringComparer.OrdinalIgnoreCase);
    public List<KFabNode> Children { get; } = new List<KFabNode>();

    public string ImageFrame => GetBehaviorProperty("kImageBehavior", "frameName");
    public string SpriteSheetFileName => GetBehaviorProperty("kImageBehavior", "spriteSheetFileName");
    public string SubPrefabFileName => GetBehaviorProperty("kPrefabBehavior", "prefabFileName");
    public string ObstacleExplosionPrefab => GetBehaviorProperty("kbmObstacleBehavior", "explosionPrefabFileName");

    public Vector2 Position
    {
        get
        {
            if (Behaviors.TryGetValue("kSpatialBehavior", out KBehavior b))
            {
                return new Vector2(b.GetFloat("x", 0f), b.GetFloat("y", 0f));
            }
            return Vector2.Zero;
        }
    }

    public int ScoreBonus
    {
        get
        {
            if (Behaviors.TryGetValue("scoreBonus", out KBehavior b))
            {
                return b.GetInt("score", 0);
            }
            return 0;
        }
    }

    public string GetBehaviorProperty(string behaviorName, string propKey, string fallback = "")
    {
        if (Behaviors.TryGetValue(behaviorName, out KBehavior b))
        {
            return b.GetString(propKey, fallback);
        }
        return fallback;
    }
}

public static class KFabParser
{
    public static KFabNode Parse(string filePath)
    {
        string globalPath = ProjectSettings.GlobalizePath(filePath);
        if (!File.Exists(globalPath))
        {
            return null;
        }

        object parsed = PlistParser.Parse(globalPath);
        if (parsed is Dictionary<string, object> root)
        {
            return ParseNode(root);
        }

        return null;
    }

    public static KFabNode ParseNode(Dictionary<string, object> dict)
    {
        if (dict == null)
        {
            return null;
        }

        KFabNode node = new KFabNode();

        if (dict.TryGetValue("name", out object nObj) && nObj != null)
        {
            node.Name = nObj.ToString();
        }

        if (dict.TryGetValue("archetypeName", out object aObj) && aObj != null)
        {
            node.ArchetypeName = aObj.ToString();
        }

        if (dict.TryGetValue("description", out object dObj) && dObj != null)
        {
            node.Description = dObj.ToString();
        }

        if (dict.TryGetValue("behaviors", out object bObj) && bObj is Dictionary<string, object> bDict)
        {
            foreach (KeyValuePair<string, object> kv in bDict)
            {
                KBehavior b = ParseBehavior(kv.Value);
                if (b != null)
                {
                    node.Behaviors[kv.Key] = b;
                }
            }
        }

        if (dict.TryGetValue("children", out object cObj) && cObj is List<object> cList)
        {
            foreach (object cItem in cList)
            {
                if (cItem is Dictionary<string, object> cDict)
                {
                    KFabNode childNode = ParseNode(cDict);
                    if (childNode != null)
                    {
                        node.Children.Add(childNode);
                    }
                }
            }
        }

        return node;
    }

    private static KBehavior ParseBehavior(object behaviorObj)
    {
        if (behaviorObj is not Dictionary<string, object> bDict)
        {
            return null;
        }

        KBehavior behavior = new KBehavior();

        if (bDict.TryGetValue("class", out object cObj) && cObj != null)
        {
            behavior.ClassName = cObj.ToString();
        }

        if (bDict.TryGetValue("data", out object dObj) && dObj is Dictionary<string, object> dDict)
        {
            if (dDict.TryGetValue("classAlias", out object caObj) && caObj != null)
            {
                behavior.ClassAlias = caObj.ToString();
            }

            if (dDict.TryGetValue("data", out object innerData) && innerData is Dictionary<string, object> innerDict)
            {
                foreach (KeyValuePair<string, object> kv in innerDict)
                {
                    behavior.Properties[kv.Key] = kv.Value;
                }
            }

            foreach (KeyValuePair<string, object> kv in dDict)
            {
                if (kv.Key != "classAlias" && kv.Key != "data")
                {
                    behavior.Properties[kv.Key] = kv.Value;
                }
            }
        }

        return behavior;
    }
}

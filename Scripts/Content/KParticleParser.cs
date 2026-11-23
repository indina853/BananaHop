using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;
using Godot;

namespace BabyMonkey;

public sealed class KParticleConfig
{
    public int MaxParticles { get; set; } = 50;
    public float Duration { get; set; } = -1f;
    public float LifeSpan { get; set; } = 1f;
    public float LifeSpanVariance { get; set; } = 0f;
    public float StartSize { get; set; } = 16f;
    public float StartSizeVariance { get; set; } = 0f;
    public float FinishSize { get; set; } = 16f;
    public float FinishSizeVariance { get; set; } = 0f;
    public float Angle { get; set; } = 0f;
    public float AngleVariance { get; set; } = 0f;
    public float Speed { get; set; } = 50f;
    public float SpeedVariance { get; set; } = 0f;
    public Vector2 Gravity { get; set; } = Vector2.Zero;
    public float RadialAcceleration { get; set; } = 0f;
    public float TangentialAcceleration { get; set; } = 0f;
    public Color StartColor { get; set; } = Colors.White;
    public Color StartColorVariance { get; set; } = Colors.Transparent;
    public Color FinishColor { get; set; } = Colors.White;
    public Color FinishColorVariance { get; set; } = Colors.Transparent;
    public string TextureFileName { get; set; } = string.Empty;
    public byte[] TextureImageData { get; set; }
    public int BlendFuncSource { get; set; } = 1;
    public int BlendFuncDestination { get; set; } = 771;
}

public static class KParticleParser
{
    public static KParticleConfig Parse(string filePath)
    {
        string globalPath = ProjectSettings.GlobalizePath(filePath);
        if (!File.Exists(globalPath))
        {
            return null;
        }

        string ext = Path.GetExtension(globalPath).ToLowerInvariant();
        if (ext == ".pex")
        {
            return ParsePex(globalPath);
        }

        object parsed = PlistParser.Parse(globalPath);
        if (parsed is Dictionary<string, object> dict)
        {
            return ParsePlistDict(dict);
        }

        return null;
    }

    private static KParticleConfig ParsePlistDict(Dictionary<string, object> dict)
    {
        KParticleConfig cfg = new KParticleConfig();

        cfg.MaxParticles = GetInt(dict, "maxParticles", 50);
        cfg.Duration = GetFloat(dict, "duration", -1f);
        cfg.LifeSpan = GetFloat(dict, "particleLifespan", 1f);
        cfg.LifeSpanVariance = GetFloat(dict, "particleLifespanVariance", 0f);
        cfg.StartSize = GetFloat(dict, "startParticleSize", 16f);
        cfg.StartSizeVariance = GetFloat(dict, "startParticleSizeVariance", 0f);
        cfg.FinishSize = GetFloat(dict, "finishParticleSize", 16f);
        cfg.FinishSizeVariance = GetFloat(dict, "finishParticleSizeVariance", 0f);
        cfg.Angle = GetFloat(dict, "angle", 0f);
        cfg.AngleVariance = GetFloat(dict, "angleVariance", 0f);
        cfg.Speed = GetFloat(dict, "speed", 50f);
        cfg.SpeedVariance = GetFloat(dict, "speedVariance", 0f);

        float gx = GetFloat(dict, "gravityx", 0f);
        float gy = GetFloat(dict, "gravityy", 0f);
        cfg.Gravity = new Vector2(gx, gy);

        cfg.RadialAcceleration = GetFloat(dict, "radialAcceleration", 0f);
        cfg.TangentialAcceleration = GetFloat(dict, "tangentialAcceleration", 0f);

        float sr = GetFloat(dict, "startColorRed", 1f);
        float sg = GetFloat(dict, "startColorGreen", 1f);
        float sb = GetFloat(dict, "startColorBlue", 1f);
        float sa = GetFloat(dict, "startColorAlpha", 1f);
        cfg.StartColor = new Color(sr, sg, sb, sa);

        float svr = GetFloat(dict, "startColorVarianceRed", 0f);
        float svg = GetFloat(dict, "startColorVarianceGreen", 0f);
        float svb = GetFloat(dict, "startColorVarianceBlue", 0f);
        float sva = GetFloat(dict, "startColorVarianceAlpha", 0f);
        cfg.StartColorVariance = new Color(svr, svg, svb, sva);

        float fr = GetFloat(dict, "finishColorRed", 1f);
        float fg = GetFloat(dict, "finishColorGreen", 1f);
        float fb = GetFloat(dict, "finishColorBlue", 1f);
        float fa = GetFloat(dict, "finishColorAlpha", 1f);
        cfg.FinishColor = new Color(fr, fg, fb, fa);

        float fvr = GetFloat(dict, "finishColorVarianceRed", 0f);
        float fvg = GetFloat(dict, "finishColorVarianceGreen", 0f);
        float fvb = GetFloat(dict, "finishColorVarianceBlue", 0f);
        float fva = GetFloat(dict, "finishColorVarianceAlpha", 0f);
        cfg.FinishColorVariance = new Color(fvr, fvg, fvb, fva);

        if (dict.TryGetValue("textureFileName", out object tObj) && tObj != null)
        {
            cfg.TextureFileName = tObj.ToString();
        }

        if (dict.TryGetValue("textureImageData", out object imgObj))
        {
            if (imgObj is byte[] bArr)
            {
                cfg.TextureImageData = bArr;
            }
            else if (imgObj is string b64Str && !string.IsNullOrWhiteSpace(b64Str))
            {
                try
                {
                    cfg.TextureImageData = Convert.FromBase64String(b64Str.Trim());
                }
                catch
                {
                    cfg.TextureImageData = null;
                }
            }
        }

        cfg.BlendFuncSource = GetInt(dict, "blendFuncSource", 1);
        cfg.BlendFuncDestination = GetInt(dict, "blendFuncDestination", 771);

        return cfg;
    }

    private static KParticleConfig ParsePex(string filePath)
    {
        string text = File.ReadAllText(filePath);
        XDocument doc = XDocument.Parse(text);
        XElement root = doc.Root;
        if (root == null)
        {
            return null;
        }

        KParticleConfig cfg = new KParticleConfig();

        cfg.MaxParticles = GetPexInt(root, "maxParticles", 50);
        cfg.Duration = GetPexFloat(root, "duration", -1f);
        cfg.LifeSpan = GetPexFloat(root, "particleLifeSpan", 1f);
        cfg.LifeSpanVariance = GetPexFloat(root, "particleLifespanVariance", 0f);
        cfg.StartSize = GetPexFloat(root, "startParticleSize", 16f);
        cfg.StartSizeVariance = GetPexFloat(root, "startParticleSizeVariance", 0f);
        cfg.FinishSize = GetPexFloat(root, "finishParticleSize", 16f);
        cfg.FinishSizeVariance = GetPexFloat(root, "FinishParticleSizeVariance", 0f);
        cfg.Angle = GetPexFloat(root, "angle", 0f);
        cfg.AngleVariance = GetPexFloat(root, "angleVariance", 0f);
        cfg.Speed = GetPexFloat(root, "speed", 50f);
        cfg.SpeedVariance = GetPexFloat(root, "speedVariance", 0f);

        float gx = GetPexFloat(root, "gravityx", 0f);
        float gy = GetPexFloat(root, "gravityy", 0f);
        cfg.Gravity = new Vector2(gx, gy);

        XElement texEl = root.Element("texture");
        if (texEl != null)
        {
            cfg.TextureFileName = texEl.Attribute("name")?.Value ?? string.Empty;
            string dataAttr = texEl.Attribute("data")?.Value;
            if (!string.IsNullOrEmpty(dataAttr))
            {
                try
                {
                    cfg.TextureImageData = Convert.FromBase64String(dataAttr);
                }
                catch
                {
                    cfg.TextureImageData = null;
                }
            }
        }

        return cfg;
    }

    private static float GetFloat(Dictionary<string, object> dict, string key, float fallback)
    {
        if (dict.TryGetValue(key, out object val) && val != null)
        {
            if (float.TryParse(val.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
            {
                return f;
            }
        }
        return fallback;
    }

    private static int GetInt(Dictionary<string, object> dict, string key, int fallback)
    {
        if (dict.TryGetValue(key, out object val) && val != null)
        {
            if (int.TryParse(val.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
            {
                return i;
            }
        }
        return fallback;
    }

    private static float GetPexFloat(XElement root, string elementName, float fallback)
    {
        XElement el = root.Element(elementName);
        if (el != null)
        {
            string val = el.Attribute("value")?.Value;
            if (!string.IsNullOrEmpty(val) && float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
            {
                return f;
            }
        }
        return fallback;
    }

    private static int GetPexInt(XElement root, string elementName, int fallback)
    {
        XElement el = root.Element(elementName);
        if (el != null)
        {
            string val = el.Attribute("value")?.Value;
            if (!string.IsNullOrEmpty(val) && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
            {
                return i;
            }
        }
        return fallback;
    }
}

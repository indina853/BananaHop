using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Godot;

namespace BabyMonkey;

public class SpriteFrameData
{
    public Texture2D Texture;
    public Vector2 Size;
}

public class SpriteSheet
{
    private readonly Dictionary<string, SpriteFrameData> _frames = new Dictionary<string, SpriteFrameData>();

    public SpriteSheet(string plistPath, string imagePath)
    {
        string globalPlist = ProjectSettings.GlobalizePath(plistPath);
        string globalImage = ProjectSettings.GlobalizePath(imagePath);

        object plistObj = PlistParser.Parse(globalPlist);
        if (plistObj is not Dictionary<string, object> root || !root.ContainsKey("frames"))
        {
            return;
        }

        if (root["frames"] is not Dictionary<string, object> framesDict)
        {
            return;
        }

        Image sheetImage = Image.LoadFromFile(globalImage);
        if (sheetImage == null)
        {
            return;
        }

        foreach (KeyValuePair<string, object> kv in framesDict)
        {
            if (kv.Value is not Dictionary<string, object> info)
            {
                continue;
            }

            string textureRectStr = info.ContainsKey("textureRect") ? info["textureRect"]?.ToString() : null;
            if (string.IsNullOrEmpty(textureRectStr))
            {
                continue;
            }

            Rect2I texRect = ParseRectI(textureRectStr);
            bool trimmed = info.ContainsKey("spriteTrimmed") && Convert.ToBoolean(info["spriteTrimmed"]);
            Vector2I sourceSize = texRect.Size;

            if (info.ContainsKey("spriteSourceSize"))
            {
                Vector2I parsedSize = ParseSizeI(info["spriteSourceSize"]?.ToString());
                if (parsedSize.X > 0 && parsedSize.Y > 0)
                {
                    sourceSize = parsedSize;
                }
            }

            Vector2I colorOffset = Vector2I.Zero;
            if (info.ContainsKey("spriteColorRect"))
            {
                Rect2I cr = ParseRectI(info["spriteColorRect"]?.ToString());
                colorOffset = cr.Position;
            }

            Image frameImg;
            if (trimmed)
            {
                frameImg = Image.CreateEmpty(sourceSize.X, sourceSize.Y, false, Image.Format.Rgba8);
                frameImg.BlitRect(sheetImage, texRect, colorOffset);
            }
            else
            {
                frameImg = sheetImage.GetRegion(texRect);
            }

            ImageTexture tex = ImageTexture.CreateFromImage(frameImg);
            _frames[kv.Key] = new SpriteFrameData
            {
                Texture = tex,
                Size = new Vector2(sourceSize.X, sourceSize.Y)
            };
        }
    }

    public SpriteFrameData GetFrame(string name)
    {
        if (_frames.TryGetValue(name, out SpriteFrameData frame))
        {
            return frame;
        }
        return null;
    }

    public Texture2D GetTexture(string name)
    {
        return GetFrame(name)?.Texture;
    }

    private static List<float> ExtractFloats(string s)
    {
        List<float> list = new List<float>();
        if (string.IsNullOrEmpty(s))
        {
            return list;
        }

        MatchCollection matches = Regex.Matches(s, @"[-+]?\d*\.?\d+");
        foreach (Match m in matches)
        {
            if (float.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
            {
                list.Add(val);
            }
        }
        return list;
    }

    private static Vector2I ParseSizeI(string s)
    {
        List<float> list = ExtractFloats(s);
        if (list.Count >= 2)
        {
            return new Vector2I((int)list[0], (int)list[1]);
        }
        return Vector2I.Zero;
    }

    private static Rect2I ParseRectI(string s)
    {
        List<float> list = ExtractFloats(s);
        if (list.Count >= 4)
        {
            return new Rect2I((int)list[0], (int)list[1], (int)list[2], (int)list[3]);
        }
        return new Rect2I(0, 0, 0, 0);
    }
}

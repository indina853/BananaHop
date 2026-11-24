using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Godot;

namespace BabyMonkey;

public class SpriteFrameData
{
    public Texture2D Texture;
    public Vector2 Size;
    public Rect2I TextureRect;
    public Rect2I ColorRect;
    public Vector2I SourceSize;
    public bool Trimmed;
    public bool Rotated;
}

public class SpriteSheet
{
    private readonly Dictionary<string, SpriteFrameData> _frames = new Dictionary<string, SpriteFrameData>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, SpriteFrameData> Frames => _frames;
    public int FrameCount => _frames.Count;

    public SpriteSheet(string plistPath, string imagePath)
    {
        string globalPlist = ProjectSettings.GlobalizePath(plistPath);
        string globalImage = ProjectSettings.GlobalizePath(imagePath);

        if (!File.Exists(globalPlist))
        {
            return;
        }

        object plistObj = PlistParser.Parse(globalPlist);
        if (plistObj is not Dictionary<string, object> root || !root.ContainsKey("frames"))
        {
            return;
        }

        if (root["frames"] is not Dictionary<string, object> framesDict)
        {
            return;
        }

        Image sheetImage = null;
        if (File.Exists(globalImage))
        {
            sheetImage = Image.LoadFromFile(globalImage);
        }

        foreach (KeyValuePair<string, object> kv in framesDict)
        {
            if (kv.Value is not Dictionary<string, object> info)
            {
                continue;
            }

            string textureRectStr = null;
            if (info.ContainsKey("textureRect"))
            {
                textureRectStr = info["textureRect"]?.ToString();
            }
            else if (info.ContainsKey("frame"))
            {
                textureRectStr = info["frame"]?.ToString();
            }

            if (string.IsNullOrEmpty(textureRectStr))
            {
                continue;
            }

            Rect2I texRect = ParseRectI(textureRectStr);
            bool trimmed = false;
            if (info.ContainsKey("spriteTrimmed"))
            {
                trimmed = Convert.ToBoolean(info["spriteTrimmed"]);
            }
            else if (info.ContainsKey("trimmed"))
            {
                trimmed = Convert.ToBoolean(info["trimmed"]);
            }

            bool rotated = false;
            if (info.ContainsKey("textureRotated"))
            {
                rotated = Convert.ToBoolean(info["textureRotated"]);
            }
            else if (info.ContainsKey("rotated"))
            {
                rotated = Convert.ToBoolean(info["rotated"]);
            }

            Vector2I sourceSize = texRect.Size;
            if (info.ContainsKey("spriteSourceSize"))
            {
                Vector2I parsedSize = ParseSizeI(info["spriteSourceSize"]?.ToString());
                if (parsedSize.X > 0 && parsedSize.Y > 0)
                {
                    sourceSize = parsedSize;
                }
            }
            else if (info.ContainsKey("sourceSize"))
            {
                Vector2I parsedSize = ParseSizeI(info["sourceSize"]?.ToString());
                if (parsedSize.X > 0 && parsedSize.Y > 0)
                {
                    sourceSize = parsedSize;
                }
            }

            Vector2I colorOffset = Vector2I.Zero;
            Rect2I colorRect = new Rect2I(Vector2I.Zero, sourceSize);
            if (info.ContainsKey("spriteColorRect"))
            {
                colorRect = ParseRectI(info["spriteColorRect"]?.ToString());
                colorOffset = colorRect.Position;
            }
            else if (info.ContainsKey("sourceColorRect"))
            {
                colorRect = ParseRectI(info["sourceColorRect"]?.ToString());
                colorOffset = colorRect.Position;
            }

            Texture2D tex = null;
            if (sheetImage != null && texRect.Size.X > 0 && texRect.Size.Y > 0)
            {
                try
                {
                    int imgW = sheetImage.GetWidth();
                    int imgH = sheetImage.GetHeight();
                    Rect2I safeRect = new Rect2I(
                        Math.Clamp(texRect.Position.X, 0, imgW),
                        Math.Clamp(texRect.Position.Y, 0, imgH),
                        Math.Clamp(texRect.Size.X, 1, Math.Max(1, imgW - texRect.Position.X)),
                        Math.Clamp(texRect.Size.Y, 1, Math.Max(1, imgH - texRect.Position.Y))
                    );

                    Image frameImg;
                    if (trimmed && sourceSize.X > 0 && sourceSize.Y > 0)
                    {
                        frameImg = Image.CreateEmpty(sourceSize.X, sourceSize.Y, false, Image.Format.Rgba8);
                        frameImg.BlitRect(sheetImage, safeRect, colorOffset);
                    }
                    else
                    {
                        frameImg = sheetImage.GetRegion(safeRect);
                        if (frameImg.GetFormat() != Image.Format.Rgba8)
                        {
                            frameImg.Convert(Image.Format.Rgba8);
                        }
                    }

                    frameImg.FixAlphaEdges();
                    frameImg.GenerateMipmaps();
                    tex = ImageTexture.CreateFromImage(frameImg);
                }
                catch
                {
                    tex = null;
                }
            }

            _frames[kv.Key] = new SpriteFrameData
            {
                Texture = tex,
                Size = new Vector2(sourceSize.X, sourceSize.Y),
                TextureRect = texRect,
                ColorRect = colorRect,
                SourceSize = sourceSize,
                Trimmed = trimmed,
                Rotated = rotated
            };
        }
    }

    public SpriteFrameData GetFrame(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        if (_frames.TryGetValue(name, out SpriteFrameData frame))
        {
            return frame;
        }

        string altName = Path.GetFileName(name);
        if (_frames.TryGetValue(altName, out SpriteFrameData altFrame))
        {
            return altFrame;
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

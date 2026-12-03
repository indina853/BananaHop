using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Godot;
using FileAccess = Godot.FileAccess;

namespace BabyMonkey;

public class SpriteFrameData
{
    public Texture2D Texture;
    public Vector2 Size;
    public Vector2 DrawSize;
    public Rect2I TextureRect;
    public Rect2I ColorRect;
    public Vector2I SourceSize;
    public bool Trimmed;
    public bool Rotated;
}

public partial class SpriteSheet
{
    private readonly Dictionary<string, SpriteFrameData> _frames = new Dictionary<string, SpriteFrameData>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, SpriteFrameData> Frames => _frames;
    public int FrameCount => _frames.Count;

    public SpriteSheet(string plistPath, string imagePath)
    {
        if (!FileAccess.FileExists(plistPath))
        {
            return;
        }

        object plistObj = PlistParser.Parse(plistPath);
        if (plistObj is not Dictionary<string, object> root || !root.ContainsKey("frames"))
        {
            return;
        }

        if (root["frames"] is not Dictionary<string, object> framesDict)
        {
            return;
        }

        Vector2I metaSize = Vector2I.Zero;
        if (root.TryGetValue("metadata", out object metaObj) && metaObj is Dictionary<string, object> metaDict)
        {
            if (metaDict.TryGetValue("size", out object metaSizeObj))
            {
                metaSize = ParseSizeI(metaSizeObj?.ToString());
            }
        }

        Image sheetImage = null;
        float sheetScaleX = 1.0f;
        float sheetScaleY = 1.0f;
        if (ResourceLoader.Exists(imagePath))
        {
            Texture2D sheetTexture = GD.Load<Texture2D>(imagePath);
            Image loaded = sheetTexture?.GetImage();
            if (loaded != null)
            {
                sheetImage = loaded.Duplicate() as Image;
                if (sheetImage != null)
                {
                    if (sheetImage.GetFormat() != Image.Format.Rgba8)
                    {
                        sheetImage.Convert(Image.Format.Rgba8);
                    }
                    if (metaSize.X > 0 && metaSize.Y > 0)
                    {
                        sheetScaleX = (float)sheetImage.GetWidth() / metaSize.X;
                        sheetScaleY = (float)sheetImage.GetHeight() / metaSize.Y;
                    }
                }
            }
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
                    int scaledX = Mathf.RoundToInt(texRect.Position.X * sheetScaleX);
                    int scaledY = Mathf.RoundToInt(texRect.Position.Y * sheetScaleY);
                    int scaledW = Mathf.Max(1, Mathf.RoundToInt(texRect.Size.X * sheetScaleX));
                    int scaledH = Mathf.Max(1, Mathf.RoundToInt(texRect.Size.Y * sheetScaleY));
                    Rect2I safeRect = new Rect2I(
                        Math.Clamp(scaledX, 0, Math.Max(0, imgW - 1)),
                        Math.Clamp(scaledY, 0, Math.Max(0, imgH - 1)),
                        Math.Clamp(scaledW, 1, Math.Max(1, imgW - scaledX)),
                        Math.Clamp(scaledH, 1, Math.Max(1, imgH - scaledY))
                    );

                    Image frameImg;
                    if (trimmed && sourceSize.X > 0 && sourceSize.Y > 0)
                    {
                        int dstW = Math.Max(1, Mathf.RoundToInt(sourceSize.X * sheetScaleX));
                        int dstH = Math.Max(1, Mathf.RoundToInt(sourceSize.Y * sheetScaleY));
                        Vector2I dstOffset = new Vector2I(
                            Mathf.RoundToInt(colorOffset.X * sheetScaleX),
                            Mathf.RoundToInt(colorOffset.Y * sheetScaleY)
                        );
                        frameImg = Image.CreateEmpty(dstW, dstH, false, Image.Format.Rgba8);
                        frameImg.BlitRect(sheetImage, safeRect, dstOffset);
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

            Vector2 drawSize = trimmed && sourceSize.X > 0 && sourceSize.Y > 0
                ? new Vector2(sourceSize.X, sourceSize.Y)
                : new Vector2(texRect.Size.X, texRect.Size.Y);

            _frames[kv.Key] = new SpriteFrameData
            {
                Texture = tex,
                Size = new Vector2(sourceSize.X, sourceSize.Y),
                DrawSize = drawSize,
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

        MatchCollection matches = FloatPattern().Matches(s);
        foreach (Match m in matches)
        {
            if (float.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
            {
                list.Add(val);
            }
        }
        return list;
    }

    [GeneratedRegex(@"[-+]?\d*\.?\d+")]
    private static partial Regex FloatPattern();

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

using System;
using System.IO;
using Godot;

namespace BabyMonkey;

public static class TextureUpscaler
{
    public const int DefaultScale = 2;
    public const int MaxOutputDimension = 16384;
    public const string HighQualitySuffix = ".hq";

    private static float[] _linearLut;

    public static string HighQualityPath(string resPath)
    {
        if (string.IsNullOrEmpty(resPath))
        {
            return resPath;
        }
        string ext = Path.GetExtension(resPath);
        if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            return string.Concat(resPath.AsSpan(0, resPath.Length - ext.Length), HighQualitySuffix, ".png");
        }
        return resPath;
    }

    public static string ResolveHighQuality(string resPath)
    {
        string candidate = HighQualityPath(resPath);
        if (candidate != resPath && ResourceLoader.Exists(candidate))
        {
            return candidate;
        }
        return resPath;
    }

    public static bool Remaster(string resPath, int scale = DefaultScale)
    {
        string source = ProjectSettings.GlobalizePath(resPath);
        if (!File.Exists(source))
        {
            return false;
        }

        Image image = Image.LoadFromFile(source);
        if (image == null)
        {
            return false;
        }

        if (image.GetFormat() != Image.Format.Rgba8)
        {
            image.Convert(Image.Format.Rgba8);
        }

        int factor = ResolveFactor(image.GetWidth(), image.GetHeight(), scale);
        Image output = Upscale(image, factor);
        if (output == null)
        {
            return false;
        }

        string target = ProjectSettings.GlobalizePath(HighQualityPath(resPath));
        string dir = Path.GetDirectoryName(target);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        return output.SavePng(target) == Error.Ok;
    }

    public static int ResolveFactor(int width, int height, int requested)
    {
        int factor = Math.Max(1, requested);
        while (factor > 1 && (width * factor > MaxOutputDimension || height * factor > MaxOutputDimension))
        {
            factor--;
        }
        return factor;
    }

    public static Image Upscale(Image source, int factor)
    {
        if (source == null || factor <= 1)
        {
            return null;
        }

        int srcW = source.GetWidth();
        int srcH = source.GetHeight();
        if (srcW < 2 || srcH < 2)
        {
            return null;
        }

        int dstW = srcW * factor;
        int dstH = srcH * factor;
        if (dstW > MaxOutputDimension || dstH > MaxOutputDimension)
        {
            return null;
        }

        byte[] data = source.GetData();
        if (data.Length < srcW * srcH * 4)
        {
            return null;
        }

        EnsureLut();

        Image dst = Image.CreateEmpty(dstW, dstH, false, Image.Format.Rgba8);
        byte[] outData = new byte[dstW * dstH * 4];
        float[] rows = new float[4 * dstW * 4];
        int stride = dstW * 4;

        for (int dy = 0; dy < dstH; dy++)
        {
            float sy = ((dy + 0.5f) / factor) - 0.5f;
            int y0 = Mathf.FloorToInt(sy);
            float ty = sy - y0;
            HorizontalPass(data, srcW, srcH, y0 - 1, factor, rows, 0, stride);
            HorizontalPass(data, srcW, srcH, y0, factor, rows, stride, stride);
            HorizontalPass(data, srcW, srcH, y0 + 1, factor, rows, 2 * stride, stride);
            HorizontalPass(data, srcW, srcH, y0 + 2, factor, rows, 3 * stride, stride);

            int rowOffset = dy * stride;
            for (int dx = 0; dx < dstW; dx++)
            {
                int col = dx * 4;
                float alpha = Mathf.Clamp(Cubic(rows[col + 3], rows[stride + col + 3], rows[2 * stride + col + 3], rows[3 * stride + col + 3], ty), 0.0f, 1.0f);
                if (alpha > 0.0001f)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        float premultiplied = Mathf.Max(0.0f, Cubic(rows[col + c], rows[stride + col + c], rows[2 * stride + col + c], rows[3 * stride + col + c], ty));
                        outData[rowOffset + col + c] = LinearToSrgb(premultiplied / alpha);
                    }
                }
                outData[rowOffset + col + 3] = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255.0f), 0, 255);
            }
        }

        dst.SetData(dstW, dstH, false, Image.Format.Rgba8, outData);
        dst.FixAlphaEdges();
        return dst;
    }

    private static void HorizontalPass(byte[] data, int srcW, int srcH, int srcRow, int factor, float[] target, int targetOffset, int stride)
    {
        int row = Mathf.Clamp(srcRow, 0, srcH - 1);
        int rowBase = (row * srcW) * 4;
        for (int dx = 0; dx < srcW * factor; dx++)
        {
            float sx = ((dx + 0.5f) / factor) - 0.5f;
            int x0 = Mathf.FloorToInt(sx);
            float tx = sx - x0;
            int c0 = Mathf.Clamp(x0 - 1, 0, srcW - 1) * 4;
            int c1 = Mathf.Clamp(x0, 0, srcW - 1) * 4;
            int c2 = Mathf.Clamp(x0 + 1, 0, srcW - 1) * 4;
            int c3 = Mathf.Clamp(x0 + 2, 0, srcW - 1) * 4;
            int outBase = targetOffset + dx * 4;
            for (int c = 0; c < 4; c++)
            {
                float a = ToLinear(data[rowBase + c0 + c], c);
                float b = ToLinear(data[rowBase + c1 + c], c);
                float d = ToLinear(data[rowBase + c2 + c], c);
                float e = ToLinear(data[rowBase + c3 + c], c);
                target[outBase + c] = Cubic(a, b, d, e, tx);
            }
            float alpha = Mathf.Clamp(target[outBase + 3], 0.0f, 1.0f);
            target[outBase + 3] = alpha;
            for (int c = 0; c < 3; c++)
            {
                target[outBase + c] = Mathf.Max(0.0f, target[outBase + c]) * alpha;
            }
        }
    }

    private static float Cubic(float a, float b, float c, float d, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        float p = (d - c) - (a - b);
        float q = (a - b) - p;
        return ((p * t3) + (q * t2) + ((c - a) * t) + b);
    }

    private static float ToLinear(byte value, int channel)
    {
        if (channel == 3)
        {
            return value / 255.0f;
        }
        return _linearLut[value];
    }

    private static byte LinearToSrgb(float linear)
    {
        float v = Mathf.Clamp(linear, 0.0f, 1.0f);
        float s = v <= 0.0031308f ? v * 12.92f : (1.055f * Mathf.Pow(v, 1.0f / 2.4f)) - 0.055f;
        return (byte)Mathf.Clamp(Mathf.RoundToInt(s * 255.0f), 0, 255);
    }

    private static void EnsureLut()
    {
        if (_linearLut != null)
        {
            return;
        }
        _linearLut = new float[256];
        for (int i = 0; i < 256; i++)
        {
            float v = i / 255.0f;
            _linearLut[i] = v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        }
    }
}
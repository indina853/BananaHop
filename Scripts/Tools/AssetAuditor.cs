using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public enum AssetStatus
{
    Active,
    Superseded,
    Support
}

public sealed class AssetEntry
{
    public string ResPath = string.Empty;
    public string Name = string.Empty;
    public string Extension = string.Empty;
    public long Bytes;
    public AssetStatus Status;
    public bool Referenced;
    public string SignatureNote = string.Empty;
}

public sealed class AtlasReport
{
    public string ResPath = string.Empty;
    public string ImagePath = string.Empty;
    public int FrameCount;
    public Vector2I MetadataSize = Vector2I.Zero;
    public Vector2I ImageSize = Vector2I.Zero;
    public Vector2I OccupiedExtent = Vector2I.Zero;
    public bool HighQualityPresent;
}

public sealed class AssetAuditReport
{
    public readonly List<AssetEntry> Entries = new List<AssetEntry>(1024);
    public readonly List<AtlasReport> Atlases = new List<AtlasReport>(64);
    public long TotalBytes;
    public int CorpusTokens;
    public string ManifestHash = string.Empty;
}

public static class AssetAuditor
{
    public const string AssetRoot = "res://assets";
    public const string ReportPath = "res://docs/audit/asset_manifest.txt";
    public const string JsonPath = "res://docs/audit/asset_manifest.json";
    public const int DetailLimit = 400;

    private static readonly string[] ReferenceExtensions =
    {
        ".kfab", ".kfab~", ".prefab", ".prefab~", ".kscene", ".kscene~", ".scene~",
        ".plist", ".plist~", ".kss", ".kss~", ".fnt", ".kata", ".html", ".import",
        ".tres", ".tscn", ".gd", ".cs", ".godot", ".json"
    };

    private static readonly string[] ContentExtensions =
    {
        ".png", ".mp3", ".wav", ".ogg", ".flac", ".mp4", ".kss", ".fnt", ".plist", ".kfab", ".scene", ".prefab"
    };

    private static readonly Dictionary<string, byte[][]> Signatures = new Dictionary<string, byte[][]>(StringComparer.OrdinalIgnoreCase)
    {
        { ".png", new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47 } } },
        { ".jpg", new[] { new byte[] { 0xFF, 0xD8, 0xFF } } },
        { ".jpeg", new[] { new byte[] { 0xFF, 0xD8, 0xFF } } },
        { ".wav", new[] { new byte[] { 0x52, 0x49, 0x46, 0x46 } } },
        { ".ogg", new[] { new byte[] { 0x4F, 0x67, 0x67, 0x53 } } },
        { ".flac", new[] { new byte[] { 0x66, 0x4C, 0x61, 0x43 } } },
        { ".mp3", new[] { new byte[] { 0x49, 0x44, 0x33 }, new byte[] { 0xFF, 0xFB }, new byte[] { 0xFF, 0xF3 }, new byte[] { 0xFF, 0xF2 } } }
    };

    public static AssetAuditReport Run()
    {
        AssetAuditReport report = new AssetAuditReport();
        string root = ProjectSettings.GlobalizePath(AssetRoot);
        if (!Directory.Exists(root))
        {
            return report;
        }

        HashSet<string> tokens = BuildCorpusTokens();
        report.CorpusTokens = tokens.Count;

        List<string> files = new List<string>(2048);
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            files.Add(file);
        }
        files.Sort(StringComparer.Ordinal);

        Dictionary<string, AtlasFacts> atlases = new Dictionary<string, AtlasFacts>(StringComparer.OrdinalIgnoreCase);

        foreach (string file in files)
        {
            FileInfo info = new FileInfo(file);
            string name = info.Name;
            string extension = info.Extension.ToLowerInvariant();

            AssetEntry entry = new AssetEntry
            {
                ResPath = AssetRoot + "/" + Path.GetRelativePath(root, file).Replace('\\', '/'),
                Name = name,
                Extension = extension,
                Bytes = info.Length,
                Status = ClassifyStatus(name)
            };

            report.TotalBytes += info.Length;

            if (entry.Status == AssetStatus.Active && IsContent(extension))
            {
                entry.Referenced = tokens.Contains(name.ToLowerInvariant()) || tokens.Contains(Path.GetFileNameWithoutExtension(name).ToLowerInvariant());
                entry.SignatureNote = CheckSignature(file, extension);
                if (extension.Equals(".kss", StringComparison.OrdinalIgnoreCase))
                {
                    AtlasFacts facts = ReadAtlasFacts(file, entry.ResPath);
                    if (facts != null)
                    {
                        atlases[entry.ResPath] = facts;
                    }
                }
            }
            else
            {
                entry.Referenced = true;
            }

            report.Entries.Add(entry);
        }

        foreach (KeyValuePair<string, AtlasFacts> pair in atlases)
        {
            AtlasReport atlas = new AtlasReport
            {
                ResPath = pair.Key,
                ImagePath = pair.Value.ImagePath,
                FrameCount = pair.Value.FrameCount,
                MetadataSize = pair.Value.MetadataSize,
                OccupiedExtent = pair.Value.OccupiedExtent,
                HighQualityPresent = ResourceLoader.Exists(TextureUpscaler.HighQualityPath(pair.Value.ImagePath))
            };

            string global = ProjectSettings.GlobalizePath(pair.Value.ImagePath);
            if (File.Exists(global))
            {
                Image image = Image.LoadFromFile(global);
                if (image != null)
                {
                    atlas.ImageSize = new Vector2I(image.GetWidth(), image.GetHeight());
                }
            }

            report.Atlases.Add(atlas);
        }

        report.Atlases.Sort((a, b) => string.CompareOrdinal(a.ResPath, b.ResPath));
        report.ManifestHash = ComputeHash(report);
        return report;
    }

    public static bool Write(AssetAuditReport report, string resPath = ReportPath)
    {
        string global = ProjectSettings.GlobalizePath(resPath);
        string dir = Path.GetDirectoryName(global);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        try
        {
            File.WriteAllText(global, BuildText(report), new UTF8Encoding(false));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool WriteJson(AssetAuditReport report, string resPath = JsonPath)
    {
        string global = ProjectSettings.GlobalizePath(resPath);
        string dir = Path.GetDirectoryName(global);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        try
        {
            File.WriteAllText(global, BuildJson(report), new UTF8Encoding(false));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string BuildText(AssetAuditReport report)
    {
        StringBuilder builder = new StringBuilder(32768);
        int active = 0;
        int superseded = 0;
        int support = 0;
        int unreferenced = 0;
        int suspect = 0;

        foreach (AssetEntry entry in report.Entries)
        {
            switch (entry.Status)
            {
                case AssetStatus.Active:
                    active++;
                    break;
                case AssetStatus.Superseded:
                    superseded++;
                    break;
                default:
                    support++;
                    break;
            }
            if (entry.Status == AssetStatus.Active && !entry.Referenced)
            {
                unreferenced++;
            }
            if (!string.IsNullOrEmpty(entry.SignatureNote))
            {
                suspect++;
            }
        }

        builder.AppendLine("BABY MONKEY ASSET MANIFEST");
        builder.AppendLine("manifest_sha256=" + report.ManifestHash);
        builder.AppendLine("total_files=" + report.Entries.Count.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("active=" + active.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("superseded=" + superseded.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("support=" + support.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("unreferenced=" + unreferenced.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("signature_flagged=" + suspect.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("corpus_tokens=" + report.CorpusTokens.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("total_bytes=" + report.TotalBytes.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine();

        builder.AppendLine("[UNREFERENCED ACTIVE ASSETS]");
        List<AssetEntry> orphaned = new List<AssetEntry>();
        foreach (AssetEntry entry in report.Entries)
        {
            if (entry.Status == AssetStatus.Active && !entry.Referenced)
            {
                orphaned.Add(entry);
            }
        }
        AppendEntries(builder, orphaned);
        builder.AppendLine();

        builder.AppendLine("[SIGNATURE OR ENCRYPTION FLAGS]");
        List<AssetEntry> flagged = new List<AssetEntry>();
        foreach (AssetEntry entry in report.Entries)
        {
            if (!string.IsNullOrEmpty(entry.SignatureNote))
            {
                flagged.Add(entry);
            }
        }
        AppendEntries(builder, flagged);
        builder.AppendLine();

        builder.AppendLine("[ATLAS CENSUS]");
        foreach (AtlasReport atlas in report.Atlases)
        {
            float ratioX = atlas.MetadataSize.X > 0 ? (float)atlas.ImageSize.X / atlas.MetadataSize.X : 1.0f;
            float ratioY = atlas.MetadataSize.Y > 0 ? (float)atlas.ImageSize.Y / atlas.MetadataSize.Y : 1.0f;
            int factor = TextureUpscaler.ResolveFactor(atlas.ImageSize.X, atlas.ImageSize.Y, TextureUpscaler.DefaultScale);
            builder.Append(atlas.ResPath)
                .Append(" frames=").Append(atlas.FrameCount.ToString(CultureInfo.InvariantCulture))
                .Append(" meta=").Append(FormatSize(atlas.MetadataSize))
                .Append(" image=").Append(FormatSize(atlas.ImageSize))
                .Append(" extent=").Append(FormatSize(atlas.OccupiedExtent))
                .Append(" ratio=").Append(ratioX.ToString("0.###", CultureInfo.InvariantCulture)).Append('x')
                .Append(ratioY.ToString("0.###", CultureInfo.InvariantCulture))
                .Append(" upscale=").Append(factor.ToString(CultureInfo.InvariantCulture))
                .Append(" hq=").Append(atlas.HighQualityPresent ? "yes" : "no")
                .AppendLine();
        }
        builder.AppendLine();

        builder.AppendLine("[SUPERSEDED BACKUPS]");
        List<AssetEntry> backups = new List<AssetEntry>();
        foreach (AssetEntry entry in report.Entries)
        {
            if (entry.Status == AssetStatus.Superseded)
            {
                backups.Add(entry);
            }
        }
        AppendEntries(builder, backups);

        return builder.ToString();
    }

    public static string BuildJson(AssetAuditReport report)
    {
        using MemoryStream stream = new MemoryStream();
        using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString("manifest_sha256", report.ManifestHash);
            writer.WriteNumber("total_files", report.Entries.Count);
            writer.WriteNumber("total_bytes", report.TotalBytes);
            writer.WriteNumber("corpus_tokens", report.CorpusTokens);

            writer.WriteStartArray("assets");
            foreach (AssetEntry entry in report.Entries)
            {
                writer.WriteStartObject();
                writer.WriteString("path", entry.ResPath);
                writer.WriteString("name", entry.Name);
                writer.WriteString("status", entry.Status.ToString());
                writer.WriteBoolean("referenced", entry.Referenced);
                writer.WriteNumber("bytes", entry.Bytes);
                if (!string.IsNullOrEmpty(entry.SignatureNote))
                {
                    writer.WriteString("signature", entry.SignatureNote);
                }
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WriteStartArray("atlases");
            foreach (AtlasReport atlas in report.Atlases)
            {
                writer.WriteStartObject();
                writer.WriteString("atlas", atlas.ResPath);
                writer.WriteString("image", atlas.ImagePath);
                writer.WriteNumber("frames", atlas.FrameCount);
                writer.WriteNumber("metadata_width", atlas.MetadataSize.X);
                writer.WriteNumber("metadata_height", atlas.MetadataSize.Y);
                writer.WriteNumber("image_width", atlas.ImageSize.X);
                writer.WriteNumber("image_height", atlas.ImageSize.Y);
                writer.WriteNumber("extent_width", atlas.OccupiedExtent.X);
                writer.WriteNumber("extent_height", atlas.OccupiedExtent.Y);
                writer.WriteBoolean("high_quality", atlas.HighQualityPresent);
                writer.WriteNumber("upscale_factor", TextureUpscaler.ResolveFactor(atlas.ImageSize.X, atlas.ImageSize.Y, TextureUpscaler.DefaultScale));
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void AppendEntries(StringBuilder builder, List<AssetEntry> entries)
    {
        if (entries.Count == 0)
        {
            builder.AppendLine("none");
            return;
        }

        int limit = Math.Min(entries.Count, DetailLimit);
        for (int i = 0; i < limit; i++)
        {
            AssetEntry entry = entries[i];
            builder.Append(entry.ResPath)
                .Append(" bytes=").Append(entry.Bytes.ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(entry.SignatureNote))
            {
                builder.Append(" flag=").Append(entry.SignatureNote);
            }
            builder.AppendLine();
        }

        if (entries.Count > limit)
        {
            builder.Append("truncated=").Append((entries.Count - limit).ToString(CultureInfo.InvariantCulture)).AppendLine();
        }
    }

    private static string FormatSize(Vector2I value)
    {
        return value.X.ToString(CultureInfo.InvariantCulture) + "x" + value.Y.ToString(CultureInfo.InvariantCulture);
    }

    private static AssetStatus ClassifyStatus(string name)
    {
        if (name.EndsWith("~", StringComparison.Ordinal) || name.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
        {
            return AssetStatus.Superseded;
        }
        if (name.EndsWith(".import", StringComparison.OrdinalIgnoreCase))
        {
            return AssetStatus.Support;
        }
        return AssetStatus.Active;
    }

    private static bool IsContent(string extension)
    {
        for (int i = 0; i < ContentExtensions.Length; i++)
        {
            if (ContentExtensions[i].Equals(extension, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static string CheckSignature(string globalPath, string extension)
    {
        if (!Signatures.TryGetValue(extension, out byte[][] allowed))
        {
            return string.Empty;
        }

        try
        {
            using FileStream stream = File.OpenRead(globalPath);
            byte[] head = new byte[16];
            int read = stream.Read(head, 0, head.Length);
            if (read < 4)
            {
                return "truncated";
            }

            for (int i = 0; i < allowed.Length; i++)
            {
                byte[] magic = allowed[i];
                if (read >= magic.Length && Matches(head, magic))
                {
                    return string.Empty;
                }
            }

            return "unexpected_magic";
        }
        catch
        {
            return "unreadable";
        }
    }

    private static bool Matches(byte[] head, byte[] magic)
    {
        for (int i = 0; i < magic.Length; i++)
        {
            if (head[i] != magic[i])
            {
                return false;
            }
        }
        return true;
    }

    private static HashSet<string> BuildCorpusTokens()
    {
        HashSet<string> tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<string> candidates = new List<string>(4096);

        string assetRoot = ProjectSettings.GlobalizePath(AssetRoot);
        if (Directory.Exists(assetRoot))
        {
            candidates.AddRange(Directory.EnumerateFiles(assetRoot, "*", SearchOption.AllDirectories));
        }

        string scriptRoot = ProjectSettings.GlobalizePath("res://Scripts");
        if (Directory.Exists(scriptRoot))
        {
            candidates.AddRange(Directory.EnumerateFiles(scriptRoot, "*", SearchOption.AllDirectories));
        }

        string projectFile = ProjectSettings.GlobalizePath("res://project.godot");
        if (File.Exists(projectFile))
        {
            candidates.Add(projectFile);
        }

        string sceneFile = ProjectSettings.GlobalizePath("res://Main.tscn");
        if (File.Exists(sceneFile))
        {
            candidates.Add(sceneFile);
        }

        candidates.Sort(StringComparer.Ordinal);
        foreach (string file in candidates)
        {
            if (!IsReferenceCandidate(file))
            {
                continue;
            }
            try
            {
                Tokenize(File.ReadAllText(file), tokens);
            }
            catch
            {
                continue;
            }
        }

        return tokens;
    }

    private static bool IsReferenceCandidate(string globalPath)
    {
        if (globalPath.EndsWith(".import", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        string extension = Path.GetExtension(globalPath);
        for (int i = 0; i < ReferenceExtensions.Length; i++)
        {
            if (ReferenceExtensions[i].Equals(extension, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static void Tokenize(string text, HashSet<string> tokens)
    {
        int start = -1;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            bool valid = char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.';
            if (valid)
            {
                if (start < 0)
                {
                    start = i;
                }
                continue;
            }

            if (start >= 0)
            {
                AddToken(text, start, i, tokens);
                start = -1;
            }
        }

        if (start >= 0)
        {
            AddToken(text, start, text.Length, tokens);
        }
    }

    private static void AddToken(string text, int start, int end, HashSet<string> tokens)
    {
        int length = end - start;
        if (length < 3)
        {
            return;
        }
        tokens.Add(text.Substring(start, length).Trim('.'));
    }

    private sealed class AtlasFacts
    {
        public string ImagePath = string.Empty;
        public int FrameCount;
        public Vector2I MetadataSize = Vector2I.Zero;
        public Vector2I OccupiedExtent = Vector2I.Zero;
    }

    private static AtlasFacts ReadAtlasFacts(string globalPath, string resPath)
    {
        object parsed;
        try
        {
            parsed = PlistParser.Parse(globalPath);
        }
        catch
        {
            return null;
        }

        if (parsed is not Dictionary<string, object> root || !root.TryGetValue("frames", out object framesObj) || framesObj is not Dictionary<string, object> frames)
        {
            return null;
        }

        AtlasFacts facts = new AtlasFacts { FrameCount = frames.Count };
        string imageName = Path.GetFileNameWithoutExtension(resPath) + ".png";
        if (root.TryGetValue("metadata", out object metaObj) && metaObj is Dictionary<string, object> meta)
        {
            if (meta.TryGetValue("realTextureFileName", out object imageObj) && imageObj != null)
            {
                imageName = imageObj.ToString();
            }
            if (meta.TryGetValue("size", out object sizeObj) && sizeObj != null)
            {
                facts.MetadataSize = ParsePair(sizeObj.ToString());
            }
        }

        string directory = resPath.Substring(0, resPath.LastIndexOf('/') + 1);
        facts.ImagePath = directory + imageName;

        int maxX = 0;
        int maxY = 0;
        foreach (object value in frames.Values)
        {
            if (value is not Dictionary<string, object> frame)
            {
                continue;
            }
            if (!frame.TryGetValue("textureRect", out object rectObj) || rectObj == null)
            {
                continue;
            }
            int[] rect = ParseQuad(rectObj.ToString());
            if (rect == null)
            {
                continue;
            }
            int right = rect[0] + rect[2];
            int bottom = rect[1] + rect[3];
            if (right > maxX)
            {
                maxX = right;
            }
            if (bottom > maxY)
            {
                maxY = bottom;
            }
        }

        facts.OccupiedExtent = new Vector2I(maxX, maxY);
        return facts;
    }

    private static Vector2I ParsePair(string value)
    {
        int[] quad = ParseQuad(value);
        return quad == null ? Vector2I.Zero : new Vector2I(quad[0], quad[1]);
    }

    private static int[] ParseQuad(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        List<int> numbers = new List<int>(4);
        StringBuilder current = new StringBuilder(8);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsDigit(c) || (c == '-' && current.Length == 0))
            {
                current.Append(c);
                continue;
            }

            if (current.Length > 0)
            {
                if (int.TryParse(current.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    numbers.Add(parsed);
                }
                current.Clear();
            }
        }

        if (current.Length > 0 && int.TryParse(current.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int last))
        {
            numbers.Add(last);
        }

        if (numbers.Count < 4)
        {
            return null;
        }
        return new[] { numbers[0], numbers[1], numbers[2], numbers[3] };
    }

    private static string ComputeHash(AssetAuditReport report)
    {
        StringBuilder builder = new StringBuilder(16384);
        foreach (AssetEntry entry in report.Entries)
        {
            builder.Append(entry.ResPath).Append('|')
                .Append(entry.Bytes.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(entry.Status).Append('|')
                .Append(entry.Referenced ? '1' : '0').Append('\n');
        }
        foreach (AtlasReport atlas in report.Atlases)
        {
            builder.Append(atlas.ResPath).Append('|')
                .Append(atlas.FrameCount.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(atlas.ImageSize.X.ToString(CultureInfo.InvariantCulture)).Append('x')
                .Append(atlas.ImageSize.Y.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
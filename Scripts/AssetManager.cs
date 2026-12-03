using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using FileAccess = Godot.FileAccess;

namespace BabyMonkey;

public class AssetManager
{
    private readonly Dictionary<string, SpriteSheet> _sheets = new Dictionary<string, SpriteSheet>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AudioStream> _sounds = new Dictionary<string, AudioStream>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, KFabNode> _fabs = new Dictionary<string, KFabNode>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, KSceneData> _scenes = new Dictionary<string, KSceneData>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, KParticleConfig> _particles = new Dictionary<string, KParticleConfig>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, KAnimationData> _animations = new Dictionary<string, KAnimationData>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SpriteFrameData> _frameLookupCache = new Dictionary<string, SpriteFrameData>(StringComparer.OrdinalIgnoreCase);

    private readonly AudioStreamPlayer _musicPlayer;
    private readonly List<AudioStreamPlayer> _soundPlayers = new List<AudioStreamPlayer>(16);
    private readonly Dictionary<string, AudioStream> _musicStreams = new Dictionary<string, AudioStream>(StringComparer.OrdinalIgnoreCase);
    private int _soundPlayerIndex;
    private readonly Node _rootNode;
    private readonly RandomNumberGenerator _audioRng = new RandomNumberGenerator();
    private bool _musicLooping = true;
    private float _pausedMusicPosition;
    private readonly bool[] _sfxPaused = new bool[16];

    public IReadOnlyDictionary<string, SpriteSheet> SpriteSheets => _sheets;
    public IReadOnlyDictionary<string, Font> Fonts => _fonts;
    public IReadOnlyDictionary<string, AudioStream> Sounds => _sounds;

    public AssetManager(Node rootNode)
    {
        _rootNode = rootNode;
        _audioRng.Randomize();
        _musicPlayer = new AudioStreamPlayer();
        _musicPlayer.Finished += OnMusicFinished;
        _rootNode.AddChild(_musicPlayer);

        for (int i = 0; i < 16; i++)
        {
            AudioStreamPlayer player = new AudioStreamPlayer();
            _rootNode.AddChild(player);
            _soundPlayers.Add(player);
        }

        DiscoverAllAssets();
    }

    private void OnMusicFinished()
    {
        if (_musicLooping && _musicPlayer.Stream != null)
        {
            _musicPlayer.Play();
        }
    }

    private const string AssetRoot = "res://assets";

    private void DiscoverAllAssets()
    {
        if (DirAccess.Open(AssetRoot) == null)
        {
            GameLog.Error(
                "AssetManager",
                "res://assets could not be opened for enumeration. The build will start with no fonts, " +
                "audio or sprite atlases.");
            return;
        }

        DiscoverSpriteSheets();
        DiscoverFonts();
        DiscoverAudio();
        DiscoverPrefabs();
        DiscoverScenes();
        DiscoverParticles();
        DiscoverAnimations();

        GameLog.Info(
            "AssetManager",
            $"Discovered {_sheets.Count} sheet keys, {_fonts.Count} font keys, {_sounds.Count} audio keys, " +
            $"{_fabs.Count} fab keys, {_scenes.Count} scenes, {_particles.Count} particles, {_animations.Count} animations");
    }

    /// <summary>
    /// Enumerates <paramref name="resDir"/> through Godot's virtual filesystem so the
    /// same code path works for loose project files and for assets packed into the
    /// executable.
    /// </summary>
    private static void CollectResFiles(string resDir, string extension, List<string> outPaths)
    {
        DirAccess dir = DirAccess.Open(resDir);
        if (dir == null)
        {
            return;
        }

        dir.ListDirBegin();
        while (true)
        {
            string entry = dir.GetNext();
            if (string.IsNullOrEmpty(entry))
            {
                break;
            }

            if (entry == "." || entry == "..")
            {
                continue;
            }

            string child = resDir + "/" + entry;
            if (dir.CurrentIsDir())
            {
                CollectResFiles(child, extension, outPaths);
            }
            else if (entry.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                outPaths.Add(child);
            }
        }

        dir.ListDirEnd();
    }

    /// <summary>
    /// Collects every <paramref name="extension"/> asset under <see cref="AssetRoot"/>.
    /// Imported asset types (textures, fonts, audio) are stored in an exported build as a
    /// sidecar <c>.import</c> file plus the compiled resource, so the source file is not
    /// present in the pack. Those entries are recovered from the <c>.import</c> sidecars.
    /// </summary>
    private static void CollectResPaths(string extension, List<string> outPaths)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        List<string> raw = new List<string>(256);
        CollectResFiles(AssetRoot, extension, raw);
        foreach (string path in raw)
        {
            if (seen.Add(path))
            {
                outPaths.Add(path);
            }
        }

        string importSuffix = extension + ".import";
        List<string> imports = new List<string>(256);
        CollectResFiles(AssetRoot, importSuffix, imports);
        foreach (string importPath in imports)
        {
            string path = importPath.Substring(0, importPath.Length - ".import".Length);
            if (seen.Add(path))
            {
                outPaths.Add(path);
            }
        }
    }

    private static string RelativeKey(string resPath)
    {
        if (resPath.Length > AssetRoot.Length + 1 && resPath.StartsWith(AssetRoot + "/", StringComparison.Ordinal))
        {
            return resPath.Substring(AssetRoot.Length + 1);
        }

        return resPath;
    }

    private void DiscoverSpriteSheets()
    {
        List<string> kssFiles = new List<string>(128);
        CollectResFiles(AssetRoot, ".kss", kssFiles);
        foreach (string kss in kssFiles)
        {
            try
            {
                string png = Path.ChangeExtension(kss, ".png");
                if (ResourceLoader.Exists(png) || FileAccess.FileExists(png))
                {
                    SpriteSheet sheet = new SpriteSheet(kss, png);
                    _sheets[Path.GetFileName(kss)] = sheet;
                    _sheets[RelativeKey(kss)] = sheet;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to load spritesheet {kss}: {ex.Message}");
            }
        }
    }

    private void DiscoverFonts()
    {
        List<string> fontFiles = new List<string>(32);
        CollectResPaths(".fnt", fontFiles);
        CollectResPaths(".ttf", fontFiles);
        CollectResPaths(".otf", fontFiles);

        foreach (string resPath in fontFiles)
        {
            try
            {
                if (!ResourceLoader.Exists(resPath))
                {
                    continue;
                }

                Font font = GD.Load<Font>(resPath);
                if (font == null)
                {
                    continue;
                }

                if (font is FontFile fontFile && !resPath.EndsWith(".fnt", StringComparison.OrdinalIgnoreCase))
                {
                    fontFile.GenerateMipmaps = true;
                    fontFile.Antialiasing = TextServer.FontAntialiasing.Gray;
                    fontFile.SubpixelPositioning = TextServer.SubpixelPositioning.Auto;
                    fontFile.MultichannelSignedDistanceField = true;
                    fontFile.MsdfSize = 48;
                    fontFile.MsdfPixelRange = 8;
                }

                _fonts[Path.GetFileNameWithoutExtension(resPath)] = font;
                _fonts[Path.GetFileName(resPath)] = font;
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to load font {resPath}: {ex.Message}");
            }
        }
    }

    private void DiscoverAudio()
    {
        List<string> audioFiles = new List<string>(64);
        CollectResPaths(".wav", audioFiles);
        CollectResPaths(".mp3", audioFiles);
        CollectResPaths(".ogg", audioFiles);

        foreach (string resPath in audioFiles)
        {
            try
            {
                if (!ResourceLoader.Exists(resPath))
                {
                    continue;
                }

                AudioStream stream = GD.Load<AudioStream>(resPath);
                if (stream == null)
                {
                    continue;
                }

                _sounds[Path.GetFileName(resPath)] = stream;
                _sounds[Path.GetFileNameWithoutExtension(resPath)] = stream;
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to load audio {resPath}: {ex.Message}");
            }
        }
    }

    private void DiscoverFabNodes(string extension, string label)
    {
        List<string> files = new List<string>(256);
        CollectResFiles(AssetRoot, extension, files);
        foreach (string f in files)
        {
            try
            {
                KFabNode node = KFabParser.Parse(f);
                if (node != null)
                {
                    _fabs[Path.GetFileName(f)] = node;
                    _fabs[RelativeKey(f)] = node;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse {label} {f}: {ex.Message}");
            }
        }
    }

    private void DiscoverPrefabs()
    {
        DiscoverFabNodes(".kfab", "kfab");
        DiscoverFabNodes(".prefab", "prefab");
    }

    private void DiscoverScenes()
    {
        List<string> files = new List<string>(64);
        CollectResFiles(AssetRoot, ".kscene", files);
        foreach (string f in files)
        {
            try
            {
                KSceneData scene = KSceneParser.Parse(f);
                if (scene != null)
                {
                    _scenes[Path.GetFileName(f)] = scene;
                    _scenes[RelativeKey(f)] = scene;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse scene {f}: {ex.Message}");
            }
        }
    }

    private void DiscoverParticles()
    {
        List<string> files = new List<string>(128);
        CollectResFiles(AssetRoot, ".kparticle", files);
        foreach (string f in files)
        {
            try
            {
                KParticleConfig p = KParticleParser.Parse(f);
                if (p != null)
                {
                    _particles[Path.GetFileName(f)] = p;
                    _particles[RelativeKey(f)] = p;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse particle {f}: {ex.Message}");
            }
        }

        List<string> plistFiles = new List<string>(256);
        CollectResFiles(AssetRoot, ".plist", plistFiles);
        foreach (string f in plistFiles)
        {
            if (!f.Contains("particle", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                KParticleConfig p = KParticleParser.Parse(f);
                if (p != null)
                {
                    _particles[Path.GetFileName(f)] = p;
                    _particles[RelativeKey(f)] = p;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse plist particle {f}: {ex.Message}");
            }
        }
    }

    private void DiscoverAnimations()
    {
        List<string> files = new List<string>(128);
        CollectResFiles(AssetRoot, ".kata", files);
        foreach (string f in files)
        {
            try
            {
                KAnimationData anim = KAnimationParser.Parse(f);
                if (anim != null)
                {
                    _animations[Path.GetFileName(f)] = anim;
                    _animations[RelativeKey(f)] = anim;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse animation {f}: {ex.Message}");
            }
        }
    }

    public SpriteFrameData GetFrame(string frameName, string preferredSheet = null)
    {
        if (string.IsNullOrEmpty(frameName))
        {
            return null;
        }

        string cacheKey = string.IsNullOrEmpty(preferredSheet) ? frameName : $"{preferredSheet}::{frameName}";
        if (_frameLookupCache.TryGetValue(cacheKey, out SpriteFrameData cached))
        {
            return cached;
        }

        if (!string.IsNullOrEmpty(preferredSheet))
        {
            string bname = Path.GetFileName(preferredSheet);
            if (_sheets.TryGetValue(bname, out SpriteSheet sheet))
            {
                SpriteFrameData f = sheet.GetFrame(frameName);
                if (f != null)
                {
                    _frameLookupCache[cacheKey] = f;
                    return f;
                }
            }
        }

        foreach (SpriteSheet sheet in _sheets.Values)
        {
            SpriteFrameData f = sheet.GetFrame(frameName);
            if (f != null)
            {
                _frameLookupCache[cacheKey] = f;
                return f;
            }
        }

        return null;
    }

    public Texture2D GetTexture(string frameName, string preferredSheet = null)
    {
        return GetFrame(frameName, preferredSheet)?.Texture;
    }

    public Font GetFont(string fontName)
    {
        if (string.IsNullOrEmpty(fontName))
        {
            return ThemeDB.FallbackFont;
        }

        if (_fonts.TryGetValue(fontName, out Font font))
        {
            return font;
        }

        string bname = Path.GetFileNameWithoutExtension(fontName);
        if (_fonts.TryGetValue(bname, out Font bFont))
        {
            return bFont;
        }

        return ThemeDB.FallbackFont;
    }

    public KFabNode GetFab(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (_fabs.TryGetValue(name, out KFabNode node)) return node;
        string bname = Path.GetFileName(name);
        if (_fabs.TryGetValue(bname, out KFabNode bnode)) return bnode;
        return null;
    }

    public KSceneData GetScene(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (_scenes.TryGetValue(name, out KSceneData sc)) return sc;
        string bname = Path.GetFileName(name);
        if (_scenes.TryGetValue(bname, out KSceneData bsc)) return bsc;
        return null;
    }

    public KParticleConfig GetParticle(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (_particles.TryGetValue(name, out KParticleConfig p)) return p;
        string bname = Path.GetFileName(name);
        if (_particles.TryGetValue(bname, out KParticleConfig bp)) return bp;
        return null;
    }

    public KAnimationData GetAnimation(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (_animations.TryGetValue(name, out KAnimationData a)) return a;
        string bname = Path.GetFileName(name);
        if (_animations.TryGetValue(bname, out KAnimationData ba)) return ba;
        return null;
    }

    public void PlaySound(string soundName, float pitchVariance = 0.04f, float volumeVarianceDb = 0.8f)
    {
        if (string.IsNullOrEmpty(soundName))
        {
            return;
        }

        string bname = Path.GetFileName(soundName);
        if (!_sounds.TryGetValue(bname, out AudioStream stream))
        {
            string nameNoExt = Path.GetFileNameWithoutExtension(soundName);
            if (!_sounds.TryGetValue(nameNoExt, out stream))
            {
                return;
            }
        }

        float pitch = 1.0f + _audioRng.RandfRange(-pitchVariance, pitchVariance);
        float vol = _audioRng.RandfRange(-volumeVarianceDb, 0.0f);

        for (int i = 0; i < _soundPlayers.Count; i++)
        {
            AudioStreamPlayer player = _soundPlayers[i];
            if (!player.Playing)
            {
                player.Stream = stream;
                player.PitchScale = pitch;
                player.VolumeDb = vol;
                player.StreamPaused = false;
                _sfxPaused[i] = false;
                player.Play();
                return;
            }
        }

        if (_soundPlayers.Count > 0)
        {
            int index = _soundPlayerIndex % _soundPlayers.Count;
            AudioStreamPlayer fallbackPlayer = _soundPlayers[index];
            _soundPlayerIndex++;
            fallbackPlayer.Stream = stream;
            fallbackPlayer.PitchScale = pitch;
            fallbackPlayer.VolumeDb = vol;
            fallbackPlayer.StreamPaused = false;
            _sfxPaused[index] = false;
            fallbackPlayer.Play();
        }
    }

    public void PlaySoundAt(string soundName, float relativeX, float maxDistance = 480.0f)
    {
        if (string.IsNullOrEmpty(soundName))
        {
            return;
        }

        string bname = Path.GetFileName(soundName);
        if (!_sounds.TryGetValue(bname, out AudioStream stream))
        {
            string nameNoExt = Path.GetFileNameWithoutExtension(soundName);
            if (!_sounds.TryGetValue(nameNoExt, out stream))
            {
                return;
            }
        }

        float dist = Mathf.Abs(relativeX);
        float norm = Mathf.Clamp(dist / maxDistance, 0.0f, 1.0f);
        float attenDb = -norm * 18.0f;
        float pitch = 1.0f + _audioRng.RandfRange(-0.03f, 0.03f);

        for (int i = 0; i < _soundPlayers.Count; i++)
        {
            AudioStreamPlayer player = _soundPlayers[i];
            if (!player.Playing)
            {
                player.Stream = stream;
                player.PitchScale = pitch;
                player.VolumeDb = attenDb;
                player.StreamPaused = false;
                _sfxPaused[i] = false;
                player.Play();
                return;
            }
        }

        if (_soundPlayers.Count > 0)
        {
            int index = _soundPlayerIndex % _soundPlayers.Count;
            AudioStreamPlayer fallbackPlayer = _soundPlayers[index];
            _soundPlayerIndex++;
            fallbackPlayer.Stream = stream;
            fallbackPlayer.PitchScale = pitch;
            fallbackPlayer.VolumeDb = attenDb;
            fallbackPlayer.StreamPaused = false;
            _sfxPaused[index] = false;
            fallbackPlayer.Play();
        }
    }

    public void PlayMusic(string relPath, bool loop = true)
    {
        _musicLooping = loop;
        string fullPath = relPath.StartsWith("res://") ? relPath : $"res://assets/{relPath}";

        if (!_musicStreams.TryGetValue(fullPath, out AudioStream stream))
        {
            if (ResourceLoader.Exists(fullPath))
            {
                stream = GD.Load<AudioStream>(fullPath);
                if (stream != null)
                {
                    _musicStreams[fullPath] = stream;
                }
            }
        }

        if (stream != null)
        {
            if (stream is AudioStreamMP3 mp3)
            {
                mp3.Loop = loop;
            }
            if (_musicPlayer.Stream != stream || !_musicPlayer.Playing)
            {
                _musicPlayer.Stream = stream;
                _musicPlayer.Play();
            }
        }
    }

    public bool IsMusicPaused => _musicPlayer.StreamPaused;

    public void PauseMusic()
    {
        if (_musicPlayer.Stream == null || _musicPlayer.StreamPaused)
        {
            return;
        }

        if (_musicPlayer.Playing)
        {
            _pausedMusicPosition = _musicPlayer.GetPlaybackPosition();
            _musicPlayer.StreamPaused = true;
        }
    }

    public void ResumeMusic()
    {
        if (_musicPlayer.Stream == null)
        {
            return;
        }

        if (_musicPlayer.StreamPaused)
        {
            _musicPlayer.StreamPaused = false;
        }

        if (!_musicPlayer.Playing)
        {
            _musicPlayer.Play(_pausedMusicPosition);
        }
    }

    public void PauseAllAudio()
    {
        PauseMusic();

        for (int i = 0; i < _soundPlayers.Count; i++)
        {
            AudioStreamPlayer player = _soundPlayers[i];
            if (player.Playing && !player.StreamPaused)
            {
                player.StreamPaused = true;
                _sfxPaused[i] = true;
            }
        }
    }

    public void ResumeAllAudio()
    {
        for (int i = 0; i < _soundPlayers.Count; i++)
        {
            if (_sfxPaused[i])
            {
                _soundPlayers[i].StreamPaused = false;
                _sfxPaused[i] = false;
            }
        }

        ResumeMusic();
    }

    public void StopMusic()
    {
        _musicLooping = false;
        _pausedMusicPosition = 0.0f;
        _musicPlayer.StreamPaused = false;
        _musicPlayer.Stop();
    }

    public void StopAllAudio()
    {
        StopMusic();
        for (int i = 0; i < _soundPlayers.Count; i++)
        {
            _soundPlayers[i].Stop();
            _sfxPaused[i] = false;
        }
    }
}

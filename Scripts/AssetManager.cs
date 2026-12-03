using System;
using System.Collections.Generic;
using System.IO;
using Godot;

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

    private void DiscoverAllAssets()
    {
        string assetsDir = ProjectSettings.GlobalizePath("res://assets");
        if (string.IsNullOrEmpty(assetsDir) || !Directory.Exists(assetsDir))
        {
            GameLog.Error(
                "AssetManager",
                "res://assets is not reachable through the filesystem. Asset discovery requires loose files; " +
                "a packed (.pck) build cannot enumerate assets this way. The build will start with no fonts, " +
                "audio or sprite atlases.");
            return;
        }

        DiscoverSpriteSheets(assetsDir);
        DiscoverFonts(assetsDir);
        DiscoverAudio(assetsDir);
        DiscoverPrefabs(assetsDir);
        DiscoverScenes(assetsDir);
        DiscoverParticles(assetsDir);
        DiscoverAnimations(assetsDir);
    }

    private static string _projectRootCache;

    private static string ProjectRoot()
    {
        if (_projectRootCache == null)
        {
            string root = ProjectSettings.GlobalizePath("res://");
            if (string.IsNullOrEmpty(root))
            {
                root = OS.GetExecutablePath().GetBaseDir();
            }
            if (string.IsNullOrEmpty(root))
            {
                root = Directory.GetCurrentDirectory();
            }
            _projectRootCache = root;
        }
        return _projectRootCache;
    }

    private void DiscoverSpriteSheets(string baseDir)
    {
        string[] kssFiles = Directory.GetFiles(baseDir, "*.kss", SearchOption.AllDirectories);
        foreach (string kss in kssFiles)
        {
            try
            {
                string png = Path.ChangeExtension(kss, ".png");
                if (File.Exists(png))
                {
                    string key = Path.GetFileName(kss);
                    SpriteSheet sheet = new SpriteSheet(kss, png);
                    _sheets[key] = sheet;
                    string relKey = Path.GetRelativePath(baseDir, kss).Replace('\\', '/');
                    _sheets[relKey] = sheet;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to load spritesheet {kss}: {ex.Message}");
            }
        }
    }

    private void DiscoverFonts(string baseDir)
    {
        string[] fontExts = ["*.fnt", "*.ttf", "*.otf"];
        foreach (string ext in fontExts)
        {
            string[] fontFiles = Directory.GetFiles(baseDir, ext, SearchOption.AllDirectories);
            foreach (string fontPath in fontFiles)
            {
                try
                {
                    string resPath = "res://" + Path.GetRelativePath(ProjectRoot(), fontPath).Replace('\\', '/');
                    if (ResourceLoader.Exists(resPath))
                    {
                        Font font = GD.Load<Font>(resPath);
                        if (font != null)
                        {
                            if (font is FontFile fontFile && !fontPath.EndsWith(".fnt", StringComparison.OrdinalIgnoreCase))
                            {
                                fontFile.GenerateMipmaps = true;
                                fontFile.Antialiasing = TextServer.FontAntialiasing.Gray;
                                fontFile.SubpixelPositioning = TextServer.SubpixelPositioning.Auto;
                                fontFile.MultichannelSignedDistanceField = true;
                                fontFile.MsdfSize = 48;
                                fontFile.MsdfPixelRange = 8;
                            }

                            string nameNoExt = Path.GetFileNameWithoutExtension(fontPath);
                            string fileName = Path.GetFileName(fontPath);
                            _fonts[nameNoExt] = font;
                            _fonts[fileName] = font;
                        }
                    }
                }
                catch (Exception ex)
                {
                    GameLog.Warn("AssetManager", $"Failed to load font {fontPath}: {ex.Message}");
                }
            }
        }
    }

    private void DiscoverAudio(string baseDir)
    {
        string[] audioExts = ["*.wav", "*.mp3", "*.ogg"];
        foreach (string ext in audioExts)
        {
            string[] files = Directory.GetFiles(baseDir, ext, SearchOption.AllDirectories);
            foreach (string file in files)
            {
                try
                {
                    string resPath = "res://" + Path.GetRelativePath(ProjectRoot(), file).Replace('\\', '/');
                    if (ResourceLoader.Exists(resPath))
                    {
                        AudioStream stream = GD.Load<AudioStream>(resPath);
                        if (stream != null)
                        {
                            string bname = Path.GetFileName(file);
                            string nameNoExt = Path.GetFileNameWithoutExtension(file);
                            _sounds[bname] = stream;
                            _sounds[nameNoExt] = stream;
                        }
                    }
                }
                catch (Exception ex)
                {
                    GameLog.Warn("AssetManager", $"Failed to load audio {file}: {ex.Message}");
                }
            }
        }
    }

    private void DiscoverPrefabs(string baseDir)
    {
        string[] kfabs = Directory.GetFiles(baseDir, "*.kfab", SearchOption.AllDirectories);
        foreach (string f in kfabs)
        {
            if (f.EndsWith("~")) continue;
            try
            {
                KFabNode node = KFabParser.Parse(f);
                if (node != null)
                {
                    string key = Path.GetFileName(f);
                    string relKey = Path.GetRelativePath(baseDir, f).Replace('\\', '/');
                    _fabs[key] = node;
                    _fabs[relKey] = node;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse kfab {f}: {ex.Message}");
            }
        }

        string[] prefabs = Directory.GetFiles(baseDir, "*.prefab", SearchOption.AllDirectories);
        foreach (string f in prefabs)
        {
            if (f.EndsWith("~")) continue;
            try
            {
                KFabNode node = KFabParser.Parse(f);
                if (node != null)
                {
                    string key = Path.GetFileName(f);
                    string relKey = Path.GetRelativePath(baseDir, f).Replace('\\', '/');
                    _fabs[key] = node;
                    _fabs[relKey] = node;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse prefab {f}: {ex.Message}");
            }
        }
    }

    private void DiscoverScenes(string baseDir)
    {
        string[] scenes = Directory.GetFiles(baseDir, "*.kscene", SearchOption.AllDirectories);
        foreach (string f in scenes)
        {
            if (f.EndsWith("~")) continue;
            try
            {
                KSceneData scene = KSceneParser.Parse(f);
                if (scene != null)
                {
                    string key = Path.GetFileName(f);
                    string relKey = Path.GetRelativePath(baseDir, f).Replace('\\', '/');
                    _scenes[key] = scene;
                    _scenes[relKey] = scene;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse scene {f}: {ex.Message}");
            }
        }
    }

    private void DiscoverParticles(string baseDir)
    {
        string[] particleFiles = Directory.GetFiles(baseDir, "*.kparticle", SearchOption.AllDirectories);
        foreach (string f in particleFiles)
        {
            if (f.EndsWith("~")) continue;
            try
            {
                KParticleConfig p = KParticleParser.Parse(f);
                if (p != null)
                {
                    string key = Path.GetFileName(f);
                    string relKey = Path.GetRelativePath(baseDir, f).Replace('\\', '/');
                    _particles[key] = p;
                    _particles[relKey] = p;
                }
            }
            catch (Exception ex)
            {
                GameLog.Warn("AssetManager", $"Failed to parse particle {f}: {ex.Message}");
            }
        }

        string[] plistFiles = Directory.GetFiles(baseDir, "*.plist", SearchOption.AllDirectories);
        foreach (string f in plistFiles)
        {
            if (f.EndsWith("~")) continue;
            if (f.Contains("particle", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    KParticleConfig p = KParticleParser.Parse(f);
                    if (p != null)
                    {
                        string key = Path.GetFileName(f);
                        string relKey = Path.GetRelativePath(baseDir, f).Replace('\\', '/');
                        _particles[key] = p;
                        _particles[relKey] = p;
                    }
                }
                catch (Exception ex)
                {
                    GameLog.Warn("AssetManager", $"Failed to parse plist particle {f}: {ex.Message}");
                }
            }
        }
    }

    private void DiscoverAnimations(string baseDir)
    {
        string[] kataFiles = Directory.GetFiles(baseDir, "*.kata", SearchOption.AllDirectories);
        foreach (string f in kataFiles)
        {
            if (f.EndsWith("~")) continue;
            try
            {
                KAnimationData anim = KAnimationParser.Parse(f);
                if (anim != null)
                {
                    string key = Path.GetFileName(f);
                    string relKey = Path.GetRelativePath(baseDir, f).Replace('\\', '/');
                    _animations[key] = anim;
                    _animations[relKey] = anim;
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

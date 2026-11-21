using System.Collections.Generic;
using System.IO;
using Godot;

namespace BabyMonkey;

public class AssetManager
{
    private readonly Dictionary<string, SpriteSheet> _sheets = new Dictionary<string, SpriteSheet>();
    private readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>();
    private readonly Dictionary<string, AudioStream> _sounds = new Dictionary<string, AudioStream>();
    private readonly AudioStreamPlayer _musicPlayer;
    private readonly List<AudioStreamPlayer> _soundPlayers = new List<AudioStreamPlayer>();
    private readonly Node _rootNode;
    private bool _musicLooping = true;

    public AssetManager(Node rootNode)
    {
        _rootNode = rootNode;
        _musicPlayer = new AudioStreamPlayer();
        _musicPlayer.Finished += OnMusicFinished;
        _rootNode.AddChild(_musicPlayer);

        for (int i = 0; i < 8; i++)
        {
            AudioStreamPlayer player = new AudioStreamPlayer();
            _rootNode.AddChild(player);
            _soundPlayers.Add(player);
        }

        LoadSpriteSheets();
        LoadFonts();
        LoadSounds();
    }

    private void OnMusicFinished()
    {
        if (_musicLooping && _musicPlayer.Stream != null)
        {
            _musicPlayer.Play();
        }
    }

    private void LoadSpriteSheets()
    {
        string[][] sheetDefs =
        [
            ["res://assets/monkey_frames_iphone.kss", "res://assets/monkey_frames_iphone.png"],
            ["res://assets/pig_frames.kss", "res://assets/pig_frames.png"],
            ["res://assets/map_images.kss", "res://assets/map_images.png"],
            ["res://assets/menus/ui_sprite_sheet.kss", "res://assets/menus/ui_sprite_sheet.png"],
            ["res://assets/intro_anim_sprite_sheet.kss", "res://assets/intro_anim_sprite_sheet.png"]
        ];

        foreach (string[] def in sheetDefs)
        {
            string pPath = def[0];
            string iPath = def[1];
            string key = Path.GetFileName(pPath);
            _sheets[key] = new SpriteSheet(pPath, iPath);
        }
    }

    private void LoadFonts()
    {
        string[][] fontDefs =
        [
            ["hvd_22", "res://assets/fonts/hvd_22.fnt"],
            ["hvd_20_wht", "res://assets/fonts/hvd_20_wht.fnt"],
            ["hvd_44", "res://assets/fonts/hvd_44.fnt"],
            ["tekton_17", "res://assets/fonts/tekton_17.fnt"]
        ];

        foreach (string[] def in fontDefs)
        {
            string key = def[0];
            string path = def[1];
            if (ResourceLoader.Exists(path))
            {
                Font font = GD.Load<Font>(path);
                if (font != null)
                {
                    _fonts[key] = font;
                }
            }
        }
    }

    private void LoadSounds()
    {
        string[] soundNames =
        [
            "pig_boing.wav",
            "monkey_boing.wav",
            "Baby Monkey Wahhh (v1).wav",
            "score_ring.wav",
            "score_ring_ripe.wav",
            "score_ring_pepper.wav",
            "coin.wav",
            "splat8.wav",
            "piggie_warble.wav",
            "Monkey screech single_BLASTWAVEFX_10247.wav",
            "Baby Monkey Outro (v2).wav",
            "angelwings.wav",
            "bush.wav",
            "fence.wav",
            "pumpkin.wav",
            "hay.wav"
        ];

        foreach (string name in soundNames)
        {
            string resPath = $"res://assets/audio/{name}";
            if (ResourceLoader.Exists(resPath))
            {
                AudioStream stream = GD.Load<AudioStream>(resPath);
                if (stream != null)
                {
                    _sounds[name] = stream;
                }
            }
        }
    }

    public SpriteFrameData GetFrame(string frameName, string preferredSheet = null)
    {
        if (!string.IsNullOrEmpty(preferredSheet))
        {
            string bname = Path.GetFileName(preferredSheet);
            if (_sheets.TryGetValue(bname, out SpriteSheet sheet))
            {
                SpriteFrameData f = sheet.GetFrame(frameName);
                if (f != null)
                {
                    return f;
                }
            }
        }

        foreach (SpriteSheet sheet in _sheets.Values)
        {
            SpriteFrameData f = sheet.GetFrame(frameName);
            if (f != null)
            {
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
        if (_fonts.TryGetValue(fontName, out Font font))
        {
            return font;
        }
        return ThemeDB.FallbackFont;
    }

    public void PlaySound(string soundName)
    {
        if (string.IsNullOrEmpty(soundName))
        {
            return;
        }

        string bname = Path.GetFileName(soundName);
        if (_sounds.TryGetValue(bname, out AudioStream stream))
        {
            foreach (AudioStreamPlayer player in _soundPlayers)
            {
                if (!player.Playing)
                {
                    player.Stream = stream;
                    player.Play();
                    return;
                }
            }

            _soundPlayers[0].Stream = stream;
            _soundPlayers[0].Play();
        }
    }

    public void PlayMusic(string relPath, bool loop = true)
    {
        _musicLooping = loop;
        string fullPath = $"res://assets/{relPath}";
        if (ResourceLoader.Exists(fullPath))
        {
            AudioStream stream = GD.Load<AudioStream>(fullPath);
            if (stream != null)
            {
                if (stream is AudioStreamMP3 mp3)
                {
                    mp3.Loop = loop;
                }
                _musicPlayer.Stream = stream;
                _musicPlayer.Play();
            }
        }
    }

    public void StopMusic()
    {
        _musicLooping = false;
        _musicPlayer.Stop();
    }
}

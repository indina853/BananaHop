import os
import plistlib
import re
import pygame

def parse_nums(s):
    return [float(x) for x in re.findall(r'[-+]?\d*\.?\d+', s)]

def parse_size(s):
    n = parse_nums(s)
    if len(n) >= 2:
        return int(n[0]), int(n[1])
    return 0, 0

def parse_rect(s):
    n = parse_nums(s)
    if len(n) >= 4:
        return int(n[0]), int(n[1]), int(n[2]), int(n[3])
    return 0, 0, 0, 0

class SpriteSheet:
    def __init__(self, plist_path, img_path):
        self.frames = {}
        with open(plist_path, 'rb') as f:
            data = plistlib.load(f)
        raw_img = pygame.image.load(img_path)
        if pygame.display.get_surface():
            self.sheet_img = raw_img.convert_alpha()
        else:
            self.sheet_img = raw_img
        for name, info in data.get('frames', {}).items():
            tx, ty, tw, th = parse_rect(info['textureRect'])
            sub = self.sheet_img.subsurface(pygame.Rect(tx, ty, tw, th))
            trimmed = info.get('spriteTrimmed', False)
            if trimmed:
                orig_w, orig_h = parse_size(info.get('spriteSourceSize', ''))
                if orig_w <= 0 or orig_h <= 0:
                    orig_w, orig_h = tw, th
                ox, oy, cw, ch = parse_rect(info.get('spriteColorRect', '{{0,0},{0,0}}'))
                frame_surf = pygame.Surface((orig_w, orig_h), pygame.SRCALPHA)
                frame_surf.blit(sub, (ox, oy))
                self.frames[name] = frame_surf
            else:
                self.frames[name] = sub

    def get(self, name):
        return self.frames.get(name)

class BMFont:
    def __init__(self, fnt_path, img_path):
        self.chars = {}
        self.line_height = 24
        raw_img = pygame.image.load(img_path)
        if pygame.display.get_surface():
            self.font_img = raw_img.convert_alpha()
        else:
            self.font_img = raw_img
        with open(fnt_path, 'r', encoding='utf-8', errors='ignore') as f:
            for line in f:
                if line.startswith('common '):
                    for part in line.split():
                        if part.startswith('lineHeight='):
                            self.line_height = int(part.split('=')[1])
                elif line.startswith('char '):
                    vals = {}
                    for part in line.split():
                        if '=' in part:
                            k, v = part.split('=', 1)
                            try:
                                vals[k] = int(v)
                            except ValueError:
                                pass
                    cid = vals.get('id')
                    if cid is not None:
                        x = vals.get('x', 0)
                        y = vals.get('y', 0)
                        w = vals.get('width', 0)
                        h = vals.get('height', 0)
                        xoff = vals.get('xoffset', 0)
                        yoff = vals.get('yoffset', 0)
                        xadv = vals.get('xadvance', w)
                        if w > 0 and h > 0:
                            glyph = self.font_img.subsurface(pygame.Rect(x, y, w, h))
                        else:
                            glyph = pygame.Surface((1, 1), pygame.SRCALPHA)
                        self.chars[cid] = {
                            'glyph': glyph,
                            'xoffset': xoff,
                            'yoffset': yoff,
                            'xadvance': xadv,
                            'width': w,
                            'height': h
                        }

    def render(self, text):
        w = 0
        for ch in text:
            cid = ord(ch)
            if cid in self.chars:
                w += self.chars[cid]['xadvance']
            else:
                w += 10
        surf = pygame.Surface((max(1, w), max(1, self.line_height)), pygame.SRCALPHA)
        curr_x = 0
        for ch in text:
            cid = ord(ch)
            if cid in self.chars:
                info = self.chars[cid]
                surf.blit(info['glyph'], (curr_x + info['xoffset'], info['yoffset']))
                curr_x += info['xadvance']
            else:
                curr_x += 10
        return surf

class AssetManager:
    def __init__(self, base_dir):
        self.base_dir = base_dir
        self.sheets = {}
        self.fonts = {}
        self.sounds = {}
        self.load_all()

    def get_path(self, rel):
        return os.path.join(self.base_dir, rel.replace('/', os.sep))

    def load_all(self):
        sheet_specs = [
            ('monkey_frames_iphone.kss', 'monkey_frames_iphone.png'),
            ('pig_frames.kss', 'pig_frames.png'),
            ('map_images.kss', 'map_images.png'),
            ('menus/ui_sprite_sheet.kss', 'menus/ui_sprite_sheet.png'),
            ('intro_anim_sprite_sheet.kss', 'intro_anim_sprite_sheet.png')
        ]
        for sp, ip in sheet_specs:
            p_path = self.get_path(sp)
            i_path = self.get_path(ip)
            if os.path.exists(p_path) and os.path.exists(i_path):
                name = os.path.basename(sp)
                self.sheets[name] = SpriteSheet(p_path, i_path)

        font_specs = [
            ('fonts/hvd_22.fnt', 'fonts/hvd_22.png', 'hvd_22'),
            ('fonts/hvd_20_wht.fnt', 'fonts/hvd_20_wht.png', 'hvd_20_wht'),
            ('fonts/hvd_44.fnt', 'fonts/hvd_44.png', 'hvd_44'),
            ('fonts/tekton_17.fnt', 'fonts/tekton_17.png', 'tekton_17')
        ]
        for fp, ip, fname in font_specs:
            f_path = self.get_path(fp)
            i_path = self.get_path(ip)
            if os.path.exists(f_path) and os.path.exists(i_path):
                self.fonts[fname] = BMFont(f_path, i_path)

        sound_names = [
            'pig_boing.wav', 'monkey_boing.wav', 'Baby Monkey Wahhh (v1).wav',
            'score_ring.wav', 'score_ring_ripe.wav', 'score_ring_pepper.wav',
            'coin.wav', 'splat8.wav', 'piggie_warble.wav',
            'Monkey screech single_BLASTWAVEFX_10247.wav', 'angelwings.wav',
            'bush.wav', 'fence.wav', 'pumpkin.wav', 'hay.wav'
        ]
        for sn in sound_names:
            sp = self.get_path('audio/' + sn)
            if os.path.exists(sp):
                try:
                    self.sounds[sn] = pygame.mixer.Sound(sp)
                except Exception:
                    pass

    def get_sprite(self, frame_name, preferred_sheet=None):
        if preferred_sheet:
            bname = os.path.basename(preferred_sheet)
            if bname in self.sheets:
                spr = self.sheets[bname].get(frame_name)
                if spr:
                    return spr
        for sheet in self.sheets.values():
            spr = sheet.get(frame_name)
            if spr:
                return spr
        return None

    def play_sound(self, sound_name):
        bname = os.path.basename(sound_name)
        if bname in self.sounds:
            self.sounds[bname].play()

    def play_music(self, rel_path, loop=True):
        mp = self.get_path(rel_path)
        if os.path.exists(mp):
            try:
                pygame.mixer.music.load(mp)
                pygame.mixer.music.play(-1 if loop else 0)
            except Exception:
                pass

    def stop_music(self):
        try:
            pygame.mixer.music.stop()
        except Exception:
            pass

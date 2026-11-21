import os
import sys
import json
import random
import pygame

from bm_assets import AssetManager
from bm_level import LevelManager
from bm_hero import Hero

SCREEN_W = 480
SCREEN_H = 320
DEFAULT_WIN_W = 960
DEFAULT_WIN_H = 640

STATE_MENU = 0
STATE_PLAYING = 1
STATE_PAUSED = 2
STATE_GAMEOVER = 3

class Game:
    def __init__(self):
        pygame.init()
        pygame.mixer.init(frequency=44100, size=-16, channels=2, buffer=1024)
        pygame.display.set_caption("Baby Monkey Riding Backwards On A Pig")
        icon_path = 'app_icon.png'
        if os.path.exists(icon_path):
            try:
                icon_surf = pygame.image.load(icon_path)
                pygame.display.set_icon(icon_surf)
            except Exception:
                pass
        self.win_w = DEFAULT_WIN_W
        self.win_h = DEFAULT_WIN_H
        self.is_fullscreen = False
        self.screen = pygame.display.set_mode((self.win_w, self.win_h), pygame.RESIZABLE)
        self.canvas = pygame.Surface((SCREEN_W, SCREEN_H))
        self.clock = pygame.time.Clock()
        self.base_dir = os.path.join('extracted', 'Payload', 'Baby Monkey.app', 'bm')
        self.asset_mgr = AssetManager(self.base_dir)
        self.level_mgr = LevelManager(self.base_dir, self.asset_mgr)
        self.hero = Hero(self.asset_mgr)
        self.state = STATE_MENU
        self.score = 0
        self.high_score = 0
        self.coins = 0
        self.streak = 0
        self.longest_streak = 0
        self.combo_timer = 0.0
        self.save_file = 'save_data.json'
        self.load_save_data()
        self.bg_x_mountains = 0.0
        self.bg_x_hills = 0.0
        self.bg_x_trees = 0.0
        self.bg_x_grass = 0.0
        self.menu_anim_timer = 0.0
        self.menu_anim_frame = 0
        self.menu_pig_x = 240.0
        self.menu_monkey_x = 100.0
        self.base_speed = 250.0
        self.current_speed = 250.0
        self.play_btn_rect = pygame.Rect(160, 115, 160, 88)
        self.replay_btn_rect = pygame.Rect(260, 185, 120, 54)
        self.main_menu_btn_rect = pygame.Rect(100, 185, 120, 54)
        self.pause_btn_rect = pygame.Rect(12, 12, 38, 38)
        self.resume_btn_rect = pygame.Rect(170, 110, 140, 36)
        self.restart_pause_btn_rect = pygame.Rect(170, 160, 140, 36)
        self.quit_pause_btn_rect = pygame.Rect(170, 210, 140, 36)
        self.start_menu()

    def load_save_data(self):
        if os.path.exists(self.save_file):
            try:
                with open(self.save_file, 'r', encoding='utf-8') as f:
                    data = json.load(f)
                    self.high_score = data.get('high_score', 0)
                    self.coins = data.get('total_coins', 0)
            except Exception:
                pass

    def save_game_data(self):
        try:
            with open(self.save_file, 'w', encoding='utf-8') as f:
                json.dump({
                    'high_score': self.high_score,
                    'total_coins': self.coins
                }, f)
        except Exception:
            pass

    def toggle_fullscreen(self):
        self.is_fullscreen = not self.is_fullscreen
        if self.is_fullscreen:
            info = pygame.display.Info()
            self.win_w = info.current_w
            self.win_h = info.current_h
            self.screen = pygame.display.set_mode((self.win_w, self.win_h), pygame.FULLSCREEN)
        else:
            self.win_w = DEFAULT_WIN_W
            self.win_h = DEFAULT_WIN_H
            self.screen = pygame.display.set_mode((self.win_w, self.win_h), pygame.RESIZABLE)

    def set_resolution(self, w, h):
        self.is_fullscreen = False
        self.win_w = w
        self.win_h = h
        self.screen = pygame.display.set_mode((self.win_w, self.win_h), pygame.RESIZABLE)

    def get_viewport_params(self):
        scale = min(self.win_w / SCREEN_W, self.win_h / SCREEN_H)
        sw = max(1, int(SCREEN_W * scale))
        sh = max(1, int(SCREEN_H * scale))
        ox = (self.win_w - sw) // 2
        oy = (self.win_h - sh) // 2
        return scale, ox, oy, sw, sh

    def start_menu(self):
        self.state = STATE_MENU
        self.asset_mgr.play_music('BabyMonkeySynth.mp3', loop=True)

    def start_game(self):
        self.state = STATE_PLAYING
        self.score = 0
        self.streak = 0
        self.longest_streak = 0
        self.combo_timer = 0.0
        self.current_speed = self.base_speed
        self.hero.reset()
        self.level_mgr.reset()
        self.asset_mgr.play_music('BabyMonkeyLoopable.mp3', loop=True)

    def trigger_game_over(self):
        self.state = STATE_GAMEOVER
        if self.score > self.high_score:
            self.high_score = self.score
        self.save_game_data()
        self.asset_mgr.stop_music()
        self.asset_mgr.play_sound('Baby Monkey Outro (v2).wav')

    def handle_input(self):
        scale, ox, oy, sw, sh = self.get_viewport_params()
        for event in pygame.event.get():
            if event.type == pygame.QUIT:
                pygame.quit()
                sys.exit(0)
            elif event.type == pygame.VIDEORESIZE:
                if not self.is_fullscreen:
                    self.win_w = max(480, event.w)
                    self.win_h = max(320, event.h)
                    self.screen = pygame.display.set_mode((self.win_w, self.win_h), pygame.RESIZABLE)
            elif event.type == pygame.KEYDOWN:
                if event.key == pygame.K_F11:
                    self.toggle_fullscreen()
                elif event.key == pygame.K_1:
                    self.set_resolution(960, 640)
                elif event.key == pygame.K_2:
                    self.set_resolution(1920, 1080)
                elif event.key == pygame.K_3:
                    self.set_resolution(2560, 1440)
                elif event.key == pygame.K_4:
                    self.set_resolution(3840, 2160)
                elif event.key in [pygame.K_ESCAPE, pygame.K_p]:
                    if self.state == STATE_PLAYING:
                        self.state = STATE_PAUSED
                        self.asset_mgr.stop_music()
                    elif self.state == STATE_PAUSED:
                        self.state = STATE_PLAYING
                        self.asset_mgr.play_music('BabyMonkeyLoopable.mp3', loop=True)
                elif self.state == STATE_MENU:
                    if event.key in [pygame.K_SPACE, pygame.K_RETURN]:
                        self.start_game()
                elif self.state == STATE_PLAYING:
                    if event.key in [pygame.K_a, pygame.K_LEFT, pygame.K_w, pygame.K_UP]:
                        self.hero.press_monkey_jump()
                    elif event.key in [pygame.K_d, pygame.K_RIGHT, pygame.K_SPACE, pygame.K_DOWN]:
                        self.hero.press_pig_jump()
                elif self.state == STATE_GAMEOVER:
                    if event.key in [pygame.K_SPACE, pygame.K_RETURN, pygame.K_r]:
                        self.start_game()
                    elif event.key in [pygame.K_m, pygame.K_ESCAPE]:
                        self.start_menu()
            elif event.type == pygame.KEYUP:
                if self.state == STATE_PLAYING:
                    if event.key in [pygame.K_a, pygame.K_LEFT, pygame.K_w, pygame.K_UP]:
                        self.hero.release_monkey_jump()
                    elif event.key in [pygame.K_d, pygame.K_RIGHT, pygame.K_SPACE, pygame.K_DOWN]:
                        self.hero.release_pig_jump()
            elif event.type == pygame.MOUSEBUTTONDOWN:
                mx = int((event.pos[0] - ox) / scale)
                my = int((event.pos[1] - oy) / scale)
                if 0 <= mx < SCREEN_W and 0 <= my < SCREEN_H:
                    if event.button == 1:
                        if self.state == STATE_MENU:
                            if self.play_btn_rect.collidepoint(mx, my):
                                self.start_game()
                        elif self.state == STATE_PLAYING:
                            if self.pause_btn_rect.collidepoint(mx, my):
                                self.state = STATE_PAUSED
                                self.asset_mgr.stop_music()
                            elif mx < SCREEN_W // 2:
                                self.hero.press_monkey_jump()
                            else:
                                self.hero.press_pig_jump()
                        elif self.state == STATE_PAUSED:
                            if self.resume_btn_rect.collidepoint(mx, my):
                                self.state = STATE_PLAYING
                                self.asset_mgr.play_music('BabyMonkeyLoopable.mp3', loop=True)
                            elif self.restart_pause_btn_rect.collidepoint(mx, my):
                                self.start_game()
                            elif self.quit_pause_btn_rect.collidepoint(mx, my):
                                self.start_menu()
                        elif self.state == STATE_GAMEOVER:
                            if self.replay_btn_rect.collidepoint(mx, my):
                                self.start_game()
                            elif self.main_menu_btn_rect.collidepoint(mx, my):
                                self.start_menu()
                    elif event.button == 3:
                        if self.state == STATE_PLAYING:
                            self.hero.press_pig_jump()
            elif event.type == pygame.MOUSEBUTTONUP:
                mx = int((event.pos[0] - ox) / scale)
                my = int((event.pos[1] - oy) / scale)
                if self.state == STATE_PLAYING:
                    if event.button == 1:
                        if mx < SCREEN_W // 2:
                            self.hero.release_monkey_jump()
                        else:
                            self.hero.release_pig_jump()
                    elif event.button == 3:
                        self.hero.release_pig_jump()

    def update_parallax(self, dt, speed):
        self.bg_x_mountains = (self.bg_x_mountains + 10.0 * dt) % 480
        self.bg_x_hills = (self.bg_x_hills + 30.0 * dt) % 480
        self.bg_x_trees = (self.bg_x_trees + 50.0 * dt) % 480
        self.bg_x_grass = (self.bg_x_grass + speed * dt) % 480

    def draw_parallax(self, surface):
        sky = self.asset_mgr.get_sprite('sky.png', 'map_images.kss')
        if sky:
            surface.blit(sky, (0, 0))
        mountains = self.asset_mgr.get_sprite('mountains.png', 'map_images.kss')
        if mountains:
            mx = -int(self.bg_x_mountains)
            my = int(320 - 180 - mountains.get_height() / 2)
            surface.blit(mountains, (mx, my))
            surface.blit(mountains, (mx + 480, my))
        hills = self.asset_mgr.get_sprite('hills.png', 'map_images.kss')
        if hills:
            hx = -int(self.bg_x_hills)
            hy = int(320 - 140 - hills.get_height() / 2)
            surface.blit(hills, (hx, hy))
            surface.blit(hills, (hx + 480, hy))
        trees = self.asset_mgr.get_sprite('trees.png', 'map_images.kss')
        if trees:
            tx = -int(self.bg_x_trees)
            ty = int(320 - 140 - trees.get_height() / 2)
            surface.blit(trees, (tx, ty))
            surface.blit(trees, (tx + 480, ty))
        terrain = self.asset_mgr.get_sprite('grass_terrain.png', 'map_images.kss')
        if terrain:
            gx = -int(self.bg_x_grass)
            gy = int(320 - 0 - terrain.get_height() / 2)
            surface.blit(terrain, (gx, gy))
            surface.blit(terrain, (gx + 480, gy))
            surface.blit(terrain, (gx + 960, gy))

    def update(self, dt):
        if self.state == STATE_MENU:
            self.update_parallax(dt, 150.0)
            self.menu_anim_timer += dt
            if self.menu_anim_timer >= 0.08:
                self.menu_anim_timer = 0.0
                self.menu_anim_frame = (self.menu_anim_frame + 1) % 7
        elif self.state == STATE_PLAYING:
            speed_mult = 1.0 + (self.level_mgr.difficulty_level * 0.03)
            if self.hero.is_invincible:
                speed_mult *= 1.25
            self.current_speed = self.base_speed * speed_mult
            self.update_parallax(dt, self.current_speed)
            self.hero.update(dt)
            if not self.hero.is_crashing:
                self.score += int(self.current_speed * dt * 0.5)
                self.level_mgr.update(dt, self.current_speed)
                if self.streak > 0:
                    self.combo_timer -= dt
                    if self.combo_timer <= 0:
                        self.streak = 0
                pig_box = self.hero.get_pig_rect()
                monkey_box = self.hero.get_monkey_rect()
                for ent in self.level_mgr.active_entities:
                    if ent.get('collected') or ent.get('exploded'):
                        continue
                    ex = ent['world_x'] - self.level_mgr.current_world_x
                    ey = ent['world_y']
                    bw = ent['bounds_w']
                    bh = ent['bounds_h']
                    bx_off = ent.get('bounds_x_off', 0)
                    by_off = ent.get('bounds_y_off', 0)
                    ent_box = pygame.Rect(int(ex + bx_off - bw / 2), int(ey + by_off - bh / 2), int(bw), int(bh))
                    if ent['is_pickup']:
                        if pig_box.colliderect(ent_box) or monkey_box.colliderect(ent_box):
                            ent['collected'] = True
                            p_type = ent.get('prefab', '').lower()
                            if 'banana' in p_type:
                                if 'ripe' in p_type:
                                    self.score += 200
                                    self.asset_mgr.play_sound('score_ring_ripe.wav')
                                else:
                                    self.score += 100
                                    self.asset_mgr.play_sound('score_ring.wav')
                                self.streak += 1
                                self.combo_timer = 4.0
                                if self.streak > self.longest_streak:
                                    self.longest_streak = self.streak
                            elif 'coin' in p_type:
                                self.coins += 1
                                self.score += 50
                                self.asset_mgr.play_sound('coin.wav')
                            elif 'pepper' in p_type:
                                self.hero.make_invincible(8.0)
                                self.score += 300
                                self.asset_mgr.play_sound('score_ring_pepper.wav')
                    elif ent['is_obstacle']:
                        collides_pig = pig_box.colliderect(ent_box)
                        collides_monkey = monkey_box.colliderect(ent_box)
                        if collides_pig or collides_monkey:
                            if self.hero.is_invincible:
                                self.level_mgr.explode_obstacle(ent)
                                self.score += 250
                            else:
                                self.hero.crash()
                                self.level_mgr.explode_obstacle(ent)
                                break
            else:
                self.hero.update(dt)
                if self.hero.crash_timer >= 1.8:
                    self.trigger_game_over()

    def draw_entities(self, surface):
        for ter in self.level_mgr.active_terrains:
            tx = int(ter['world_x'] - self.level_mgr.current_world_x)
            ty = int(320 - ter['world_y'])
            frame_name = ter.get('frame')
            if frame_name:
                spr = self.asset_mgr.get_sprite(frame_name, ter.get('sheet'))
                if spr:
                    if ter.get('scale_x', 1.0) < 0:
                        draw_spr = pygame.transform.flip(spr, True, False)
                    else:
                        draw_spr = spr
                    surface.blit(draw_spr, (int(tx - draw_spr.get_width() / 2), int(ty - draw_spr.get_height() / 2)))

        for ent in self.level_mgr.active_entities:
            if ent.get('collected') or ent.get('exploded'):
                continue
            ex = int(ent['world_x'] - self.level_mgr.current_world_x)
            ey = int(320 - ent['world_y'])
            frame_name = ent.get('frame')
            if frame_name:
                spr = self.asset_mgr.get_sprite(frame_name, ent.get('sheet'))
                if spr:
                    if ent.get('scale_x', 1.0) < 0:
                        draw_spr = pygame.transform.flip(spr, True, False)
                    else:
                        draw_spr = spr
                    surface.blit(draw_spr, (int(ex - draw_spr.get_width() / 2), int(ey - draw_spr.get_height() / 2)))

        for frag in self.level_mgr.active_fragments:
            frame_name = frag.get('frame')
            if frame_name:
                spr = self.asset_mgr.get_sprite(frame_name, frag.get('sheet'))
                if spr:
                    rot_spr = pygame.transform.rotate(spr, frag['angle'])
                    fx = int(frag['x'])
                    fy = int(320 - frag['y'])
                    surface.blit(rot_spr, (int(fx - rot_spr.get_width() / 2), int(fy - rot_spr.get_height() / 2)))

    def draw_hud(self, surface):
        score_font = self.asset_mgr.fonts.get('hvd_22')
        if score_font:
            score_txt = score_font.render(f"SCORE: {self.score}")
            surface.blit(score_txt, (SCREEN_W - score_txt.get_width() - 15, 12))
            if self.streak > 1:
                combo_font = self.asset_mgr.fonts.get('hvd_20_wht')
                if combo_font:
                    streak_txt = combo_font.render(f"x{self.streak}")
                    banana_icon = self.asset_mgr.get_sprite('banana_streak_icon.png', 'menus/ui_sprite_sheet.kss')
                    if banana_icon:
                        surface.blit(banana_icon, (SCREEN_W - streak_txt.get_width() - banana_icon.get_width() - 20, 40))
                    surface.blit(streak_txt, (SCREEN_W - streak_txt.get_width() - 15, 40))

        pause_spr = self.asset_mgr.get_sprite('pause_btn.png', 'menus/ui_sprite_sheet.kss')
        if pause_spr:
            surface.blit(pause_spr, (self.pause_btn_rect.x, self.pause_btn_rect.y))

        coin_spr = self.asset_mgr.get_sprite('coins_collected_icon.png', 'menus/ui_sprite_sheet.kss')
        if not coin_spr:
            coin_spr = self.asset_mgr.get_sprite('coin.png', 'map_images.kss')
        if coin_spr:
            surface.blit(coin_spr, (58, 16))
            tek_font = self.asset_mgr.fonts.get('tekton_17')
            if tek_font:
                c_txt = tek_font.render(str(self.coins))
                surface.blit(c_txt, (58 + coin_spr.get_width() + 5, 20))

        m_btn = self.asset_mgr.get_sprite('monkey_jump_btn.png', 'menus/ui_sprite_sheet.kss')
        if m_btn:
            surface.blit(m_btn, (15, 215))
        p_btn = self.asset_mgr.get_sprite('pig_jump_btn.png', 'menus/ui_sprite_sheet.kss')
        if p_btn:
            surface.blit(p_btn, (SCREEN_W - p_btn.get_width() - 15, 215))

        if self.hero.is_invincible:
            bar_w = int(100 * (self.hero.invincible_timer / 8.0))
            pygame.draw.rect(surface, (255, 50, 0), (190, 15, bar_w, 8))
            pygame.draw.rect(surface, (255, 255, 255), (190, 15, 100, 8), 1)
            tek_font = self.asset_mgr.fonts.get('tekton_17')
            if tek_font:
                b_txt = tek_font.render("BOOST!")
                surface.blit(b_txt, (240 - b_txt.get_width() // 2, 26))

    def draw_menu(self, surface):
        self.draw_parallax(surface)
        pig_spr = self.asset_mgr.get_sprite(f'pig_run_{(self.menu_anim_frame % 7) + 1}.png', 'pig_frames.kss')
        if pig_spr:
            px = int(self.menu_pig_x - pig_spr.get_width() / 2)
            py = int(320 - 108 - pig_spr.get_height() / 2)
            surface.blit(pig_spr, (px, py))
        m_frame_name = f'monkey_run_main_menu_{(self.menu_anim_frame % 5) + 1}.png'
        monkey_spr = self.asset_mgr.get_sprite(m_frame_name, 'monkey_frames_iphone.kss')
        if monkey_spr:
            mx = int(self.menu_monkey_x - monkey_spr.get_width() / 2)
            my = int(320 - 136 - monkey_spr.get_height() / 2)
            surface.blit(monkey_spr, (mx, my))
        hvd_big = self.asset_mgr.fonts.get('hvd_44')
        if hvd_big:
            t1 = hvd_big.render("BABY MONKEY")
            surface.blit(t1, (SCREEN_W // 2 - t1.get_width() // 2, 20))
        hvd_med = self.asset_mgr.fonts.get('hvd_22')
        if hvd_med:
            t2 = hvd_med.render("Riding Backwards On A Pig")
            surface.blit(t2, (SCREEN_W // 2 - t2.get_width() // 2, 70))
        play_spr = self.asset_mgr.get_sprite('play_btn.png', 'menus/ui_sprite_sheet.kss')
        if play_spr:
            scaled_play = pygame.transform.smoothscale(play_spr, (160, 88))
            self.play_btn_rect = pygame.Rect(SCREEN_W // 2 - 80, 115, 160, 88)
            surface.blit(scaled_play, (self.play_btn_rect.x, self.play_btn_rect.y))
        tek = self.asset_mgr.fonts.get('tekton_17')
        if tek:
            hint1 = tek.render("[A] / Click Left: Baby Monkey Jump")
            hint2 = tek.render("[D] / Space / Click Right: Pig Jump")
            surface.blit(hint1, (SCREEN_W // 2 - hint1.get_width() // 2, 220))
            surface.blit(hint2, (SCREEN_W // 2 - hint2.get_width() // 2, 245))
            if self.high_score > 0:
                hs_txt = tek.render(f"BEST SCORE: {self.high_score}")
                surface.blit(hs_txt, (SCREEN_W // 2 - hs_txt.get_width() // 2, 275))

    def draw_paused(self, surface):
        overlay = pygame.Surface((SCREEN_W, SCREEN_H), pygame.SRCALPHA)
        overlay.fill((0, 0, 0, 160))
        surface.blit(overlay, (0, 0))
        hvd_big = self.asset_mgr.fonts.get('hvd_44')
        if hvd_big:
            p_txt = hvd_big.render("PAUSED")
            surface.blit(p_txt, (SCREEN_W // 2 - p_txt.get_width() // 2, 40))
        hvd_med = self.asset_mgr.fonts.get('hvd_22')
        if hvd_med:
            r_txt = hvd_med.render("RESUME")
            rst_txt = hvd_med.render("RESTART")
            q_txt = hvd_med.render("MAIN MENU")
            self.resume_btn_rect = pygame.Rect(SCREEN_W // 2 - 70, 110, 140, 36)
            self.restart_pause_btn_rect = pygame.Rect(SCREEN_W // 2 - 70, 160, 140, 36)
            self.quit_pause_btn_rect = pygame.Rect(SCREEN_W // 2 - 70, 210, 140, 36)
            pygame.draw.rect(surface, (60, 40, 20), self.resume_btn_rect, border_radius=6)
            pygame.draw.rect(surface, (255, 215, 0), self.resume_btn_rect, 2, border_radius=6)
            surface.blit(r_txt, (SCREEN_W // 2 - r_txt.get_width() // 2, 116))
            pygame.draw.rect(surface, (60, 40, 20), self.restart_pause_btn_rect, border_radius=6)
            pygame.draw.rect(surface, (255, 215, 0), self.restart_pause_btn_rect, 2, border_radius=6)
            surface.blit(rst_txt, (SCREEN_W // 2 - rst_txt.get_width() // 2, 166))
            pygame.draw.rect(surface, (60, 40, 20), self.quit_pause_btn_rect, border_radius=6)
            pygame.draw.rect(surface, (255, 215, 0), self.quit_pause_btn_rect, 2, border_radius=6)
            surface.blit(q_txt, (SCREEN_W // 2 - q_txt.get_width() // 2, 216))

    def draw_game_over(self, surface):
        overlay = pygame.Surface((SCREEN_W, SCREEN_H), pygame.SRCALPHA)
        overlay.fill((0, 0, 0, 160))
        surface.blit(overlay, (0, 0))
        bg_popup = self.asset_mgr.get_sprite('game_over_background.png', 'menus/ui_sprite_sheet.kss')
        if bg_popup:
            px = int(SCREEN_W / 2 - bg_popup.get_width() / 2)
            py = int(SCREEN_H / 2 - bg_popup.get_height() / 2 - 20)
            surface.blit(bg_popup, (px, py))
        hvd_big = self.asset_mgr.fonts.get('hvd_44')
        if hvd_big:
            go_txt = hvd_big.render("GAME OVER")
            surface.blit(go_txt, (SCREEN_W // 2 - go_txt.get_width() // 2, 35))
        hvd_med = self.asset_mgr.fonts.get('hvd_22')
        tek = self.asset_mgr.fonts.get('tekton_17')
        if hvd_med:
            s_lbl = hvd_med.render(f"SCORE: {self.score}")
            surface.blit(s_lbl, (SCREEN_W // 2 - s_lbl.get_width() // 2, 80))
            hs_lbl = hvd_med.render(f"BEST SCORE: {self.high_score}")
            surface.blit(hs_lbl, (SCREEN_W // 2 - hs_lbl.get_width() // 2, 115))
        if tek:
            strk_txt = tek.render(f"Max Streak: x{self.longest_streak}    Total Coins: {self.coins}")
            surface.blit(strk_txt, (SCREEN_W // 2 - strk_txt.get_width() // 2, 150))
        menu_spr = self.asset_mgr.get_sprite('main_menu_btn.png', 'menus/ui_sprite_sheet.kss')
        if menu_spr:
            scaled_menu = pygame.transform.smoothscale(menu_spr, (120, 54))
            self.main_menu_btn_rect = pygame.Rect(100, 185, 120, 54)
            surface.blit(scaled_menu, (self.main_menu_btn_rect.x, self.main_menu_btn_rect.y))
        rep_spr = self.asset_mgr.get_sprite('replay_btn.png', 'menus/ui_sprite_sheet.kss')
        if rep_spr:
            scaled_rep = pygame.transform.smoothscale(rep_spr, (120, 54))
            self.replay_btn_rect = pygame.Rect(260, 185, 120, 54)
            surface.blit(scaled_rep, (self.replay_btn_rect.x, self.replay_btn_rect.y))
        if tek:
            khint = tek.render("[SPACE] Replay   |   [M] Main Menu")
            surface.blit(khint, (SCREEN_W // 2 - khint.get_width() // 2, 255))

    def render(self):
        if self.state == STATE_MENU:
            self.draw_menu(self.canvas)
        else:
            self.draw_parallax(self.canvas)
            self.draw_entities(self.canvas)
            self.hero.draw(self.canvas)
            fg_grass = self.asset_mgr.get_sprite('grass_texture.png', 'map_images.kss')
            if fg_grass:
                gx = -int(self.bg_x_grass)
                gy = int(320 - 40 - fg_grass.get_height() / 2)
                self.canvas.blit(fg_grass, (gx, gy))
                self.canvas.blit(fg_grass, (gx + 480, gy))
                self.canvas.blit(fg_grass, (gx + 960, gy))
            self.draw_hud(self.canvas)
            if self.state == STATE_PAUSED:
                self.draw_paused(self.canvas)
            elif self.state == STATE_GAMEOVER:
                self.draw_game_over(self.canvas)
        scale, ox, oy, sw, sh = self.get_viewport_params()
        if scale == 1.0 and ox == 0 and oy == 0:
            self.screen.blit(self.canvas, (0, 0))
        else:
            scaled_surf = pygame.transform.smoothscale(self.canvas, (sw, sh))
            self.screen.fill((0, 0, 0))
            self.screen.blit(scaled_surf, (ox, oy))
        pygame.display.flip()

    def run(self, max_frames=None):
        frame_count = 0
        running = True
        while running:
            dt = self.clock.tick(60) / 1000.0
            dt = min(0.05, dt)
            self.handle_input()
            self.update(dt)
            self.render()
            frame_count += 1
            if max_frames and frame_count >= max_frames:
                break
        pygame.quit()

if __name__ == '__main__':
    game = Game()
    game.run()

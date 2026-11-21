import random
import pygame

class Hero:
    def __init__(self, asset_mgr):
        self.asset_mgr = asset_mgr
        self.base_x = 150.0
        self.ground_y = 108.0
        self.pig_y = 0.0
        self.pig_vy = 0.0
        self.pig_is_jumping = False
        self.pig_grounded = True
        self.pig_jump_pressed = False
        self.monkey_y = 28.0
        self.monkey_vy = 0.0
        self.monkey_is_jumping = False
        self.monkey_grounded = True
        self.monkey_jump_pressed = False
        self.monkey_bouncing = False
        self.bounce_frame_idx = 0
        self.bounce_timer = 0.0
        self.anim_timer = 0.0
        self.anim_frame = 0
        self.warble_timer = 5.0
        self.screech_timer = 7.0
        self.dust_timer = 0.0
        self.dust_particles = []
        self.is_crashing = False
        self.crash_timer = 0.0
        self.crash_rot = 0.0
        self.monkey_crash_x = -23.0
        self.monkey_crash_y = 28.0
        self.monkey_crash_vx = 120.0
        self.monkey_crash_vy = 400.0
        self.monkey_crash_rot = 0.0
        self.is_invincible = False
        self.invincible_timer = 0.0
        self.flame_particles = []

    def reset(self):
        self.pig_y = 0.0
        self.pig_vy = 0.0
        self.pig_is_jumping = False
        self.pig_grounded = True
        self.pig_jump_pressed = False
        self.monkey_y = 28.0
        self.monkey_vy = 0.0
        self.monkey_is_jumping = False
        self.monkey_grounded = True
        self.monkey_jump_pressed = False
        self.monkey_bouncing = False
        self.bounce_frame_idx = 0
        self.bounce_timer = 0.0
        self.anim_timer = 0.0
        self.anim_frame = 0
        self.warble_timer = random.uniform(3.0, 7.0)
        self.screech_timer = random.uniform(4.0, 8.0)
        self.dust_timer = 0.0
        self.dust_particles.clear()
        self.is_crashing = False
        self.crash_timer = 0.0
        self.crash_rot = 0.0
        self.monkey_crash_x = -23.0
        self.monkey_crash_y = 28.0
        self.monkey_crash_vx = 120.0
        self.monkey_crash_vy = 400.0
        self.monkey_crash_rot = 0.0
        self.is_invincible = False
        self.invincible_timer = 0.0
        self.flame_particles.clear()

    def press_pig_jump(self):
        if self.is_crashing:
            return
        self.pig_jump_pressed = True
        if self.pig_grounded:
            self.pig_grounded = False
            self.pig_is_jumping = True
            self.pig_vy = 420.0
            self.asset_mgr.play_sound('pig_boing.wav')

    def release_pig_jump(self):
        self.pig_jump_pressed = False
        if self.pig_is_jumping and self.pig_vy > 150.0:
            self.pig_vy = 150.0

    def press_monkey_jump(self):
        if self.is_crashing:
            return
        self.monkey_jump_pressed = True
        if self.monkey_grounded:
            self.monkey_grounded = False
            self.monkey_is_jumping = True
            self.monkey_bouncing = False
            self.monkey_vy = 440.0
            self.asset_mgr.play_sound('monkey_boing.wav')

    def release_monkey_jump(self):
        self.monkey_jump_pressed = False
        if self.monkey_is_jumping and self.monkey_vy > 180.0:
            self.monkey_vy = 180.0

    def make_invincible(self, duration=8.0):
        self.is_invincible = True
        self.invincible_timer = duration

    def crash(self):
        if self.is_crashing:
            return
        self.is_crashing = True
        self.crash_timer = 0.0
        self.monkey_crash_x = -23.0
        self.monkey_crash_y = self.monkey_y
        self.monkey_crash_vx = 180.0
        self.monkey_crash_vy = 450.0
        self.asset_mgr.play_sound('Baby Monkey Wahhh (v1).wav')
        self.asset_mgr.play_sound('splat8.wav')

    def update(self, dt):
        if self.is_crashing:
            self.crash_timer += dt
            self.crash_rot = min(90.0, self.crash_rot + 360.0 * dt)
            self.monkey_crash_x += self.monkey_crash_vx * dt
            self.monkey_crash_y += self.monkey_crash_vy * dt
            self.monkey_crash_vy -= 1000.0 * dt
            self.monkey_crash_rot += 500.0 * dt
            if self.monkey_crash_y < 0.0:
                self.monkey_crash_y = 0.0
                self.monkey_crash_vx = max(0.0, self.monkey_crash_vx - 300.0 * dt)
            return

        if self.is_invincible:
            self.invincible_timer -= dt
            if self.invincible_timer <= 0:
                self.is_invincible = False
            if random.random() < 0.4:
                self.flame_particles.append({
                    'x': self.base_x + random.uniform(-30, 20),
                    'y': self.ground_y + self.pig_y + random.uniform(5, 40),
                    'vx': random.uniform(-100, -30),
                    'vy': random.uniform(-20, 50),
                    'radius': random.uniform(3, 7),
                    'life': 0.35,
                    'color': random.choice([(255, 100, 0), (255, 200, 0), (255, 50, 0)])
                })

        rem_flames = []
        for fp in self.flame_particles:
            fp['x'] += fp['vx'] * dt
            fp['y'] += fp['vy'] * dt
            fp['life'] -= dt
            if fp['life'] > 0:
                rem_flames.append(fp)
        self.flame_particles = rem_flames

        self.anim_timer += dt
        if self.anim_timer >= 0.08:
            self.anim_timer = 0.0
            self.anim_frame = (self.anim_frame + 1) % 7

        if not self.pig_grounded:
            self.pig_y += self.pig_vy * dt
            self.pig_vy -= 1150.0 * dt
            if self.pig_y <= 0.0:
                self.pig_y = 0.0
                self.pig_vy = 0.0
                self.pig_grounded = True
                self.pig_is_jumping = False
        else:
            self.pig_y = 0.0

        pig_top = self.pig_y + 28.0
        if not self.monkey_grounded:
            self.monkey_y += self.monkey_vy * dt
            self.monkey_vy -= 1100.0 * dt
            if self.monkey_y <= pig_top:
                self.monkey_y = pig_top
                self.monkey_vy = 0.0
                self.monkey_grounded = True
                self.monkey_is_jumping = False
                self.monkey_bouncing = True
                self.bounce_frame_idx = 0
                self.bounce_timer = 0.0
        else:
            self.monkey_y = pig_top

        if self.monkey_bouncing:
            self.bounce_timer += dt
            if self.bounce_timer >= 0.06:
                self.bounce_timer = 0.0
                self.bounce_frame_idx += 1
                if self.bounce_frame_idx >= 5:
                    self.monkey_bouncing = False

        if self.pig_grounded:
            self.dust_timer += dt
            if self.dust_timer >= 0.12:
                self.dust_timer = 0.0
                self.dust_particles.append({
                    'x': self.base_x - 15,
                    'y': self.ground_y - 28,
                    'vx': random.uniform(-60, -20),
                    'vy': random.uniform(10, 35),
                    'radius': random.uniform(2, 5),
                    'life': 0.4
                })

        rem_dust = []
        for dp in self.dust_particles:
            dp['x'] += dp['vx'] * dt
            dp['y'] += dp['vy'] * dt
            dp['life'] -= dt
            if dp['life'] > 0:
                rem_dust.append(dp)
        self.dust_particles = rem_dust

        self.warble_timer -= dt
        if self.warble_timer <= 0:
            self.asset_mgr.play_sound('piggie_warble.wav')
            self.warble_timer = random.uniform(6.0, 14.0)

        self.screech_timer -= dt
        if self.screech_timer <= 0:
            self.asset_mgr.play_sound('Monkey screech single_BLASTWAVEFX_10247.wav')
            self.screech_timer = random.uniform(8.0, 18.0)

    def get_pig_rect(self):
        cx = self.base_x
        cy = self.ground_y + self.pig_y
        return pygame.Rect(cx - 32, cy - 21, 64, 42)

    def get_monkey_rect(self):
        cx = self.base_x - 23
        cy = self.ground_y + self.monkey_y
        return pygame.Rect(cx - 15, cy - 18, 30, 36)

    def draw(self, surface):
        for dp in self.dust_particles:
            py_x = int(dp['x'])
            py_y = int(320 - dp['y'])
            alpha = max(0, min(255, int(255 * (dp['life'] / 0.4))))
            rad = max(1, int(dp['radius']))
            ds = pygame.Surface((rad * 2, rad * 2), pygame.SRCALPHA)
            pygame.draw.circle(ds, (210, 195, 160, alpha), (rad, rad), rad)
            surface.blit(ds, (py_x - rad, py_y - rad))

        if not self.is_crashing:
            pig_sh = self.asset_mgr.get_sprite('shadow_pig.png', 'pig_frames.kss')
            if pig_sh:
                scale = max(0.4, 1.0 - (self.pig_y / 160.0))
                sw = max(1, int(pig_sh.get_width() * scale))
                sh = max(1, int(pig_sh.get_height() * scale))
                scaled_sh = pygame.transform.scale(pig_sh, (sw, sh))
                sx = int(self.base_x - sw / 2)
                sy = int(320 - (self.ground_y - 35) - sh / 2)
                surface.blit(scaled_sh, (sx, sy))

            if not self.monkey_grounded:
                m_sh = self.asset_mgr.get_sprite('shadow_monkey.png', 'intro_anim_sprite_sheet.kss')
                if m_sh:
                    m_scale = max(0.4, 1.0 - ((self.monkey_y - self.pig_y) / 160.0))
                    msw = max(1, int(m_sh.get_width() * m_scale))
                    msh = max(1, int(m_sh.get_height() * m_scale))
                    scaled_m_sh = pygame.transform.scale(m_sh, (msw, msh))
                    msx = int(self.base_x - 23 - msw / 2)
                    msy = int(320 - (self.ground_y + self.pig_y + 15) - msh / 2)
                    surface.blit(scaled_m_sh, (msx, msy))

            if not self.pig_grounded:
                if not self.monkey_grounded:
                    p_frame = 'pig_jump.png'
                else:
                    p_frame = 'pig_jump_tail_pull.png'
            else:
                p_frame = f'pig_run_{self.anim_frame + 1}.png'
            p_spr = self.asset_mgr.get_sprite(p_frame, 'pig_frames.kss')
            if p_spr:
                px = int(self.base_x - p_spr.get_width() / 2)
                py = int(320 - (self.ground_y + self.pig_y) - p_spr.get_height() / 2)
                surface.blit(p_spr, (px, py))

            if not self.monkey_grounded:
                m_frame_num = min(5, max(1, int(5 - (self.monkey_vy + 400.0) / 160.0)))
                m_frame = f'monkey_jump_{m_frame_num}.png'
            elif not self.pig_grounded:
                m_frame = 'monkey_tail_pull.png'
            elif self.monkey_bouncing:
                m_frame = f'monkey_bounce_{self.bounce_frame_idx + 1}.png'
            else:
                m_frame = f'monkey_ride_{self.anim_frame + 1}.png'

            m_spr = self.asset_mgr.get_sprite(m_frame, 'monkey_frames_iphone.kss')
            if m_spr:
                mx = int(self.base_x - 23 - m_spr.get_width() / 2)
                my = int(320 - (self.ground_y + self.monkey_y) - m_spr.get_height() / 2)
                surface.blit(m_spr, (mx, my))
        else:
            p_spr = self.asset_mgr.get_sprite('pig_crash.png', 'pig_frames.kss')
            if p_spr:
                rot_p = pygame.transform.rotate(p_spr, self.crash_rot)
                px = int(self.base_x - rot_p.get_width() / 2)
                py = int(320 - (self.ground_y + self.pig_y) - rot_p.get_height() / 2)
                surface.blit(rot_p, (px, py))

            m_spr = self.asset_mgr.get_sprite('monkey_fall_1.png', 'monkey_frames_iphone.kss')
            if m_spr:
                rot_m = pygame.transform.rotate(m_spr, self.monkey_crash_rot)
                mx = int(self.base_x + self.monkey_crash_x - rot_m.get_width() / 2)
                my = int(320 - (self.ground_y + self.monkey_crash_y) - rot_m.get_height() / 2)
                surface.blit(rot_m, (mx, my))

        for fp in self.flame_particles:
            fx = int(fp['x'])
            fy = int(320 - fp['y'])
            frad = max(1, int(fp['radius']))
            fs = pygame.Surface((frad * 2, frad * 2), pygame.SRCALPHA)
            pygame.draw.circle(fs, (*fp['color'], 200), (frad, frad), frad)
            surface.blit(fs, (fx - frad, fy - frad))

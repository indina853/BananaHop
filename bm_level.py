import os
import plistlib
import random
import pygame

def get_prefab_fn(beh):
    pb = beh.get('kPrefabBehavior', {})
    d = pb.get('data', {})
    if isinstance(d, dict):
        if 'prefabFileName' in d:
            return d['prefabFileName']
        if 'data' in d and isinstance(d['data'], dict):
            return d['data'].get('prefabFileName')
    return None

def get_spatial_data(beh):
    sb = beh.get('kSpatialBehavior', {})
    d = sb.get('data', {})
    if isinstance(d, dict):
        if 'data' in d and isinstance(d['data'], dict):
            return d['data']
        return d
    return {}

class LevelManager:
    def __init__(self, base_dir, asset_mgr):
        self.base_dir = base_dir
        self.asset_mgr = asset_mgr
        self.areas_data = {}
        self.difficulty_times = []
        self.potential_areas = []
        self.active_entities = []
        self.active_fragments = []
        self.active_terrains = []
        self.current_world_x = 0.0
        self.next_spawn_x = 0.0
        self.difficulty_level = 0
        self.elapsed_time = 0.0
        self.load_metadata()

    def get_path(self, rel):
        return os.path.join(self.base_dir, rel.replace('/', os.sep))

    def load_plist(self, rel):
        p = self.get_path(rel)
        if os.path.exists(p):
            with open(p, 'rb') as f:
                return plistlib.load(f)
        return None

    def load_metadata(self):
        data = self.load_plist('Areas.kfab')
        if not data:
            return
        beh = data.get('behaviors', {}).get('kCCNodeBehavior', {}).get('data', {}).get('data', {})
        self.difficulty_times = beh.get('difficultyTimes', [30, 4, 30, 5, 35, 5, 40, 5])
        self.potential_areas = beh.get('potentialPrefabItems', [])
        for group in self.potential_areas:
            for sub in group:
                for area_fn in sub:
                    if area_fn not in self.areas_data:
                        self.areas_data[area_fn] = self.parse_area_file(area_fn)

    def parse_area_file(self, rel):
        data = self.load_plist(rel)
        if not data:
            return []
        items = []
        for child in data.get('children', []):
            beh = child.get('behaviors', {})
            prefab_fn = get_prefab_fn(beh)
            spat = get_spatial_data(beh)
            cx = spat.get('x', None)
            cy = spat.get('y', None)
            scale_x = spat.get('scaleX', 1.0)
            scale_y = spat.get('scaleY', 1.0)
            if prefab_fn:
                pdata = self.load_plist(prefab_fn)
                if pdata:
                    pchildren = pdata.get('children', [])
                    if pchildren:
                        for pc in pchildren:
                            pc_beh = pc.get('behaviors', {})
                            pc_spat = get_spatial_data(pc_beh)
                            px = pc_spat.get('x', 0)
                            py = pc_spat.get('y', 0)
                            pc_img = pc_beh.get('kImageBehavior', {}).get('data', {})
                            if 'data' in pc_img and isinstance(pc_img['data'], dict):
                                pc_img = pc_img['data']
                            frame = pc_img.get('frameName')
                            sheet = pc_img.get('spriteSheetFileName')
                            if frame:
                                final_x = (cx if cx is not None else 0) + px
                                final_y = (cy if cy is not None else 0) + py
                                items.append({
                                    'name': pc.get('name'),
                                    'prefab': prefab_fn,
                                    'x': final_x,
                                    'y': final_y,
                                    'frame': frame,
                                    'sheet': sheet,
                                    'is_obstacle': False,
                                    'is_pickup': False,
                                    'is_terrain': True,
                                    'scale_x': pc_spat.get('scaleX', scale_x),
                                    'scale_y': pc_spat.get('scaleY', scale_y),
                                    'bounds_w': 40,
                                    'bounds_h': 40,
                                    'bounds_x_off': 0,
                                    'bounds_y_off': 0,
                                    'sound': None,
                                    'fragments': []
                                })
                    else:
                        pbeh = pdata.get('behaviors', {})
                        pimg = pbeh.get('kImageBehavior', {}).get('data', {})
                        if 'data' in pimg and isinstance(pimg['data'], dict):
                            pimg = pimg['data']
                        frame = pimg.get('frameName')
                        sheet = pimg.get('spriteSheetFileName')
                        pspat = get_spatial_data(pbeh)
                        px = pspat.get('x', 0)
                        py = pspat.get('y', 0)
                        final_x = cx if cx is not None else px
                        final_y = cy if cy is not None else py
                        obs_data = pbeh.get('kbmObstacleBehavior', {}).get('data', {})
                        if 'data' in obs_data and isinstance(obs_data['data'], dict):
                            obs_data = obs_data['data']
                        item_data = pbeh.get('kbmSceneItemBehavior', {}).get('data', {})
                        if 'data' in item_data and isinstance(item_data['data'], dict):
                            item_data = item_data['data']
                        is_terrain = 'bmTerrainBehavior' in pbeh
                        is_pickup = 'itemPickupBonus' in pbeh or 'kbmPowerupBehavior' in pbeh
                        sound = None
                        if obs_data:
                            sound = obs_data.get('destructableSoundEffect')
                            if not sound and 'fence' in prefab_fn.lower():
                                sound = 'fence.wav'
                            elif not sound and 'bush' in prefab_fn.lower():
                                sound = 'bush.wav'
                            elif not sound and 'pumpkin' in prefab_fn.lower():
                                sound = 'pumpkin.wav'
                            elif not sound and 'cactus' in prefab_fn.lower():
                                sound = 'splat8.wav'
                            elif not sound and 'hay' in prefab_fn.lower():
                                sound = 'hay.wav'
                        fragments = []
                        expl_fn = obs_data.get('explosionPrefabFileName')
                        if expl_fn:
                            edata = self.load_plist(expl_fn)
                            if edata:
                                for ec in edata.get('children', []):
                                    if ec.get('name') == 'kPhysics':
                                        for eb in ec.get('children', []):
                                            eb_img = eb.get('behaviors', {}).get('kImageBehavior', {}).get('data', {})
                                            if 'data' in eb_img and isinstance(eb_img['data'], dict):
                                                eb_img = eb_img['data']
                                            f_frame = eb_img.get('frameName')
                                            f_sheet = eb_img.get('spriteSheetFileName')
                                            if f_frame:
                                                fragments.append((f_frame, f_sheet))
                        bw = obs_data.get('boundsWidth', item_data.get('boundsWidth', 40))
                        bh = obs_data.get('boundsHeight', item_data.get('boundsHeight', 40))
                        bx_off = obs_data.get('boundsXOffset', 0)
                        by_off = obs_data.get('boundsYOffset', 0)
                        items.append({
                            'name': child.get('name'),
                            'prefab': prefab_fn,
                            'x': final_x,
                            'y': final_y,
                            'frame': frame,
                            'sheet': sheet,
                            'is_obstacle': bool(obs_data),
                            'is_pickup': is_pickup,
                            'is_terrain': is_terrain,
                            'scale_x': scale_x,
                            'scale_y': scale_y,
                            'bounds_w': bw,
                            'bounds_h': bh,
                            'bounds_x_off': bx_off,
                            'bounds_y_off': by_off,
                            'sound': sound,
                            'fragments': fragments
                        })
        return items

    def reset(self):
        self.active_entities.clear()
        self.active_fragments.clear()
        self.active_terrains.clear()
        self.current_world_x = 0.0
        self.next_spawn_x = 0.0
        self.difficulty_level = 0
        self.elapsed_time = 0.0
        for _ in range(4):
            self.spawn_next_area()

    def get_candidate_areas(self):
        if not self.potential_areas:
            return ['areas/bushArea.kfab', 'areas/lowArea.kfab', 'areas/fenceArea.kfab', 'areas/bananasArea.kfab']
        d_idx = min(self.difficulty_level, len(self.potential_areas) - 1)
        group = self.potential_areas[d_idx]
        if not group:
            return ['areas/bushArea.kfab']
        sub = random.choice(group)
        return sub

    def spawn_next_area(self):
        candidates = self.get_candidate_areas()
        if not candidates:
            chosen = 'areas/bushArea.kfab'
        else:
            chosen = random.choice(candidates)
        if chosen not in self.areas_data:
            self.areas_data[chosen] = self.parse_area_file(chosen)
        items = self.areas_data.get(chosen, [])
        for item in items:
            inst = dict(item)
            inst['world_x'] = self.next_spawn_x + item['x']
            inst['world_y'] = item['y']
            inst['collected'] = False
            inst['exploded'] = False
            if inst['is_terrain']:
                self.active_terrains.append(inst)
            else:
                self.active_entities.append(inst)
        self.next_spawn_x += 480.0

    def update(self, dt, speed):
        self.elapsed_time += dt
        move_dist = speed * dt
        self.current_world_x += move_dist
        time_acc = 0.0
        for idx, t in enumerate(self.difficulty_times):
            try:
                tval = float(t)
            except ValueError:
                tval = 30.0
            time_acc += tval
            if self.elapsed_time < time_acc:
                self.difficulty_level = idx
                break
        else:
            self.difficulty_level = len(self.difficulty_times) - 1
        while self.next_spawn_x - self.current_world_x < 960:
            self.spawn_next_area()
        self.active_entities = [e for e in self.active_entities if e['world_x'] - self.current_world_x > -200 and not e['collected'] and not e['exploded']]
        self.active_terrains = [t for t in self.active_terrains if t['world_x'] - self.current_world_x > -550]
        rem_frags = []
        for frag in self.active_fragments:
            frag['x'] += frag['vx'] * dt
            frag['y'] += frag['vy'] * dt
            frag['vy'] -= 600.0 * dt
            frag['angle'] += frag['vrot'] * dt
            frag['life'] -= dt
            if frag['life'] > 0:
                rem_frags.append(frag)
        self.active_fragments = rem_frags

    def explode_obstacle(self, obs):
        obs['exploded'] = True
        if obs.get('sound'):
            self.asset_mgr.play_sound(obs['sound'])
        frags = obs.get('fragments', [])
        ox = obs['world_x'] - self.current_world_x
        oy = obs['world_y']
        if frags:
            for ff, fs in frags:
                self.active_fragments.append({
                    'frame': ff,
                    'sheet': fs,
                    'x': ox,
                    'y': oy,
                    'vx': random.uniform(-100, 200),
                    'vy': random.uniform(150, 400),
                    'angle': random.uniform(0, 360),
                    'vrot': random.uniform(-360, 360),
                    'life': 1.5
                })
        else:
            for _ in range(3):
                self.active_fragments.append({
                    'frame': obs['frame'],
                    'sheet': obs['sheet'],
                    'x': ox,
                    'y': oy,
                    'vx': random.uniform(-100, 200),
                    'vy': random.uniform(150, 350),
                    'angle': random.uniform(0, 360),
                    'vrot': random.uniform(-360, 360),
                    'life': 1.0
                })

# Пакует звуки (sounds/*.ogg) и текстуры кита (Assets/Game/Textures/PolyHaven, CC0) в assets.js как base64: с file:// страница не может читать файлы сама.
# Источники звуков: OpenGameArt, CC0 — chain-winch-sounds (mech, clank), tree-creaking (creak, mech), blacksmiths-hammer (hammer), dripping-water-loop (drips), rumble-fx и low-rumbling (quake); остальное — Assets/Game/Audio/Dungeon.
# Запуск: py Docs/02_Gameplay/HubMockup/tools/pack.py
import base64, glob, io, json, os
from PIL import Image

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
KIT = os.path.join(HERE, '../../../Assets/Game/Textures/PolyHaven')
# имя → (набор, сторона в пикселях, какие карты)
TEXTURES = {'wall': ('large_sandstone_blocks', 1024, ('Color', 'Normal')), 'floor': ('monastery_stone_floor', 1024, ('Color', 'Normal', 'ARM')), 'carve': ('rock_surface', 512, ('Color', 'Normal')),
            'rock': ('rock_wall_02', 512, ('Color', 'Normal')), 'wood': ('rough_wood', 512, ('Color', 'Normal')), 'rust': ('rust_coarse_01', 512, ('Color', 'Normal'))}
b64 = lambda data, mime: f'data:{mime};base64,' + base64.b64encode(data).decode()
out = {'tex': {}, 'snd': {}}

for name, (folder, size, maps) in TEXTURES.items():
    for kind in maps:
        path = next(p for p in glob.glob(f'{KIT}/{folder}/{folder}_{kind}.*') if not p.endswith('.meta'))
        buffer = io.BytesIO()
        Image.open(path).convert('RGB').resize((size, size), Image.LANCZOS).save(buffer, 'JPEG', quality=84)
        out['tex'][f'{name}_{kind}'] = b64(buffer.getvalue(), 'image/jpeg')

for path in sorted(glob.glob(f'{HERE}/sounds/*.ogg')):
    out['snd'][os.path.basename(path)[:-4]] = b64(open(path, 'rb').read(), 'audio/ogg')

with open(f'{HERE}/assets.js', 'w', encoding='utf8', newline='\n') as f:
    f.write('// Собрано tools/pack.py — руками не править.\nwindow.HUB_ASSETS = ' + json.dumps(out) + ';\n')

print(f"assets.js: {os.path.getsize(HERE + '/assets.js') / 1e6:.1f} MB, textures {len(out['tex'])}, sounds {len(out['snd'])}")

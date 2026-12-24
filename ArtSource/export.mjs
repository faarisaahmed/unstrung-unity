// Exports the original game's data (read-only) into Resources/Rooms/*.txt and Resources/Data/*.
//   node ArtSource/export.mjs [path to the original metroidvania folder]
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const HERE = path.dirname(fileURLToPath(import.meta.url));
const OLD = path.resolve(process.argv[2] || path.join(HERE, '../../metroidvania'));
const RES = path.join(HERE, '../Assets/Unstrung/Resources');
const imp = (p) => import(path.join(OLD, 'src', p));
const { ROOMS, AREAS, LOAD_ERRORS } = await imp('data/world.js');
const { ENEMIES } = await imp('data/enemies/index.js');
const { BOSS_INFO } = await imp('data/bossinfo.js');
const { ITEMS, KEY_ITEMS } = await imp('data/items.js');
const { ABILITY_INFO } = await imp('data/abilities.js');
const { KNOTS } = await imp('data/knots.js');
const { LORE } = await imp('data/lore.js');
const { TILE_CHARS } = await imp('world/tiles.js');
const { computeLayout } = await imp('world/layout.js');
const story = await imp('data/story.js');
if (LOAD_ERRORS.length) throw new Error(LOAD_ERRORS.join('\n'));
fs.mkdirSync(path.join(RES, 'Data'), { recursive: true });
fs.mkdirSync(path.join(RES, 'Rooms'), { recursive: true });
const J = (o) => JSON.stringify(o);
const put = (f, s) => fs.writeFileSync(path.join(RES, f), s);

// ---- my own Fray replaces the old one: parse it so the map layout can join the two worlds
const mine = {};
for (const chunk of fs.readFileSync(path.join(RES, 'Rooms/fray.txt'), 'utf8').split(/\n(?=room )/)) {
  const m = /^room (\S+) (.*)/.exec(chunk); if (!m) continue;
  const tiles = chunk.slice(chunk.indexOf('\ntiles\n') + 7).split('\n').filter((l) => l.length);
  const doors = {}; for (const d of chunk.matchAll(/^door (\S) (\S+)/gm)) doors[d[1]] = d[2];
  const legend = {}; for (const d of chunk.matchAll(/^key (\S) (\S+)/gm)) legend[d[1]] = { e: d[2] };
  mine[m[1]] = { id: m[1], area: 'fray', name: m[2], tiles, doors, legend };
}
const RELINK = { 'fray_exit:9': 'fray_end:9', 'fray_secret:8': 'fray_chimney:8' };

const all = { ...mine }, areas = {};
for (const r of Object.values(ROOMS)) {
  if (r.area === 'fray' || r.area === 'test' || r.id.startsWith('test_') || r.id.startsWith('__')) continue;
  const doors = {}; for (const [k, v] of Object.entries(r.doors || {})) doors[k] = RELINK[v] || v;
  all[r.id] = { ...r, doors }; (areas[r.area] ??= []).push(all[r.id]);
}
const bad = [];
for (const r of Object.values(all)) for (const [k, v] of Object.entries(r.doors)) {
  const [to, d] = v.split(':');
  if (!all[to]) bad.push(`${r.id}:${k} -> missing room ${v}`);
  else if (all[to].doors[d] !== `${r.id}:${k}` && !(r.oneWay || []).includes?.(k)) bad.push(`${r.id}:${k} -> ${v} comes back to ${all[to].doors[d]}`);
}

const SKIP = new Set(['id', 'area', 'name', 'legend', 'doors', 'tiles']);
for (const [a, list] of Object.entries(areas)) {
  let out = '';
  for (const r of list) {
    out += `room ${r.id} ${r.name || r.id}\nlook ${a}\nmusic ${r.music || (AREAS[a] && AREAS[a].music) || a}\n`;
    for (const f of ['dark', 'sky']) if (r[f]) out += `${f} 1\n`;
    for (const [k, v] of Object.entries(r.doors)) out += `door ${k} ${v}\n`;
    const used = new Set(r.tiles.join(''));
    for (const [k, l] of Object.entries(r.legend || {})) if (used.has(k) && !TILE_CHARS.has(k)) { const { e, ...rest } = l; out += `key ${k} ${e} ${J(rest)}\n`; }
    const W = Math.max(...r.tiles.map((t) => t.length));
    out += 'tiles\n' + r.tiles.map((t) => t.replace(/\./g, ' ').replace(/\t/g, ' ').padEnd(W, '#')).join('\n') + '\n\n';
  }
  put(`Rooms/${a}.txt`, out);
}

const { pos, issues } = computeLayout(all, 'fray_cradle');
put('Data/map.txt', Object.values(all).map((r) => `${r.id} ${r.area} ${pos[r.id].x} ${pos[r.id].y} ${Math.max(...r.tiles.map((t) => t.length))} ${r.tiles.length}`).join('\n') + '\n');
put('Data/areas.txt', Object.entries(AREAS).map(([k, a]) => J({ id: k, ...a })).join('\n') + '\n');
const clean = ({ art, journal, ...e }) => ({ ...e, journal });
put('Data/enemies.txt', Object.values(ENEMIES).filter((e) => !['boss', 'test'].includes(e.area)).map((e) => J(clean(e))).join('\n') + '\n');
put('Data/bosses.txt', Object.entries(BOSS_INFO).map(([id, b]) => J({ id, ...b })).join('\n') + '\n');
put('Data/items.json', J({ items: ITEMS, keys: KEY_ITEMS, abilities: ABILITY_INFO }));
put('Data/knots.txt', Object.entries(KNOTS).map(([id, { apply, ...k }]) => J({ id, ...k })).join('\n') + '\n');
put('Data/lore.txt', Object.entries(LORE).map(([id, l]) => J({ id, ...l })).join('\n') + '\n');
put('Data/story.json', J({ intro: story.INTRO, endings: story.ENDINGS, credits: story.CREDITS, tips: story.TIPS }));

const count = {}; for (const r of Object.values(all)) for (const row of r.tiles) for (const c of row) { const l = (r.legend || {})[c]; if (l && !TILE_CHARS.has(c)) count[l.e] = (count[l.e] || 0) + 1; }
console.log(Object.keys(all).length, 'rooms;', Object.keys(ENEMIES).length, 'enemies;', 'layout issues', issues.length, J(issues.slice(0, 5)));
console.log('door problems', bad.length, bad.slice(0, 12)); console.log(count);
const fns = Object.values(ENEMIES).filter((e) => /function/.test(Object.values(e).map((v) => typeof v).join())).map((e) => e.id); console.log('enemies with code:', fns);

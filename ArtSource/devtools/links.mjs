const {ROOMS}=await import('/Users/faaris/WORKSPACE/games/metroidvania/src/data/world.js');
for(const r of Object.values(ROOMS)) for(const [d,l] of Object.entries(r.doors||{})) if((r.area==='fray')!==(l.startsWith('fray'))&&r.area!=='test') console.log(r.id,d,'->',l,r.tiles[0].length+'x'+r.tiles.length);
const f=Object.values(ROOMS).filter(r=>r.area==='fray'); for(const r of f) console.log(r.id,r.name,JSON.stringify(r.doors),JSON.stringify(Object.values(r.legend||{}).filter(l=>!['enemy','deco'].includes(l.e))).slice(0,500));
const kinds={}; for(const r of Object.values(ROOMS)) for(const l of Object.values(r.legend||{})) {const k=l.e; (kinds[k]??=new Set()); for(const q in l) kinds[k].add(q);} console.log(Object.fromEntries(Object.entries(kinds).map(([k,v])=>[k,[...v].join()])));
const sk=new Set(); for(const r of Object.values(ROOMS)) for(const k in r) sk.add(k); console.log([...sk].join());
console.log(ROOMS.town_gate.tiles.join('\n'), JSON.stringify(ROOMS.town_gate.legend)); console.log(ROOMS.dunes_entry.tiles.join('\n'));

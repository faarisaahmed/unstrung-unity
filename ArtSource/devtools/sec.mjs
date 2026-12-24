const {ROOMS}=await import('/Users/faaris/WORKSPACE/games/metroidvania/src/data/world.js');
for (const id of ['fray_secret']) { const r=ROOMS[id]; console.log(r.tiles.join('\n')); console.log(JSON.stringify({...r,tiles:0})); }
console.log(JSON.stringify({...ROOMS.dunes_entry,tiles:0}));
const d={}; for (const r of Object.values(ROOMS)) for (const l of Object.values(r.legend||{})) if(l.e==='deco'){ (d[l.kind]??=new Set()).add(Object.keys(l).join()); } console.log(d);
const gs=[]; for (const r of Object.values(ROOMS)) for (const l of Object.values(r.legend||{})) if(['gate','trigger','lever','item','statue','pantheon','boss'].includes(l.e)) gs.push(r.id+' '+JSON.stringify(l).slice(0,170)); console.log(gs.join('\n'));

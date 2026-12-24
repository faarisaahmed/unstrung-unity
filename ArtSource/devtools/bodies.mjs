import fs from 'node:fs'; const D='/Users/faaris/WORKSPACE/games/metroidvania/src/data/enemies/'; const by={}; let n=0; const ex={};
for (const f of fs.readdirSync(D)) { if(f==='index.js')continue; for(const e of (await import(D+f)).default){ n++; (by[e.art.body]??=[]).push(e.id+'['+e.size+']'+e.behavior); for(const k in e.art) if(!['body','c1','c2','c3','eye'].includes(k)) (ex[k]??=new Set()).add(JSON.stringify(e.art[k])); } }
console.log(n); for(const b in by) console.log(b,by[b].length,by[b].join(' ')); for(const k in ex) console.log(k,[...ex[k]].slice(0,12).join(','));

import fs from 'fs';const r=p=>fs.readFileSync(p,'utf8');const A='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/';
const M='/Users/faaris/WORKSPACE/games/metroidvania/src/data/';const art=new Set(r(A+'art.txt').split('\n').map(l=>l.split(' ')[0])),rig=new Set(r(A+'rigs.txt').split('\n').map(l=>l.split(' ')[0]));
const K=[...r(M+'knots.js').matchAll(/^  (\w+): \{ name/gm)].map(m=>m[1]);const N=[...r(M+'npcs.js').split('export const NPCS')[1].matchAll(/^  (\w+): \{$/gm)].map(m=>m[1]);
const P='spindle ferry lever lore sign well house lamppost fence candle statue bones banner bossstatue pantheon tangle beadling beadlingjar gate pot potbig glint'.split(' ');
const I='sap dash shard glide magnet shell pound comet dbljump shrink hook unravel lantern howl greatbead ring bearing marble ore key map notch glints knot'.split(' ');
const U='ui/logo ui/cursor ui/slot ui/slotfull ui/portraitframe ui/tab map/bead map/spindle map/ferry map/shop map/boss map/tangle fx/shard fx/burst prop/lever.arm'.split(' ');
console.log(K.length,'knots',N.length,'npcs');console.log('missing:',K.filter(k=>!art.has('knot/'+k)),N.concat('pip','wisp').filter(k=>!rig.has('npc/'+k)),P.filter(k=>!rig.has('prop/'+k)),I.filter(k=>!art.has('item/'+k)),U.filter(k=>!art.has(k)));

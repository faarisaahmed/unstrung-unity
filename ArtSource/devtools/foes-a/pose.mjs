// node asm.mjs out.png id-prefix... : whole creatures at rest pose, big (left) and at game size (right)
import fs from 'node:fs'; import path from 'node:path';
const { default: puppeteer } = await import('/Users/faaris/WORKSPACE/games/metroidvania/node_modules/puppeteer-core/lib/esm/puppeteer/puppeteer-core.js');
const A='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/'; const [out,...pre]=process.argv.slice(2);
const art={},rigs={}; for(const l of fs.readFileSync(A+'art.txt','utf8').split('\n')){const [n,p,x,y]=l.split(' ');art[n]=[+p,+x,+y];} for(const l of fs.readFileSync(A+'rigs.txt','utf8').split('\n')){const i=l.indexOf(' ');rigs[l.slice(0,i)]=JSON.parse(l.slice(i+1)||'[]');}
const size={}; let order=[]; for(const a of 'fray hollows gardens catacombs hushwood bastion cistern kilns dunes'.split(' ')) for(const e of (await import('/Users/faaris/WORKSPACE/games/metroidvania/src/data/enemies/'+a+'.js')).default){size['foe/'+e.id]=[...e.size,e.behavior];order.push('foe/'+e.id);}
size['foe/fray_pincushion']=[48,36,'thrower'];order.splice(6,0,'foe/fray_pincushion');
const fl=new Set('flyer swarm swooper flyshooter orbiter phaser dasher bomber swimmer hazard'.split(' '));
const ids=(pre.length?order.filter(i=>pre.some(p=>i.startsWith('foe/'+p))):order).filter(i=>rigs[i]||console.log('MISSING',i));
const imgs={}; for(const i of ids) for(const p of rigs[i]) if(!imgs[p.art]){ if(!art[p.art]){console.log('no art',p.art);continue;} imgs[p.art]='data:image/png;base64,'+fs.readFileSync(A+p.art+'.png').toString('base64'); }
const b=await puppeteer.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',headless:'new'}); const pg=await b.newPage();
const d=await pg.evaluate(async(ids,rigs,art,imgs,size,fl)=>{const im={};for(const k in imgs){const i=new Image();i.src=imgs[k];await i.decode();im[k]=i;}
 const cw=430,ch=400,n=4,cv=document.createElement('canvas');cv.width=cw*n;cv.height=ch*Math.ceil(ids.length/n);const c=cv.getContext('2d');c.fillStyle='#6a6390';c.fillRect(0,0,cv.width,cv.height);c.imageSmoothingQuality='high';
 const rig=(id,X,Y,s)=>{for(const p of rigs[id]){const m=im[p.art];if(!m)continue;const [ppu,px,py]=art[p.art],k=(p.k||1)*s/ppu;c.save();c.translate(X+p.x*s,Y-p.y*s);const R=(p.r||0)+({arm:-1,jaw:1,flap:1,leg:Math.sin(p.ph||0),sway:1}[p.m]||0)*(p.a||0);c.rotate(-R*Math.PI/180);c.scale((p.f?-1:1)*k,k);c.drawImage(m,-px*m.width,-(1-py)*m.height);c.restore();}};
 ids.forEach((id,i)=>{const x=(i%n)*cw,y=Math.floor(i/n)*ch,[w,h,be]=size[id],F=fl.includes(be);const s=Math.min(200,290/(h/32*1.35),300/(w/32*1.35));const X=x+165,Y=F?y+190:y+345;const g=F?0:1;
  c.strokeStyle='rgba(255,255,255,.22)';c.strokeRect(X-w/32*s/2,g?Y-h/32*s:Y-h/32*s/2,w/32*s,h/32*s);if(g){c.beginPath();c.moveTo(x+5,Y);c.lineTo(x+cw-10,Y);c.stroke();}
  rig(id,X,Y,s);rig(id,x+cw-55,F?Y:Y,78);c.fillStyle='#fff';c.font='15px sans-serif';c.fillText(id.slice(4)+'  '+be,x+8,y+18);});
 return cv.toDataURL('image/png').split(',')[1];},ids,rigs,art,imgs,size,[...fl]); fs.writeFileSync(out,Buffer.from(d,'base64')); await b.close();

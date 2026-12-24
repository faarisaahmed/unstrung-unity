R='/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/'
def rm(f,*starts):
    s=open(R+f).read()
    for a in starts:
        if s.count(a)<1: print('MISSING',f,a); continue
        i=s.index(a); j=s.index(';',i)+1; s=s[:i]+s[j:]
    open(R+f,'w').write(s)
def sw(f,a,b,new):
    s=open(R+f).read(); i=s.find(a)
    if i<0: print('MISSING',f,a); return
    j=s.index(b,i); s=s[:i]+new+s[j+len(b):]; open(R+f,'w').write(s)
e='art-30-2-early.js'
sw(e,"face: (c, r) => { const m = L([[-r * .86, r * .4]","t1: .1 }); } } })); }","})); }")
rm(e,"const m = S([[-92, 62], [-40, 76], [30, 74]"); sw(e," fill(c, m, '#0d0816'); outline(c, m, 7); for (let i = 0; i < 8; i++) { const x = -74 + i * 22","t1: .1 }); } });"," });")
m='art-30-3-mid.js'
sw(m,"face: c => ink(c, L([[-20, 44], [-4, 50], [12, 44]]), 6)"," }))","}))")
rm(m,"teeth(c, [[-70, 24], [-30, 34], [16, 30]]","ink(c, L([[-76, 24], [-30, 34], [24, 28]])")
sw(m,"const m = E(-6, 42, 12, 15); fill(c, m, '#2a1a48');","'#2a1a48');","")
rm(m,"for (const [x, y] of [[-66, 28], [56, 30]]) fill(c, E(x, y, 13, 8), '#e89aa8'")
sw(m,"const q = E(-10, 4, 96, 96, .01); skin(","t1: .8 }); });","fill(c, E(-10, 4, 100, 100, .01), '#0c0716'); });")
sw(m,"eye(c, 0, 0, 50, { k: 'lamp', ir: '#ffb03a', sy: 1, slit: 1, lx: -.12 });",";","glow(c, 0, 0, 96, '#ffb03a', .7); fill(c, E(0, 0, 32, 48, .01), '#fff1c4');")
l='art-30-4-late.js'
rm(l,"ink(c, L([[-18, 34], [-6, 40], [8, 34]])","const m = E(-6, 34, 8, 9)"," fill(c, m, '#0f2040')","ink(c, L([[-116, 30], [-50, 14], [10, 34]])")
sw(l,"const m = E(-10, 46, 12, 14);","outline(c, m, 5);","")
g='art-31-c-mirror.js'
sw(g,"const e = blob(0, Y, 94, 92, 16, .01); paint(","outline(c, e, 8);","fill(c, blob(0, Y, 94, 92, 16, .01), '#0c0716');")
sw(g,"const e = blob(-14, Y, 58, 60, 14, .015); paint(","'#ffd6f3');","glow(c, -14, Y, 88, '#ff7fcf', .6); fill(c, blob(-14, Y, 33, 48, 14, .01), '#fff0fa');")
rm('art-31-d-bellfry.js',"b_pen(c, [[-26, Y + 26]"); rm('art-31-e-archive.js',"b_pen(c, [[-62, 62], [-20, 48]")
a='art-31-e-archive.js'
sw(a,"b_form(c, e, ['#7a5f7c', '#c8b0ae'","outline(c, e, 10);","fill(c, e, '#0c0716'); outline(c, e, 10);")
sw(a,"const e = blob(-16, -8, 60, 62, 14, .015); paint(","'#c9c2ff');","glow(c, -16, -8, 92, '#9a8cff', .6); fill(c, blob(-16, -8, 32, 47, 14, .01), '#f2eeff');")
rm('art-31-g-frost.js',"const m = blob(-28, 34, 12, 15)"," fill(c, m, '#12274a')","b_pen(c, [[-164, -56], [-144, -44]","fill(c, blob(-116, -70, 13, 8)")
o='art-31-h-loom.js'
sw(o,"b_form(c, e, ['#aeaac4', '#e8e4f0', '#ffffff', '#ffffff']","t1: .7 });","fill(c, blob(0, 0, 80, 78, 18, .01), '#0c0716');")
sw(o,"const e = blob(-12, 0, 43, 45, 14, .01); fill(","'#ffffff');","glow(c, -12, 0, 76, '#cfc8ff', .5); fill(c, blob(-12, 0, 29, 43, 14, .01), '#fbf8ff');")
q='art-31-i-cradle.js'
sw(q,"for (const k of [-.6, 0, .6]) b_pen(","5); }","}"); rm(q,"b_pen(c, [[-24, Y + 44]")
u='art-31-j-unwoven.js'
rm(u,"b_pen(c, [[-42, 6], [-24, -2]"); sw(u,"ink(c, [...e, e[0]], 9, { col: '#fbecff', closed: true }); fill(c, blob(x - 4, -56, 8, 10), '#fbecff');","'#fbecff');","fill(c, e, '#fbecff');")
sw('art-31-h-loom.js',"const m = b_sp([[-44, -60], [-24, -70]","'#0d0a18');",""); sw('art-31-h-loom.js',"fill(c, blob(x - 3, -108, 7, 9), '#ffffff');",";","fill(c, blob(x - 2, -112, r * .52, r * 1.05), '#ffffff');")
sw(m,"const m = S([[-14, 40], [0, 34], [10, 44]","'#2a0f28');",""); sw(m,"const m = E(-8, 48, 11, 13);","'#2a0f28');",""); sw(e,"const m = E(-3, 28, 8, 9);","'#1a1428');","")
rm('art-20-f-npcs.js',"line(c, [[-42, -350], [-26, -343]","line(c, [[-54, -288], [-42, -283]","line(c, [[-60, -232], [-26, -226]")
rm('art-20-e-npcs.js',"line(c, [[-52, -420], [-40, -414]","line(c, [[-104, -118], [-76, -128]","fill(c, blob(x - 2, -105, 4.5, o.sad ? 6 : 8)")
sw('art-20-f-npcs.js',"for (const s of [-1, 1]) G(c, S([[NOPE","x","") if 0 else None

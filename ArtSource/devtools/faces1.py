# plain faces: two simple eyes, nothing else
import re,sys
R='/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/'
class F:
    def __init__(s,n): s.p=R+n; s.t=open(s.p).read()
    def sub(s,a,b,n=1):
        assert s.t.count(a)>=1,(s.p,a[:80]); s.t=s.t.replace(a,b,n) if n else s.t.replace(a,b); return s
    def line(s,start,new):
        L=s.t.split('\n'); i=[k for k,l in enumerate(L) if l.strip().startswith(start)]; assert len(i)==1,(s.p,start,len(i)); L[i[0]]=new; s.t='\n'.join(L); return s
    def block(s,a,b,new):
        i=s.t.index(a); j=s.t.index(b,i); s.t=s.t[:i]+new+s.t[j:]; return s
    def save(s): open(s.p,'w').write(s.t)
f=F('art-20-a-kit.js')
f.line('eye: (c, x, y, rx, ry',"    // Bead's own kind of eye: one plain lit oval. No pupils, lashes or brows on anybody\n    eye: (c, x, y, rx, ry, o = {}) => { const e = blob(x, y, rx * .86, ry, 14, .015, 2); fill(c, e, o.w || '#fff3dc'); outline(c, e, o.lw || Math.max(4, rx * .2), { seed: 2 }); },").save()
f=F('art-41-selene.js')
f.block("    // face, painted on the satin","  };\n  const almond","")
f.line('const eye = c =>',"  const eye = c => { const e = ell(0, 0, 84, 108, 0, 30); fill(c, e, '#0a0c26'); outline(c, e, 11); };")
f.line('const iris = c =>',"  const iris = c => fill(c, ell(0, 0, 46, 64, 0, 24), '#fffbe6');")
f.line('const lid = c =>',"  const lid = c => ink(c, spline([[-118, -34], [-70, 18], [0, 38], [70, 18], [118, -34]]), 26, { col: '#1c2456', t0: .2, t1: .2 });")
i=f.t.index("    ink(c, spline([[-192, 22]"); j=f.t.index("  const brow = c",i); f.t=f.t[:i]+f.t[j:]
f.line('const brow = c =>',"  const brow = c => {};").line('const lips = c =>',"  const lips = c => {};")
f.line('const mouth = c =>',"  const mouth = c => { const o = ell(0, 0, 58, 78, 0, 28); fill(c, o, '#070616'); outline(c, o, 11); };")
f.block("    for (const s of [-1, 1]) { c.save(); c.translate(s * E, EY); c.scale(-s, 1); c.rotate(-.12);","c.translate(0, 372); lips(c); }","    for (const s of [-1, 1]) { c.save(); c.translate(s * E, EY); lid(c); c.restore(); } ").save()
f=F('art-41-weaver.js')
f.line('const brow = c =>',"  const brow = c => {};")
s=f.t; a=s.index("in: () => { for (const k of [-1, 1]) { fill(c, ell(k * 19 * Q"); b=s.index("t0: .7, t1: .4 }); } });",a); f.t=s[:a]+"in: () => {} });"+s[b+len("t0: .7, t1: .4 }); } });"):]
f.sub(" for (let i = 0; i < 6; i++) G(c, S(M([[-20 + i * 7, -14], [-13.6 + i * 7, -14], [-15 + i * 7, -3], [-18.6 + i * 7, -3]])), IVO, { w: 6, size: 7, seed: i });","")
f.line("sp('seam', [-24","  sp('seam', [-24, -8, 24, 10], c => {});")
f.line("sp('sew', [-40","  sp('sew', [-40, -24, 40, 14], c => { for (const s of [-1, 1]) ink(c, spline(M([[s * 10, -8], [s * 14, -3], [s * 20, -1], [s * 26, -3], [s * 30, -8]])), 17, { t0: .15, t1: .15 }); });")
f.line("sp('wake', [-38","  sp('wake', [-38, -20, 38, 10], c => { for (const s of [-1, 1]) { const e = ell(s * 20 * Q, -6 * Q, 8.5 * Q, 12 * Q, 0, 20); fill(c, e, '#fff6dc'); outline(c, e, 9); } });")
f.line("sp('weep', [-7","  sp('weep', [-7, -3, 7, 58], c => {}, 4);").save()
f=F('art-41-glassmoths.js')
i=f.t.index(" for (const d of [-1, 1]) { const e = S([[x + d * 18, y + 14]"); j=f.t.index(" if (M.k === 'L') { G(c, ell(x, y - 74",i)
f.t=f.t[:i]+" for (const d of [-1, 1]) { const e = ell(x + d * 48, y - 4, 25, 35, 0, 20); fill(c, e, '#0d0716'); outline(c, e, 6); }"+f.t[j:]
f.line('const eyes = (c, x, y)',"    const eyes = (c, x, y) => { for (const d of [-1, 1]) { glow(c, x + d * 48, y, 44, M.eye, .7); fill(c, ell(x + d * 48, y, 15, 23, 0, 18), M.k === 'L' ? '#fff6d8' : '#efe4ff'); } };").save()
f=F('art-41-cindertwins.js')
i=f.t.index("    fill(c, S([[-110, -676], [-84, -692]"); j=f.t.index("  const eyeA",i)
f.t=f.t[:i]+"    { const e = ell(-84, -664, 21, 30, 0, 20); fill(c, e, '#120a18'); } };\n"+f.t[j:]
f.line('const eyeA = (c',"  const eyeA = (c, x = -84, y = -664, k = 1) => { fill(c, ell(x, y, 17 * k, 25 * k, 0, 18), '#ff9a34'); fill(c, ell(x, y, 11 * k, 18 * k, 0, 18), '#fff3c4'); };")
f.sub(" for (const x of [-78, 10]) fill(c, blob(x, -636, 17, 13, 10), '#e8743a', .55);","")
i=f.t.index("    for (const [x, d] of [[-66, 1], [2, -1]])"); j=f.t.index("  const eyesE",i)
f.t=f.t[:i]+"    for (const x of [-66, 2]) line(c, [[x - 20, -688], [x, -674], [x + 20, -688]], 9, { t0: .2, t1: .2 }); };\n"+f.t[j:]
f.line('const eyesE = (c',"  const eyesE = (c, k = 1) => { for (const x of [-66, 2]) { fill(c, ell(x, -680, 21, 29, 0, 18), '#1a0c14'); fill(c, ell(x, -680, 14, 21, 0, 18), '#fff3c0'); } };").save()
f=F('art-41-wickwidow.js')
f.block("      for (const [x, y, r] of [[-118, 76, 46]","      for (const p of [[[150, -150]","")
f.block("    // great drooping sockets","  };\n","    for (const x of [-94, 54]) { const e = ell(x, -8, 40, 54, 0, 22); fill(c, e, '#140b18'); outline(c, e, 8); }\n")
f.line('const tears = c =>',"  const tears = c => {};")
f.line('const eyeB = (c, r)',"  const eyeB = (c, r) => { fill(c, ell(0, 0, r * .92, r * 1.4, 0, 20), '#ffb04a'); fill(c, ell(0, 0, r * .66, r * 1.1, 0, 20), '#fff3cf'); };")
f.sub("b: [-124, -40, -60, 24]","b: [-124, -50, -60, 34]").sub("b: [26, -40, 90, 24]","b: [26, -50, 90, 34]").sub("ink(c, spline([[366, 60], [404, 50], [440, 64]]), 9); ink(c, spline([[474, 64], [510, 50], [546, 62]]), 9); ","").save()
f=F('art-41-brinematron.js')
i=f.t.index("in: () => { for (const x of [-92, 88])"); j=f.t.index("ink(c, spline([[150, -100], [120, 60], [30, 170]])",i); f.t=f.t[:i]+"in: () => { "+f.t[j:]
i=f.t.index("    // hollow eyes under a mother's frown"); j=f.t.index("K.dot(c, -4, -122, 15, 15",i); f.t=f.t[:i]+"    for (const d of [-1, 1]) { const e = ell(d * 62 - 4, -18, 32, 46, 0, 20); fill(c, e, NIGHT); outline(c, e, 7); }\n    "+f.t[j:]
f.save()
f=F('art-41-carillon.js')
f.block("      // cheeks and the hollows of the face","      runs(c, 292","")
f.block("    for (const s of [-1, 1]) {   // eye sockets","    // where he cracked","    for (const s of [-1, 1]) { const q = ell(s * 130, -26, 74, 100, 0, 30); fill(c, q, '#0b0612'); outline(c, q, 12, { seed: 3 }); }\n")
f.line('const eye_ = c =>',"  const eye_ = c => { fill(c, ell(0, 0, 46, 64, 0, 24), '#ffb347'); fill(c, ell(0, 0, 34, 52, 0, 24), '#fff3cc'); };")
i=f.t.index("d: c => { const q = S(socket.map(f)); G(c, q, BRZ, { seed: 9"); j=f.t.index("t0: .2, t1: .2 }); } });",i)
f.t=f.t[:i]+"d: c => { const q = ell(s * 130, -26, 80, 106, 0, 30); G(c, q, BRZ, { seed: 9, w: 9, size: 16, base: .5 }); ink(c, spline([[s * 130 - 54, 14], [s * 130, 40], [s * 130 + 54, 14]]), 13, { "+f.t[j:]
f.sub("b: s < 0 ? [-250, -140, -20, 80] : [20, -140, 250, 80]","b: s < 0 ? [-250, -150, -20, 100] : [20, -150, 250, 100]")
i=f.t.index("d: c => { const q = S([[-10, -30], [-40, -74]"); j=f.t.index("\n",i); f.t=f.t[:i]+"d: c => {} });"+f.t[j:]
i=f.t.index("face: (f, s) => { ink(c, [f([-62, -34])"); j=f.t.index("K.CREAM, { w: 4 }); }",i)+len("K.CREAM, { w: 4 }); }"); f.t=f.t[:i]+"face: () => {}"+f.t[j:]
f.line("kin('eye', 80","  kin('eye', 80, 80, .5, .5, c => { const e = ell(40, 40, 19, 27, 0, 18); fill(c, e, '#fff3cc'); outline(c, e, 7); });").save()
f=F('art-41-choir.js')
f.sub("const EYE = d => S([[d * 16, MY - 16], [d * 30, MY - 50], [d * 62, MY - 44], [d * 70, MY - 14], [d * 46, MY + 8]])","const EYE = d => ell(d * 43, MY - 22, 23, 32, 0, 20)")
i=f.t.index(" for (const d of [-1, 1]) { ink(c, spline([[d * 40, MY + 34]"); j=f.t.index(" } });\n",i); f.t=f.t[:i]+f.t[j:]
i=f.t.index(" ink(c, spline([[d * 10, MY - 62]"); j=f.t.index(" screw(c, d * 50, -566",i); f.t=f.t[:i]+f.t[j:]
i=f.t.index(" G(c, S([[-13, MY - 34]"); j=f.t.index(" K.hi(c, [[-74, -520]",i); f.t=f.t[:i]+f.t[j:]
f.line('D.tears = c =>',"  D.tears = c => {};").line('D.lids = c =>',"  D.lids = c => { for (const d of [-1, 1]) { G(c, EYE(d), TIN, { w: 0, size: 9, base: .7 }); ink(c, spline([[d * 43 - 20, MY - 20], [d * 43, MY - 8], [d * 43 + 20, MY - 20]]), 10, { t0: .2, t1: .2 }); } };")
f.line('D.eyes = c =>',"  D.eyes = c => { for (const d of [-1, 1]) { glow(c, d * 43, MY - 22, 62, '#ffffff', .5); fill(c, ell(d * 43, MY - 22, 14, 22, 0, 18), '#ffffff'); } };")
f.sub("const e = S([[d * 16, -14], [d * 30, -46], [d * 70, -52], [d * 78, -20], [d * 48, 4]]);","const e = ell(d * 46, -26, 25, 36, 0, 20);",0)
i=f.t.index(" ink(c, spline([[d * 8, -46], [d * 40, -72]"); j=f.t.index("});",i)+3; f.t=f.t[:i]+f.t[j:]
f.sub("ink(c, spline([[d * 18, -14], [d * 48, 0], [d * 76, -20]])","ink(c, spline([[d * 46 - 22, -22], [d * 46, -10], [d * 46 + 22, -22]])").sub("fill(c, blob(d * 46, -26, 13, 15, 10, .03), '#fff0c8')","fill(c, ell(d * 46, -26, 16, 25, 0, 18), '#fff0c8')").save()
f=F('art-41-hollowthread.js')
f.line('const socket = s =>',"  const socket = s => ell(s * 15 * k, -6 * k, 6.6 * k, 9.4 * k, 0, 26);")
f.block("      // painted once, by whoever","      ink(c, spline(m([[0, -13]","")
i=f.t.index("ink(c, spline(m([[0, -13]"); j=f.t.index("web(c, -150",i); f.t=f.t[:i]+f.t[j:]
i=f.t.index(" ink(c, spline(m([[7, 4.6]"); j=f.t.index("a: .8 });",i)+9; f.t=f.t[:i]+f.t[j:]
i=f.t.index("for (const sd of [-1, 1]) { ink(c, spline(m([[17 * sd, 13]"); j=f.t.index("web(c, 90, 200",i); f.t=f.t[:i]+f.t[j:]
f.save()
f=F('art-41-inkwraith.js')
f.line('const sockL =',"  const sockL = ell(-128, -888, 30, 42, 0, 20), sockR = ell(-14, -892, 34, 48, 0, 20);")
i=f.t.index("      fill(c, S([[-96, -1062], [-40, -1052]"); j=f.t.index("    } });\n",i); f.t=f.t[:i]+f.t[j:]
i=f.t.index(" ink(c, spline([[x - 30, y + 36]"); j=f.t.index(" }\n",i); f.t=f.t[:i]+f.t[j:]
i=f.t.index("    // brows pressed into the glaze"); j=f.t.index("    K.hi(c, [[-170, -944]",i); f.t=f.t[:i]+f.t[j:]
f.line('const eyeArt = (c',"  const eyeArt = (c, x, y, r) => { const e = ell(x, y, r * .62, r * .9, 0, 24); fill(c, e, '#fff6ea'); outline(c, e, r * .14); };").save()
f=F('art-41-unraveller.js')
i=f.t.index("      const g = S(M([[0, -70], [30, -50]"); j=f.t.index("    outline(c, K.cw(FACE)",i); f.t=f.t[:i]+"    } });\n"+f.t[j:]
i=f.t.index("    ink(c, spline(M([[-8, 33], [0, 36]"); j=f.t.index("  sp('mask', ",i); f.t=f.t[:i]+"  };\n"+f.t[j:]
f.save()
f=F('art-41-vitrius.js')
i=f.t.index(" for (const [x, d] of [[-176, 1], [-34, -1]])"); j=f.t.index("line(c, [[4, -980]",i); f.t=f.t[:i]+" "+f.t[j:]
i=f.t.index("    // sockets like thumbed holes"); j=f.t.index("  const crack = (c, L)",i)
f.t=f.t[:i]+"    for (const x of [-150, -52]) fill(c, ell(x, -904, 33, 46, 0, 22), '#120a18');\n    fill(c, blob(-113, -818, 27, 26, 14, .04), '#120a18'); hi(c, [[-184, -1006], [-140, -1030], [-80, -1034]], 8);\n  };\n"+f.t[j:]
f.line('const eyes = c => { eye(c, -150',"  const eyes = c => { eye(c, -150); eye(c, -52); }, eye = (c, x) => { fill(c, ell(x, -904, 22, 33, 0, 20), '#ff9a30'); fill(c, ell(x, -904, 15, 25, 0, 20), '#fff1c4'); };").save()
f=F('art-41-firstbead.js')
f.line('const iris = (c',"  const iris = (c, a, b) => { for (const s of [-1, 1]) { const x = s * EX; glow(c, x, 4, 70, a, .6); fill(c, ell(x, 2, 36, 58, -s * .12, 22), b); } };")
f.line('const lids = c =>',"  const lids = c => {};").line('const brow = c =>',"  const brow = c => {};").line('const tears = c =>',"  const tears = c => {};")
f.line('const shut = c =>',"  const shut = c => { for (const s of [-1, 1]) ink(c, arc(.2, 2.94, 52, 44, s * EX, -8, 16), 17, { t0: .15, t1: .15 }); };").save()
f=F('art-41-sporecap.js')
i=f.t.index("      for (const [x, y, rx, ry, a, r] of [[92, 340"); j=f.t.index("      for (const q of [[[312, 60]",i); f.t=f.t[:i]+f.t[j:]
i=f.t.index("    for (const [x, y, rx, ry] of [[120, 214, 48, 40]"); j=f.t.index("    // the mark of his order",i); f.t=f.t[:i]+"    for (const [x, y] of [[120, 214], [262, 208]]) { const q = ell(x + ox, y + oy, 40, 54, 0, 22); fill(c, q, '#0f0820'); outline(c, q, 7); }\n"+f.t[j:]
i=f.t.index(" const x = w + 20, s = S([[20, 26]"); j=f.t.index(" }, 4); lid('lid1'",i); f.t=f.t[:i]+" const x = w + 20; ink(c, spline([[x - w * .75, h * .95], [x, h * 1.4], [x + w * .75, h * .95]]), 12, { t0: .2, t1: .2 });"+f.t[j:]
f.sub("G(c, s, ['#9a5a3a', '#e8a94e', '#ffdc86', '#fff6cf', '#ffffff'], { size: 9, w: 0, sh: 0, tone: (x, y) => 1.02 - Math.hypot(x - 44, y - 44) / 56 }); fill(c, blob(47, 51, r * .3, r * .52, 10, .03), '#1a0c26'); fill(c, blob(41, 41, 6, 6, 8), '#fff');","fill(c, ell(50, 50, r * .8, r * 1.3, 0, 20), '#fff3cc');").save()
f=F('art-41-rollmasters.js')
f.line('const wBrow =',"  const wBrow = (c, s) => {};").line('const wNose =',"  const wNose = c => {};").line('const wTash =',"  const wTash = (c, s) => {};")
f.line('const cBrow =',"  const cBrow = (c, s) => {};").line('const cGrin =',"  const cGrin = c => {};").line('const cWoozy =',"  const cWoozy = c => {};").line('const cSpit =',"  const cSpit = c => { const e = ell(0, 4, 32, 38, 0, 20); fill(c, e, '#0a0616'); outline(c, e, 9); };")
f.line('const vMouth =',"  const vMouth = c => {};")
i=f.t.index(" line(c, [[x - 34, -44 + s * 4]"); j=f.t.index("t1: .4 });",i)+10; f.t=f.t[:i]+f.t[j:]
f.sub(" line(c, [[-94, -46], [-56, -40], [-14, -20]], 13, { t0: .4, t1: .1 }); line(c, [[92, -46], [52, -40], [12, -20]], 13, { t0: .4, t1: .1 });","").sub("d: c => { K.cheek(c, -100, 0, 19); K.cheek(c, 96, 0, 19); }","d: c => {}")
f.save()
f=F('art-20-e-npcs.js')
f.line('const cheek = K20.cheek',"  const cheek = K20.cheek = () => {};").save()
print('ok')

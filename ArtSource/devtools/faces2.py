import re
exec(open('/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/faces1.py').read().split("f=F('art-20-a-kit.js')")[0])
f=F('art-20-a-kit.js'); f.line('dot: (c, x, y, rx',"    dot: (c, x, y, rx, ry = rx * 1.25, o = {}) => fill(c, blob(x, y, rx, ry, 14, .015, 2), o.col || '#120c20'),").save()
for n in ('art-20-e-npcs.js','art-20-f-npcs.js'):
    f=F(n)
    # mouths: the short stroke drawn right after the cheeks
    pt=r"\[-?\d+, -?\d+\]"; f.t,k=re.subn(r"(cheek\(c, [^)]*\); )line\(c, \["+pt+", "+pt+", "+pt+r"\], [\d.]+\);",r"\1",f.t); print(n,'mouths',k)
    # lids, moustaches of wax and angry brows laid over the eyes
    f.t,k=re.subn(r" line\(c, \[(?:"+pt+r"(?:, )?){3}\], (?:5\.5|6|7|8|13|16)(?:, \{[^}]*\})?\);(?=[^\n]*\n)",lambda m:m.group(0),f.t)
    f.save()
f=F('art-20-e-npcs.js')
for a in [" G(c, blob(-50, -222, 18, 15, 12, .03), PINK, { w: 6, round: 1 });"," fill(c, blob(-28, -356, 9, 7), '#d98283');"," line(c, [[-222, -254], [-190, -250], [-160, -260]], 13, { t0: .2, t1: .3 });"," line(c, [[x - 14, -338], [x, -333], [x + 14, -339]], 3.5, { col: '#a9776c' });"," for (const x of [-46, -4]) line(c, [[x - 17, -456], [x, -462], [x + 17, -454]], 8);"," line(c, [[-148, -206], [-118, -196], [-88, -182]], 16, { t0: .3, t1: .1 }); line(c, [[-6, -210], [-34, -196], [-62, -182]], 16, { t0: .3, t1: .1 });"," line(c, [[x - 28, -256], [x, -266], [x + 28, -254]], 8, { t0: .3, t1: .3 });"," G(c, S([[x - 26, -256], [x, -272], [x + 26, -258], [x + 4, -254]]), ['#a49bc0', '#e6e0ec', '#ffffff'], { w: 5 });"," line(c, [[x - 12, -328], [x - 20, -336]], 4.5, { t0: 0 });"," line(c, [[x - 18, -238], [x, -246], [x + 18, -236]], 7);"," line(c, [[-44, -186], [-26, -178], [-6, -188]], 7);"," fill(c, blob(-18, -62, 7, 8), INK);"," line(c, [[-60, -201], [-44, -196], [-26, -202]], 6);"," G(c, S([[-266, -366], [-256, -394], [-230, -394], [-208, -368], [-236, -374]]), ['#4c5a50', '#7f8f6e', '#b3bd90'], { w: 5 });"," G(c, S([[-212, -342], [-202, -372], [-174, -374], [-150, -346], [-180, -352]]), ['#4c5a50', '#8d9a78', '#c4cc9e'], { w: 5 });"]:
    if a in f.t: f.t=f.t.replace(a,"")
    else: print('gone already:',a[:60])
f.save()
f=F('art-20-f-npcs.js')
for a in [" G(c, S([[x - 21, -166], [x - 16, -186], [x + 6, -188], [x + 20, -172], [x, -174]]), ['#a3403c', '#e2765a', '#ffb488'], { w: 5 });"," line(c, [[-62, -132], [-48, -136], [-32, -130]], 5.5, { col: '#ffb488' });"," line(c, [[m * 24, -402 - f * 1], [m * 40, -402 + f * 9], [m * 58, -404 - f * 2]], 7);"," line(c, [[-86, -210], [-68, -208], [-50, -212]], 8);"," line(c, [[-82, -292], [-66, -300], [-48, -302]], 6); line(c, [[20, -294], [6, -302], [-12, -302]], 6);"," fill(c, blob(-28, -274, 6, 6), INK);"," fill(c, blob(-13, -240, 9, 11, 10), '#ffd98a', .9);"," fill(c, blob(x - 3, -263, 6, 9), INK); fill(c, blob(x - 6, -271, 4, 4), '#ffffff');"," line(c, [[-38, -230], [-28, -236], [-18, -230]], 6);"," line(c, [[-28, -286], [-17, -279], [-6, -286]], 6);"]:
    if a in f.t: f.t=f.t.replace(a,"")
    else: print('gone already:',a[:60])
# the jester's stitched smile
i=f.t.index("line(c, [[-84, -88], [-56, -64], [-16, -62], [22, -90]], 8);"); j=f.t.index("} }",i); f.t=f.t[:i]+f.t[j+0:]
f.save()
f=F('art-20-b-props.js')
f.sub(" line(c, [[-26 + s * 44 - 20, -346], [-26 + s * 44, -332], [-26 + s * 44 + 20, -348]], 4, { col: '#e0d3d0', a: .7 }); } line(c, [[-40, -290], [-26, -284], [-12, -291]], 7);"," }")
f.sub(" for (const x of [-56, 38]) fill(c, blob(x, -46, 8, 5, 8), '#e4574f', .55); line(c, [[-16, -44], [-10, -39], [-4, -44]], 5);","").save()

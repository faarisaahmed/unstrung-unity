R='/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/'
def sw(f,a,b,new):
    s=open(R+f).read(); i=s.find(a)
    if i<0: print('MISSING',f,a); return
    j=s.index(b,i); s=s[:i]+new+s[j+len(b):]; open(R+f,'w').write(s)
g='art-40-gnarlknot.js'
sw(g,"ink(c, spline([[92, 96], [150, 92]","// brows","")
l='art-41-lintking.js'
sw(l,"const brow = (c, f = 1) => {","i + 30); };","const brow = () => {};   // plain faces: just the eyes")
sw(l,"const st1 = c => lock(c,","37, 4);","const st1 = () => {}, st2 = st1; void lock;")
sw(l,"const nose = c => {","9); };","const nose = () => {};")
sw(l,"fill(c, S([[x - 6, y - r * .78]","'#ffffff'); };","};")
sw(l,"fill(c, ell(x - 3, 63, 3.6, 8), '#180a14');",";","")
sw(l,"ink(c, spline([[38, 38], [66, 46]","{ col: FUR[3] });",""); sw(l,"ink(c, spline([[104, 56], [124, 44]","{ col: FUR[3] });","")
b='art-41-brinematron.js'
sw(b,", { scowl: x < 50 ? -.35 : .35 }"," }",""); sw(b,"ink(c, spline([[44, 70], [56, 66], [66, 71]]), 5);",";","")
m='art-41-mossmother.js'
sw(m,"K.line(c, [[44, 108], [70, 108]], 7);",";",""); sw(m,"K.line(c, [[90, 98], [124, 110]], 7);",";","")
sw(m,"fill(c, blob(x - 3, y, r * .42, r * .42, 8, .04), '#9dffdc');",";","fill(c, blob(x - 1, y, r * .5, r * .62, 8, .04), '#9dffdc');")
sw('art-30-1-plans.js',"if (o.mouth !== false) ink(c, L([[-w * .49, -h * .5]","t1: .2 });","")
a='art-31-j-unwoven.js'
sw(a,"const e = blob(-14, 0, 62, 64, 16, .015); paint(","'#ffffff');","fill(c, blob(-14, 0, 32, 47, 14, .01), '#fbecff');")
e='art-20-e-npcs.js'
sw(e,"fuzz(c, -192, -186, 44, 23,",";",""); sw(e,"fuzz(c, -74, -200, 48, 19,",";","")
sw('art-30-0-lib.js',"for (const [a, b] of [[-.62, .4], [-.12, .58], [.42, .48]]) ink(","t1: .8 });","")

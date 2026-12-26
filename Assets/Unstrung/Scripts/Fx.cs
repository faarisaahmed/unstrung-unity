using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// All transient effects. One pooled ParticleSystem per kind, fed through Emit; positions are sim pixels.
    public class Fx
    {
        readonly Transform root; readonly ParticleSystem fluff, bits, spark, dust, motes, air;
        class Mark { public Transform t; public Material m; public float life, max; public System.Action<Mark, float> tick; }
        readonly List<Mark> live = new List<Mark>(); readonly Stack<Mark> pool = new Stack<Mark>();

        public Fx(Transform parent)
        {
            root = Kit.Node("fx", parent);
            fluff = Sys("fluff", 5, false, 2.4f, .9f); bits = Sys("bits", 6, false, 9, 1.2f); spark = Sys("spark", 0, true, 0, 2.2f, true); dust = Sys("dust", 0, false, -.4f, 2.5f);
            motes = Sys("motes", 0, true, 0, 0); var no = motes.noise; no.enabled = true; no.strength = .35f; no.frequency = .3f; air = Sys("air", 0, true, 0, 0);
        }
        ParticleSystem Sys(string name, float shape, bool add, float gravity, float drag, bool stretch = false)
        {
            var g = Kit.Node(name, root).gameObject; var p = g.AddComponent<ParticleSystem>(); var m = p.main; m.playOnAwake = false; m.loop = false; m.maxParticles = 700; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity / 9.81f * 3; m.startSpeed = 0;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .6f), new Keyframe(.15f, 1), new Keyframe(1, name == "dust" ? 1.5f : 0)));
            var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, name is "motes" or "air" ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) } : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .5f), new GradientAlphaKey(0, 1) }); c.color = gr;
            if (drag > 0) { var l = p.limitVelocityOverLifetime; l.enabled = true; l.limit = 100; l.drag = drag; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false; }
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sortingOrder = Art.FxO + (add ? 1 : 0); string art = name == "fluff" || name == "dust" ? "fx/puff0" : name == "bits" ? "fx/bit0" : name == "spark" ? "fx/spark" : "fx/mote"; r.sharedMaterial = new Material(Art.Unlit) { mainTexture = Art.Tex(art) }; if (name == "spark") { r.velocityScale = 0; } if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .02f; r.lengthScale = 3.2f; }
            p.Play(); return p;
        }
        void Emit(ParticleSystem s, float x, float y, Color c, float speed, float ang, float spread, float size, float life, float z)
        {
            float a = ang + U.Rand(-.5f, .5f) * spread, v = speed / U.T * U.Rand(.35f, 1.15f);
            s.Emit(new ParticleSystem.EmitParams { position = U.W(x, y, z), velocity = new Vector3(Mathf.Cos(a) * v, -Mathf.Sin(a) * v, 0), startColor = s == fluff || s == dust ? Color.Lerp(Color.white, c.A(1), .3f) : c, startSize = size * (s == bits ? 1.9f : 1) * U.Rand(.6f, 1.35f), startLifetime = life * U.Rand(.6f, 1.25f), rotation = U.Rand(0, 360), angularVelocity = U.Rand(-260, 260), applyShapeToPosition = false }, 1);
        }
        /// What hangs in the air of each kingdom: rain on the town, snow in the shrine, pages in the archive.
        class Weather { public string art = "fx/mote", hex; public float rate, vx0, vx1, vy0, vy1, s0, s1, life = 5, a = .7f, glow = 1, wob = .35f, streak; public bool behind, outdoors; }
        static readonly Dictionary<string, Weather> weathers = new Dictionary<string, Weather>
        {
            ["town"] = new Weather { art = "fx/spark", hex = "#C4DCF0", rate = 260, vx0 = -2.4f, vx1 = -1.8f, vy0 = -26, vy1 = -20, s0 = .05f, s1 = .09f, life = .9f, a = .8f, wob = 0, streak = 14, behind = true, outdoors = true },
            ["hollows"] = new Weather { hex = "#A8F5CC", rate = 9, vx0 = -.2f, vx1 = .2f, vy0 = .1f, vy1 = .45f, s0 = .06f, s1 = .17f, glow = 1.5f, wob = .5f },
            ["gardens"] = new Weather { hex = "#F2F29A", rate = 9, vx0 = .2f, vx1 = .6f, vy0 = -.25f, vy1 = .12f, s0 = .06f, s1 = .17f, glow = 1.4f, wob = .6f },
            ["catacombs"] = new Weather { hex = "#FFA64A", rate = 7, vx0 = -.3f, vx1 = .3f, vy0 = .5f, vy1 = 1.6f, s0 = .05f, s1 = .11f, life = 3.5f, glow = 2.4f, wob = .7f },
            ["hushwood"] = new Weather { hex = "#DDB6FF", rate = 12, vx0 = -.2f, vx1 = .2f, vy0 = .1f, vy1 = .4f, s0 = .06f, s1 = .19f, glow = 1.6f, wob = .5f },
            ["bastion"] = new Weather { hex = "#FFB05A", rate = 9, vx0 = -.6f, vx1 = .6f, vy0 = -1, vy1 = 1.1f, s0 = .04f, s1 = .09f, life = 1.3f, glow = 2.6f, wob = .8f },
            ["cistern"] = new Weather { art = "fx/bubble", hex = "#A9DCF5", rate = 5, vx0 = -.1f, vx1 = .1f, vy0 = .5f, vy1 = 1.25f, s0 = .1f, s1 = .3f, life = 6, a = .5f, wob = .3f },
            ["kilns"] = new Weather { hex = "#FF7A32", rate = 13, vx0 = -.3f, vx1 = .4f, vy0 = .7f, vy1 = 2.1f, s0 = .05f, s1 = .12f, life = 4, glow = 2.6f, wob = .8f },
            ["mirror"] = new Weather { hex = "#FFD8F4", rate = 16, vx0 = -.2f, vx1 = .2f, vy0 = -.2f, vy1 = .2f, s0 = .04f, s1 = .12f, life = 2.2f, glow = 2, wob = .2f },
            ["bellfry"] = new Weather { art = "fx/spark", hex = "#FFF3DA", rate = 13, vx0 = -9, vx1 = -5.5f, vy0 = -.3f, vy1 = .3f, s0 = .045f, s1 = .08f, life = 2.6f, a = .8f, wob = .3f, streak = 26 },
            ["archive"] = new Weather { art = "fx/page", hex = "#CDBE98", rate = 2, vx0 = -.35f, vx1 = .35f, vy0 = -.65f, vy1 = -.2f, s0 = .28f, s1 = .5f, life = 9, a = .75f, wob = .5f, behind = true },
            ["warrens"] = new Weather { hex = "#D6F060", rate = 7, vx0 = -.2f, vx1 = .2f, vy0 = .1f, vy1 = .4f, s0 = .05f, s1 = .15f, glow = 1.4f, wob = .5f },
            ["frost"] = new Weather { hex = "#F4FFFF", rate = 30, vx0 = -.6f, vx1 = .1f, vy0 = -1.7f, vy1 = -.7f, s0 = .12f, s1 = .34f, life = 8, a = 1, wob = .4f },
            ["loom"] = new Weather { art = "fx/bit0", hex = "#F0E4DC", rate = 4, vx0 = -.25f, vx1 = .25f, vy0 = -.35f, vy1 = .1f, s0 = .12f, s1 = .24f, life = 7, a = .5f, wob = .5f },
            ["cradle"] = new Weather { hex = "#F6F4FF", rate = 16, vx0 = -.2f, vx1 = .2f, vy0 = -.2f, vy1 = .25f, s0 = .04f, s1 = .13f, life = 2.6f, glow = 2.2f, wob = .2f },
            ["unwoven"] = new Weather { hex = "#B45CFF", rate = 7, vx0 = -.15f, vx1 = .15f, vy0 = .2f, vy1 = .65f, s0 = .08f, s1 = .22f, glow = 1.6f, wob = .5f },
            ["dunes"] = new Weather { art = "fx/bit1", hex = "#EBD9A8", rate = 6, vx0 = -1.6f, vx1 = -.5f, vy0 = -.3f, vy1 = .15f, s0 = .1f, s1 = .22f, life = 7, a = .55f, wob = .6f },
            ["echoes"] = new Weather { hex = "#FFE6A8", rate = 12, vx0 = -.15f, vx1 = .15f, vy0 = -.2f, vy1 = .2f, s0 = .04f, s1 = .11f, life = 2.8f, glow = 2, wob = .2f },
        };
        Weather sky; float airT;
        /// Change the weather for a new room. Rain stays outside.
        public void Air(string look, bool outdoors)
        {
            weathers.TryGetValue(look, out sky); if (sky != null && sky.outdoors && !outdoors) sky = null; air.Clear(); airT = 0; if (sky == null) return;
            var r = air.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial.mainTexture = Art.Tex(sky.art); r.sortingOrder = sky.behind ? Art.Back + 1 : Art.FxO; r.renderMode = sky.streak > 0 ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard; r.velocityScale = 0; r.lengthScale = Mathf.Max(1, sky.streak);
            var n = air.noise; n.enabled = sky.wob > 0; n.strength = sky.wob; n.frequency = .3f; ColorUtility.TryParseHtmlString(sky.hex, out airC); airC = airC.X(sky.glow);
        }
        Color airC;
        void Blow(Vector3 cam, float dt)
        {
            if (sky == null) return; airT += dt * sky.rate; while (airT > 1)
            {
                airT--; float life = sky.life * U.Rand(.7f, 1.3f), vx = U.Rand(sky.vx0, sky.vx1), vy = U.Rand(sky.vy0, sky.vy1); bool spin = sky.streak == 0 && sky.art != "fx/bubble";
                air.Emit(new ParticleSystem.EmitParams { position = new Vector3(cam.x + U.Rand(-19, 19) - vx * life * .4f, cam.y + U.Rand(-11, 11) - vy * life * .4f, 0), velocity = new Vector3(vx, vy, 0), startColor = airC.A(sky.a * U.Rand(.45f, 1)), startSize = U.Rand(sky.s0, sky.s1), startLifetime = life, rotation = spin ? U.Rand(0, 360) : 0, angularVelocity = spin ? U.Rand(-50, 50) : 0 }, 1);
            }
        }

        const float TAU = Mathf.PI * 2;
        /// Angles are in sim space (y down): -PI/2 is up.
        public void Fluff(float x, float y, int n, Color c, float speed = 170, float ang = -1.57f, float spread = TAU, float size = .3f, float life = .8f) { while (n-- > 0) Emit(fluff, x, y, c, speed, ang, spread, size, life, U.Rand(-.5f, .2f)); }
        public void Bits(float x, float y, int n, Color c, float speed = 280, float ang = -1.57f, float spread = TAU, float size = .22f, float life = .7f) { while (n-- > 0) Emit(bits, x, y, c, speed, ang, spread, size, life, U.Rand(-.5f, .2f)); }
        public void Spark(float x, float y, int n, Color c, float speed = 420, float ang = 0, float spread = TAU, float size = .13f, float life = .28f) { while (n-- > 0) Emit(spark, x, y, c.X(2.2f), speed, ang, spread, size, life, -.4f); }
        public void Dust(float x, float y, int n, Color c, float speed = 70, float ang = -1.57f, float spread = 2.6f, float size = .5f, float life = .55f) { while (n-- > 0) Emit(dust, x, y, c.A(.35f), speed, ang, spread, size, life, U.Rand(-.3f, .4f)); }

        float moteT;
        public void Motes(Vector3 cam, Color c, float dt)
        {
            Blow(cam, dt); moteT += dt * (sky == null ? 16 : 5); while (moteT > 1) { moteT--; motes.Emit(new ParticleSystem.EmitParams { position = cam + new Vector3(U.Rand(-17, 17), U.Rand(-9, 9), 0) + Vector3.forward * -cam.z, velocity = new Vector3(U.Rand(-.2f, .3f), U.Rand(-.22f, .05f), 0), startColor = c.A(U.Rand(.25f, .8f)), startSize = U.Rand(.05f, .15f), startLifetime = U.Rand(3, 7) }, 1); }
        }

        Mark Get(float shape, Color c, float life, bool add, int ztest = 4)
        {
            var k = pool.Count > 0 ? pool.Pop() : new Mark { m = Kit.NewGlow(Color.white, 0) }; if (!k.t) k.t = Art.Mesh(root, Kit.Quad, k.m, Art.FxO, "mark").transform;
            k.t.gameObject.SetActive(true); k.t.localRotation = Quaternion.identity; k.m.SetFloat("_Shape", shape); k.m.SetColor("_Color", c); k.m.SetFloat("_Fill", 0); if (shape == 2) k.m.SetVector("_Size", new Vector4(.16f, 0)); k.m.SetFloat("_Dst", add ? 1 : 10); k.m.SetFloat("_ZTest", ztest); k.life = k.max = life; live.Add(k); return k;
        }
        /// A ring keeps the same pen width however big it grows.
        static void Hoop(Mark q, float size) { q.t.localScale = Vector3.one * size; q.m.SetVector("_Size", new Vector4(Mathf.Clamp(.62f / Mathf.Max(.1f, size), .03f, .16f), 0)); }
        public void Ring(float x, float y, float r0, float r1, float life, Color c)
        {
            var k = Get(2, c, life, true, 8); k.t.position = U.W(x, y, -.7f);
            k.tick = (q, f) => { Hoop(q, Mathf.Lerp(r0, r1, 1 - Mathf.Pow(1 - f, 3)) / U.T * 2); q.m.SetColor("_Color", c.A(c.a * .4f * (1 - f))); };
        }
        /// Impact: an inked star that snaps open and is gone, never a glow that hides what was hit.
        public void Pop(float x, float y, float size, Color c, float life = .12f)
        {
            var r = Art.Put(root, "fx/hit", Art.FxO + 1, U.W(x, y), .1f, U.Rand(0, 360), false); drawn.Add(new Drawn { r = r, life = Mathf.Max(life, .1f), star = size / U.T / 2.8f });
        }
        /// The end of something great: every thread it was made of lets go at once, flies out in long curls and sinks away.
        public void Unravel(float x, float y, Color c)
        {
            Ring(x, y, 20, 520, 1.1f, Palette.Bone); Ring(x, y, 10, 300, .8f, c); var halo = Get(0, c, 1.5f, true, 8); halo.t.position = U.W(x, y, -.74f); halo.tick = (q, f) => { q.t.localScale = Vector3.one * Mathf.Lerp(4, 24, 1 - Mathf.Pow(1 - f, 3)); q.m.SetColor("_Color", c.A(.5f * (1 - f) * (1 - f))); };
            for (int i = 0; i < 30; i++)
            {
                var col = i % 3 == 0 ? Color.white : i % 3 == 1 ? Color.Lerp(c, Palette.Bone, .5f) : Color.Lerp(Palette.Red, Color.white, .1f); var l = Art.Thread(root, .1f, Art.FxO + 1); if (!strand) strand = new Material(Art.Unlit) { mainTexture = Art.Tex("thread/white") }; l.sharedMaterial = strand; l.widthMultiplier = U.Rand(.09f, .2f); l.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.5f, .8f), new Keyframe(.85f, 1), new Keyframe(1, .15f)); l.positionCount = 30; float a = (i + U.Rand(-.4f, .4f)) / 30 * TAU;
                curls.Add(new Curl { l = l, c = col, at = U.W(x, y), a = a, bend = U.Rand(-2.6f, 2.6f), far = U.Rand(5, 15), len = U.Rand(.4f, .75f), life = U.Rand(1.2f, 2.4f), wave = U.Rand(0, 6) });
            }
            Spark(x, y, 40, c, 620, 0, TAU, .14f, .9f); Fluff(x, y, 18, Palette.Cotton, 300, 0, TAU, .3f, 1.3f);
        }
        /// A Coat torn off: one whole layer of yarn, let go of in long loops.
        public void Peel(float x, float y, int dir)
        {
            for (int i = 0; i < 4; i++) { var l = Art.Thread(root, .1f, Art.FxO + 1); l.widthMultiplier = U.Rand(.11f, .17f); l.widthCurve = new AnimationCurve(new Keyframe(0, .2f), new Keyframe(.5f, 1), new Keyframe(1, .3f)); l.positionCount = 30; curls.Add(new Curl { l = l, c = Color.white, at = U.W(x, y), a = (dir > 0 ? .5f : Mathf.PI - .5f) + U.Rand(-.6f, .6f), bend = U.Rand(2.4f, 4.6f) * (i % 2 == 0 ? 1 : -1), far = U.Rand(2, 4.2f), len = U.Rand(.6f, .85f), life = U.Rand(.8f, 1.3f), wave = U.Rand(0, 6) }); }
        }
        static Material strand; class Curl { public LineRenderer l; public Color c; public Vector3 at; public float a, bend, far, len, life, t, wave; } readonly List<Curl> curls = new List<Curl>();
        static void Tick(Curl k, float dt)
        {
            k.t += dt; float f = k.t / k.life, head = 1 - Mathf.Pow(1 - Mathf.Clamp01(f), 7), tail = Mathf.Max(0, head - k.len * (1 - f * .6f)); if (!k.l) return;
            for (int i = 0; i < 30; i++) { float u = Mathf.Lerp(tail, head, i / 29f), a = k.a + k.bend * u * u + Mathf.Sin(u * 9 + k.wave + k.t * 2) * .13f, r = u * k.far; k.l.SetPosition(i, k.at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r - f * f * 2.6f * (.4f + u), 0)); }
            k.l.startColor = k.c.A(0); k.l.endColor = k.c.A(Mathf.Clamp01((1 - f) * 2.2f));
        }
        class Drawn { public SpriteRenderer r; public float t, life, star; } readonly List<Drawn> drawn = new List<Drawn>();
        /// Four drawings of a slash, held on twos like a drawn animation. Angle in sim space; size in pixels.
        public void Slash(float x, float y, float ang, float size, Color c, float life = .16f, bool flip = false)
        {
            var r = Art.Put(root, "fx/slash0", Art.FxO + 2, U.W(x - Mathf.Cos(ang) * size * .4f, y - Mathf.Sin(ang) * size * .4f), size / 92, 0, false); bool left = Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, 180)) < 60; r.transform.localRotation = Quaternion.Euler(0, 0, left ? 0 : -ang * Mathf.Rad2Deg); r.flipX = left; r.flipY = flip; r.color = Color.Lerp(Color.white, c.A(1), .5f); var d = new Drawn { r = r, life = life }; drawn.Add(d); Tick(d, 0);
        }
        void Tick(Drawn d, float dt) { d.t += dt; float f = d.t / d.life; if (d.star > 0) { float k = f < .35f ? Mathf.Lerp(.55f, 1, f / .35f) : 1; d.r.transform.localScale = new Vector3(d.star * k, d.star * k * (f < .35f ? 1 : Mathf.Lerp(1, .12f, (f - .35f) / .65f)), 1); return; } d.r.sprite = Art.Get("fx/slash" + Mathf.Clamp((int)(f * 4), 0, 3)); }

        /// The original's burst: shape "shard" flies and falls, "streak" and glowing ones spark, the rest is fluff.
        public void Burst(float x, float y, int n, Color c, float speed = 200, float size = 3, float life = .5f, string shape = "", bool glow = false, float angle = -1.57f, float spread = TAU)
        { if (glow || shape == "streak") Spark(x, y, n, c, speed * 1.3f, angle, spread, size * .035f, life * .7f); else if (shape == "shard") Bits(x, y, n, c, speed, angle, spread, size * .055f, life); else Fluff(x, y, n, c, speed, angle, spread, size * .08f, life); }

        /// A cut-out piece of a puppet, tumbling away.
        class Scrap_ { public Transform t; public SpriteRenderer r; public Vector2 v; public float spin, life; } readonly List<Scrap_> scraps = new List<Scrap_>();
        public void Scrap(SpriteRenderer from, float push)
        {
            var t = Kit.Node("scrap", root, from.transform.position); t.rotation = from.transform.rotation; t.localScale = from.transform.lossyScale; var r = t.gameObject.AddComponent<SpriteRenderer>(); r.sprite = from.sprite; r.color = from.color; r.flipX = from.flipX; r.flipY = from.flipY; r.sharedMaterial = Art.Lit; r.sortingOrder = Art.Actor + 6; scraps.Add(new Scrap_ { t = t, r = r, v = new Vector2(push * U.Rand(1.5f, 5) + U.Rand(-3, 3), U.Rand(3, 9)), spin = U.Rand(-400, 400), life = U.Rand(1.6f, 2.8f) });
        }

        /// Pieces have weight: they clatter down, bounce, roll and lie where they stop.
        static void Fall(Scrap_ k, float dt)
        {
            var room = Game.I.room; Vector3 p = k.t.position, q = p; float r = Mathf.Clamp(k.r.bounds.extents.y * .6f, .06f, .4f); bool In(Vector3 a) => room.Blocked(a.x * U.T - 2, (-a.y + r) * U.T - 4, 4, 4) || room.SlopeSurface(a.x * U.T, (-a.y + r) * U.T - 12, (-a.y + r) * U.T) != null;
            q.x += k.v.x * dt; if (In(q) && !In(p)) { q.x = p.x; k.v.x *= -.45f; k.spin *= -.6f; } float y = q.y; q.y += k.v.y * dt; if (In(q)) { q.y = y; if (k.v.y < -2.2f) { k.v.y *= -.36f; k.v.x *= .7f; k.spin = -k.v.x * 80; } else { k.v.y = 0; k.v.x *= 1 - 7 * dt; k.spin = -k.v.x * 60; } } k.t.position = q;
        }

        /// A word or two that floats up and fades.
        class Word { public TextMesh m; public float t; } readonly List<Word> words = new List<Word>(); static Font font;
        public void Text(float x, float y, string s, Color c, float size = 14)
        {
            if (!font) font = Resources.Load<Font>("Fonts/IMFeENrm28P"); var t = Kit.Node("word", root, U.W(x, y)); var m = t.gameObject.AddComponent<TextMesh>(); m.font = font; m.text = s; m.fontSize = 64; m.characterSize = size * .0085f; m.anchor = TextAnchor.MiddleCenter; m.color = c; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = Art.Front; words.Add(new Word { m = m });
        }

        /// A running-stitch telegraph: the dashes march and the box fills until the hit lands.
        public class Warning { public Box box; public float life, max; public bool dead; internal object mark; }
        public Warning Warn(Box b, float life, Color? col = null)
        {
            var w = new Warning { box = b, life = life, max = life }; var c = (col ?? Palette.Danger).X(1.5f); var k = Get(3, c, life + .06f, false, 8); w.mark = k;
            k.tick = (q, f) => { var o = w.box; q.t.position = U.W(o.cx, o.cy, -.75f); q.t.localScale = new Vector3(o.w, o.h, 1) / U.T; q.m.SetVector("_Size", new Vector4(o.w / U.T, o.h / U.T)); q.m.SetFloat("_Fill", Mathf.Clamp01(f)); q.m.SetColor("_Color", c.A(.9f)); if (w.dead) q.life = 0; };
            k.tick(k, 0); return w;
        }
        /// An aimed line, for lunges, beams and grapples. Moves if you change its ends.
        public class LineWarning { public Vector2 a, b; public float w; public bool dead; }
        public LineWarning WarnLine(float x1, float y1, float x2, float y2, float w, float life, Color c)
        {
            var o = new LineWarning { a = new Vector2(x1, y1), b = new Vector2(x2, y2), w = w }; var k = Get(3, c, life + .04f, false, 8); k.tick = (q, f) => { var d = o.b - o.a; var m = (o.a + o.b) / 2; q.t.position = U.W(m.x, m.y, -.75f); q.t.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); float t = Mathf.Max(8, o.w) * (.55f + .45f * f); q.t.localScale = new Vector3(d.magnitude, t, 1) / U.T; q.m.SetVector("_Size", new Vector4(d.magnitude / U.T, Mathf.Max(.5f, t / U.T))); q.m.SetFloat("_Fill", 1); q.m.SetColor("_Color", c.A(.35f + .6f * f)); if (o.dead) q.life = 0; }; k.tick(k, 0); return o;
        }
        public class CircleWarning { public float x, y, r; public bool dead; }
        public CircleWarning WarnCircle(float x, float y, float r, float life, Color c)
        {
            var o = new CircleWarning { x = x, y = y, r = r }; var rim = Get(2, c, life + .04f, false, 8); rim.tick = (q, f) => { q.t.position = U.W(o.x, o.y, -.75f); Hoop(q, o.r * 2.35f / U.T); q.m.SetColor("_Color", c.A(.35f + .5f * f)); if (o.dead) q.life = 0; }; rim.tick(rim, 0); var fill = Get(0, c, life + .04f, false, 8); fill.tick = (q, f) => { q.t.position = U.W(o.x, o.y, -.74f); q.t.localScale = Vector3.one * (o.r * 2.6f * (.25f + .75f * f) / U.T); q.m.SetColor("_Color", c.A(.45f * f)); if (o.dead) q.life = 0; }; fill.tick(fill, 0); return o;
        }
        public void Update(float dt)
        {
            for (int i = scraps.Count - 1; i >= 0; i--) { var k = scraps[i]; k.life -= dt; k.v.y -= 30 * dt; Fall(k, Mathf.Min(dt, .034f)); k.t.Rotate(0, 0, k.spin * dt); k.r.color = k.r.color.A(Mathf.Clamp01(k.life * 3)); if (k.life <= 0) { Kit.Kill(k.t.gameObject); scraps.RemoveAt(i); } }
            for (int i = words.Count - 1; i >= 0; i--) { var k = words[i]; k.t += dt; k.m.transform.position += Vector3.up * dt * .7f; k.m.color = k.m.color.A(Mathf.Clamp01((1.3f - k.t) * 2.5f)); if (k.t > 1.3f) { Kit.Kill(k.m.gameObject); words.RemoveAt(i); } }
            for (int i = curls.Count - 1; i >= 0; i--) { Tick(curls[i], dt); if (curls[i].t >= curls[i].life) { if (curls[i].l) Kit.Kill(curls[i].l.gameObject); curls.RemoveAt(i); } }
            for (int i = drawn.Count - 1; i >= 0; i--) { Tick(drawn[i], dt); if (drawn[i].t >= drawn[i].life) { Kit.Kill(drawn[i].r.gameObject); drawn.RemoveAt(i); } }
            for (int i = live.Count - 1; i >= 0; i--) { var k = live[i]; k.life -= dt; if (k.life > 0) k.tick(k, 1 - k.life / k.max); if (k.life <= 0) { k.t.gameObject.SetActive(false); live.RemoveAt(i); pool.Push(k); } }
        }
        public void Clear() { foreach (var k in scraps) Kit.Kill(k.t.gameObject); scraps.Clear(); foreach (var k in words) Kit.Kill(k.m.gameObject); words.Clear(); foreach (var d in drawn) Kit.Kill(d.r.gameObject); drawn.Clear(); foreach (var k in curls) if (k.l) Kit.Kill(k.l.gameObject); curls.Clear(); foreach (var k in live) { k.t.gameObject.SetActive(false); pool.Push(k); } live.Clear(); foreach (var p in new[] { fluff, bits, spark, dust, motes, air }) p.Clear(); }
        public int Live => live.Count; public void Simulate(float dt) { foreach (var p in new[] { fluff, bits, spark, dust, motes, air }) p.Simulate(dt, true, false, false); }
        public void Resume() { foreach (var p in new[] { fluff, bits, spark, dust, motes, air }) p.Play(); }
    }
}

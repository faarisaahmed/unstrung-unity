using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    public partial class Bead
    {
        readonly Game g; public readonly BeadMotor m = new BeadMotor(); Save S => g.save; Stats K => g.stats;
        public float cx => m.b.cx; public float cy => m.b.cy; public Box Hurtbox => new Box(m.b.x + 4, m.b.y + 4, m.b.w - 8, m.b.h - 8);
        public bool dead; bool locked => g.Locked; public float invuln, stun; float knock, hurtT = -9; Vector2 prev; public Vector2 safe; float safeT;
        // attack
        public int swing, combo; public Vector2Int dir; public bool finisher; float atkT = -1, atkCd, atkBuf, comboT; bool terrainHit; public float Bonk => Mathf.Round(K.damage * (K["desperate"] && S.hp == 1 ? 1.75f : 1)); public float Dmg => Bonk * (finisher ? 1.7f : 1);
        // focus: hold it rolling to mend, tap it to let the thread fly
        float spinAcc, buffT, focusT, spellCd, chargeT, sinceDash = 9, shieldCd, regenT, orbitA; public bool buffing, winding; public string blocked = ""; float ghostT; readonly List<Transform> orbit = new List<Transform>(); readonly object[] orbitId = { new object(), new object(), new object() };

        // ---- looks: painted parts, jointed in code
        readonly Transform root, squash, turn, face, curl, tipKnot; readonly Transform[] eyes = new Transform[2]; float curlA, curlV, wide = 1, spinV, turnT; int faceSide = 1; readonly SpriteRenderer[] lids = new SpriteRenderer[2]; readonly SpriteRenderer[] parts; readonly LineRenderer tail; readonly List<LineRenderer> chute = new List<LineRenderer>(); readonly SpriteRenderer shell; float size = 1, chuteK; readonly UnityEngine.Rendering.Universal.Light2D glow;
        const int N = 13; readonly Vector3[] rope = new Vector3[N], ropeV = new Vector3[N]; float sx = 1, sy = 1, vsx, vsy, spin, blinkT = 2, flash; const float R = .43f;
        // the swing: the loose end itself, thrown round and cracked
        const float SwingT = .27f; const int WN = 24, SM = 20; readonly Vector3[] whip = new Vector3[WN]; readonly Mesh smear = new Mesh(); readonly MeshRenderer smearR; readonly Vector3[] smV = new Vector3[SM * WN]; readonly Color[] smC = new Color[SM * WN]; float sweep = 1; bool wasSwinging, jab;

        public Bead(Game g, Transform parent)
        {
            this.g = g; m.On += Event; root = Kit.Node("bead", parent); squash = Kit.Node("squash", root); int o = Art.Hero; var mid = Vector2.up * R;
            turn = Art.Put(squash, "bead/wound", o, mid).transform; Art.Put(squash, "bead/shade", o + 1, mid); face = Kit.Node("face", squash, mid); for (int i = 0; i < 2; i++) { eyes[i] = Art.Put(face, "bead/eye", o + 2).transform; lids[i] = Art.Put(face, "bead/lid", o + 4); } curl = Art.Put(face, "bead/curl", o - 1, new Vector2(0, R * .9f)).transform;
            parts = squash.GetComponentsInChildren<SpriteRenderer>(); tail = Art.Thread(parent, .094f, o - 2); tail.positionCount = N; for (int i = 0; i < 4; i++) { chute.Add(Art.Thread(parent, .05f, o - 2)); chute[i].enabled = false; } shell = Art.Put(root, "fx/soft", o + 6, Vector2.up * R, 1.5f, 0, false); shell.color = Color.clear; tipKnot = Art.Put(parent, "thread/knot", o - 1).transform; glow = Art.Lamp(root, Palette.Candle.To(Color.white, .5f), .5f, 4.2f, Vector2.up * R);
            var tri = new List<int>(); for (int k = 0; k < SM - 1; k++) for (int i = 0; i < WN - 1; i++) { int q = k * WN + i; tri.AddRange(new[] { q, q + 1, q + WN, q + 1, q + WN + 1, q + WN }); } smear.MarkDynamic(); smear.vertices = smV; smear.colors = smC; var uv = new Vector2[SM * WN]; for (int q = 0; q < uv.Length; q++) uv[q] = new Vector2(q / WN / (SM - 1f), (q % WN) / (WN - 1f)); smear.uv = uv; smear.triangles = tri.ToArray(); smearR = Art.Mesh(parent, smear, new Material(Art.Unlit) { mainTexture = Art.Tex("fx/smear") }, o - 3, "smear"); smearR.enabled = false;
        }

        public void Place(float x, float y) { Unpin(); m.Place(x, y); prev = safe = new Vector2(x, y); atkT = -1; for (int i = 0; i < N; i++) { rope[i] = U.W(cx - m.facing * (12 + i * 2), m.b.y + 12); ropeV[i] = Vector3.zero; } }
        public void Impulse(float x, float y) { vsx += (x - 1) * 22; vsy += (y - 1) * 22; sx = Mathf.Lerp(sx, x, .6f); sy = Mathf.Lerp(sy, y, .6f); }

        void Event(string e, float v)
        {
            float fx = cx, fy = m.b.y + m.b.h; var dustc = g.look.top;
            switch (e)
            {
                case "jump": g.snd.Play("jump"); Impulse(.74f, 1.32f); g.fx.Dust(fx, fy, 4, dustc); break;
                case "launch": g.snd.Play("jump", 1.3f, .8f); g.snd.Play("whip", .4f); Impulse(.7f, 1.4f); g.fx.Dust(fx, fy, 9, dustc, 160); g.fx.Ring(fx, fy, 4, 40, .3f, Palette.Moon); break;
                case "land": if (v > 235) { float k = Mathf.Min(1, v / 740); Impulse(1 + .5f * k, 1 - .42f * k); g.snd.Play("land", .5f + k); g.fx.Dust(fx, fy, 3 + (int)(8 * k), dustc, 60 + 90 * k); if (v > 700) { g.cam.AddTrauma(.18f); g.cam.Kick(0, 2.5f); } } break;
                case "dash": g.snd.Play("dash"); Impulse(1.45f, .72f); g.cam.Kick(v * 1.6f, 0); g.fx.Ring(fx - v * 12, cy, 6, 30, .22f, Palette.Felt); g.fx.Dust(fx - v * 10, fy, 6, dustc, 150, v > 0 ? Mathf.PI : 0, 1); break;
                case "tuck": g.snd.Play("rustle", .5f, 1.4f); Impulse(1.12f, .86f); break;
                case "wall": g.snd.Play("land"); g.cam.AddTrauma(.2f); Impulse(.7f, 1.2f); break;
                case "walljump": g.snd.Play("jump"); Impulse(1.25f, .8f); g.fx.Dust(fx - v * 12, cy, 5, dustc, 120); break; case "cling": Impulse(.8f, 1.12f); break;
                case "hop": g.snd.Play("dbljump"); Impulse(.7f, 1.35f); g.fx.Ring(fx, fy, 4, 32, .3f, Palette.Moon); g.fx.Fluff(fx, fy, 6, Palette.Moon, 120, 1.57f, 1.6f, .25f, .5f); break;
                case "swim": g.snd.Play("swim"); Impulse(.86f, 1.18f); g.fx.Fluff(fx, fy, 3, Palette.Moon, 80, 1.57f, 1.5f, .16f, .5f); break;
                case "poundStart": g.snd.Play("poundStart"); Impulse(.7f, 1.3f); break; case "pound": g.snd.Play("pound"); g.cam.AddTrauma(.45f); g.cam.Kick(0, 5); Impulse(1.55f, .55f); g.fx.Dust(fx, fy, 16, dustc, 280); g.fx.Bits(fx, fy, 8, dustc, 300); g.fx.Ring(fx, fy, 8, 90, .3f, Palette.Bone); g.Pounded(fx, fy); break;
                case "charge": g.snd.Play("cometCharge"); break; case "comet": g.snd.Play("comet"); g.cam.AddTrauma(.25f); g.cam.Kick(v * 4, 0); Impulse(1.5f, .65f); g.fx.Ring(fx, cy, 8, 80, .3f, Palette.Red); break; case "cometHit": g.snd.Play("bonkWall"); g.cam.AddTrauma(.4f); g.fx.Dust(fx + m.facing * 12, cy, 10, dustc, 220); Impulse(.6f, 1.4f); break;
                case "hook": g.snd.Play("hook"); break; case "hang": g.snd.Play("hang"); Impulse(.86f, 1.18f); spinV -= v * .8f; break; case "thud": g.snd.Play("land", .8f); Impulse(.78f, 1.16f); g.fx.Dust(cx + (m.vx > 0 ? 12 : -12), cy, 4, dustc, 90); break; case "magnet": g.snd.Play("magnet"); g.fx.Spark(cx, cy, 8, Palette.Gold, 200); Impulse(1.2f, .8f); break;
                case "shrink": g.snd.Play("shrink"); g.fx.Ring(cx, cy, 30, 5, .25f, Palette.Bone); break; case "grow": g.snd.Play("grow"); g.fx.Ring(cx, cy, 5, 34, .25f, Palette.Bone); Impulse(1.3f, 1.3f); break;
            }
        }

        // ================================================================= simulation
        public void Refresh()
        {
            var a = S.abilities; var c = m.can; c.sap = a.Has("sap"); c.dash = a.Has("dash"); c.glide = a.Has("glide"); c.magnet = a.Has("magnet"); c.shell = a.Has("shell"); c.pound = a.Has("pound"); c.comet = a.Has("comet"); c.dbljump = a.Has("dbljump"); c.shrink = a.Has("shrink"); c.hook = a.Has("hook"); c.dashCd = K["dashmaster"] ? .55f : 1; c.glideMul = K["feather"] ? .7f : 1; c.hookMul = K["longline"] ? 1.5f : 1; c.pogo = K["bouncy"] ? 1.2f : 1;
            while (orbit.Count < 3) { var t = Art.Put(root.parent, "bead/wound", Art.Hero + 7, default, .26f).transform; t.gameObject.SetActive(false); orbit.Add(t); } foreach (var t in orbit) t.gameObject.SetActive(K["orbitals"] && !dead);
        }
        bool Full => S.hp >= S.maxHp;
        public void Step(float dt)
        {
            clock += dt; prev = new Vector2(m.b.x, m.b.y); invuln -= dt; stun -= dt; atkCd -= dt; atkBuf -= dt; comboT -= dt; spellCd -= dt; shieldCd -= dt; if (atkT >= 0) { atkT += dt; if (atkT > SwingT) atkT = -1; } if (dead) return; if (Stitching(dt)) { GameInput.Take(GameInput.B.Stitch); return; }
            m.can.speed = K.speedMul * (K["wanderer"] && Full ? 1.08f : 1) * (auto != 0 ? Mathf.Abs(auto) : 1); bool can = !locked && stun <= 0; var i = new MoveInput(); sinceDash = m.dashing ? 0 : sinceDash + dt; blocked = "";
            if (can)
            {
                i.x = GameInput.X; i.y = GameInput.Y; i.jump = GameInput.Held(GameInput.B.Jump); i.jumpP = GameInput.Take(GameInput.B.Jump); i.dash = GameInput.Held(GameInput.B.Dash); i.dashP = GameInput.Take(GameInput.B.Dash); i.abilityP = GameInput.Take(GameInput.B.Ability); if (GameInput.Take(GameInput.B.Stitch)) { Backstitch(); if (reeling) return; } if (GameInput.Take(GameInput.B.Attack)) atkBuf = .14f; Focus(dt, i); Techniques(dt, i);
            }
            else { buffing = false; focusT = 0; chargeT = 0; if (locked) { GameInput.Take(GameInput.B.Jump); GameInput.Take(GameInput.B.Dash); GameInput.Take(GameInput.B.Ability); GameInput.Take(GameInput.B.Attack); GameInput.Take(GameInput.B.Stitch); } if (auto != 0) i.x = auto > 0 ? 1 : -1; }
            if (atkBuf > 0 && atkCd <= 0 && can && !buffing && (m.mode is BeadMotor.Mode.Normal or BeadMotor.Mode.Hang or BeadMotor.Mode.Magnet)) Swing(i);
            m.Step(i, g.room, dt); if (stun > 0 && knock != 0) m.vx = knock; else knock = 0; Wind(dt); Charms(dt);
            if (m.dashing && (ghostT -= dt) < 0) { ghostT = .02f; g.fx.Fluff(cx, cy, 1, Palette.Red.A(.55f), 10, 0, 6, .55f, .22f); } if (m.mode == BeadMotor.Mode.Comet && (ghostT -= dt) < 0) { ghostT = .012f; g.fx.Fluff(cx, cy, 1, Palette.Red, 60, m.vx > 0 ? Mathf.PI : 0, 1, .7f, .3f); g.fx.Spark(cx, cy, 1, Palette.Candle, 260, m.vx > 0 ? Mathf.PI : 0, .9f); }
            if (m.tucked && m.Ramming && (ghostT -= dt) < 0) { ghostT = .025f; g.fx.Spark(cx, cy + 10, 1, Palette.Candle, 120, m.vx > 0 ? Mathf.PI : 0, 1.2f); } if (m.mode == BeadMotor.Mode.Charge && U.Chance(60)) { float a = U.Rand(0, 6.28f); g.fx.Spark(cx + Mathf.Cos(a) * 50, cy + Mathf.Sin(a) * 50, 1, Palette.Red, 260, a + Mathf.PI, 0, .12f, .2f); }
            if (m.clinging && U.Chance(22)) g.fx.Dust(cx + m.wall * 12, cy, 1, g.look.dust, 30); if (atkT >= 0 && atkT < .1f && !terrainHit) Terrain(); Hazards();
            if (m.grounded && m.mode == BeadMotor.Mode.Normal && !m.inWater && (safeT += dt) > .12f && Mathf.Abs(m.vx) < 256 && SafeSpot()) { safe = new Vector2(m.b.x, m.b.y); safeT = 0; }
        }
        bool SafeSpot() { var near = new Box(m.b.x - 44, m.b.y - 30, m.b.w + 88, m.b.h + 54); foreach (char c in "^!GC") if (g.room.Has(near, c)) return false; return !g.FoeNear(cx, cy, 60) && g.room.Blocked(m.b.x, m.b.y + m.b.h + 1, m.b.w, 2); }
        void Hazards()
        {
            if (g.Busy) return; var b = new Box(m.b.x + 5, m.b.y + 6, m.b.w - 10, m.b.h - 7); bool hit = false; for (int ty = Mathf.FloorToInt(b.y / 32); ty <= Mathf.FloorToInt((b.y + b.h) / 32) && !hit; ty++) for (int tx = Mathf.FloorToInt(b.x / 32); tx <= Mathf.FloorToInt((b.x + b.w) / 32); tx++) if (g.room.At(tx, ty) == '^' && b.Hits(new Box(tx * 32 + 5, ty * 32 + 7, 22, 20))) { hit = true; break; }
            if (hit || !m.can.shell && g.room.Has(new Box(b.x, b.y + 6, b.w, b.h - 6), '!')) Hurt(1, cx, true);
        }

        bool Rolling => m.mode == BeadMotor.Mode.Normal && m.grounded && Mathf.Abs(m.vx) > BeadMotor.RunSpeed * .7f * m.can.speed || m.tucked;
        void Wind(float dt)
        {
            bool fast = Rolling || m.dashing || m.mode == BeadMotor.Mode.Comet; winding = fast && !buffing && S.spin < S.maxSpin; if (!winding) return; spinAcc += dt * K.rollGain * (m.tucked ? 1.7f : 1) * (m.mode == BeadMotor.Mode.Comet ? 2 : 1); if (spinAcc >= 1) { int n = (int)spinAcc; spinAcc -= n; S.spin = Mathf.Min(S.maxSpin, S.spin + n); }
        }
        void Focus(float dt, MoveInput i)
        {
            if (!GameInput.Held(GameInput.B.Focus)) { if (focusT > 0 && focusT <= .22f && !buffing) Cast(i); focusT = 0; buffing = false; return; }
            focusT += dt; bool roll = Rolling || K["airMend"] && m.mode == BeadMotor.Mode.Normal, able = roll && S.spin >= K.mendCost && !Full; if (focusT <= .22f) return;
            if (able)
            {
                if (!buffing) { buffing = true; buffT = 0; g.snd.Play("mendStart"); } buffT += dt; if (U.Chance(70)) { float a = U.Rand(0, 6.28f); g.fx.Spark(cx + Mathf.Cos(a) * 15, cy + Mathf.Sin(a) * 15, 1, Palette.Candle, 90, a, .5f, .1f); } if (buffT < K.mendTime) return;
                buffT = 0; S.spin -= K.mendCost; S.hp = Mathf.Min(S.maxHp, S.hp + K.mendAmount); S.flags["buffs"]++; g.hud.Coats(1); g.snd.Play("mend"); g.fx.Ring(cx, cy, 6, 60, .45f, Palette.Candle); g.fx.Pop(cx, cy, 90, Palette.Candle, .25f); Impulse(1.3f, .8f);
            }
            else if (buffing) { buffing = false; if (!Full && S.spin >= K.mendCost) { g.fx.Text(cx, cy - 28, "Keep rolling!", Palette.Candle); g.snd.Play("deny"); } } else if (!Full) blocked = S.spin < K.mendCost ? "spin" : "still";
        }
        void Cast(MoveInput i)
        {
            if (spellCd > 0) return; var a = S.abilities; string k = i.y < 0 && a.Has("howl") ? "howl" : i.y > 0 && a.Has("unravel") ? "unravel" : a.Has("shard") ? "shard" : a.Has("unravel") ? "unravel" : null; if (k == null) return; if (S.spin < K.spellCost) { g.snd.Play("deny"); return; } S.spin -= K.spellCost; spellCd = K["quickcast"] ? .12f : .35f; float mul = K.spellMul; Vector2 Here() => new Vector2(cx, cy);
            if (k == "shard") { bool up = a.Has("shardUp"); float[] an = K["tripleShard"] ? new[] { -.16f, 0, .16f } : new[] { 0f }; foreach (float q in an) g.Add(new Shot(g, cx + m.facing * 10, cy, Mathf.Cos(q) * m.facing * 820, Mathf.Sin(q) * 820, new Opt { friendly = true, dmg = (up ? 30 : 15) * mul * (an.Length > 1 ? .6f : 1), pierce = true, art = "shard", life = 1.2f, r = up ? 14 : 10, color = "#ffe9c0" })); m.vx -= m.facing * 120; Impulse(1.4f, .7f); g.cam.Kick(-m.facing * 2, 0); g.snd.Play("shard"); }
            else if (k == "howl") { g.Add(new Shot(g, cx, cy - 20, 0, 0, new Opt { friendly = true, dmg = 13 * mul, multi = 3, art = "howl", life = .45f, r = 0, boxW = 84, boxH = 175, boxY = -175, follow = () => new Vector2(cx, cy - 10) })); Impulse(.7f, 1.4f); g.cam.AddTrauma(.25f); g.snd.Play("howl"); }
            else { g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = 12 * mul, multi = 3, art = "unravel", life = .5f, r = 0, boxW = 185, boxH = 185, follow = Here })); Impulse(1.4f, 1.4f); g.cam.AddTrauma(.3f); g.snd.Play("unravel"); }
        }
        /// What the three Rollmasters teach.
        void Techniques(float dt, MoveInput i)
        {
            var q = S.techniques; Vector2 Here() => new Vector2(cx, cy); if (q.Has("rebound") && atkBuf > .12f && sinceDash < .22f && !m.dashing) { atkBuf = 0; sinceDash = 9; int f = m.facing; g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = Bonk * 2, art = "none", life = .18f, r = 0, boxW = 110, boxH = 44, boxX = f * 60, follow = Here })); g.fx.Slash(cx + f * 60, cy, f > 0 ? 0 : Mathf.PI, 120, Palette.Bone, .2f); m.vx = -f * 380; m.vy = -420; m.lockX = .12f; Impulse(1.3f, .8f); g.snd.Play("thrust"); return; }
            if ((q.Has("spin") || q.Has("cyclone")) && GameInput.Held(GameInput.B.Attack) && !buffing) { float was = chargeT; chargeT += dt; if (was <= .65f && chargeT > .65f) { g.snd.Play("cometCharge"); g.fx.Ring(cx, cy, 44, 8, .3f, Palette.Candle); } return; }
            if (chargeT > .65f) { if (q.Has("cyclone") && (i.y < 0 || !q.Has("spin"))) { g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = Bonk * 1.2f, multi = 4, art = "unravel", life = .55f, r = 0, boxW = 115, boxH = 115, boxY = -72, follow = Here })); m.Release(); m.vy = -640; m.grounded = false; g.snd.Play("howl"); g.cam.AddTrauma(.25f); } else { g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = Bonk * 2.5f, art = "unravel", life = .3f, r = 0, boxW = 145, boxH = 86, follow = Here })); g.snd.Play("slash"); g.cam.AddTrauma(.25f); } Impulse(1.35f, .8f); spinV += 1500; } chargeT = 0;
        }
        void Charms(float dt)
        {
            if (K["regen"]) { bool still = m.grounded && Mathf.Abs(m.vx) < 1 && atkT < 0 && !Full && !g.FoeNear(cx, cy, 200); regenT = still ? regenT + dt : 0; if (regenT > 10) { regenT = 0; S.hp++; g.hud.Coats(1); g.snd.Play("mend"); g.fx.Ring(cx, cy, 6, 44, .4f, Palette.Bone); } }
            if (!K["orbitals"]) return; orbitA += dt * 3; for (int n = 0; n < 3; n++) { var o = OrbitAt(n); foreach (var e in g.ents) if (e is Mob f && !f.dead && f.hittable) foreach (var hb in f.HurtBoxes()) if (o.x > hb.x && o.x < hb.x + hb.w && o.y > hb.y && o.y < hb.y + hb.h) { if (f.HitAgo(orbitId[n], .6f)) f.Hurt(4, f.cx > cx ? 1 : -1, "spell"); break; } }
        }
        Vector2 OrbitAt(int n) => new Vector2(cx + Mathf.Cos(orbitA + n * 2.094f) * 44, cy + Mathf.Sin(orbitA + n * 2.094f) * 32);
        public void Knock(float v, float t) { knock = v; stun = Mathf.Max(stun, t); }

        void Swing(MoveInput i)
        {
            atkBuf = 0; atkT = 0; swing++; fresh = clock - swungAt > .42f; swungAt = clock; terrainHit = false; combo = comboT > 0 ? combo % 3 + 1 : 1; comboT = .52f;
            dir = i.y < 0 ? new Vector2Int(0, -1) : i.y > 0 && !m.grounded ? new Vector2Int(0, 1) : new Vector2Int(m.facing, 0);
            finisher = combo == 3 && dir.x != 0; atkCd = (finisher ? .4f : .25f) * K.attackCd * (K["wanderer"] && Full ? .85f : 1); if (finisher) combo = 0;
            m.tucked = false; g.snd.Play("swing", finisher ? 1.5f : 1, finisher ? .78f : 1 + combo * .08f);
            if (dir.x != 0) { if (m.grounded) m.vx += dir.x * (finisher ? 120 : 48); Impulse(1.22f, .84f); } else Impulse(.86f, 1.2f);
            // over the top, then back up from underneath; the third goes the whole way round
            jab = combo == 2 && m.grounded && dir.x != 0; sweep = (combo == 2 && !jab ? -1 : 1) * (dir.x != 0 ? dir.x : m.facing); spinV -= sweep * 520;
        }
        public Box? AttackBox()
        {
            if (atkT < 0 || atkT > .1f) return null; var b = m.b; float q = K.reach, r = (finisher ? 66 : 54) * q;
            if (dir.y < 0) return new Box(b.cx - 25, b.y - 50 * q, 50, 50 * q + 8); if (dir.y > 0) return new Box(b.cx - 24, b.y + b.h - 8, 48, 52 * q);
            return new Box(dir.x > 0 ? b.x + b.w - 8 : b.x - r + 8, b.y - 14, r, b.h + 24);
        }
        void Terrain()
        {
            var a = AttackBox(); if (a == null) return;
            if (g.room.Has(a.Value, 'B', out var at)) { terrainHit = true; g.HitPatch(at); Recoil(); return; }
            if (dir.y > 0 && (g.room.Has(a.Value, '^') || !m.can.shell && g.room.Has(a.Value, '!'))) { terrainHit = true; m.Pogo(); g.snd.Play("clink"); g.fx.Spark(cx, m.b.y + 38, 8, Palette.Steel); g.cam.Kick(0, -1.2f); Impulse(.78f, 1.26f); return; }
            if (dir.x != 0 && atkT < .03f && g.room.Blocked(dir.x > 0 ? m.b.x + m.b.w + 14 : m.b.x - 20, m.b.y + 5, 6, m.b.h - 10)) { terrainHit = true; g.snd.Play("clink", .6f); g.fx.Fluff(cx + dir.x * 26, cy, 3, g.look.top, 90); Recoil(.5f); }
        }
        void Recoil(float k = 1) { if (K["steady"] || m.mode != BeadMotor.Mode.Normal) return; if (dir.x != 0) { m.vx = -dir.x * 118 * k; m.lockX = .05f; } else if (dir.y < 0 && m.vy < 0) m.vy *= .5f; }
        /// Called when a swing lands on something.
        public void Landed(bool gainsSpin, bool bounce = true)
        {
            if (gainsSpin) S.spin = Mathf.Min(S.maxSpin, S.spin + K.spinGain * (finisher ? 1.5f : 1));
            if (dir.y > 0) { if (bounce) { m.Pogo(); Impulse(.78f, 1.26f); } } else Recoil(finisher ? 1.3f : 1);
        }

        public bool Hurt(int dmg, float fromX, bool pins = false)
        {
            // Pins never miss: being untouchable after a blow is no way across them. Knocked onto them by that very blow, Bead only pays once.
            if (dead || g.Safe || g.god || !pins && (invuln > 0 || m.dashing && S.Can("dashUp"))) return false; if (pins && clock - hurtT < .6f) { g.PinReset(); return true; } hurtT = clock;
            if (!pins && K["shield"] && shieldCd <= 0) { shieldCd = 6; invuln = .6f; g.snd.Play("parry"); g.fx.Ring(cx, cy, 14, 60, .4f, Palette.Gold); return false; } if (!pins && K["lucky"] && Random.value < .15f) { invuln = .5f; g.snd.Play("clink"); g.fx.Text(cx, cy - 30, "Lucky!", Palette.Gold); return false; }
            dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * K.damageTaken)); S.hp -= dmg; g.hud.Coats(-1); invuln = K.invuln; flash = 1; stun = .2f; buffing = false; focusT = 0; m.Release(); m.tucked = false; if (K["hurtThread"]) S.spin = Mathf.Min(S.maxSpin, S.spin + 15); if (K["briar"]) g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = 12, art = "unravel", life = .35f, r = 0, boxW = 150, boxH = 150, follow = () => new Vector2(cx, cy) }));
            float d = cx < fromX ? -1 : 1; if (!K["noKnock"]) { m.vx = d * 215; knock = d * 215; } m.vy = -335; m.lockX = .2f; m.grounded = false; Impulse(1.4f, .6f);
            g.HitStop(.14f); g.cam.AddTrauma(.62f); g.cam.Kick(d * 4, 0); g.cam.hurt = 1; g.cam.Punch(.6f); g.snd.Play("hurt"); g.fx.Bits(cx, cy, 12, Palette.Red, 380); g.fx.Spark(cx, cy, 10, Palette.Bone, 500); g.fx.Ring(cx, cy, 8, 80, .35f, Palette.Red);
            if (S.hp <= 0) { S.hp = 0; Die(); } else if (pins) g.PinReset(); return true;
        }
        void Die()
        {
            dead = true; Unpin(); root.gameObject.SetActive(false); tail.enabled = smearR.enabled = false; foreach (var l in chute) l.enabled = false; foreach (var t in orbit) t.gameObject.SetActive(false); tipKnot.gameObject.SetActive(false); g.fx.Fluff(cx, cy, 16, Palette.Bone, 260); g.fx.Bits(cx, cy, 26, Palette.Red, 420, -1.57f, 6.28f, .3f, 1.4f); g.fx.Pop(cx, cy, 200, Palette.Cotton, .3f); g.snd.Play("death"); g.OnDeath();
        }
        public void Revive() { dead = false; root.gameObject.SetActive(true); tail.enabled = true; tipKnot.gameObject.SetActive(true); invuln = 1; stun = 0; foreach (var t in orbit) t.gameObject.SetActive(K["orbitals"]); }

        // ================================================================= presentation
        public Vector2 Shown(float a) => new Vector2(Mathf.Lerp(prev.x, m.b.x, a) + m.b.w / 2, Mathf.Lerp(prev.y, m.b.y, a) + m.b.h / 2);
        public void Render(float a, float dt)
        {
            var p = Shown(a); Loosen(Mathf.Max(dt, 1e-5f)); size = Mathf.Lerp(size, (m.small ? .5f : 1) * Loose, U.Damp(18, Mathf.Max(dt, 1e-5f))); root.localPosition = U.W(p.x, p.y + m.b.h / 2); root.localScale = Vector3.one * size; if (dt <= 0) dt = 1e-5f; float run = Mathf.Abs(m.vx) / BeadMotor.RunSpeed;
            vsx += ((1 - sx) * 420 - vsx * 21) * dt; vsy += ((1 - sy) * 420 - vsy * 21) * dt; sx += vsx * dt; sy += vsy * dt; float air = m.grounded ? 0 : Mathf.Clamp(-m.vy / 3300, -.16f, .2f), br = m.grounded && run < .02f ? Mathf.Sin(Time.time * 2.6f) * .022f : 0; float shiver = m.mode == BeadMotor.Mode.Charge ? Mathf.Sin(Time.time * 70) * .05f * Mathf.Min(1, m.cometT * 2) : 0; squash.localScale = new Vector3(Mathf.Clamp(sx - air * .5f - br + shiver, .5f, 1.7f), Mathf.Clamp(sy + air + br - shiver, .5f, 1.6f), 1);
            var mode = m.mode; float roll = mode == BeadMotor.Mode.Charge ? -m.cometDir * m.cometT * 900 : mode == BeadMotor.Mode.Magnet ? m.MagnetRoll(new MoveInput { x = GameInput.X, y = GameInput.Y }) : mode == BeadMotor.Mode.Pound ? 700 : m.vx; bool swinging = atkT >= 0 && !dead;
            // The face is part of the wool, so it goes wherever the wool goes: over and over in a roll, tumbling through a jump. Standing still, the ball rocks to rest the right way up, like a toy with a weight in it.
            bool rolls = m.tucked || m.dashing || mode is BeadMotor.Mode.Comet or BeadMotor.Mode.Pound or BeadMotor.Mode.Charge || mode == BeadMotor.Mode.Magnet && roll != 0 || mode == BeadMotor.Mode.Normal && m.grounded && Mathf.Abs(m.vx) > 36;
            if (!g.frozen) for (float left = Mathf.Min(dt, .05f); left > 0; left -= .004f)
            {
                float h = Mathf.Min(left, .004f); if (rolls && !swinging) { spinV = Mathf.Lerp(spinV, -roll / U.T / (R * size) * Mathf.Rad2Deg * (m.dashing ? .6f : 1), 1 - Mathf.Exp(-45 * h)); spin += spinV * h; continue; }
                float up = mode == BeadMotor.Mode.Hang ? Mathf.Atan2(m.HookAt.x - cx, cy - m.HookAt.y) * -Mathf.Rad2Deg : Mathf.Clamp(-m.vx / 26, -12, 12), k = m.grounded || mode == BeadMotor.Mode.Hang || swinging ? 190 : 34; spinV += (Mathf.DeltaAngle(spin, up) * k - spinV * (k > 100 ? 15 : 4.5f)) * h; spin += spinV * h;
            }
            turn.localRotation = face.localRotation = Quaternion.Euler(0, 0, spin); float faceUp = Mathf.Cos(spin * Mathf.Deg2Rad);
            // turning round: a blink, and it is looking the other way
            turnT -= dt; if (turnT <= 0 && faceSide != m.facing) turnT = .13f; if (turnT < .065f) faceSide = m.facing; blinkT -= dt; if (blinkT < -.11f) blinkT = U.Rand(1.4f, 4.5f); bool shut = asleep || blinkT < 0 || turnT > 0 || stun > 0 || buffing || mode == BeadMotor.Mode.Pound;
            // plain eyes, sewn in place: they narrow on a swing, go round in a fall, and sink a little when only one coat is left
            wide = Mathf.Lerp(wide, swinging ? .56f : m.dashing ? .62f : !m.grounded && m.vy > 330 ? 1.16f : S.hp == 1 ? .8f : 1, U.Damp(22, dt));
            for (int i = 0; i < 2; i++) { float side = i * 2 - 1, far = side == faceSide ? .88f : 1; var at = new Vector3(faceSide * .085f + side * .1f, .0f, 0); eyes[i].localPosition = at; eyes[i].localScale = new Vector3(far * (1.35f - wide * .35f), wide * (.5f + far * .5f), 1); lids[i].transform.localPosition = at; if (eyes[i].gameObject.activeSelf == shut) eyes[i].gameObject.SetActive(!shut); lids[i].enabled = shut; }
            // the cowlick leans away from wherever Bead is going, and takes a moment to settle
            { float want = rolls ? 0 : Mathf.Clamp(m.vx * .09f, -48, 48) + Mathf.Sin(Time.time * 2.1f) * 3, h = Mathf.Min(dt, .04f); for (int n = 0; n < 2; n++) { curlV += ((want - curlA) * 190 - curlV * 9) * h * .5f; curlA += curlV * h * .5f; } curlA = Mathf.Clamp(curlA, -75, 75); curl.localRotation = Quaternion.Euler(0, 0, curlA); float up = (m.grounded ? 1 : Mathf.Clamp(1 + m.vy / 2600, .7f, 1.3f)) * Mathf.Lerp(.42f, 1, faceUp * .5f + .5f); curl.localScale = new Vector3(-faceSide, up, 1); }
            flash = Mathf.MoveTowards(flash, 0, dt * 9); bool fl = flash > 0 || invuln > 0 && !dead && Mathf.Repeat(Time.time * 9, 1) < .32f && invuln < 1.2f; var mat = fl ? Art.Flash : Art.Lit; if (parts[0].sharedMaterial != mat) foreach (var r in parts) r.sharedMaterial = mat; glow.intensity = Mathf.Lerp(glow.intensity, buffing || chargeT > .65f || mode == BeadMotor.Mode.Comet ? 1.7f : g.room.dark ? 1.05f : .5f, U.Damp(8, dt)); glow.pointLightOuterRadius = (g.room.dark ? S.Can("lantern") ? 9 : 3.1f : 4.2f) + (K["firefly"] ? 3.5f : 0); bool wet = m.can.shell && m.inWater; float sh = wet ? .3f : K["shield"] && shieldCd <= 0 ? .16f : chargeT > .2f ? Mathf.Min(.45f, chargeT * .6f) : 0; shell.color = Color.Lerp(shell.color, (wet ? Palette.Moon : Palette.Gold).A(sh), U.Damp(10, dt)); for (int n = 0; n < orbit.Count; n++) if (orbit[n].gameObject.activeSelf) { var o = OrbitAt(n) + p - new Vector2(cx, cy); orbit[n].position = U.W(o.x, o.y); orbit[n].Rotate(0, 0, 400 * dt); }
            var c = squash.TransformPoint(new Vector3(0, R, 0)); float lunge = swinging ? Mathf.Sin(Mathf.Clamp01(atkT / .16f) * Mathf.PI) : 0; squash.localPosition = new Vector3(dir.x, -dir.y, 0) * (lunge * (finisher ? .2f : .12f));
            if (swinging) DrawSwing(c, Mathf.Min(1, atkT / SwingT)); else if ((mode is BeadMotor.Mode.Hook or BeadMotor.Mode.Hang) && !dead) Rope(c); else Trail(c, dt); Chute(c, dt); DrawStitch(c);
        }

        // Where the thread is, f of the way through a swing: it uncoils off the ball, the far end always lagging, cracks out straight in front, then winds back in.
        Vector3 WhipAt(Vector3 c, float s, float f)
        {
            float aim = Mathf.Atan2(-dir.y, dir.x), from = finisher ? 4.6f : jab ? .75f : 2.5f, k = Mathf.Clamp01((f - s * .1f) / .3f); k = 1 - (1 - k) * (1 - k) * (1 - k); float drop = Mathf.Clamp01((f - .4f) / .6f), a = aim + sweep * (Mathf.Lerp(from, -.12f, k) - drop * (.35f + s * .6f));
            float len = (finisher ? 1.95f : 1.55f) * K.reach * size * (f < .26f ? Mathf.Lerp(jab ? .05f : .5f, jab ? 1.12f : 1, Mathf.Sin(f / .26f * Mathf.PI / 2)) : f < .5f ? 1 : Mathf.Lerp(1, .42f, Mathf.SmoothStep(0, 1, (f - .5f) / .5f))), r = R * .7f * size + s * len; float slack = Mathf.Sin(s * 7 - f * 16) * .16f * s * (.35f + drop * 1.1f) * (1 - Mathf.Exp(-Mathf.Abs(f - .3f) * 9));
            var p = c + new Vector3(Mathf.Cos(a) * r - Mathf.Sin(a) * slack, Mathf.Sin(a) * r + Mathf.Cos(a) * slack, 0); if (m.grounded) p.y = Mathf.Max(p.y, root.position.y + .09f); return p;
        }
        /// Swinging from a hook: the thread runs taut from the ball to the eye of it.
        void Rope(Vector3 c)
        {
            wasSwinging = true; smearR.enabled = false; var h = U.W(m.HookAt.x, m.HookAt.y); tail.widthMultiplier = .16f; tail.positionCount = WN; for (int i = 0; i < WN; i++) { float s = i / (WN - 1f); whip[i] = Vector3.Lerp(c, h, s) + new Vector3(Mathf.Sin(s * 9 + Time.time * 20) * .06f * (m.mode == BeadMotor.Mode.Hook ? 1 : 0) * Mathf.Sin(s * Mathf.PI), 0, 0); } tail.SetPositions(whip); Knot(h, h - c, .8f);
        }
        /// Gliding: a loop of thread billows out overhead like a parachute.
        void Chute(Vector3 c, float dt)
        {
            chuteK = Mathf.MoveTowards(chuteK, m.gliding && !dead ? 1 : 0, dt * 7); bool on = chuteK > .02f; foreach (var l in chute) l.enabled = on; if (!on) return; float k = 1 - (1 - chuteK) * (1 - chuteK), sway = Mathf.Sin(Time.time * 5) * .06f - m.vx / 1500; Vector3 Rim(float t) { float a = Mathf.Lerp(Mathf.PI * .97f, Mathf.PI * .03f, t); return c + new Vector3(Mathf.Cos(a) * .95f * k + sway, .35f + (.55f + Mathf.Sin(a) * .62f) * k + Mathf.Sin(t * 9 + Time.time * 9) * .03f, 0); }
            chute[0].positionCount = 20; for (int i = 0; i < 20; i++) chute[0].SetPosition(i, Rim(i / 19f)); chute[0].widthMultiplier = .16f; for (int n = 1; n < 4; n++) { chute[n].positionCount = 2; chute[n].SetPosition(0, c + Vector3.up * .3f); chute[n].SetPosition(1, Rim((n - 1) * .5f)); chute[n].widthMultiplier = .06f; }
        }
        void DrawSwing(Vector3 c, float f)
        {
            wasSwinging = true; for (int i = 0; i < WN; i++) whip[i] = WhipAt(c, i / (WN - 1f), f); tail.widthMultiplier = finisher ? .23f : .19f; tail.positionCount = WN; tail.SetPositions(whip); Knot(whip[WN - 1], whip[WN - 1] - whip[WN - 3], finisher ? 1.05f : .8f);
            // the smear is the thread's own path over the last few hundredths of a second
            smearR.enabled = f < .62f; if (!smearR.enabled) return; float gone = 1 - Mathf.Clamp01((f - .3f) / .32f); for (int k = 0; k < SM; k++) for (int i = 0; i < WN; i++) { float s = i / (WN - 1f), u = k / (SM - 1f); smV[k * WN + i] = WhipAt(c, s, Mathf.Max(0, f - k * .0105f)); smC[k * WN + i] = Color.white.A(Mathf.SmoothStep(0, 1, (s - .25f) / .4f) * Mathf.Clamp01((1 - u) * 2.5f) * gone); }
            smear.vertices = smV; smear.colors = smC; smear.RecalculateBounds();
        }
        void Knot(Vector3 at, Vector3 along, float size) { tipKnot.position = at; tipKnot.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg); tipKnot.localScale = Vector3.one * size; }
        /// The loose end: a real length of thread. It has weight, drags over whatever it lies on, whips when Bead turns, and hangs when there is nothing under it.
        void Trail(Vector3 c, float dt)
        {
            if (wasSwinging) { wasSwinging = false; smearR.enabled = false; tail.widthMultiplier = .15f; tail.positionCount = N; for (int i = 0; i < N; i++) { rope[i] = whip[i * (WN - 1) / (N - 1)]; ropeV[i] = Vector3.zero; } }
            var top = c + new Vector3(-faceSide * R * .72f, -.14f, 0) * size; int n = Mathf.Clamp(Mathf.CeilToInt(dt / .006f), 1, 9); float h = Mathf.Min(dt, .05f) / n, seg = .098f * Mathf.Lerp(.6f, 1, m.small ? .5f : 1) * (1 + fray * .85f), wind = Mathf.Sin(Time.time * 2.3f) * 1.1f; bool wet = m.inWater; var room = g.room;
            bool In(Vector3 q) => room.Blocked(q.x * U.T - 1, -q.y * U.T - 1, 2, 2) || room.SlopeSurface(q.x * U.T, -q.y * U.T - 14, -q.y * U.T) != null;
            for (int s = 0; s < n; s++)
            {
                var was = rope[0]; rope[0] = Vector3.Lerp(rope[0], top, 1f / (n - s)); if ((rope[0] - was).sqrMagnitude > 4) for (int i = 1; i < N; i++) rope[i] += rope[0] - was;   // carried somewhere else entirely
                for (int i = 1; i < N; i++)
                {
                    var old = rope[i]; float free = (float)i / N; ropeV[i].y -= (wet ? 2.5f : 19) * (i == N - 1 ? 1.25f : 1) * h; ropeV[i].x += wind * free * h; ropeV[i] *= 1 - (wet ? 6 : 1.5f) * h; var to = old + Vector3.ClampMagnitude(ropeV[i], 24) * h;
                    if (In(to)) { var slide = new Vector3(to.x, old.y, 0); var fall = new Vector3(old.x, to.y, 0); if (!In(slide)) { to = Vector3.Lerp(old, slide, 1 - 7 * h); } else to = In(fall) ? old : fall; } rope[i] = to; ropeV[i] = old;   // hold on to where it was until the pulling is done
                }
                for (int pass = 0; pass < 5; pass++) for (int i = 1; i < N; i++)
                {
                    var d = rope[i] - rope[i - 1]; float L = d.magnitude; if (L <= seg || L < 1e-5f) continue; d *= (L - seg) / L; if (i == 1) rope[1] -= d; else { rope[i] -= d * .56f; rope[i - 1] += d * .44f; }
                }
                for (int i = 1; i < N; i++) { var d = rope[i] - rope[i - 1]; float L = d.magnitude; if (L > seg * 1.15f) rope[i] = rope[i - 1] + d * (seg * 1.15f / L); if (In(rope[i]) && !In(ropeV[i])) { var up = new Vector3(rope[i].x, ropeV[i].y, 0); rope[i] = In(up) ? new Vector3(ropeV[i].x, rope[i].y, 0) : up; } ropeV[i] = Vector3.ClampMagnitude((rope[i] - ropeV[i]) / h, 24); }
            }
            tail.SetPositions(rope); Knot(rope[N - 1], rope[N - 1] - rope[N - 3], .58f);
        }
    }
}

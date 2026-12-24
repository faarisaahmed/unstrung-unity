p='Bead.cs'; s=open(p).read()
def r(a,b):
    global s
    assert s.count(a)==1,(s.count(a),a[:90]); s=s.replace(a,b)
i=s.index("        readonly Game g; public readonly BeadMotor m"); j=s.index("        // ---- looks: painted parts")
s=s[:i]+'''        readonly Game g; public readonly BeadMotor m = new BeadMotor(); Save S => g.save; Stats K => g.stats;
        public float cx => m.b.cx; public float cy => m.b.cy; public Box Hurtbox => new Box(m.b.x + 4, m.b.y + 4, m.b.w - 8, m.b.h - 8);
        public bool dead; bool locked => g.Locked; public float invuln, stun; float knock; Vector2 prev; public Vector2 safe; float safeT;
        // attack
        public int swing, combo; public Vector2Int dir; public bool finisher; float atkT = -1, atkCd, atkBuf, comboT; bool terrainHit; public float Bonk => Mathf.Round(K.damage * (K["desperate"] && S.hp == 1 ? 1.75f : 1)); public float Dmg => Bonk * (finisher ? 1.7f : 1);
        // focus: hold it rolling to mend, tap it to let the thread fly
        float spinAcc, buffT, focusT, spellCd, chargeT, sinceDash = 9, shieldCd, regenT, orbitA; public bool buffing, winding; public string blocked = ""; float ghostT; readonly List<Transform> orbit = new List<Transform>(); readonly object[] orbitId = { new object(), new object(), new object() };

'''+s[j:]
r("tail.positionCount = N; tipKnot =","tail.positionCount = N; for (int i = 0; i < 4; i++) { chute.Add(Art.Thread(parent, .05f, o - 2)); chute[i].enabled = false; } shell = Art.Put(root, \"fx/soft\", o + 6, Vector2.up * R, 1.5f, 0, false); shell.color = Color.clear; tipKnot =")
r("readonly LineRenderer tail;","readonly LineRenderer tail; readonly List<LineRenderer> chute = new List<LineRenderer>(); readonly SpriteRenderer shell; float size = 1, chuteK;")
r("                case \"wall\": g.snd.Play(\"land\"); g.cam.AddTrauma(.2f); Impulse(.7f, 1.2f); break;",'''                case "wall": g.snd.Play("land"); g.cam.AddTrauma(.2f); Impulse(.7f, 1.2f); break;
                case "walljump": g.snd.Play("jump"); Impulse(1.25f, .8f); g.fx.Dust(fx - v * 12, cy, 5, dustc, 120); break; case "cling": Impulse(.8f, 1.12f); break;
                case "hop": g.snd.Play("dbljump"); Impulse(.7f, 1.35f); g.fx.Ring(fx, fy, 4, 32, .3f, Palette.Moon); g.fx.Fluff(fx, fy, 6, Palette.Moon, 120, 1.57f, 1.6f, .25f, .5f); break;
                case "swim": g.snd.Play("swim"); Impulse(.86f, 1.18f); g.fx.Fluff(fx, fy, 3, Palette.Moon, 80, 1.57f, 1.5f, .16f, .5f); break;
                case "poundStart": g.snd.Play("poundStart"); Impulse(.7f, 1.3f); break; case "pound": g.snd.Play("pound"); g.cam.AddTrauma(.45f); g.cam.Kick(0, 5); Impulse(1.55f, .55f); g.fx.Dust(fx, fy, 16, dustc, 280); g.fx.Bits(fx, fy, 8, dustc, 300); g.fx.Ring(fx, fy, 8, 90, .3f, Palette.Bone); g.Pounded(fx, fy); break;
                case "charge": g.snd.Play("cometCharge"); break; case "comet": g.snd.Play("comet"); g.cam.AddTrauma(.25f); g.cam.Kick(v * 4, 0); Impulse(1.5f, .65f); g.fx.Ring(fx, cy, 8, 80, .3f, Palette.Red); break; case "cometHit": g.snd.Play("bonkWall"); g.cam.AddTrauma(.4f); g.fx.Dust(fx + m.facing * 12, cy, 10, dustc, 220); Impulse(.6f, 1.4f); break;
                case "hook": g.snd.Play("hook"); break; case "hang": g.snd.Play("hang"); Impulse(.9f, 1.12f); break; case "magnet": g.snd.Play("magnet"); g.fx.Spark(cx, cy, 8, Palette.Gold, 200); Impulse(1.2f, .8f); break;
                case "shrink": g.snd.Play("shrink"); g.fx.Ring(cx, cy, 30, 5, .25f, Palette.Bone); break; case "grow": g.snd.Play("grow"); g.fx.Ring(cx, cy, 5, 34, .25f, Palette.Bone); Impulse(1.3f, 1.3f); break;''')
i=s.index("        // ================================================================= simulation"); j=s.index("        void Swing(MoveInput i)")
s=s[:i]+'''        // ================================================================= simulation
        public void Refresh()
        {
            var a = S.abilities; var c = m.can; c.sap = a.Has("sap"); c.dash = a.Has("dash"); c.glide = a.Has("glide"); c.magnet = a.Has("magnet"); c.shell = a.Has("shell"); c.pound = a.Has("pound"); c.comet = a.Has("comet"); c.dbljump = a.Has("dbljump"); c.shrink = a.Has("shrink"); c.hook = a.Has("hook"); c.dashCd = K["dashmaster"] ? .55f : 1; c.glideMul = K["feather"] ? .7f : 1; c.hookMul = K["longline"] ? 1.5f : 1; c.pogo = K["bouncy"] ? 1.2f : 1;
            while (orbit.Count < 3) { var t = Art.Put(root.parent, "bead/wound", Art.Hero + 7, default, .26f).transform; t.gameObject.SetActive(false); orbit.Add(t); } foreach (var t in orbit) t.gameObject.SetActive(K["orbitals"] && !dead);
        }
        bool Full => S.hp >= S.maxHp;
        public void Step(float dt)
        {
            prev = new Vector2(m.b.x, m.b.y); invuln -= dt; stun -= dt; atkCd -= dt; atkBuf -= dt; comboT -= dt; spellCd -= dt; shieldCd -= dt; if (atkT >= 0) { atkT += dt; if (atkT > SwingT) atkT = -1; } if (dead) return;
            m.can.speed = K.speedMul * (K["wanderer"] && Full ? 1.08f : 1); bool can = !locked && stun <= 0; var i = new MoveInput(); sinceDash = m.dashing ? 0 : sinceDash + dt; blocked = "";
            if (can)
            {
                i.x = GameInput.X; i.y = GameInput.Y; i.jump = GameInput.Held(GameInput.B.Jump); i.jumpP = GameInput.Take(GameInput.B.Jump); i.dash = GameInput.Held(GameInput.B.Dash); i.dashP = GameInput.Take(GameInput.B.Dash); i.abilityP = GameInput.Take(GameInput.B.Ability); if (GameInput.Take(GameInput.B.Attack)) atkBuf = .14f; Focus(dt, i); Techniques(dt, i);
            }
            else { buffing = false; focusT = 0; chargeT = 0; if (locked) { GameInput.Take(GameInput.B.Jump); GameInput.Take(GameInput.B.Dash); GameInput.Take(GameInput.B.Ability); GameInput.Take(GameInput.B.Attack); } }
            if (atkBuf > 0 && atkCd <= 0 && can && !buffing && m.mode is BeadMotor.Mode.Normal or BeadMotor.Mode.Hang or BeadMotor.Mode.Magnet && atkBuf > 0 && atkCd <= 0 && can && !buffing) Swing(i);
            m.Step(i, g.room, dt); if (stun > 0 && knock != 0) m.vx = knock; else knock = 0; Wind(dt); Charms(dt);
            if (m.dashing && (ghostT -= dt) < 0) { ghostT = .02f; g.fx.Fluff(cx, cy, 1, Palette.Red.A(.55f), 10, 0, 6, .55f, .22f); } if (m.mode == BeadMotor.Mode.Comet && (ghostT -= dt) < 0) { ghostT = .012f; g.fx.Fluff(cx, cy, 1, Palette.Red, 60, m.vx > 0 ? Mathf.PI : 0, 1, .7f, .3f); g.fx.Spark(cx, cy, 1, Palette.Candle, 260, m.vx > 0 ? Mathf.PI : 0, .9f); }
            if (m.tucked && m.Ramming && (ghostT -= dt) < 0) { ghostT = .025f; g.fx.Spark(cx, cy + 10, 1, Palette.Candle, 120, m.vx > 0 ? Mathf.PI : 0, 1.2f); } if (m.mode == BeadMotor.Mode.Charge && U.Chance(60)) { float a = U.Rand(0, 6.28f); g.fx.Spark(cx + Mathf.Cos(a) * 50, cy + Mathf.Sin(a) * 50, 1, Palette.Red, 260, a + Mathf.PI, 0, .12f, .2f); }
            if (m.clinging && U.Chance(22)) g.fx.Dust(cx + m.wall * 12, cy, 1, g.look.dust, 30); if (atkT >= 0 && atkT < .1f && !terrainHit) Terrain(); Hazards();
            if (m.grounded && m.mode == BeadMotor.Mode.Normal && !m.inWater && (safeT += dt) > .12f && Mathf.Abs(m.vx) < 330 && SafeSpot()) { safe = new Vector2(m.b.x, m.b.y); safeT = 0; }
        }
        bool SafeSpot() { var near = new Box(m.b.x - 44, m.b.y - 30, m.b.w + 88, m.b.h + 54); foreach (char c in "^!GC") if (g.room.Has(near, c)) return false; return !g.FoeNear(cx, cy, 60) && g.room.Blocked(m.b.x, m.b.y + m.b.h + 1, m.b.w, 2); }
        void Hazards()
        {
            if (invuln > 0) return; var b = new Box(m.b.x + 5, m.b.y + 6, m.b.w - 10, m.b.h - 7); bool hit = false; for (int ty = Mathf.FloorToInt(b.y / 32); ty <= Mathf.FloorToInt((b.y + b.h) / 32) && !hit; ty++) for (int tx = Mathf.FloorToInt(b.x / 32); tx <= Mathf.FloorToInt((b.x + b.w) / 32); tx++) if (g.room.At(tx, ty) == '^' && b.Hits(new Box(tx * 32 + 5, ty * 32 + 7, 22, 20))) { hit = true; break; }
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
            if (chargeT > .65f) { if (q.Has("cyclone") && (i.y < 0 || !q.Has("spin"))) { g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = Bonk * 1.2f, multi = 4, art = "unravel", life = .55f, r = 0, boxW = 115, boxH = 115, boxY = -72, follow = Here })); m.Release(); m.vy = -640; m.grounded = false; g.snd.Play("howl"); g.cam.AddTrauma(.25f); } else { g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = Bonk * 2.5f, art = "unravel", life = .3f, r = 0, boxW = 145, boxH = 86, follow = Here })); g.snd.Play("slash"); g.cam.AddTrauma(.25f); } Impulse(1.35f, .8f); spin += 700; } chargeT = 0;
        }
        void Charms(float dt)
        {
            if (K["regen"]) { bool still = m.grounded && Mathf.Abs(m.vx) < 1 && atkT < 0 && !Full && !g.FoeNear(cx, cy, 200); regenT = still ? regenT + dt : 0; if (regenT > 10) { regenT = 0; S.hp++; g.hud.Coats(1); g.snd.Play("mend"); g.fx.Ring(cx, cy, 6, 44, .4f, Palette.Bone); } }
            if (!K["orbitals"]) return; orbitA += dt * 3; for (int n = 0; n < 3; n++) { var o = OrbitAt(n); foreach (var e in g.ents) if (e is Mob f && !f.dead && f.hittable) foreach (var hb in f.HurtBoxes()) if (o.x > hb.x && o.x < hb.x + hb.w && o.y > hb.y && o.y < hb.y + hb.h) { if (f.HitAgo(orbitId[n], .6f)) f.Hurt(4, f.cx > cx ? 1 : -1, "spell"); break; } }
        }
        Vector2 OrbitAt(int n) => new Vector2(cx + Mathf.Cos(orbitA + n * 2.094f) * 44, cy + Mathf.Sin(orbitA + n * 2.094f) * 32);
        public void Knock(float v, float t) { knock = v; stun = Mathf.Max(stun, t); }

'''+s[j:]
# swing
r("finisher = combo == 3 && dir.x != 0; atkCd = finisher ? .4f : .25f; if (finisher) combo = 0;","finisher = combo == 3 && dir.x != 0; atkCd = (finisher ? .4f : .25f) * K.attackCd * (K[\"wanderer\"] && Full ? .85f : 1); if (finisher) combo = 0;")
r("var b = m.b; float r = finisher ? 66 : 54;","var b = m.b; float q = K.reach, r = (finisher ? 66 : 54) * q;")
r("return new Box(b.cx - 25, b.y - 50, 50, 58); if (dir.y > 0) return new Box(b.cx - 24, b.y + b.h - 8, 48, 52);","return new Box(b.cx - 25, b.y - 50 * q, 50, 50 * q + 8); if (dir.y > 0) return new Box(b.cx - 24, b.y + b.h - 8, 48, 52 * q);")
r("if (dir.y > 0 && g.room.Has(a.Value, '^', out _))","if (dir.y > 0 && (g.room.Has(a.Value, '^') || !m.can.shell && g.room.Has(a.Value, '!')))")
r("void Recoil(float k = 1) { if (dir.x","void Recoil(float k = 1) { if (K[\"steady\"] || m.mode != BeadMotor.Mode.Normal) return; if (dir.x")
r("if (gainsSpin) S.spin = Mathf.Min(100, S.spin + (finisher ? 14 : 9));","if (gainsSpin) S.spin = Mathf.Min(S.maxSpin, S.spin + K.spinGain * (finisher ? 1.5f : 1));")
i=s.index("        public void Hurt(int dmg, float fromX, bool pins = false)"); j=s.index("        void Die()")
s=s[:i]+'''        public bool Hurt(int dmg, float fromX, bool pins = false)
        {
            if (invuln > 0 || dead || g.Safe || g.god || !pins && m.dashing && S.Can("dashUp")) return false;
            if (!pins && K["shield"] && shieldCd <= 0) { shieldCd = 6; invuln = .6f; g.snd.Play("parry"); g.fx.Ring(cx, cy, 14, 60, .4f, Palette.Gold); return false; } if (!pins && K["lucky"] && Random.value < .15f) { invuln = .5f; g.snd.Play("clink"); g.fx.Text(cx, cy - 30, "Lucky!", Palette.Gold); return false; }
            dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * K.damageTaken)); S.hp -= dmg; g.hud.Coats(-1); invuln = K.invuln; flash = 1; stun = .2f; buffing = false; focusT = 0; m.Release(); m.tucked = false; if (K["hurtThread"]) S.spin = Mathf.Min(S.maxSpin, S.spin + 15); if (K["briar"]) g.Add(new Shot(g, cx, cy, 0, 0, new Opt { friendly = true, dmg = 12, art = "unravel", life = .35f, r = 0, boxW = 150, boxH = 150, follow = () => new Vector2(cx, cy) }));
            float d = cx < fromX ? -1 : 1; if (!K["noKnock"]) { m.vx = d * 270; knock = d * 270; } m.vy = -390; m.lockX = .2f; m.grounded = false; Impulse(1.4f, .6f);
            g.HitStop(.14f); g.cam.AddTrauma(.62f); g.cam.Kick(d * 4, 0); g.cam.hurt = 1; g.cam.Punch(.6f); g.snd.Play("hurt"); g.fx.Bits(cx, cy, 12, Palette.Red, 380); g.fx.Spark(cx, cy, 10, Palette.Bone, 500); g.fx.Ring(cx, cy, 8, 80, .35f, Palette.Red);
            if (S.hp <= 0) { S.hp = 0; Die(); } else if (pins) g.PinReset(); return true;
        }
'''+s[j:]
r("tail.enabled = smearR.enabled = false; tipKnot.gameObject.SetActive(false);","tail.enabled = smearR.enabled = false; foreach (var l in chute) l.enabled = false; foreach (var t in orbit) t.gameObject.SetActive(false); tipKnot.gameObject.SetActive(false);")
r("invuln = 1; stun = 0; locked = false; }","invuln = 1; stun = 0; foreach (var t in orbit) t.gameObject.SetActive(K[\"orbitals\"]); }")
# presentation
r("root.localPosition = U.W(p.x, p.y + 12); if (dt <= 0) dt = 1e-5f;","size = Mathf.Lerp(size, m.small ? .5f : 1, U.Damp(18, Mathf.Max(dt, 1e-5f))); root.localPosition = U.W(p.x, p.y + m.b.h / 2); root.localScale = Vector3.one * size; if (dt <= 0) dt = 1e-5f;")
r("squash.localScale = new Vector3(Mathf.Clamp(sx - air * .5f - br, .5f, 1.7f), Mathf.Clamp(sy + air + br, .5f, 1.6f), 1);","float shiver = m.mode == BeadMotor.Mode.Charge ? Mathf.Sin(Time.time * 70) * .05f * Mathf.Min(1, m.cometT * 2) : 0; squash.localScale = new Vector3(Mathf.Clamp(sx - air * .5f - br + shiver, .5f, 1.7f), Mathf.Clamp(sy + air + br - shiver, .5f, 1.6f), 1);")
r("bool curled = m.tucked || m.dashing; if (!g.frozen) spin -= m.vx / U.T / R * dt * Mathf.Rad2Deg * (m.dashing ? .6f : 1);","var mode = m.mode; bool curled = m.tucked || m.dashing || mode is BeadMotor.Mode.Comet or BeadMotor.Mode.Pound; float roll = mode == BeadMotor.Mode.Charge ? -m.cometDir * m.cometT * 900 : mode == BeadMotor.Mode.Magnet ? m.MagnetRoll(new MoveInput { x = GameInput.X, y = GameInput.Y }) : mode == BeadMotor.Mode.Pound ? 700 : m.vx; if (!g.frozen) spin -= roll / U.T / (R * size) * dt * Mathf.Rad2Deg * (m.dashing ? .6f : 1);")
r("bool shut = blinkT < 0 || stun > 0 || buffing;","bool shut = blinkT < 0 || stun > 0 || buffing || mode == BeadMotor.Mode.Pound;")
r("glow.intensity = Mathf.Lerp(glow.intensity, buffing ? 1.7f : .5f, U.Damp(8, dt));","glow.intensity = Mathf.Lerp(glow.intensity, buffing || chargeT > .65f || mode == BeadMotor.Mode.Comet ? 1.7f : g.room.dark ? 1.05f : .5f, U.Damp(8, dt)); glow.pointLightOuterRadius = (g.room.dark ? S.Can(\"lantern\") ? 9 : 3.1f : 4.2f) + (K[\"firefly\"] ? 3.5f : 0); bool wet = m.can.shell && m.inWater; float sh = wet ? .3f : K[\"shield\"] && shieldCd <= 0 ? .16f : chargeT > .2f ? Mathf.Min(.45f, chargeT * .6f) : 0; shell.color = Color.Lerp(shell.color, (wet ? Palette.Moon : Palette.Gold).A(sh), U.Damp(10, dt)); for (int n = 0; n < orbit.Count; n++) if (orbit[n].gameObject.activeSelf) { var o = OrbitAt(n) + p - new Vector2(cx, cy); orbit[n].position = U.W(o.x, o.y); orbit[n].Rotate(0, 0, 400 * dt); }")
r("if (swinging) DrawSwing(c, Mathf.Min(1, atkT / SwingT)); else Trail(c, dt);","if (swinging) DrawSwing(c, Mathf.Min(1, atkT / SwingT)); else if (mode is BeadMotor.Mode.Hook or BeadMotor.Mode.Hang && !dead) Rope(c); else Trail(c, dt); Chute(c, dt);")
r("        void DrawSwing(Vector3 c, float f)",'''        /// Swinging from a hook: the thread runs taut from the ball to the eye of it.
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
        void DrawSwing(Vector3 c, float f)''')
r("float len = (finisher ? 1.95f : 1.55f) *","float len = (finisher ? 1.95f : 1.55f) * K.reach * size *")
r("r = R * .7f + s * len;","r = R * .7f * size + s * len;")
r("top = c + new Vector3(-Mathf.Clamp(lookX * 9, -1, 1) * R * .8f, -.12f, 0);","top = c + new Vector3(-Mathf.Clamp(lookX * 9, -1, 1) * R * .8f, -.12f, 0) * size;")
r("const float seg = .1f;","float seg = .1f * Mathf.Lerp(.6f, 1, size);")
s=s.replace("&& m.mode is BeadMotor.Mode.Normal or BeadMotor.Mode.Hang or BeadMotor.Mode.Magnet && atkBuf > 0 && atkCd <= 0 && can && !buffing)","&& (m.mode is BeadMotor.Mode.Normal or BeadMotor.Mode.Hang or BeadMotor.Mode.Magnet))")
s=s.replace("else if (mode is BeadMotor.Mode.Hook or BeadMotor.Mode.Hang && !dead) Rope(c);","else if ((mode is BeadMotor.Mode.Hook or BeadMotor.Mode.Hang) && !dead) Rope(c);")
open(p,'w').write(s)

p='GameInput.cs'; s=open(p).read()
s=s.replace("Focus, Map, Pause, Confirm }","Focus, Map, Pause, Confirm, Ability, Bag }").replace("new bool[11]","new bool[13]")
r("Set(B.Focus, K(Key.F, Key.L) || (p?.buttonNorth.isPressed ?? false));","Set(B.Focus, K(Key.F, Key.L) || (p?.buttonNorth.isPressed ?? false)); Set(B.Ability, K(Key.V, Key.I) || (p?.leftShoulder.isPressed ?? false) || (p?.buttonEast.isPressed ?? false)); Set(B.Bag, K(Key.E) || (p?.leftTrigger.isPressed ?? false));")
open(p,'w').write(s)

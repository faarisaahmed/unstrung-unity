using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// For tuning: outlines what can be hit (green), what hurts (red), Bead (white) and Bead's swing (yellow).
    public static class Boxes
    {
        public static bool On; static readonly List<LineRenderer> pool = new List<LineRenderer>(); static int used;
        static void Put(Game g, Box b, Color c, float grow = 0)
        {
            if (used == pool.Count) { var n = Kit.Node("box", g.transform); var q = n.gameObject.AddComponent<LineRenderer>(); q.sharedMaterial = Art.Unlit; q.positionCount = 4; q.loop = true; q.useWorldSpace = true; q.startWidth = q.endWidth = .06f; q.sortingOrder = 30000; pool.Add(q); }
            var l = pool[used]; if (!l) { pool.RemoveAt(used); Put(g, b, c, grow); return; } used++; l.enabled = true; l.startColor = l.endColor = c; float x0 = b.x - grow, y0 = b.y - grow, x1 = b.x + b.w + grow, y1 = b.y + b.h + grow; l.SetPosition(0, U.W(x0, y0)); l.SetPosition(1, U.W(x1, y0)); l.SetPosition(2, U.W(x1, y1)); l.SetPosition(3, U.W(x0, y1));
        }
        public static void Draw(Game g)
        {
            used = 0; if (On)
            {
                foreach (var e in g.ents) { if (e.dead) continue; if (e.Hittable || e is Boss) foreach (var b in e.HurtBoxes()) Put(g, b, Color.green, 1); if (e.Harmful || e is Boss) foreach (var b in e.HitBoxes()) Put(g, b, Color.red); }
                Put(g, g.bead.Hurtbox, Color.white); var a = g.bead.AttackBox(); if (a != null) Put(g, a.Value, Color.yellow);
            }
            for (int i = used; i < pool.Count; i++) if (pool[i]) pool[i].enabled = false;
        }
    }
}

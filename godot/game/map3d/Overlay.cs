// What stays flat on the 3D map, drawn over it at the places the camera puts them: city names with their bars, units' health,
// the yields lens, resource badges, the bonus on quarter spots, and the numbers that float up from a fight.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public partial class Map3DView
{
    readonly Canvas2D canvas = new();
    bool overlayDirty = true;
    // kept between drawings, so that a drawing (one a frame while the camera moves) makes no lists of its own
    readonly List<(CityActor ca, Vector2 sp, Rect2 box, double rank)> plates = new();
    readonly List<Rect2> kept = new(); readonly List<(CityActor ca, Vector2 sp, bool faint)> order = new();
    static readonly Comparison<(CityActor ca, Vector2 sp, Rect2 box, double rank)> BY_RANK = (x, y) => y.rank.CompareTo(x.rank);
    readonly (string kind, double n)[] yields4 = new (string, double)[4];

    void DrawOverlay()
    {
        var s = State; var c = ctx; var v = View;
        if (s == null || c == null || v.vis.Length != s.w * s.h) return;
        var ctx2 = canvas;
        ulong t0 = Time.GetTicksUsec(); OverlayDraws++;
        ctx2.Begin(overlay, MapRender.PixelRatio(overlay));
        float zoom = (float)v.cam.zoom;
        // labels keep a readable size: they shrink and grow far less than the world does
        double k = Mathf.Clamp(0.78f + 0.36f * zoom, 0.95f, 1.7f);
        bool detail = zoom >= 0.62f;
        var screen = new Rect2(-80, -80, Size.X + 160, Size.Y + 160);
        void at(Vector2 p, double scale) => ctx2.setTransform(scale, 0, 0, scale, p.X, p.Y);

        // tiles in view: yields, resource badges, pillage marks, quarter bonuses
        if (detail)
        {
            int tx0 = Mathf.FloorToInt(viewMin.X / 2) - 1, tx1 = Mathf.CeilToInt(viewMax.X / 2), ty0 = Mathf.FloorToInt(viewMin.Z / Hex3.DZ) - 1, ty1 = Mathf.CeilToInt(viewMax.Z / Hex3.DZ);
            for (int ty = ty0; ty <= ty1; ty++) for (int tx = tx0; tx <= tx1; tx++)
            {
                int i = idx(s, tx, ty);
                if (!c.Known(i)) continue;
                var t = s.tiles[i];
                var p = Hex3.Centre(tx, ty); p.Y = Hex3.TopY(t);
                bool veiled = c.Veiled(i);
                bool isCity = c.cityAt.ContainsKey(i);
                if (!isCity && v.lens.resources && t.resource != null && resourceVisible(s, v.player, t) && zoom >= 0.8f)
                {
                    var sp = Project(p + TileBuilder.ResourceAt + new Vector3(0, 0.62f, 0));
                    if (screen.HasPoint(sp))
                    {
                        at(sp, k * 0.72); ctx2.globalAlpha = c.Seen(i) ? 1 : 0.6;
                        MapRender.badge(ctx2, 0, 0, t.resource, MapRender.RES_COLOR[RESOURCE_KIND[t.resource]], "#fff");
                        ctx2.globalAlpha = 1;
                    }
                }
                if (!isCity && !veiled && t.pillaged && (t.improvement != null || t.quarter != null))
                {
                    var sp = Project(p + new Vector3(0, 0.3f, 0));
                    if (screen.HasPoint(sp)) { at(sp, k); MapRender.slash(ctx2, 0, 0); }
                }
                if (v.lens.yields && c.Seen(i))
                {
                    var sp = Project(p + new Vector3(0, 0.05f, 0.58f));
                    if (screen.HasPoint(sp))
                    {
                        var shown = t;
                        if (veiled) shown = new Tile { terrain = t.terrain, hills = t.hills, feature = t.feature, river = t.river, resource = t.resource, road = t.road, pillaged = t.pillaged, city = t.city, ruin = t.ruin, lair = t.lair };
                        var y = veiled ? tileYield(s, v.player, shown) : tileYieldAt(s, v.player, i);
                        at(sp, k * 1.05);
                        yields4[0] = ("food", y.Get("food", 0)); yields4[1] = ("production", y.Get("production", 0)); yields4[2] = ("gold", y.Get("gold", 0)); yields4[3] = ("mana", y.Get("mana", 0));
                        Icons.drawYields(ctx2, yields4, 0, 0);
                    }
                }
            }
        }
        if (v.spots != null) foreach (var (i, n) in v.spots)
        {
            if (n < 0) continue;
            var sp = Project(LitAt(i));
            at(sp, k);
            MapRender.spotNumber(ctx2, n, v.spotsKind, 0, 0, true);
        }

        // ui-map: the context lens's figures (a site's score), and the person's map pins
        if (v.tintText != null && detail) foreach (var (i, txt) in v.tintText)
        {
            var sp = Project(LitAt(i) + new Vector3(0, 0, 0.42f));
            if (!screen.HasPoint(sp)) continue;
            at(sp, k);
            ctx2.font = "700 13px Georgia, serif"; ctx2.textAlign = "center"; ctx2.textBaseline = "middle";
            ctx2.lineWidth = 3; ctx2.strokeStyle = "#10191b"; ctx2.fillStyle = "#fff6dc";
            ctx2.strokeText(txt, 0, 0); ctx2.fillText(txt, 0, 0);
        }
        if (v.pins != null) foreach (var pin in v.pins)
        {
            int i = idx(s, pin.x, pin.y);
            var sp = Project(LitAt(i) + new Vector3(0, 0.1f, 0));
            if (!screen.HasPoint(sp)) continue;
            at(sp, k);
            MapPins.Draw(ctx2, pin, 0, 0);
        }

        // units: health, a promotion waiting, sleep
        foreach (var a in actors.Values)
        {
            var u = a.u;
            var foot = Project(a.pos + new Vector3(0, 0, 0.62f * a.scale));
            if (!screen.HasPoint(foot)) continue;
            double us = k * (0.7 + 0.3 * a.scale);
            if (u.hp < 100)
            {
                at(foot, us);
                ctx2.fillStyle = MapRender.INK; ctx2.fillRect(-17, 3, 34, 7);
                ctx2.fillStyle = u.hp > 60 ? "#5f9e4a" : u.hp > 30 ? "#d6a21f" : "#c2452f";
                ctx2.fillRect(-16, 4, (32 * Math.Max(0, u.hp)) / 100, 5);
            }
            if (a.cargo > 0)
            {
                // a ship's cargo: a tag beside the mast with a head for each unit aboard
                var tag = Project(a.pos + new Vector3(0.42f * a.scale, a.mesh.height * a.scale * 0.8f, 0));
                at(tag, us);
                var race = MapRender.raceOfOwner(s, u.owner);
                MapRender.cargoBadge(ctx2, 0, 0, a.cargo, (race != null ? Palette.Player(race.id) : MapRender.NEUTRAL_COLOR));
            }
            bool mine = u.owner == v.player;
            if (mine && (u.asleep || u.promos.Count < (u.xp >= 15 ? 1 : 0) + (u.xp >= 45 ? 1 : 0) + (u.xp >= 90 ? 1 : 0)))
            {
                var head = Project(a.pos + new Vector3(0, a.mesh.height * a.scale + 0.12f, 0));
                at(head, us);
                if (u.asleep)
                {
                    ctx2.font = "700 13px Georgia, serif"; ctx2.textAlign = "center"; ctx2.textBaseline = "middle";
                    ctx2.lineWidth = 3; ctx2.strokeStyle = "rgba(16,25,27,0.85)"; ctx2.fillStyle = "#e8eef0";
                    ctx2.strokeText("z z", 0, -4); ctx2.fillText("z z", 0, -4);
                }
                else
                {
                    ctx2.fillStyle = "#d9a514"; ctx2.strokeStyle = MapRender.INK; ctx2.lineWidth = 1.2;
                    ctx2.beginPath(); ctx2.moveTo(0, -12); ctx2.lineTo(7, 0); ctx2.lineTo(-7, 0); ctx2.closePath(); ctx2.fill(); ctx2.stroke();
                }
            }
        }

        // cities: the name plate with size, health and what is being made
        // (where plates would lie over one another the more important stays whole: the viewer's own before others', capitals first,
        // then whatever is nearer the middle of the screen; the rest fade back to a faint plate without its second line)
        plates.Clear(); kept.Clear(); order.Clear();
        ctx2.font = "600 11px Georgia, \"Times New Roman\", serif";
        foreach (var ca in cityActors.Values)
        {
            var p = Near(Hex3.Centre(ca.c.x, ca.c.y)); p.Y = Hex3.TopY(s.tiles[ca.tile]);
            var sp = Project(p + new Vector3(0, 0, 0.98f));
            if (!screen.HasPoint(sp)) continue;
            float w = (float)((Math.Max(44, ctx2.measureText(ca.c.name).width + 30) + 26) * k * 1.12), h = (float)(40 * k * 1.12);
            // a city in combat: its large health readout is never faded, and its box reaches up over the readout
            bool fight = MapRender.fightFor(s, v, ca.c) != null;
            float up = fight ? (float)(40 * k * 1.12) : 0;
            double rank = (fight ? 2e6 : 0) + (ca.c.owner == v.player ? 1e6 : 0) + (ca.c.capital ? 5e5 : 0) - sp.DistanceTo(screen.GetCenter());
            plates.Add((ca, sp, new Rect2(sp.X - w / 2, sp.Y - h * 0.3f - up, w, h + up), rank));
        }
        plates.Sort(BY_RANK);
        foreach (var pl in plates)
        {
            bool hit = false;
            foreach (var r in kept) if (r.Intersects(pl.box)) { hit = true; break; }
            if (!hit) kept.Add(pl.box);
            order.Add((pl.ca, pl.sp, hit));
        }
        // the faint ones first (under the whole ones), each lot from the least important up
        for (int pass = 0; pass < 2; pass++) for (int oi = order.Count - 1; oi >= 0; oi--)
        {
            var (ca, sp, faint) = order[oi];
            if (faint != (pass == 0)) continue;
            at(sp, k * (faint ? 0.9 : 1.12));
            ctx2.globalAlpha = faint ? 0.3 : ca.dim ? 0.78 : 1;
            Making? mk = !faint && v.building != null && v.building.TryGetValue(ca.c.id, out var q) ? q : null;
            MapRender.cityBanner(ctx2, s, ca.c, -MapRender.TILE / 2, -(MapRender.TILE - 13) + 2, mk, false, faint ? null : MapRender.fightFor(s, v, ca.c));
            if (ca.c.capital)
            {
                // the capital's star, at the left end of the plate
                ctx2.font = "600 11px Georgia, \"Times New Roman\", serif";
                double w = Math.Max(44, ctx2.measureText(ca.c.name).width + 30);
                ctx2.fillStyle = "#d9a514"; ctx2.strokeStyle = MapRender.INK; ctx2.lineWidth = 1;
                ctx2.beginPath();
                for (int n = 0; n < 10; n++) { double r = n % 2 != 0 ? 3.2 : 7.5, an = -Math.PI / 2 + (n * Math.PI) / 5; ctx2.lineTo(-w / 2 - 9 + Math.Cos(an) * r, 9.5 + Math.Sin(an) * r); }
                ctx2.closePath(); ctx2.fill(); ctx2.stroke();
            }
            ctx2.globalAlpha = 1;
        }

        // floating numbers
        ctx2.textAlign = "center"; ctx2.textBaseline = "middle";
        foreach (var e in v.effects)
        {
            double f = (v.now - e.t0) / 900;
            f = (Clock - e.t0) / 900;
            if (f < 0 || f > 1 || e.i < 0 || e.i >= s.tiles.Count) continue;
            var p = Near(Hex3.Centre(e.i % s.w, e.i / s.w)); p.Y = c.Top(e.i) + 1.5f + (float)f * 0.8f;
            at(Project(p), k * 1.15);
            ctx2.globalAlpha = 1 - f * f;
            ctx2.font = "700 22px Georgia, serif";
            ctx2.lineWidth = 4; ctx2.strokeStyle = "#10191b"; ctx2.fillStyle = e.color;
            ctx2.strokeText(e.text, 0, 0); ctx2.fillText(e.text, 0, 0);
        }
        ctx2.globalAlpha = 1;
        ctx2.setTransform(1, 0, 0, 1, 0, 0);
        canvas.End();
        LastOverlayMs = (Time.GetTicksUsec() - t0) / 1000.0;
    }
}

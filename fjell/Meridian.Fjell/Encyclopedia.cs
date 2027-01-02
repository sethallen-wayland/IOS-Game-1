// The encyclopedia (F1), after the Godot game's: the same pages, made by the shared PediaData.cs from the rules' own tables
// with the player's people's real numbers. Kinds down the left, then the pages of that kind (or what the search finds), and
// the page itself: what it is, its facts, its text and the pages it leads to. Back returns to the page before.
using Meridian.Core;
using Meridian.Game;

namespace Meridian.Fjell;

public sealed partial class Game
{
    bool pediaOpen, pediaTyping; string pediaCat = "concept", pediaSearch = ""; string? pediaPage;
    readonly List<string> pediaBack = new();
    float pediaListScroll, pediaPageScroll;
    string typedNow = "";
    /// Kinds of page left behind by the magic rebuild (the Circles replaced the techs; traditions, policy cards and governments
    /// are gone): their pages are not listed.
    static readonly HashSet<string> PediaHidden = new() { "tech", "trad", "policy", "gov" };
    static IEnumerable<PediaEntry> PediaShown => Pedia.Order.Where(e => !PediaHidden.Contains(e.Cat));

    void OpenPedia(string? page = null)
    {
        Pedia.Build(s, sight.player, fresh: true);
        pediaOpen = true; pediaTyping = false;
        if (page != null && Pedia.Get(page) is PediaEntry e) { pediaPage = page; pediaCat = e.Cat; }
        pediaPage ??= Pedia.Order.FirstOrDefault(p => p.Cat == pediaCat)?.Id;
    }

    void GoPage(string id)
    {
        if (Pedia.Get(id) == null || id == pediaPage) return;
        if (pediaPage != null) pediaBack.Add(pediaPage);
        pediaPage = id; pediaPageScroll = 0; Sfx.Tap();
    }

    /// While the search box has the keys, they type into it (and do nothing else).
    void PediaTyping()
    {
        if (!pediaOpen || !pediaTyping) return;
        foreach (char ch in typedNow) if (!char.IsControl(ch) && pediaSearch.Length < 40) { pediaSearch += ch; pediaListScroll = 0; }
        if (keysNow.Contains(8) && pediaSearch.Length > 0) { pediaSearch = pediaSearch[..^1]; pediaListScroll = 0; }
        if (keysNow.Contains(13)) { pediaTyping = false; var first = Pedia.Search(pediaSearch).FirstOrDefault(e => !PediaHidden.Contains(e.Cat)); if (first != null) GoPage(first.Id); }
        else if (keysNow.Contains(27)) { pediaTyping = false; if (pediaSearch == "") { } else pediaSearch = ""; }
        keysNow.Clear();
    }

    bool PediaPanel()
    {
        if (!pediaOpen) return false;
        float W = scrW, H = scrH, w = MathF.Min(1180, W - 60), h = MathF.Min(760, H - 80), x = (W - w) / 2, y = (H - h) / 2 + 10;
        uiRects.Add((0, 0, W, H));
        Eng.Box(0, 0, W, H, 0, new Rgba(0, 0, 0, 0.5f));
        Panel(x, y, w, h);
        Eng.Text(x + 22, y + 36, "ENCYCLOPEDIA", fontHead, Gold);
        if (Button(x + w - 44, y + 12, 28, 26, "×", true, 27)) { pediaOpen = false; return true; }
        if (pediaBack.Count > 0 && Button(x + w - 130, y + 12, 76, 26, "Back", true, 8)) { pediaPage = pediaBack[^1]; pediaBack.RemoveAt(pediaBack.Count - 1); pediaPageScroll = 0; }

        // the search box
        float sx = x + 210, sw = 300;
        bool hovS = mx >= sx && mx < sx + sw && my >= y + 12 && my < y + 40;
        Eng.Box(sx, y + 12, sw, 28, 6, new Rgba(0, 0, 0, 0.35f));
        Eng.Ring(sx, y + 12, sw, 28, 6, 1, pediaTyping ? Gold : Edge);
        string st = pediaSearch == "" && !pediaTyping ? "Search…" : pediaSearch + (pediaTyping && ((int)(time * 2) & 1) == 0 ? "|" : "");
        Eng.Text(sx + 10, y + 31, st, fontSmall, pediaSearch == "" && !pediaTyping ? Ink2 : Ink);
        if (leftClick && !clickUsed) { if (hovS) { clickUsed = true; pediaTyping = true; } else pediaTyping = false; }
        if (pediaSearch != "" && Button(sx + sw + 6, y + 12, 28, 28, "×", true, 0)) { pediaSearch = ""; pediaTyping = false; }

        float top = y + 56, bottom = y + h - 14;
        // the kinds
        float cx = x + 14, cy = top;
        foreach (var (k, name) in T.panels.pedia.cats)
        {
            if (PediaHidden.Contains(k) || !Pedia.Order.Any(e => e.Cat == k)) continue;
            bool on = pediaSearch == "" && pediaCat == k;
            bool hov = mx >= cx && mx < cx + 160 && my >= cy && my < cy + 30;
            if (on || hov) Eng.Box(cx, cy, 160, 30, 6, on ? new Rgba(0.93f, 0.74f, 0.41f, 0.18f) : new Rgba(1, 1, 1, 0.05f));
            Eng.Text(cx + 12, cy + 21, name, fontSmall, on ? Gold : Ink);
            if (hov && leftClick && !clickUsed) { clickUsed = true; pediaCat = k; pediaSearch = ""; pediaTyping = false; pediaListScroll = 0; Sfx.Tap(); if (Pedia.Order.FirstOrDefault(e => e.Cat == k) is PediaEntry first) GoPage(first.Id); }   // a kind opens on its first page
            cy += 32;
        }

        // the pages of the kind, or what the search finds
        var list = pediaSearch != "" ? Pedia.Search(pediaSearch).Where(e => !PediaHidden.Contains(e.Cat)).ToList() : Pedia.Order.Where(e => e.Cat == pediaCat).ToList();
        float lx = x + 186, lw = 250, rowH = 28;
        Eng.Box(lx, top, lw, bottom - top, 6, new Rgba(0, 0, 0, 0.2f));
        if (pediaSearch != "") Eng.Text(lx + 10, top - 4, T.panels.pedia.results(list.Count), fontSmall, Ink2);
        if (mx >= lx && mx < lx + lw && my >= top && my < bottom && wheelNow != 0) pediaListScroll = MathF.Max(0, MathF.Min(pediaListScroll - wheelNow * 40, list.Count * rowH - (bottom - top) + 8));
        Eng.Clip(lx, top + 4, lw, bottom - top - 8);
        for (int k = 0; k < list.Count; k++)
        {
            float ry = top + 4 + k * rowH - pediaListScroll;
            if (ry + rowH < top || ry > bottom) continue;
            var e = list[k]; bool on = e.Id == pediaPage;
            bool hov = mx >= lx && mx < lx + lw && my >= MathF.Max(ry, top) && my < MathF.Min(ry + rowH, bottom);
            if (on || hov) Eng.Box(lx + 4, ry, lw - 8, rowH - 2, 5, on ? new Rgba(0.93f, 0.74f, 0.41f, 0.18f) : new Rgba(1, 1, 1, 0.05f));
            string t = e.Title; while (t.Length > 3 && Eng.Width(t, fontSmall) > lw - 30) t = t[..^2];
            Eng.Text(lx + 14, ry + 19, t == e.Title ? t : t + "…", fontSmall, on ? Gold : Ink);
            if (hov && leftClick && !clickUsed) { clickUsed = true; GoPage(e.Id); }
        }
        if (list.Count == 0) Eng.Text(lx + 14, top + 24, T.panels.pedia.noMatch, fontSmall, Ink2);
        Eng.Unclip();

        // the page
        float px = lx + lw + 20, pw = x + w - px - 20;
        if (pediaPage == null || Pedia.Get(pediaPage) is not PediaEntry pg) return true;
        var lines = new List<(string text, int face, Rgba c, float dx, string? link)>();
        void Para(string text, int face, Rgba c) { foreach (var l in Wrap(text, face, pw - 8)) lines.Add((l, face, c, 0, null)); lines.Add(("", fontSmall, c, 0, null)); }
        if (pg.Summary != "") Para(pg.Summary, fontBody, Ink);
        foreach (var (label, value) in pg.Facts)
        {
            var vs = Wrap(value, fontSmall, pw - 190);
            for (int i = 0; i < vs.Count; i++) lines.Add(((i == 0 ? label + "\t" : "\t") + vs[i], fontSmall, Ink, 180, null));
        }
        if (pg.Facts.Count > 0) lines.Add(("", fontSmall, Ink, 0, null));
        foreach (var p in pg.Text) Para(p, fontSmall, Ink);
        var rel = pg.Related.Where(r => Pedia.Get(r) is PediaEntry re && !PediaHidden.Contains(re.Cat)).ToList();
        if (rel.Count > 0)
        {
            lines.Add((T.panels.pedia.seeAlso.ToUpperInvariant(), fontSmall, Gold, 0, null));
            foreach (var r in rel) lines.Add(("· " + Pedia.Get(r)!.Title + "  (" + T.panels.pedia.cat1.GetValueOrDefault(Pedia.Get(r)!.Cat, "") + ")", fontSmall, Ink, 0, r));
        }
        Eng.Text(px, top + 20, pg.Title, fontHead, Gold);
        Eng.Text(px, top + 42, T.panels.pedia.cat1.GetValueOrDefault(pg.Cat, pg.Cat), fontSmall, Ink2);
        float ptop = top + 58;
        float total = lines.Sum(l => l.text == "" ? 8f : Eng.LineHeight(l.face) + 2);
        if (mx >= px && mx < px + pw && my >= ptop && my < bottom && wheelNow != 0) pediaPageScroll = MathF.Max(0, MathF.Min(pediaPageScroll - wheelNow * 40, total - (bottom - ptop) + 10));
        Eng.Clip(px - 4, ptop, pw + 8, bottom - ptop);
        float ly = ptop + 16 - pediaPageScroll;
        foreach (var (text, face, c, dx, link) in lines)
        {
            float lh = text == "" ? 8f : Eng.LineHeight(face) + 2;
            if (text != "" && ly > ptop - lh && ly < bottom + lh)
            {
                int tab = text.IndexOf('\t');
                if (tab >= 0) { Eng.Text(px, ly, text[..tab], face, Ink2); Eng.Text(px + dx, ly, text[(tab + 1)..], face, c); }
                else if (link != null)
                {
                    bool hov = mx >= px && mx < px + Eng.Width(text, face) && my >= ly - lh + 4 && my < ly + 4 && my >= ptop && my < bottom;
                    Eng.Text(px, ly, text, face, hov ? Gold : c);
                    if (hov) Eng.Line(px + 10, ly + 3, px + Eng.Width(text, face), ly + 3, 1, Gold);
                    if (hov && leftClick && !clickUsed) { clickUsed = true; GoPage(link); }
                }
                else Eng.Text(px, ly, text, face, c);
            }
            ly += lh;
        }
        Eng.Unclip();
        return true;
    }
}

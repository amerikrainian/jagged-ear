using System;
using System.Collections.Generic;
using System.Linq;
using JaggedEar.Core.Input;
using JaggedEar.Core.Strings;
using JaggedEar.Core.Text;
using JaggedEar.Module.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JaggedEar.Module.Screens
{
    /// <summary>One thing on a page of How to Play: a line, or a table by its rows, headers first.</summary>
    internal struct HelpItem
    {
        public string Line;
        public List<string[]> Table;
    }

    /// <summary>
    /// A page of How to Play as text. The labels that point into a picture are one line, a card shown as an
    /// example is read title first, a chart of cells is a table, and a term stands with its definition.
    /// </summary>
    internal static class HelpPageReader
    {
        private const float CaptionSize = 20.5f; // the body is set in 22 and up

        // A page never changes once it is laid out, which takes it some frames; the screen is built many
        // times a second.
        private static Transform _page;
        private static float _since;
        private static List<HelpItem> _items;

        public static List<HelpItem> Read(Transform page)
        {
            if (page != _page)
            {
                _page = page;
                _since = Time.unscaledTime;
                _items = null;
                // A page just made has its texts nowhere yet, and the first of them is read at once.
                Canvas.ForceUpdateCanvases();
                if (page is RectTransform rect) LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
            if (_items != null) return _items;
            var items = Items(page);
            if (Time.unscaledTime - _since > 1f) _items = items;
            return items;
        }

        private static List<HelpItem> Items(Transform page)
        {
            var items = new List<HelpItem>();
            var done = new HashSet<object>();
            var texts = WidgetWalk.Texts(page).Where(t => Shown(t, page)).OrderBy(t => t.transform.parent.name.StartsWith("Header") && t.transform.parent.parent == page ? 0 : 1).ToList();
            var definitions = new Dictionary<TMP_Text, TMP_Text>(); // by term
            foreach (var text in texts)
            {
                var term = Term(text, Top(text.transform, page));
                if (term != null) definitions[term] = text;
            }
            foreach (var text in texts)
            {
                var card = Above(text.transform, page, n => n.StartsWith("CardView", StringComparison.Ordinal));
                if (card != null) { if (done.Add(card)) Card(items, card, page); continue; }
                var chart = Above(text.transform, page, n => n == "Action Chart");
                if (chart != null) { if (done.Add(chart)) Pairs(items, chart); continue; }

                var top = Top(text.transform, page);
                if (text.transform.parent.name.StartsWith("Player Marker") || Over(text.transform) != null) continue; // no picture's label; read with its card
                if (IsCaption(text, page))
                {
                    if (!done.Add(top)) continue;
                    var labels = texts.Where(t => Top(t.transform, page) == top && IsCaption(t, page)).Select(t => RulebookText.Line(t.text)).Where(HasLetters).Distinct().ToList();
                    if (labels.Count > 0) items.Add(new HelpItem { Line = Strings.F("help_page.picture", string.Join(", ", labels)) });
                    continue;
                }
                if (definitions.ContainsValue(text)) continue; // read with its term
                if (definitions.TryGetValue(text, out var defined))
                {
                    // A term that is only an icon says no more than its definition.
                    string term = System.Text.RegularExpressions.Regex.Replace(text.text, "<[^>]*>", "").Trim().Length == 0 ? "" : RulebookText.Line(text.text) + ": ";
                    items.Add(new HelpItem { Line = term + RulebookText.Line(defined.text) });
                    continue;
                }
                string marker = "marker." + text.transform.parent.name.Trim().ToLowerInvariant();
                string lead = Above(text.transform, page, n => n == "Planning Indicator Chart") != null && Strings.Has(marker) ? Strings.Get(marker) + ": " : "";
                foreach (string line in RulebookText.Lines(text.text)) if (HasLetters(line)) items.Add(new HelpItem { Line = lead + line });
            }
            return items.Select(Worded).Where(i => i.Table != null || HasLetters(i.Line)).ToList();
        }

        // The page's mouse instructions as keys and choices.
        private static HelpItem Worded(HelpItem item)
            => item.Table != null ? item : new HelpItem { Line = RulebookMouse.Words(item.Line, key => InputManager.Find(key)?.BindingsDisplay ?? key) };

        // An example card: its title, then its parts in the order the game builds them, the adversary's
        // levels as a table.
        private static void Card(List<HelpItem> items, Transform card, Transform page)
        {
            var parts = card.GetComponentsInChildren<TMP_Text>().Where(t => Shown(t, page) && !string.IsNullOrWhiteSpace(t.text)
                && !(t.name.EndsWith("Title Label") && t.transform.parent.name.Contains("Label")) && t.name != "Speed Title Label" && t.name != "Target Type Label" && t.name != "Artist Label").ToList();
            var levels = parts.Select(t => t.transform.parent).Where(r => r.name.Contains("Row")).Distinct().ToList();
            var lines = new List<string>();
            foreach (var text in parts.Where(t => !levels.Contains(t.transform.parent)).OrderBy(t => t.name == "Title Label" && !t.transform.parent.name.Contains("(Clone)") ? 0 : 1))
                foreach (string line in RulebookText.Lines(text.text))
                {
                    if (text.name == "Cost Label") lines.Add(Strings.F("cost.is", line));
                    else if (line.Length <= 3 && lines.Count > 0) lines[lines.Count - 1] += ", " + line; // "TERROR LEVEL, II"
                    else lines.Add(line);
                }
            var caption = Caption(card);
            if (caption != null && lines.Count > 0) lines[0] = RulebookText.Line(caption.text) + ": " + lines[0];
            items.AddRange(lines.Select(l => new HelpItem { Line = l }));
            if (levels.Count > 0)
                items.Add(new HelpItem { Table = levels.Select(r => parts.Where(t => t.transform.parent == r).Select(t => RulebookText.Line(t.text)).ToArray()).ToList() });
        }

        // What stands over an example card: "full power card".
        private static TMP_Text Caption(Transform card)
        {
            var holder = card.parent;
            for (int up = 0; up < 2 && holder != null; up++, holder = holder.parent)
                foreach (Transform child in holder)
                    if (holder.name.Contains("Card") && child.GetComponent<TMP_Text>() is TMP_Text text && text != null) return text;
            return null;
        }

        // The card a text is the caption of, or null.
        private static Transform Over(Transform text)
        {
            var card = text.parent.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("CardView", StringComparison.Ordinal));
            return card != null && Caption(card)?.transform == text ? card : null;
        }

        // A chart of two columns, cell after cell.
        private static void Pairs(List<HelpItem> items, Transform chart)
        {
            var cells = chart.GetComponentsInChildren<TMP_Text>().Select(t => RulebookText.Line(t.text)).ToList();
            items.Add(new HelpItem { Table = Enumerable.Range(0, cells.Count / 2).Select(i => new[] { cells[2 * i], cells[2 * i + 1] }).ToList() });
        }

        // The text whose definition this is, or null: a definition lies under its term or beside it.
        private static TMP_Text Term(TMP_Text text, Transform top)
        {
            var over = text.transform.parent.GetComponent<TMP_Text>();
            if (over != null) return over;
            return text.name == "Definition" ? top.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t => t.name == "Word") : null;
        }

        private static bool IsCaption(TMP_Text text, Transform page)
        {
            if (text.fontSize > CaptionSize || text.name == "Word") return false;
            for (var t = text.transform.parent; t != null && t != page; t = t.parent) if (t.GetComponent<Image>() != null) return true;
            return false;
        }

        private static bool Shown(TMP_Text text, Transform page)
        {
            float alpha = text.color.a;
            for (var t = text.transform; t != null && t != page; t = t.parent) { var group = t.GetComponent<CanvasGroup>(); if (group != null) alpha *= group.alpha; }
            return text.enabled && alpha > 0.05f;
        }

        private static Transform Above(Transform from, Transform page, Func<string, bool> named)
        {
            for (var t = from.parent; t != null && t != page; t = t.parent) if (named(t.name)) return t;
            return null;
        }

        private static Transform Top(Transform from, Transform page)
        {
            while (from.parent != null && from.parent != page) from = from.parent;
            return from;
        }

        private static bool HasLetters(string line) => line.Any(char.IsLetter);
    }
}

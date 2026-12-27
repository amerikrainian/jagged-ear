using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JaggedEar.Module.UI
{
    /// <summary>
    /// The widgets and texts a mouse could reach now, in reading order: every active Selectable whose
    /// centre a click would land on, and every shown text outside them that nothing covers. A popup thus
    /// hides whatever it is drawn over, with no knowledge of the popup. It searches the whole scene, so
    /// it serves the fallback screen alone and is walked a few times a second, not per frame.
    /// </summary>
    internal static class WidgetWalk
    {
        private const float RowHeight = 24f; // screen pixels: controls this close in height read as a row

        public static List<Component> Reachable()
        {
            var found = new List<Component>();
            var es = EventSystem.current;
            if (es == null) return found;
            var hits = new List<RaycastResult>();
            foreach (var widget in Object.FindObjectsOfType<Selectable>())
            {
                if (!Usable(widget)) continue;
                var top = TopAt(es, Centre(widget), hits);
                if (top != null && (top.transform.IsChildOf(widget.transform) || widget.transform.IsChildOf(top.transform))) found.Add(widget);
            }
            var widgets = new HashSet<Transform>(found.Select(w => w.transform));
            foreach (var text in Object.FindObjectsOfType<TMP_Text>())
            {
                if (string.IsNullOrWhiteSpace(text.Content()) || text.color.a < 0.05f || !Visible(text) || Under(text.transform, widgets)) continue;
                if (Captions(text)) continue; // a covered or offscreen widget's
                var top = TopAt(es, Centre(text), hits);
                if (top != null && !Related(top.transform, text.transform)) continue;
                found.Add(text);
            }
            return InOrder(found);
        }

        /// <summary>The shown widgets and texts of one panel, in reading order; what covers the panel is
        /// the caller's to know.</summary>
        public static List<Component> In(GameObject panel)
        {
            var found = new List<Component>();
            if (panel == null || !panel.activeInHierarchy) return found;
            foreach (var widget in panel.GetComponentsInChildren<Selectable>())
                if (Usable(widget)) found.Add(widget);
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
                if (!string.IsNullOrWhiteSpace(text.Content()) && !Captions(text) && Visible(text)) found.Add(text);
            return InOrder(found);
        }

        /// <summary>Every text of a page that scrolls, on the screen or not, in reading order.</summary>
        public static List<TMP_Text> Texts(Transform page)
            => InOrder(page.GetComponentsInChildren<TMP_Text>().Where(t => !string.IsNullOrWhiteSpace(t.Content())).Cast<Component>().ToList()).Cast<TMP_Text>().ToList();

        private static List<Component> InOrder(List<Component> found)
        {
            float scale = Mathf.Max(1f, UnityEngine.Screen.height / 1080f);
            return found.OrderByDescending(c => Mathf.Round(Centre(c).y / (RowHeight * scale))).ThenBy(c => Centre(c).x).ToList();
        }

        private static GameObject TopAt(EventSystem es, Vector2 point, List<RaycastResult> hits)
        {
            hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = point }, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        // A text under what was hit, or beside it in the same panel, is not covered by it.
        private static bool Related(Transform hit, Transform text)
            => text.IsChildOf(hit) || hit.IsChildOf(text) || (hit.parent != null && text.IsChildOf(hit.parent));

        private static bool Under(Transform t, HashSet<Transform> widgets)
        {
            for (; t != null; t = t.parent)
                if (widgets.Contains(t)) return true;
            return false;
        }

        private static bool Usable(Selectable widget) => !(widget is Scrollbar) && !IsBackdrop(widget) && Visible(widget);

        // The game makes a dialog's whole panel a button, to catch clicks beside its real ones: a widget
        // with widgets inside it is such a backdrop, and the texts on it are the dialog's own.
        private static bool IsBackdrop(Selectable widget)
        {
            if (!(widget is Button)) return false;
            // Or a wordless picture laid beneath it, for the same clicks.
            if ((widget.name.Contains("Background") || widget.name.Contains("Blocking")) && widget.GetComponentInChildren<TMP_Text>() == null) return true;
            foreach (var inner in widget.GetComponentsInChildren<Selectable>())
                if (inner != widget) return true;
            return false;
        }

        private static bool Captions(TMP_Text text)
        {
            var widget = text.GetComponentInParent<Selectable>();
            return widget != null && !IsBackdrop(widget);
        }

        private static bool Visible(Component c)
        {
            if (!c.gameObject.activeInHierarchy) return false;
            foreach (var group in c.GetComponentsInParent<CanvasGroup>())
                if (group.alpha < 0.05f) return false;
            var p = Centre(c);
            return p.x >= 0 && p.y >= 0 && p.x <= UnityEngine.Screen.width && p.y <= UnityEngine.Screen.height;
        }

        internal static Vector2 Centre(Component c)
        {
            var rect = c.transform as RectTransform;
            var canvas = c.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas : null;
            var camera = root == null || root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera != null ? root.worldCamera : Camera.main;
            var world = rect != null ? rect.TransformPoint(rect.rect.center) : c.transform.position;
            return RectTransformUtility.WorldToScreenPoint(camera, world);
        }
    }
}

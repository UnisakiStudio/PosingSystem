using System;
using System.Linq;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEngine;
using Entry = jp.unisakistudio.posingsystemeditor.PosingSystemMenuLayout.Entry;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed partial class PosingSystemMenuWheel
    {
        private static readonly Color Back = new(.055f, .09f, .12f);
        private static readonly Color Edge = new(.19f, .32f, .37f);
        private static readonly Color Accent = new(.35f, .92f, .83f);
        private static readonly Color Muted = new(.60f, .73f, .76f);
        private static readonly Color Ink = new(.93f, .98f, .98f);
        private string folderPath = "", pressed;
        private int page;
        private Vector2 down, dragPoint;
        private bool dragging;
        private int navigationPress;

        private static GUIStyle Style(int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var style = new GUIStyle(EditorStyles.label) { alignment = align, fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, clipping = TextClipping.Clip,
                padding = new RectOffset() };
            style.normal.textColor = color;
            return style;
        }

        private static Vector2 Direction(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
        }

        private static void Disc(Vector2 at, float radius, Color color)
        {
            Handles.color = color;
            Handles.DrawSolidDisc(at, Vector3.forward, radius);
        }

        private bool initializedPoseIds;

        internal void Draw(SerializedObject serialized, PosingSystem ps, Action repaint)
        {
            if (!initializedPoseIds || Event.current.type == EventType.MouseDown || Event.current.type == EventType.KeyDown)
            {
                PosingSystemMenuLayout.PreparePoseIds(ps);
                initializedPoseIds = true;
            }
            var layout = PosingSystemMenuLayout.Read(ps);
            if (layout.UnresolvedLegacyPoses.Count > 0)
                EditorGUILayout.HelpBox(PosingSystemLocalization.Format("以前のメニュー配置を復元できないポーズ: {0}",
                    string.Join(", ", layout.UnresolvedLegacyPoses)), MessageType.Warning);
            var folder = layout.Find(folderPath) ?? layout.Root;
            if (folder == null) return;
            folderPath = folder.Path;
            int control = GUIUtility.GetControlID(FocusType.Passive);

            var items = folder.Children;
            var last = Math.Max(0, (items.Count - 2) / 7);
            page = Mathf.Clamp(page, 0, last);
            var visible = items.Skip(page * 7).Take(page < last ? 7 : 8).ToArray();
            int slots = 1 + visible.Length + (page < last ? 1 : 0);
            // Keep a game-sized wheel in a narrow Inspector by moving the palette below it.
            bool stacked = EditorGUIUtility.currentViewWidth < 540f;
            float wheelHeight = stacked ? Mathf.Clamp(EditorGUIUtility.currentViewWidth + 52f, 280f, 455f) : 455f;
            var panel = GUILayoutUtility.GetRect(0, wheelHeight + (stacked ? 174f : 0f), GUILayout.ExpandWidth(true));
            var area = panel;
            area.height = wheelHeight;
            area.width = stacked ? panel.width : Mathf.Min(366f, panel.width * .64f);
            var create = new Rect(area.x + 8, area.yMax - 39, 44, 32);
            var trash = new Rect(area.xMax - 42, area.yMax - 40, 34, 34);
            var palette = stacked
                ? new Rect(panel.x, area.yMax + 6, panel.width, panel.height - area.height - 6)
                : new Rect(area.xMax + 6, panel.y, Mathf.Max(1, panel.xMax - area.xMax - 6), panel.height);
            DrawPalette(palette, ps, layout, control);
            if (GUI.Button(create, new GUIContent("", PosingSystemLocalization.Text("フォルダを新規作成")), GUIStyle.none))
                PopupWindow.Show(create, new FolderPopup(name =>
                {
                    serialized.Update();
                    Save(serialized, PosingSystemMenuLayout.Folder, NewId(), folder.Path, name: name);
                    PosingSystemEditorChangeUtility.Apply(serialized);
                    repaint();
                }));
            var center = new Vector2(area.center.x, area.y + (area.height - 39) / 2);
            float radius = Mathf.Min((area.width - 8) / 2, (area.height - 101) / 2);
            if (radius < 5) return;
            var e = Event.current;
            var pointer = dragging && e.type == EventType.Repaint ? dragPoint : e.mousePosition;
            var offset = pointer - center;
            float distance = offset.magnitude;
            float step = 360f / Mathf.Max(1, slots);
            float angle = Mathf.Repeat(Mathf.Atan2(offset.x, -offset.y) * Mathf.Rad2Deg + step / 2, 360);
            int hit = slots > 0 && distance >= radius * .31f && distance <= radius ?
                Mathf.Min(slots - 1, Mathf.FloorToInt(angle / step)) : -1;
            var target = hit > 0 && hit <= visible.Length ? visible[hit - 1] : null;
            bool back = hit == 0;
            var source = adding ? layout.Source(pressed) : layout.Find(pressed);
            bool canTrash = dragging && !adding && source?.Parent != null;
            bool trashHover = canTrash && (pointer - trash.center).sqrMagnitude <= trash.width * trash.width / 4;
            bool inside = dragging && target != null && target.Folder && distance < radius * .80f;
            bool after = Mathf.Repeat(angle, step) > step / 2;
            var previous = new Rect(area.xMax - 78, area.y + 8, 28, 26);
            var next = new Rect(area.xMax - 37, area.y + 8, 28, 26);
            int navigate = page > 0 && previous.Contains(pointer) ? -1 :
                page < last && (next.Contains(pointer) || hit == visible.Length + 1) ? 1 : 0;
            bool pageDrop = dragging && (navigate != 0 || (back && page > 0));
            int destinationPage = navigate != 0 ? page + navigate : page - 1;
            // Each event starts with a fresh projection of the saved menu. Hit-test its
            // original sectors so the preview cannot change the target under a stationary mouse.
            Entry parent = inside ? target : back && page == 0 ? folder.Parent : back || target != null ? folder : null;
            Entry before = back ? (page == 0 ? folder : items[page * 7 - 1]) : inside || target == null ? null : after ?
                items.ElementAtOrDefault(items.IndexOf(target) + 1) : target;
            if (distance < radius * .31f && (adding || folder.Children.Count == 0)) parent = folder;
            if (pageDrop)
            {
                parent = folder;
                // The slot index is in the final order, after taking out the dragged occurrence.
                int slot = navigate > 0 ? destinationPage * 7 : page * 7 - 1;
                before = items.Where(item => adding || item != source).ElementAtOrDefault(slot);
            }
            bool projected = false;
            if (dragging && source != null)
            {
                if (adding)
                {
                    var preview = layout.Place("@preview", source, null, parent, before);
                    if (preview != null) { source = preview; projected = true; }
                }
                else projected = layout.Move(source, parent, before);
            }
            if (e.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(area, Back);
                EditorGUI.DrawRect(new Rect(area.x, area.y, area.width, 2), Accent);
                bool crossLevel = projected && parent != folder;
                int position = projected ? parent.Children.IndexOf(source) : -1;
                // Keep the original sectors under the cursor when a drop would leave this folder.
                var shownLast = last;

                var entries = visible;
                if (projected && !crossLevel && !pageDrop)
                {
                    shownLast = Math.Max(0, (items.Count - 2) / 7);

                    entries = items.Skip(page * 7).Take(page < shownLast ? 7 : 8).ToArray();
                }
                int count = 1 + entries.Length + (page < shownLast ? 1 : 0);
                float sector = 360f / count;
                var trail = Breadcrumb(folder);
                GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - (shownLast > 0 ? 105 : 26), 27),
                    trail, Style(15, Ink, true, TextAnchor.MiddleLeft));
                if (shownLast > 0)
                {
                    GUI.Label(previous, "‹", Style(21, page > 0 ? Accent : Edge));
                    GUI.Label(new Rect(previous.x + 20, previous.y, 29, 26), (page + 1) + "/" + (shownLast + 1), Style(10, Muted));
                    GUI.Label(next, "›", Style(21, page < shownLast ? Accent : Edge));
                }
                Handles.BeginGUI();
                var old = Handles.color;
                Disc(center, radius + 2, Edge);
                Disc(center, radius, Back);
                for (int i = 0; i < count; i++)
                {
                    var entry = i > 0 && i <= entries.Length ? entries[i - 1] : null;
                    float start = sector * (i - .5f);
                    var direction = Direction(start + .65f);
                    bool highlight = projected && (crossLevel || pageDrop ? i == hit : entry == source);
                    bool hovered = projected ? highlight : hit == i;
                    Handles.color = hovered ? new Color(.13f,.38f,.40f) :
                        (i % 2 == 0 ? new Color(.13f,.20f,.25f) : new Color(.115f,.18f,.22f));
                    Handles.DrawSolidArc(center, Vector3.forward, direction, sector - 1.3f, radius - 2);
                    if (highlight)
                    {
                        Handles.color = Accent;
                        Handles.DrawWireArc(center, Vector3.forward, direction, sector - 1.3f, radius - 4, 3);
                    }
                    var pos = center + Direction(i * sector) * (radius * .685f);
                    float labelWidth = Mathf.Min(radius * .95f, count <= 1 ? radius : 2 * radius * .72f * Mathf.Sin(Mathf.PI / count) + 12);
                    var label = i == 0 ? PosingSystemLocalization.Text("戻る") : entry?.Label ?? "•••";
                    float iconSize = radius * .37f;
                    var iconRect = new Rect(pos.x - iconSize / 2, pos.y - iconSize * .83f, iconSize, iconSize);
                    var icon = entry?.Icon;
                    if (icon != null) GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
                    else GUI.Label(iconRect, i == 0 ? "↶" : entry == null ? "•••" : entry.Folder ? "▸" : "●", Style(Mathf.Max(12, Mathf.RoundToInt(iconSize * .65f)), Accent, true));
                    var captionY = pos.y + iconSize * .17f;
                    var caption = new Rect(pos.x - labelWidth / 2, captionY, labelWidth, Mathf.Min(radius * .32f, center.y + radius - captionY));
                    var captionStyle = Style(Mathf.Clamp(Mathf.RoundToInt(radius * .115f), 12, 21), hovered ? Color.white : Ink, true);
                    captionStyle.alignment = TextAnchor.UpperCenter;
                    captionStyle.wordWrap = true;
                    if (i == 0 || entry != null) GUI.Label(caption, new GUIContent(label, label), captionStyle);
                }
                Disc(center, radius * .315f, projected ? Accent : Edge);
                Disc(center, radius * .303f, Back);
                var middle = new Rect(center.x - radius * .28f, center.y - 17, radius * .56f, 34);
                GUI.Label(middle, projected ? "#" + (position + 1) : "EX", Style(21, Accent, true));
                DrawCornerActions(create, trash, !dragging && create.Contains(pointer), canTrash, trashHover);
                Handles.color = old;
                Handles.EndGUI();
                string status = trashHover ? source.Label + "   →   " + PosingSystemLocalization.Text("ゴミ箱") : projected ? source.Label + "   →   " + (crossLevel ? Breadcrumb(parent) : trail) + (pageDrop ? "   ›   " + (destinationPage + 1) + "/" + (last + 1) : "") + "   ·   #" + (position + 1) :
                    dragging ? source?.Label : target?.Label;
                GUI.Label(new Rect(area.x + 8, area.yMax - 64, area.width - 16, 26),
                    status ?? PosingSystemLocalization.Text("ドラッグで並べ替え、上の「戻る」にドロップで親メニューへ"),
                    Style(11, dragging ? Accent : Muted));
            }

            GUI.Label(trash, new GUIContent("", PosingSystemLocalization.Text("ゴミ箱")), GUIStyle.none);
            if (e.type == EventType.ContextClick && PosingSystemMenuLayout.CanRemove(target))
            {
                var menu = new GenericMenu();
                menu.AddItem(new GUIContent(PosingSystemLocalization.Text("削除")), false, () =>
                {
                    serialized.Update();
                    var current = PosingSystemMenuLayout.Read(ps);
                    var placement = current.Find(target.Path);
                    if (!PosingSystemMenuLayout.CanRemove(placement)) return;
                    SaveDeletion(serialized, current, placement, PosingSystemMenuLayout.Remove);
                    if (PosingSystemEditorChangeUtility.Apply(serialized)) PosingSystemFeatureUtility.Synchronize(ps, true);
                    repaint();
                });
                menu.ShowAsContext(); e.Use();
            }
            // Navigation requires a complete click on the same button. A release belonging
            // to an item drag must never open the page underneath it.
            int navigation = navigate != 0 ? navigate : back && page > 0 ? -1 :
                back && folder.Parent != null ? -2 : 0;
            if (!dragging && GUIUtility.hotControl == 0 && e.type == EventType.MouseDown &&
                e.button == 0 && area.Contains(e.mousePosition))
            {
                if (navigation != 0)
                {
                    navigationPress = navigation;
                    down = e.mousePosition;
                    GUIUtility.hotControl = control;
                }
                else if (target != null) { pressed = target.Path; down = e.mousePosition; GUIUtility.hotControl = control; }
                e.Use(); repaint();
            }
            else if (GUIUtility.hotControl == control && navigationPress != 0)
            {
                if (e.type == EventType.MouseDrag && (e.mousePosition - down).sqrMagnitude > 16)
                {
                    Cancel(); e.Use();
                }
                else if (e.type == EventType.MouseUp && e.button == 0)
                {
                    if (navigationPress == navigation)
                    {
                        if (navigation == -2) { folderPath = folder.Parent.Path; page = 0; }
                        else page += navigation;
                    }
                    Cancel(); e.Use(); repaint();
                }
                else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Cancel(); e.Use(); }
            }
            else if (GUIUtility.hotControl == control && pressed != null)
            {
                if (e.type == EventType.MouseDrag)
                {
                    dragPoint = e.mousePosition;
                    dragging |= (e.mousePosition - down).sqrMagnitude > 16;
                    e.Use(); repaint();
                }
                else if (e.type == EventType.MouseUp)
                {
                    if (dragging && source != null)
                    {
                        if (trashHover) SaveDeletion(serialized, layout, source, PosingSystemMenuLayout.Trash);
                        else if (projected)
                        {
                            if (adding) SaveCopy(serialized, pressed, parent.Path, before?.Path);
                            else Save(serialized, "", source.Path, parent.Path, before?.Path);
                        }
                    }
                    else if (!adding && target != null && target == source && target.Folder) { folderPath = target.Path; page = 0; }
                    Cancel(); e.Use(); repaint();
                }
                else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Cancel(); e.Use(); repaint(); }
            }
            if (e.type == EventType.MouseMove) repaint();
        }

        private static void DrawCornerActions(Rect create, Rect trash, bool folderHover, bool canTrash, bool trashHover)
        {
            Vector2 c = create.center;
            // A pill-shaped button and a circular drop target have distinct silhouettes.
            Color fill = folderHover ? Edge : new Color(.12f, .21f, .25f);
            for (int inset = 0; inset <= 1; inset++)
            {
                float r = create.height / 2 - inset;
                Color color = inset == 0 ? (folderHover ? Accent : Muted) : fill;
                float halfBar = (create.width - create.height) / 2;
                Disc(c - Vector2.right * halfBar, r, color);
                Disc(c + Vector2.right * halfBar, r, color);
                EditorGUI.DrawRect(new Rect(c.x - halfBar, c.y - r, 2 * halfBar, 2 * r), color);
            }
            Handles.color = Ink;
            Handles.DrawAAPolyLine(2.5f, c + new Vector2(1, 6), c + new Vector2(-10, 6),
                c + new Vector2(-10, -7), c + new Vector2(-4, -7), c + new Vector2(-1, -4),
                c + new Vector2(7, -4), c + new Vector2(7, -1));
            Handles.color = Accent;
            Handles.DrawAAPolyLine(3, c + new Vector2(3, 4), c + new Vector2(12, 4));
            Handles.DrawAAPolyLine(3, c + new Vector2(7.5f, -.5f), c + new Vector2(7.5f, 8.5f));

            c = trash.center;
            Color rim = canTrash ? new Color(1, .55f, .52f) : Muted;
            Disc(c, trash.width / 2, rim);
            Disc(c, trash.width / 2 - (canTrash ? 2 : 1), trashHover ? new Color(.60f, .17f, .18f) : Back);
            Handles.color = trashHover ? Color.white : rim;
            Handles.DrawAAPolyLine(2.5f, c + new Vector2(-8, -5), c + new Vector2(8, -5));
            Handles.DrawAAPolyLine(2.5f, c + new Vector2(-3, -8), c + new Vector2(3, -8));
            Handles.DrawAAPolyLine(2.5f, c + new Vector2(-6, -2), c + new Vector2(-5, 7),
                c + new Vector2(5, 7), c + new Vector2(6, -2));
        }

        private static string Breadcrumb(Entry folder)
        {
            string trail = "Expression Menu";
            for (var node = folder; node.Parent != null; node = node.Parent)
                trail = trail.Insert("Expression Menu".Length, "  ›  " + node.Label);
            return trail;
        }

        private void Cancel()
        {
            GUIUtility.hotControl = 0;
            dragging = false;
            navigationPress = 0;
            pressed = null;
            adding = false;
        }
    }
}

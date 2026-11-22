using System;
using System.Linq;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEngine;
using Entry = jp.unisakistudio.posingsystemeditor.PosingSystemMenuLayout.Entry;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed class PosingSystemMenuWheel
    {
        private static readonly Color Back = new(.055f, .09f, .12f);
        private static readonly Color Edge = new(.19f, .32f, .37f);
        private static readonly Color Accent = new(.35f, .92f, .83f);
        private static readonly Color Muted = new(.60f, .73f, .76f);
        private static readonly Color Ink = new(.93f, .98f, .98f);
        private string folderPath = "", pressed;
        private int page;
        private Vector2 down;
        private bool dragging;
        private double pageHoverTime;
        private int hoverDirection;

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

        internal void Draw(SerializedObject serialized, PosingSystem ps, Action repaint)
        {
            var layout = PosingSystemMenuLayout.Read(ps);
            var folder = layout.Find(folderPath) ?? layout.Root;
            if (folder == null) return;
            folderPath = folder.Path;
            var items = folder.Children;
            var last = Math.Max(0, (items.Count - 2) / 7);
            page = Mathf.Clamp(page, 0, last);
            var visible = items.Skip(page * 7).Take(page < last ? 7 : 8).ToArray();
            int slots = visible.Length + (page < last ? 1 : 0);
            var width = EditorGUIUtility.currentViewWidth;
            var area = GUILayoutUtility.GetRect(0, Mathf.Clamp(width - 28, 245, 375) + 95, GUILayout.ExpandWidth(true));
            var center = new Vector2(area.center.x, area.y + (area.height - 95) / 2 + 48);
            float radius = Mathf.Min((area.width - 20) / 2, (area.height - 95) / 2);
            if (radius < 5) return;
            var e = Event.current;
            var offset = e.mousePosition - center;
            float distance = offset.magnitude;
            float step = 360f / Mathf.Max(1, slots);
            float angle = Mathf.Repeat(Mathf.Atan2(offset.x, -offset.y) * Mathf.Rad2Deg + step / 2, 360);
            int hit = slots > 0 && distance >= radius * .31f && distance <= radius ?
                Mathf.Min(slots - 1, Mathf.FloorToInt(angle / step)) : -1;
            var target = hit >= 0 && hit < visible.Length ? visible[hit] : null;
            bool hub = distance < radius * .31f;
            var source = layout.Find(pressed);
            bool inside = dragging && target != null && target.Folder && distance < radius * .80f;
            bool after = Mathf.Repeat(angle, step) > step / 2;
            var previous = new Rect(area.xMax - 78, area.y + 8, 28, 26);
            var next = new Rect(area.xMax - 37, area.y + 8, 28, 26);
            int navigate = page > 0 && previous.Contains(e.mousePosition) ? -1 :
                page < last && (next.Contains(e.mousePosition) || hit == visible.Length) ? 1 : 0;
            if (e.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(area, Back);
                EditorGUI.DrawRect(new Rect(area.x, area.y, area.width, 2), Accent);
                var trail = folder == layout.Root ? "Expression Menu" : "Expression Menu  ›  " + folder.Label;
                GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - (last > 0 ? 105 : 26), 27),
                    trail, Style(15, Ink, true, TextAnchor.MiddleLeft));
                if (last > 0)
                {
                    GUI.Label(previous, "‹", Style(21, page > 0 ? Accent : Edge));
                    GUI.Label(new Rect(previous.x + 20, previous.y, 29, 26), (page + 1) + "/" + (last + 1), Style(10, Muted));
                    GUI.Label(next, "›", Style(21, page < last ? Accent : Edge));
                }
                Handles.BeginGUI();
                var old = Handles.color;
                Disc(center, radius + 2, Edge);
                Disc(center, radius, Back);
                for (int i = 0; i < slots; i++)
                {
                    var entry = i < visible.Length ? visible[i] : null;
                    float start = step * (i - .5f);
                    var direction = Direction(start + .65f);
                    bool hovered = hit == i;
                    Handles.color = hovered ? new Color(.13f,.38f,.40f) :
                        (i % 2 == 0 ? new Color(.13f,.20f,.25f) : new Color(.115f,.18f,.22f));
                    Handles.DrawSolidArc(center, Vector3.forward, direction, step - 1.3f, radius - 2);
                    if (hovered && dragging && target != null && target != source && !inside)
                    {
                        var edge = Direction(after ? start + step : start);
                        Handles.color = Accent;
                        Handles.DrawAAPolyLine(4, center + edge * radius * .32f, center + edge * (radius - 2));
                    }
                    var pos = center + Direction(i * step) * (radius * .685f);
                    float labelWidth = Mathf.Min(radius * .95f, slots <= 1 ? radius : 2 * radius * .72f * Mathf.Sin(Mathf.PI / slots) + 12);
                    var label = entry?.Label ?? "•••";
                    float iconSize = Mathf.Clamp(radius * .19f, 20, 34);
                    var iconRect = new Rect(pos.x - iconSize / 2, pos.y - iconSize * .75f, iconSize, iconSize);
                    var icon = entry?.Menu.Control?.icon;
                    if (icon != null) GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
                    else GUI.Label(iconRect, entry == null ? "•••" : entry.Folder ? "▸" : "●", Style(19, Accent, true));
                    var caption = new Rect(pos.x - labelWidth / 2, pos.y + iconSize * .26f, labelWidth, 30);
                    var captionStyle = Style(radius < 145 ? 10 : 12, hovered ? Color.white : Ink, true);
                    captionStyle.wordWrap = true;
                    GUI.Label(caption, new GUIContent(label, label), captionStyle);
                }
                Disc(center, radius * .315f, hub ? Accent : Edge);
                Disc(center, radius * .303f, Back);
                var middle = new Rect(center.x - radius * .28f, center.y - 17, radius * .56f, 34);
                GUI.Label(middle, folder == layout.Root ? "EX" : "↶", Style(folder == layout.Root ? 21 : 25, Accent, true));
                Handles.color = old;
                Handles.EndGUI();
                string status = dragging ? source?.Label : target?.Label;
                GUI.Label(new Rect(area.x + 8, area.yMax - 39, area.width - 16, 33),
                    status ?? PosingSystemLocalization.Text("ドラッグで並べ替え、中央にドロップで上の階層へ"),
                    Style(11, dragging ? Accent : Muted));
            }

            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (dragging && navigate != 0)
            {
                if (hoverDirection != navigate) pageHoverTime = EditorApplication.timeSinceStartup;
                if (EditorApplication.timeSinceStartup - pageHoverTime > .55)
                {
                    page += navigate;
                    pageHoverTime = EditorApplication.timeSinceStartup;
                }
                repaint();
            }
            hoverDirection = navigate;
            if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition))
            {
                if (navigate != 0) page += navigate;
                else if (hub && folder.Parent != null) { folderPath = folder.Parent.Path; page = 0; }
                else if (target != null) { pressed = target.Path; down = e.mousePosition; GUIUtility.hotControl = control; }
                e.Use(); repaint();
            }
            else if (GUIUtility.hotControl == control && pressed != null)
            {
                if (e.type == EventType.MouseDrag)
                {
                    dragging |= (e.mousePosition - down).sqrMagnitude > 16;
                    e.Use(); repaint();
                }
                else if (e.type == EventType.MouseUp)
                {
                    if (dragging && source != null)
                    {
                        Entry parent = inside ? target : hub ? folder.Parent : target == null ? null : folder;
                        Entry before = hub ? folder : inside || target == null ? null : after ?
                            items.ElementAtOrDefault(items.IndexOf(target) + 1) : target;
                        if (layout.Move(source, parent, before))
                        {
                            var moves = serialized.FindProperty(nameof(PosingSystem.menuMoves));
                            moves.arraySize++;
                            var move = moves.GetArrayElementAtIndex(moves.arraySize - 1);
                            move.FindPropertyRelative("item").stringValue = source.Path;
                            move.FindPropertyRelative("parent").stringValue = parent.Path;
                            move.FindPropertyRelative("before").stringValue = before?.Path ?? "";
                        }
                    }
                    else if (target != null && target == source && target.Folder) { folderPath = target.Path; page = 0; }
                    Cancel(); e.Use(); repaint();
                }
                else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Cancel(); e.Use(); repaint(); }
            }
            if (e.type == EventType.MouseMove) repaint();
        }

        private void Cancel()
        {
            GUIUtility.hotControl = 0;
            dragging = false;
            pressed = null;
        }
    }
}

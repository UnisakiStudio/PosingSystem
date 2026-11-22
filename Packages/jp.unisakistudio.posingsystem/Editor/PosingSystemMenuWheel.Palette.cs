using System;
using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEngine;
using Entry = jp.unisakistudio.posingsystemeditor.PosingSystemMenuLayout.Entry;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed partial class PosingSystemMenuWheel
    {
        private bool adding, paletteOpen = true;
        private int paletteTab;
        private Vector2 paletteScroll;
        private string query = "", folderName = "";

        private static string NewId() => "@placed/" + Guid.NewGuid().ToString("N");

        private static void Save(SerializedObject serialized, string operation, string item, string parent = "",
            string before = "", string source = "", string name = "")
        {
            var list = serialized.FindProperty(nameof(PosingSystem.menuMoves));
            list.arraySize++;
            var edit = list.GetArrayElementAtIndex(list.arraySize - 1);
            // Unity duplicates the last element when growing an array.
            edit.FindPropertyRelative("operation").stringValue = operation;
            edit.FindPropertyRelative("item").stringValue = item;
            edit.FindPropertyRelative("parent").stringValue = parent;
            edit.FindPropertyRelative("before").stringValue = before ?? "";
            edit.FindPropertyRelative("source").stringValue = source;
            edit.FindPropertyRelative("folderName").stringValue = name;
        }

        internal static void SaveCopy(SerializedObject serialized, string source, string parent, string before)
        {
            var operation = PosingSystemMenuLayout.Copy;
            var feature = PosingSystemSettingsInspector.MenuAdditions.FirstOrDefault(s =>
                PosingSystemMenuLayout.FeatureId(s.Path) == source);
            if (feature != null)
            {
                var property = serialized.FindProperty(feature.Path);
                bool active = property.boolValue;
                if (feature.Path == "features.breathingControl")
                {
                    active &= PosingSystemFeatureUtility.UsesBreathing((PosingSystem)serialized.targetObject);
                    serialized.FindProperty("features.breathing").boolValue = true;
                    serialized.FindProperty("additiveBreathing.enabled").boolValue = true;
                }
                property.boolValue = true;
                if (!active) operation = PosingSystemMenuLayout.Activate;
            }
            Save(serialized, operation, NewId(), parent, before, source);
        }

        private void DrawPalette(SerializedObject serialized, PosingSystemMenuLayout layout, Entry folder, int control)
        {
            paletteOpen = EditorGUILayout.Foldout(paletteOpen, PosingSystemLocalization.Text("メニュー項目をドラッグして追加"), true);
            if (!paletteOpen) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                folderName = EditorGUILayout.TextField(new GUIContent(PosingSystemLocalization.Text("フォルダ名")), folderName);
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(folderName)))
                    if (GUILayout.Button("+", GUILayout.Width(32)))
                    {
                        Save(serialized, PosingSystemMenuLayout.Folder, NewId(), folder.Path, name: folderName.Trim());
                        folderName = "";
                        GUI.FocusControl(null);
                    }
            }
            int tab = GUILayout.Toolbar(paletteTab, new[] { PosingSystemLocalization.Text("メニュー"), PosingSystemLocalization.Text("ポーズ一覧") });
            if (tab != paletteTab)
            {
                paletteScroll = Vector2.zero;
                paletteTab = tab;
                query = "";
                GUI.FocusControl(null);
            }
            query = EditorGUILayout.TextField(PosingSystemLocalization.Text("検索"), query);
            var evt = Event.current;
            var rows = Candidates(layout).Where(r => string.IsNullOrWhiteSpace(query) ||
                r.label.IndexOf(query.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0).ToArray();
            string pick = null;
            paletteScroll = EditorGUILayout.BeginScrollView(paletteScroll, GUILayout.Height(105));
            // Lay out one block so scrolling a large pose library only paints its visible rows.
            var block = GUILayoutUtility.GetRect(0, rows.Length * 22, GUILayout.ExpandWidth(true));
            var first = Mathf.Max(0, (int)(paletteScroll.y / 22) - 1);
            for (int i = first; i < Math.Min(rows.Length, first + 8); i++)
            {
                var row = new Rect(block.x, block.y + i * 22, block.width, 22);
                var data = rows[i];
                if (evt.type == EventType.Repaint)
                {
                    if ((i & 1) == 0) EditorGUI.DrawRect(row, new Color(.45f, .58f, .62f, .08f));
                    var grip = EditorGUIUtility.isProSkin ? Muted : new Color(.39f, .45f, .47f);
                    for (int y = 0; y < 3; y++)
                        for (int x = 0; x < 2; x++)
                            EditorGUI.DrawRect(new Rect(row.x + 6 + x * 4, row.center.y - 5 + y * 4, 2, 2), grip);
                    var icon = data.feature == null ? data.icon :
                        PosingSystemFeatureUtility.GetFeatureMenuIcon((PosingSystem)serialized.targetObject, data.feature);
                    if (icon != null) GUI.DrawTexture(new Rect(row.x + 22, row.y + 2, 18, 18), icon, ScaleMode.ScaleToFit);
                    PosingSystemTextGUI.Label(new Rect(row.x + 46, row.y, row.width - 46, 22), data.label, EditorStyles.label);
                }
                if (evt.type == EventType.MouseDown && evt.button == 0 && row.Contains(evt.mousePosition))
                    pick = data.id;
            }
            EditorGUILayout.EndScrollView();
            if (pick != null && GUILayoutUtility.GetLastRect().Contains(evt.mousePosition))
            {
                pressed = pick;
                adding = dragging = true;
                GUIUtility.hotControl = control;
                evt.Use();
            }
        }

        private IEnumerable<(string id, string label, Texture2D icon, string feature)> Candidates(PosingSystemMenuLayout layout)
        {
            var featureTitles = new HashSet<string>();
            if (paletteTab == 0)
                foreach (var setting in PosingSystemSettingsInspector.MenuAdditions)
                {
                    featureTitles.Add(setting.Title);
                    yield return (PosingSystemMenuLayout.FeatureId(setting.Path), PosingSystemLocalization.Text(setting.Title), null, setting.Path);
                }
            foreach (var entry in layout.Originals)
            {
                bool pose = entry.Path.StartsWith("@group/", StringComparison.Ordinal);
                if (pose != (paletteTab == 1) || featureTitles.Contains(entry.Name)) continue;
                string label = entry.Label;
                if (entry.Category != null) label = layout.Find(entry.Category)?.Label + "  ›  " + label;
                yield return (entry.Path, label, entry.Icon, null);
            }
        }
    }
}

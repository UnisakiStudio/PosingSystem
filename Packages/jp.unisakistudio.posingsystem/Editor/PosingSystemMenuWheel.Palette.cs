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
        private bool adding;
        private int paletteTab;
        private Vector2 paletteScroll;
        private string query = "";

        private static string NewId() => "@placed/" + Guid.NewGuid().ToString("N");

        private static void Save(SerializedObject serialized, string operation, string item, string parent = "",
            string before = "", string source = "", string name = "", Entry deletedFolder = null)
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
            var paths = edit.FindPropertyRelative("deletedPaths");
            var entries = deletedFolder?.Subtree().ToArray() ?? Array.Empty<Entry>();
            paths.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
                paths.GetArrayElementAtIndex(i).stringValue = entries[i].Path;
        }

        internal static void SaveDeletion(SerializedObject serialized, PosingSystemMenuLayout layout, Entry item, string operation)
        {
            foreach (var setting in PosingSystemSettingsInspector.MenuAdditions)
            {
                if (PosingSystemMenuLayout.ContainsFeature(item, setting.Path) &&
                    !PosingSystemMenuLayout.ContainsFeature(layout.Root, setting.Path, item))
                    serialized.FindProperty(setting.Path).boolValue = false;
            }
            Save(serialized, operation, item.Path, deletedFolder: item.Folder ? item : null);
        }

        internal static void RestoreFeature(SerializedObject serialized, string setting)
        {
            var ps = (PosingSystem)serialized.targetObject;
            if (ps.menuMoves == null || !ps.menuMoves.Any(edit => edit?.operation == PosingSystemMenuLayout.Trash ||
                edit?.operation == PosingSystemMenuLayout.Remove)) return;
            Save(serialized, PosingSystemMenuLayout.Restore, NewId(), source: PosingSystemMenuLayout.FeatureId(setting));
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

        private sealed class FolderPopup : PopupWindowContent
        {
            private readonly Action<string> create;
            private string name = "";
            private bool focus = true;
            internal FolderPopup(Action<string> create) { this.create = create; }
            public override Vector2 GetWindowSize() => new Vector2(228, 82);
            public override void OnGUI(Rect rect)
            {
                GUI.Label(new Rect(8, 4, 212, 18), PosingSystemLocalization.Text("フォルダ名"));
                GUI.SetNextControlName("MenuFolderName");
                name = EditorGUI.TextField(new Rect(8, 24, 212, 20), name);
                if (focus) { EditorGUI.FocusTextInControl("MenuFolderName"); focus = false; }
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(name)))
                    if (GUI.Button(new Rect(8, 50, 212, 24), "+   " + PosingSystemLocalization.Text("フォルダを新規作成")) ||
                        (!string.IsNullOrWhiteSpace(name) && Event.current.type == EventType.KeyDown &&
                         Event.current.keyCode == KeyCode.Return))
                    {
                        create(name.Trim());
                        editorWindow.Close();
                    }
            }
        }

        private void DrawPalette(Rect area, PosingSystem ps, PosingSystemMenuLayout layout, int control)
        {
            int tab = GUI.Toolbar(new Rect(area.x, area.y, area.width, 23), paletteTab,
                new[] { PosingSystemLocalization.Text("メニュー"), PosingSystemLocalization.Text("ポーズ一覧") });
            if (tab != paletteTab)
            {
                paletteScroll = Vector2.zero;
                paletteTab = tab;
                query = "";
                GUI.FocusControl(null);
            }
            var search = new Rect(area.x, area.y + 28, area.width, 20);
            query = EditorGUI.TextField(search, query, EditorStyles.toolbarSearchField);
            var evt = Event.current;
            var rows = Candidates(layout).Where(r => string.IsNullOrWhiteSpace(query) ||
                r.label.IndexOf(query.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0).ToArray();
            string pick = null;
            var viewport = new Rect(area.x, search.yMax + 5, area.width, area.yMax - search.yMax - 5);
            bool overList = viewport.Contains(evt.mousePosition);
            var block = new Rect(0, 0, Mathf.Max(1, viewport.width - 17), rows.Length * 22);
            paletteScroll = GUI.BeginScrollView(viewport, paletteScroll, block);
            var first = Mathf.Max(0, (int)(paletteScroll.y / 22));
            int end = Math.Min(rows.Length, first + Mathf.CeilToInt(viewport.height / 22) + 1);
            for (int i = first; i < end; i++)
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
                        PosingSystemFeatureUtility.GetFeatureMenuIcon(ps, data.feature);
                    if (icon != null) GUI.DrawTexture(new Rect(row.x + 22, row.y + 2, 18, 18), icon, ScaleMode.ScaleToFit);
                    PosingSystemTextGUI.Label(new Rect(row.x + 46, row.y, row.width - 46, 22), data.label, EditorStyles.label);
                }
                if (evt.type == EventType.MouseDown && evt.button == 0 && row.Contains(evt.mousePosition))
                    pick = data.id;
            }
            GUI.EndScrollView();
            if (pick != null && overList)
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

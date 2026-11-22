using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed class PosingSystemMenuLayout
    {
        internal sealed class Entry
        {
            internal string Path;
            internal ModularAvatarMenuItem Menu;
            internal Entry Parent;
            internal bool Folder;
            internal readonly List<Entry> Children = new();
            internal string Label => PosingSystemLocalization.DisplayName(
                string.IsNullOrEmpty(Menu.label) ? Menu.name : Menu.label);
        }

        internal Entry Root { get; private set; }
        private readonly Dictionary<string, Entry> byPath = new();
        internal Entry Find(string path) => path != null && byPath.TryGetValue(path, out var item) ? item : null;

        private static bool OwnChildren(ModularAvatarMenuItem item) =>
            item.Control?.type == VRCExpressionsMenu.Control.ControlType.SubMenu &&
            item.MenuSource == SubmenuSource.Children && item.menuSource_otherObjectChildren == null;

        internal static PosingSystemMenuLayout Read(PosingSystem ps, bool build = false)
        {
            var installers = ps.GetComponentsInChildren<ModularAvatarMenuInstaller>(true)
                .Where(i => i.GetComponentInParent<PosingSystem>(true) == ps &&
                    i.GetComponent<ModularAvatarMenuItem>() is ModularAvatarMenuItem item && OwnChildren(item)).ToArray();
            var installer = installers.FirstOrDefault(i => ps.SubmenuRoot != null &&
                ps.SubmenuRoot.IsChildOf(i.transform)) ?? (installers.Length == 1 ? installers[0] : null);
            var layout = new PosingSystemMenuLayout();
            if (installer == null) return layout;
            layout.Root = layout.Add(installer.GetComponent<ModularAvatarMenuItem>(), "", null);
            // Reproduce the first 3.3.0 prototype's pinned items before replaying later edits.
            if (ps.firstLevelMenuPaths != null)
                foreach (var path in ps.firstLevelMenuPaths.Distinct().Reverse())
                {
                    var item = layout.Find(path);
                    if (item != null) layout.Move(item, layout.Root, layout.Root.Children.FirstOrDefault(), build);
                }
            if (ps.menuMoves != null)
                foreach (var move in ps.menuMoves)
                    if (move != null) layout.Move(layout.Find(move.item), layout.Find(move.parent), layout.Find(move.before), build);
            return layout;
        }

        private Entry Add(ModularAvatarMenuItem menu, string path, Entry parent)
        {
            var entry = new Entry { Menu = menu, Path = path, Parent = parent, Folder = OwnChildren(menu) };
            // A duplicate path has no stable identity across a build clone.
            byPath[path] = byPath.ContainsKey(path) ? null : entry;
            parent?.Children.Add(entry);
            if (entry.Folder)
                foreach (Transform child in menu.transform)
                {
                    var item = child.GetComponent<ModularAvatarMenuItem>();
                    if (item != null && item.enabled && child.gameObject.activeSelf && !child.CompareTag("EditorOnly") &&
                        child.GetComponent<PosingSystem>() == null)
                        Add(item, path.Length == 0 ? child.name : path + "/" + child.name, entry);
                }
            return entry;
        }

        internal bool Move(Entry item, Entry parent, Entry before, bool build = false)
        {
            if (item?.Parent == null || parent == null || !parent.Folder || before == item ||
                Find(item.Path) != item || Find(parent.Path) != parent) return false;
            for (var ancestor = parent; ancestor != null; ancestor = ancestor.Parent)
                if (ancestor == item) return false;
            if (before?.Parent != parent) before = null;
            var siblings = parent.Children;
            if (item.Parent == parent && siblings.IndexOf(item) + 1 ==
                (before == null ? siblings.Count : siblings.IndexOf(before))) return false;
            item.Parent.Children.Remove(item);
            item.Parent = parent;
            siblings.Insert(before == null ? siblings.Count : siblings.IndexOf(before), item);
            if (build)
            {
                var t = item.Menu.transform;
                t.SetParent(parent.Menu.transform, false);
                t.SetAsLastSibling();
                if (before != null) t.SetSiblingIndex(before.Menu.transform.GetSiblingIndex());
            }
            return true;
        }

        internal static void Apply(PosingSystem ps)
        {
            if (ps.firstLevelMenuPaths?.Count > 0 || ps.menuMoves?.Count > 0) Read(ps, true);
        }
    }
}

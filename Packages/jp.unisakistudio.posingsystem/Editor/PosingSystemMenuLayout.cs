using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed partial class PosingSystemMenuLayout
    {
        internal sealed class Entry
        {
            internal string Path;
            internal ModularAvatarMenuItem Menu;
            internal Entry Parent, DefaultParent;
            internal ModularAvatarMenuItem OriginalMenu;
            internal Component InstallTarget;
            internal Transform Mount => InstallTarget != null ? InstallTarget.transform : Menu.transform;
            internal bool Folder;
            internal string Name, Category;
            internal bool CustomName, Added;
            internal Texture2D Image;
            internal Texture2D Icon => Menu != null ? Menu.Control?.icon : Image;
            internal readonly List<Entry> Children = new();
            internal IEnumerable<Entry> Subtree()
            {
                yield return this;
                foreach (var child in Children)
                    foreach (var descendant in child.Subtree())
                        yield return descendant;
            }
            internal string Label => CustomName ? Name : PosingSystemLocalization.DisplayName(Name);
        }

        internal Entry Root { get; private set; }
        private PosingSystem system;
        private Transform poseContainer;
        private bool building;
        private readonly Dictionary<string, Entry> byPath = new();
        internal Entry Find(string path) => path != null && byPath.TryGetValue(UpgradePath(path, legacyPosePaths), out var item) ? item : null;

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
            var layout = new PosingSystemMenuLayout { system = ps, building = build, poseContainer = ps.SubmenuRoot };
            if (installer == null) return layout;
            if (layout.poseContainer == null)
                layout.poseContainer = ps.GetComponentsInChildren<ModularAvatarMenuGroup>(true)
                    .FirstOrDefault(g => g.name == "姿勢メニュー")?.transform;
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
                    if (move != null) layout.Replay(move);
            // Only actual pose groups set USSPS_LastMenu. Keep individual shortcuts as direct toggles.
            return layout;
        }

        private Entry Add(ModularAvatarMenuItem menu, string path, Entry parent)
        {
            var entry = new Entry { Menu = menu, OriginalMenu = menu, Path = path, Parent = parent, DefaultParent = parent, Folder = OwnChildren(menu),
                Name = string.IsNullOrEmpty(menu.label) ? menu.name : menu.label };
            // A duplicate path has no stable identity across a build clone.
            byPath[path] = byPath.ContainsKey(path) ? null : entry;
            parent?.Children.Add(entry);
            if (entry.Folder)
                foreach (Transform child in menu.transform)
                {
                    if (child == poseContainer && child.gameObject.activeSelf && !child.CompareTag("EditorOnly"))
                    {
                        AddPoses(entry);
                        continue;
                    }
                    var item = child.GetComponent<ModularAvatarMenuItem>();
                    Component target = null;
                    if (item == null)
                    {
                        // MA's install target is internal. Its serialized installer identifies
                        // the control while the target itself determines its position.
                        target = child.GetComponent("ModularAvatarMenuInstallTarget");
                        var installer = target == null ? null : new UnityEditor.SerializedObject(target)
                            .FindProperty("installer")?.objectReferenceValue as ModularAvatarMenuInstaller;
                        if (installer != null && installer.enabled && installer.gameObject.activeInHierarchy &&
                            !installer.CompareTag("EditorOnly") && installer.GetComponentInParent<PosingSystem>(true) == system)
                        {
                            var installed = installer.GetComponent<ModularAvatarMenuItem>();
                            if (installed != null && !OwnChildren(installed)) item = installed;
                        }
                    }
                    if (item != null && item.enabled && child.gameObject.activeSelf && !child.CompareTag("EditorOnly") &&
                        child.GetComponent<PosingSystem>() == null)
                        Add(item, path.Length == 0 ? child.name : path + "/" + child.name, entry).InstallTarget = target;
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
                var t = item.Mount;
                var container = parent.Menu.transform;
                if (poseContainer != null && before?.Menu != null && before.Mount.parent == poseContainer && poseContainer.parent == container)
                    container = poseContainer;
                t.SetParent(container, false);
                t.SetAsLastSibling();
                if (before != null) t.SetSiblingIndex(before.Mount.GetSiblingIndex());
            }
            return true;
        }

        internal static HashSet<ModularAvatarMenuItem> Apply(PosingSystem ps)
        {
            if (!(ps.firstLevelMenuPaths?.Count > 0 || ps.menuMoves?.Count > 0)) return null;
            return new HashSet<ModularAvatarMenuItem>(Read(ps, true).byPath.Values
                .Where(e => e?.CustomName == true && e.Menu != null).Select(e => e.Menu));
        }
    }
}

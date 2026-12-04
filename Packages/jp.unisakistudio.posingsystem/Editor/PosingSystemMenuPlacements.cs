using System;
using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;
using Control = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed partial class PosingSystemMenuLayout
    {
        internal const string Copy = "copy", Folder = "folder", Remove = "remove", Activate = "activate", Trash = "trash", Restore = "restore";
        private readonly Dictionary<string, Entry> hiddenOriginals = new();
        private const string FeaturePrefix = "@feature/";
        internal static string FeatureId(string setting) => FeaturePrefix + setting;
        internal static string GroupId(string group) => "@group/" + Uri.EscapeDataString(group ?? "");
        internal static string PoseId(string group, string parameter, string name) =>
            GroupId(group) + "/" + Uri.EscapeDataString(parameter ?? "") + "/" + Uri.EscapeDataString(name ?? "");
        // Persist identities on the editable instance before recording menu edits. A build
        // that has never opened the new Inspector can still replay its legacy name paths.
        internal static void PreparePoseIds(PosingSystem system)
        {
            if (system.defines == null) return;
            var used = new HashSet<string>();
            var aliases = new Dictionary<string, string>();
            bool changed = false;
            foreach (var layer in system.defines)
            {
                if (layer?.animations == null) continue;
                foreach (var pose in layer.animations)
                {
                    if (pose == null) continue;
                    if (string.IsNullOrEmpty(pose.menuEntryId) || !used.Add(pose.menuEntryId))
                    {
                        pose.menuEntryId = Guid.NewGuid().ToString("N");
                        used.Add(pose.menuEntryId);
                        changed = true;
                    }
                    string old = PoseId(layer.menuName, layer.paramName, pose.displayName);
                    aliases[old] = aliases.ContainsKey(old) ? null : "@pose/" + pose.menuEntryId;
                }
            }
            void Update(ref string path)
            {
                var next = UpgradePath(path, aliases);
                if (path != next) { path = next; changed = true; }
            }
            if (system.menuMoves != null)
                foreach (var move in system.menuMoves.Where(m => m != null))
                {
                    Update(ref move.item); Update(ref move.parent); Update(ref move.before); Update(ref move.source);
                    if (move.deletedPaths != null)
                        for (int i = 0; i < move.deletedPaths.Length; i++) Update(ref move.deletedPaths[i]);
                }
            if (system.firstLevelMenuPaths != null)
                for (int i = 0; i < system.firstLevelMenuPaths.Count; i++)
                {
                    var old = system.firstLevelMenuPaths[i];
                    var next = UpgradePath(old, aliases);
                    if (next != old) { system.firstLevelMenuPaths[i] = next; changed = true; }
                }
            if (!changed) return;
            EditorUtility.SetDirty(system);
            PrefabUtility.RecordPrefabInstancePropertyModifications(system);
            if (system.gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(system.gameObject.scene);
        }

        private readonly Dictionary<string, string> legacyPosePaths = new();

        private static string UpgradePath(string path, Dictionary<string, string> aliases)
        {
            if (path == null || aliases.Count == 0) return path;
            if (aliases.TryGetValue(path, out var stable)) return stable ?? path;
            if (!path.StartsWith("@placed/", StringComparison.Ordinal)) return path;
            // A copied folder stores its source children's escaped paths below its own ID.
            int split = path.LastIndexOf('/');
            if (split <= "@placed".Length) return path;
            string parent = path.Substring(0, split);
            string child = Uri.UnescapeDataString(path.Substring(split + 1));
            string nextParent = UpgradePath(parent, aliases), nextChild = UpgradePath(child, aliases);
            return nextParent == parent && nextChild == child ? path : nextParent + "/" + Uri.EscapeDataString(nextChild);
        }

        internal IEnumerable<Entry> Originals => byPath.Values.Where(e => e != null && !e.Added && e.Parent != null).Concat(hiddenOriginals.Values);

        private void AddPoses(Entry parent)
        {
            // Live preview uses definitions even before the first prebuild. The build resolves the
            // actual generated controls, whose numeric values belong to this particular avatar.
            var generated = poseContainer.Cast<Transform>().Select(t => t.GetComponent<ModularAvatarMenuItem>())
                .Where(m => m != null).ToLookup(m => m.name);
            foreach (var layers in system.defines.Where(d => d?.animations != null && d.animations.Any(a => a != null && a.enabled))
                         .GroupBy(d => d.menuName))
            {
                var groupMenu = generated[layers.Key].FirstOrDefault(m => m.Control?.type == Control.ControlType.SubMenu);
                if (building && groupMenu == null) continue;
                var group = new Entry { Path = GroupId(layers.Key), Name = layers.Key, Image = layers.First().icon,
                    Parent = parent, Folder = true, Menu = groupMenu };
                Register(group);
                var toggles = groupMenu == null ? null : groupMenu.transform.Cast<Transform>()
                    .Select(t => t.GetComponent<ModularAvatarMenuItem>()).Where(m => m?.Control != null)
                    .ToLookup(m => (m.Control.parameter?.name, (int)m.Control.value));
                foreach (var layer in layers)
                    foreach (var pose in layer.animations.Where(a => a != null && a.enabled))
                    {
                        var toggle = toggles?[(layer.paramName, pose.typeParameterValue)].FirstOrDefault(m => m.name == pose.displayName);
                        if (building && toggle == null) continue;
                        string oldPath = PoseId(layers.Key, layer.paramName, pose.displayName);
                        string path = string.IsNullOrEmpty(pose.menuEntryId) ? oldPath : "@pose/" + pose.menuEntryId;
                        legacyPosePaths[oldPath] = legacyPosePaths.ContainsKey(oldPath) ? null : path;
                        Register(new Entry { Path = path,
                            Name = pose.displayName, Category = group.Path, Menu = toggle, Parent = group,
                            Image = pose.isCustomIcon && !pose.isRollover ? pose.icon : pose.previewImage ?? pose.icon });
                    }
            }
        }

        private void Register(Entry entry)
        {
            byPath[entry.Path] = byPath.ContainsKey(entry.Path) ? null : entry;
            entry.Parent.Children.Add(entry);
        }

        internal Entry Source(string key)
        {
            if (key == null || !key.StartsWith(FeaturePrefix, StringComparison.Ordinal)) return Find(key) ?? (key != null && hiddenOriginals.TryGetValue(UpgradePath(key, legacyPosePaths), out var original) ? original : null);
            var path = key.Substring(FeaturePrefix.Length);
            var setting = PosingSystemSettingsInspector.MenuAdditions.FirstOrDefault(s => s.Path == path);
            if (setting == null) return null;
            var entry = Originals.FirstOrDefault(e => PosingSystemFeatureUtility.MatchesMenuFeature(e.Menu, path) &&
                e.Menu.transform.parent?.name != PosingSystemFeatureUtility.PhotoMenuName);
            if (entry != null) return entry;
            return new Entry { Name = setting.Title, Path = key, Folder = path == "features.photography",
                Image = PosingSystemFeatureUtility.GetFeatureMenuIcon(system, path) };
        }

        internal static bool ContainsFeature(Entry entry, string setting, Entry excluded = null)
        {
            if (entry == null || entry == excluded) return false;
            if (PosingSystemFeatureUtility.MatchesMenuFeature(entry.OriginalMenu, setting)) return true;
            foreach (var child in entry.Children)
                if (ContainsFeature(child, setting, excluded)) return true;
            return false;
        }

        internal readonly HashSet<string> UnresolvedLegacyPoses = new();

        private void CheckLegacyPose(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (path.StartsWith("@placed/", StringComparison.Ordinal))
            {
                int split = path.LastIndexOf('/');
                if (split > "@placed".Length)
                {
                    CheckLegacyPose(path.Substring(0, split));
                    CheckLegacyPose(Uri.UnescapeDataString(path.Substring(split + 1)));
                }
                return;
            }
            if (!path.StartsWith("@group/", StringComparison.Ordinal)) return;
            var parts = path.Split('/');
            if (parts.Length == 4 && (!legacyPosePaths.TryGetValue(path, out var stable) || stable == null))
                UnresolvedLegacyPoses.Add(Uri.UnescapeDataString(parts[1]) + " / " + Uri.UnescapeDataString(parts[3]));
        }

        private void Replay(PosingSystem.MenuMove edit)
        {
            if (!building)
            {
                CheckLegacyPose(edit.item); CheckLegacyPose(edit.parent); CheckLegacyPose(edit.before); CheckLegacyPose(edit.source);
                if (edit.deletedPaths != null) foreach (var path in edit.deletedPaths) CheckLegacyPose(path);
            }
            var parent = Find(edit.parent);
            var before = string.IsNullOrEmpty(edit.before) ? null : Find(edit.before);
            switch (edit.operation)
            {
                case Copy:
                    var template = Source(edit.source);
                    if (template != null && template.Parent != null)
                        Place(edit.item, template, null, parent, before);
                    break;
                case Folder:
                    Place(edit.item, null, edit.folderName, parent, before);
                    break;
                case Activate:
                    var activated = Source(edit.source);
                    if (activated?.Parent != null)
                    {
                        if (Find(activated.Path) == activated) Move(activated, parent, before, building);
                        else Place(edit.item, activated, null, parent, before);
                    }
                    break;
                case Restore:
                    if (edit.source == null || !edit.source.StartsWith(FeaturePrefix, StringComparison.Ordinal)) break;
                    var original = Source(edit.source);
                    if (original?.DefaultParent != null &&
                        !ContainsFeature(Root, edit.source.Substring(FeaturePrefix.Length)))
                    {
                        var home = original.DefaultParent;
                        while (home != null && Find(home.Path) != home) home = home.DefaultParent;
                        Place(edit.item, original, null, home ?? Root, null);
                    }
                    break;
                case Trash:
                case Remove:
                    var discarded = Find(edit.item);
                    bool archive = edit.operation == Trash;
                    if (discarded?.Parent != null && (archive || CanRemove(discarded)))
                    {
                        var paths = edit.deletedPaths?.Length > 0 ? new HashSet<string>(edit.deletedPaths.Select(path => UpgradePath(path, legacyPosePaths))) : null;
                        DeleteRecorded(discarded, paths, archive);
                    }
                    break;
                default:
                    Move(Find(edit.item), parent, before, building);
                    break;
            }
        }

        private void DeleteRecorded(Entry entry, HashSet<string> paths, bool archive)
        {
            if (paths != null)
            {
                if (!paths.Contains(entry.Path)) return;
                // Retain the original folder chain (including pose type controls) for later additions.
                if (entry.Subtree().Any(child => !paths.Contains(child.Path)))
                {
                    foreach (var child in entry.Children.ToArray()) DeleteRecorded(child, paths, archive);
                    return;
                }
            }
            entry.Parent.Children.Remove(entry);
            Forget(entry, archive);
            if (!building) return;
            if (archive) entry.Mount.SetParent(system.transform, false);
            else UnityEngine.Object.DestroyImmediate(entry.Mount.gameObject);
        }

        private void Forget(Entry entry, bool archive = false)
        {
            if (archive && !entry.Added) hiddenOriginals[entry.Path] = entry;
            byPath.Remove(entry.Path);
            foreach (var child in entry.Children) Forget(child, archive);
        }

        internal static bool CanRemove(Entry entry) =>
            entry != null && entry.Added && entry.Children.All(CanRemove);

        internal Entry Place(string id, Entry source, string folderName, Entry parent, Entry before)
        {
            if (parent == null || !parent.Folder || Find(parent.Path) != parent || string.IsNullOrEmpty(id) ||
                byPath.ContainsKey(id) || (source == null && string.IsNullOrWhiteSpace(folderName))) return null;
            // Copy just the controls, never the source GameObject's components or animator.
            // Snapshot before inserting, including when making another copy inside the source.
            for (var ancestor = parent; ancestor != null; ancestor = ancestor.Parent)
                if (ancestor == source) return null;
            var entry = Duplicate(id, source, folderName, parent);
            if (before?.Parent == parent) Move(entry, parent, before, building);
            return entry;
        }

        private Entry Duplicate(string id, Entry source, string folderName, Entry parent)
        {
            var entry = new Entry { Path = id, Name = source?.Name ?? folderName, Folder = source?.Folder ?? true,
                CustomName = source?.CustomName ?? true, Category = source?.Category, Image = source?.Icon,
                OriginalMenu = source?.OriginalMenu, Added = true, Parent = parent };
            if (building)
            {
                var obj = new GameObject(entry.Name);
                obj.transform.SetParent(parent.Menu.transform, false);
                if (source?.InstallTarget != null)
                {
                    entry.InstallTarget = obj.AddComponent(source.InstallTarget.GetType());
                    EditorUtility.CopySerialized(source.InstallTarget, entry.InstallTarget);
                    entry.Menu = source.Menu;
                }
                else if (source?.Menu != null)
                {
                    entry.Menu = obj.AddComponent<ModularAvatarMenuItem>();
                    EditorUtility.CopySerialized(source.Menu, entry.Menu);
                }
                else
                {
                    entry.Menu = obj.AddComponent<ModularAvatarMenuItem>();
                    entry.Menu.Control.type = Control.ControlType.SubMenu;
                    entry.Menu.MenuSource = SubmenuSource.Children;
                    entry.Menu.Control.name = entry.Name;
                }
            }
            Register(entry);
            if (source != null)
                foreach (var child in source.Children)
                    Duplicate(id + "/" + Uri.EscapeDataString(child.Path), child, null, entry);
            return entry;
        }

        private void PreservePoseContext()
        {
            foreach (var pose in byPath.Values.Where(e => e?.Category != null && e.Menu != null))
            {
                var group = Source(pose.Category)?.Menu;
                if (group == null) continue;
                // A VRChat submenu sets its parameter while open. Outside its original type,
                // retain that contract with a one-pose submenu before the normal toggle.
                bool hasContext = false;
                for (var p = pose.Parent; p != null; p = p.Parent)
                {
                    var control = p.Menu?.Control;
                    if (control?.parameter?.name != "USSPS_LastMenu") continue;
                    hasContext = control.value == group.Control.value;
                    break;
                }
                if (hasContext) continue;
                var toggle = pose.Menu.transform;
                var wrapper = new GameObject(pose.Name).AddComponent<ModularAvatarMenuItem>();
                wrapper.transform.SetParent(toggle.parent, false);
                wrapper.transform.SetSiblingIndex(toggle.GetSiblingIndex());
                EditorUtility.CopySerialized(group, wrapper);
                wrapper.label = wrapper.Control.name = pose.Name;
                wrapper.Control.icon = pose.Menu.Control.icon;
                toggle.SetParent(wrapper.transform, false);
            }
        }
    }
}

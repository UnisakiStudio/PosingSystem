using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace jp.unisakistudio.posingsystemeditor
{
    internal static class PosingSystemMenuLayout
    {
        private static Transform Root(PosingSystem ps)
        {
            var installers = ps.GetComponentsInChildren<ModularAvatarMenuInstaller>(true)
                .Where(i => i.GetComponentInParent<PosingSystem>(true) == ps &&
                    i.GetComponent<ModularAvatarMenuItem>() is ModularAvatarMenuItem item &&
                    OwnChildren(item)).ToArray();
            return installers.FirstOrDefault(i => ps.SubmenuRoot != null &&
                ps.SubmenuRoot.IsChildOf(i.transform))?.transform ??
                (installers.Length == 1 ? installers[0].transform : null);
        }

        private static bool OwnChildren(ModularAvatarMenuItem item) =>
            item.Control?.type == VRCExpressionsMenu.Control.ControlType.SubMenu &&
            item.MenuSource == SubmenuSource.Children && item.menuSource_otherObjectChildren == null;

        private static IEnumerable<(string path, string label, Transform item)> Choices(
            Transform parent, string pathPrefix, string labelPrefix)
        {
            foreach (Transform child in parent)
            {
                var menu = child.GetComponent<ModularAvatarMenuItem>();
                if (!child.gameObject.activeSelf || child.CompareTag("EditorOnly") ||
                    child.GetComponent<PosingSystem>() != null || menu == null || !menu.enabled) continue;
                var path = pathPrefix + child.name;
                var label = labelPrefix + PosingSystemLocalization.DisplayName(
                    string.IsNullOrEmpty(menu.label) ? child.name : menu.label);
                yield return (path, label, child);
                if (OwnChildren(menu))
                    foreach (var nested in Choices(child, path + "/", label + " › "))
                        yield return nested;
            }
        }

        internal static void Draw(SerializedObject serialized, PosingSystem ps)
        {
            var root = Root(ps);
            if (root == null) return;
            var paths = serialized.FindProperty(nameof(PosingSystem.firstLevelMenuPaths));
            var selected = Enumerable.Range(0, paths.arraySize)
                .Select(i => paths.GetArrayElementAtIndex(i).stringValue).ToList();
            foreach (var choice in Choices(root, "", ""))
            {
                var index = selected.IndexOf(choice.path);
                if (EditorGUILayout.ToggleLeft(choice.label, index >= 0) == (index >= 0)) continue;
                if (index >= 0) { paths.DeleteArrayElementAtIndex(index); selected.RemoveAt(index); }
                else
                {
                    paths.arraySize++;
                    paths.GetArrayElementAtIndex(paths.arraySize - 1).stringValue = choice.path;
                    selected.Add(choice.path);
                }
            }
        }

        // Called on the build clone, after optional controls exist and before MA reads the menu.
        internal static void Apply(PosingSystem ps)
        {
            if (ps.firstLevelMenuPaths == null || ps.firstLevelMenuPaths.Count == 0) return;
            var root = Root(ps);
            if (root == null) return;
            // Resolve all choices first so moving a submenu cannot invalidate a child's path.
            var selected = Choices(root, "", "").ToLookup(c => c.path);
            var position = 0;
            foreach (var path in ps.firstLevelMenuPaths.Distinct())
            {
                var matches = selected[path];
                if (matches.Count() != 1) continue;
                var item = matches.First().item;
                item.SetParent(root, false);
                item.SetSiblingIndex(position++);
            }
        }
    }
}

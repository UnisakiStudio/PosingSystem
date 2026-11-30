using System;
using System.Collections.Generic;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace jp.unisakistudio.posingsystemeditor
{
    // Inspector-only checks. Other tools can repair some of these references at build time.
    internal sealed class PosingSystemAvatarInspection
    {
        internal sealed class Finding
        {
            internal string Code, Label;
            internal readonly List<(UnityEngine.Object target, string detail)> Locations = new();
            internal int Index;
            internal int Count => Locations.Count;
            internal UnityEngine.Object Target => Locations[Index].target;
            internal string Detail => Locations[Index].detail;
        }

        private VRCAvatarDescriptor target;
        private int revision = -1;
        private double nextStart;
        private IEnumerator<int> work;
        private Action repaint;
        private List<Finding> pending;
        internal List<Finding> Results { get; private set; } = new List<Finding>();

        internal void Request(VRCAvatarDescriptor avatar, Action onComplete)
        {
            if (avatar != target || (avatar == null && !ReferenceEquals(target, null)))
            {
                Stop();
                target = avatar;
            }
            if (avatar == null || work != null || revision == PosingSystemHierarchyBadge.Revision ||
                EditorApplication.timeSinceStartup < nextStart) return;
            revision = PosingSystemHierarchyBadge.Revision;
            nextStart = EditorApplication.timeSinceStartup + 2;
            repaint = onComplete;
            pending = new List<Finding>();
            work = Scan(avatar, pending).GetEnumerator();
            EditorApplication.update += Tick;
        }

        internal void Stop()
        {
            EditorApplication.update -= Tick;
            work?.Dispose();
            work = null;
            repaint = null;
            target = null;
            revision = -1;
            nextStart = 0;
            Results.Clear();
        }

        private void Tick()
        {
            if (target == null || EditorApplication.isCompiling) { Stop(); return; }
            var deadline = EditorApplication.timeSinceStartup + .001;
            for (int i = 0; i < 48; i++)
            {
                if (!work.MoveNext())
                {
                    EditorApplication.update -= Tick;
                    work.Dispose();
                    work = null;
                    Results = pending;
                    repaint?.Invoke();
                    return;
                }
                if (EditorApplication.timeSinceStartup >= deadline) return;
            }
        }

        internal static IEnumerable<int> Scan(VRCAvatarDescriptor avatar, List<Finding> findings)
        {
            void Note(string code, string label, UnityEngine.Object obj, string detail)
            {
                var finding = findings.Find(f => f.Code == code);
                if (finding == null)
                {
                    finding = new Finding { Code = code, Label = label };
                    findings.Add(finding);
                }
                finding.Locations.Add((obj, detail));
            }

            var menus = new Queue<VRCExpressionsMenu>();
            var visited = new HashSet<VRCExpressionsMenu>();
            void VisitMenu(VRCExpressionsMenu menu)
            {
                if (menu != null && visited.Add(menu)) menus.Enqueue(menu);
            }
            if (avatar.customExpressions) VisitMenu(avatar.expressionsMenu);
            var nodes = new Stack<(Transform node, int child)>();
            var items = new List<ModularAvatarMenuItem>();
            var installers = new List<ModularAvatarMenuInstaller>();
            nodes.Push((avatar.transform, -1));
            while (nodes.Count > 0)
            {
                yield return 0;
                var (node, child) = nodes.Pop();
                if (node == null) continue;
                if (child < 0)
                {
                    if (node != avatar.transform && node.GetComponent<VRCAvatarDescriptor>() != null) continue;
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) > 0)
                        Note("PS082", "Missing Script", node.gameObject, node.name);
                    // Null is valid for a clip with an authored roll; a broken serialized reference is not.
                    var system = node.GetComponent<PosingSystem>();
                    if (system != null && system.defines != null)
                    {
                        for (int layer = 0; system != null && system.defines != null && layer < system.defines.Count; layer++)
                        {
                            var poses = system.defines[layer]?.animations;
                            if (poses == null) continue;
                            for (int index = 0; index < poses.Count; index++)
                            {
                                yield return 0;
                                if (system == null || index >= poses.Count) break;
                                var pose = poses[index];
                                if (pose == null || !pose.enabled || !pose.isRollover || pose.rolloverSideAnimation != null) continue;
                                using var serialized = new SerializedObject(system);
                                var reference = serialized.FindProperty($"defines.Array.data[{layer}].animations.Array.data[{index}].rolloverSideAnimation");
                                if (reference != null && reference.objectReferenceInstanceIDValue != 0)
                                {
                                    var category = system.defines[layer].menuName;
                                    if (string.IsNullOrWhiteSpace(category)) category = PosingSystemLocalization.FormatFor(system, "カテゴリ{0}", layer + 1);
                                    Note("PS074", "AnimationClip · Missing", system, PosingSystemLocalization.DisplayName(category) + " / " + PosingSystemDiagnostics.PoseName(pose, index));
                                }
                            }
                        }
                        if (node == null) continue;
                    }
                    node.GetComponents(items);
                    foreach (var item in items)
                    {
                        yield return 0;
                        if (item == null || item.Control?.type != VRCExpressionsMenu.Control.ControlType.SubMenu ||
                            item.MenuSource != SubmenuSource.MenuAsset) continue;
                        if (item.Control.subMenu == null) Note("PS083", "MA Menu Item · Sub Menu → None", item, node.name);
                        else VisitMenu(item.Control.subMenu);
                    }
                    if (node == null) continue;
                    node.GetComponents(installers);
                    foreach (var installer in installers) if (installer != null) VisitMenu(installer.menuToAppend);
                    child = 0;
                }
                if (child < node.childCount)
                {
                    nodes.Push((node, child + 1));
                    nodes.Push((node.GetChild(child), -1));
                }
            }
            while (menus.Count > 0)
            {
                var menu = menus.Dequeue();
                for (int i = 0; menu != null && menu.controls != null && i < menu.controls.Count; i++)
                {
                    yield return 0;
                    if (menu == null || menu.controls == null || i >= menu.controls.Count) break;
                    var control = menu.controls[i];
                    if (control == null) Note("PS084", "Expressions Menu · Control → None", menu, menu.name + " [" + (i + 1) + "]");
                    else if (control.type == VRCExpressionsMenu.Control.ControlType.SubMenu)
                    {
                        if (control.subMenu == null) Note("PS085", "Expressions Menu · Sub Menu → None", menu, menu.name + " / " + control.name);
                        else VisitMenu(control.subMenu);
                    }
                }
                yield return 0;
            }
        }
    }
}

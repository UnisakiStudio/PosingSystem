using System;
using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;
using Issue = jp.unisakistudio.posingsystemeditor.PosingSystemDiagnostics.Issue;
using ValueType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.ValueType;

namespace jp.unisakistudio.posingsystemeditor
{
    internal static class PosingSystemParameterConflicts
    {
        internal const string Action = "ポーズシステム側の名前と型は変更せず、もう一方の型を合わせてください。";
        internal const string Copy = "コピーを作成して型を修正";
        internal const string Fix = "このパラメーターの型を修正";

        // Resolve scoped MA renames from the declaration to the avatar. Internal names never collide outside their scope.
        private static string Resolve(ModularAvatarParameters source, ParameterConfig parameter, Transform root)
        {
            if (parameter.internalParameter || parameter.isPrefix || parameter.syncType == ParameterSyncType.NotSynced ||
                string.IsNullOrWhiteSpace(parameter.nameOrPrefix)) return null;
            var name = string.IsNullOrEmpty(parameter.remapTo) ? parameter.nameOrPrefix : parameter.remapTo;
            for (var t = source.transform == root ? null : source.transform.parent; t != null; t = t.parent)
            {
                var parent = t.GetComponent<ModularAvatarParameters>();
                if (parent?.parameters != null)
                    foreach (var map in parent.parameters)
                    {
                        if (map.isPrefix || map.nameOrPrefix != name) continue;
                        if (map.internalParameter) return null;
                        if (!string.IsNullOrEmpty(map.remapTo)) name = map.remapTo;
                        break;
                    }
                if (t == root) break;
            }
            return name;
        }

        internal sealed class Conflict
        {
            internal string Name;
            internal ParameterSyncType Expected;
            internal Object Source;
            internal int Index;
            internal bool Repairable;
            internal Issue Issue;
        }

        private static bool Known(string name) => name.StartsWith("USSPS_", StringComparison.Ordinal) ||
            name is "SitShallow" or "SitDeep" or "SitSleepUp" or "SitSleepDown" or "SitStand" or
                "VirtualLoveType" or "KawaiiPosing_IsDown" or "HeadTrackingLock" or "HandTrackingLock" or "LocomotionLock";

        internal static IEnumerable<Conflict> Find(PosingSystem ps)
            => Find(ps, PosingSystemEditor.HasKawaiiSitting(ps.GetAvatar()));

        internal static IEnumerable<Conflict> Find(PosingSystem ps, bool sitting)
        {
            var avatar = ps.GetAvatar();
            if (avatar == null) yield break;
            var components = avatar.GetComponentsInChildren<ModularAvatarParameters>(true)
                .Where(c => c.parameters != null && PosingSystemConflicts.Included(c, avatar)).ToArray();
            var types = new Dictionary<string, ParameterSyncType>();
            var owned = new HashSet<string>();
            var ambiguous = new HashSet<string>();
            foreach (var c in components.Where(c => c.GetComponentInParent<PosingSystem>(true) == ps))
                foreach (var p in c.parameters)
                {
                    var name = Resolve(c, p, avatar.transform);
                    if (name == null) continue;
                    if (types.TryGetValue(name, out var prior) && prior != p.syncType) ambiguous.Add(name);
                    types[name] = p.syncType;
                    if (name == p.nameOrPrefix && Known(name)) owned.Add(name);
                }

            Conflict Compare(string name, string actual, Object source, int index, string label, bool direct)
            {
                if (sitting && (name == "SitShallow" || name == "SitDeep")) return null;
                if (name == null || !types.TryGetValue(name, out var expected) || expected.ToString() == actual) return null;
                return new Conflict {
                    Name = name, Expected = expected, Source = source, Index = index,
                    Repairable = direct && owned.Contains(name) && !ambiguous.Contains(name),
                    Issue = new Issue("PS089", "[MA-0006] " + name + " · " + label + " (" + actual + ") → Posing System (" + expected + ")",
                        Action, MessageType.Warning, source)
                };
            }
            var asset = avatar.expressionParameters;
            if (asset != null && asset.parameters != null)
                for (var i = 0; i < asset.parameters.Length; i++)
                {
                    var p = asset.parameters[i];
                    if (p == null) continue;
                    var conflict = Compare(p.name, p.valueType.ToString(), asset, i, "VRCExpressionParameters / " + asset.name, true);
                    if (conflict != null) yield return conflict;
                }
            foreach (var c in components)
            {
                var system = c.GetComponentInParent<PosingSystem>(true);
                if (system == ps) continue;
                for (var i = 0; i < c.parameters.Count; i++)
                {
                    var p = c.parameters[i];
                    var name = Resolve(c, p, avatar.transform);
                    var conflict = Compare(name, p.syncType.ToString(), c, i,
                        "MA Parameters / " + AnimationUtility.CalculateTransformPath(c.transform, avatar.transform),
                        system == null && name == p.nameOrPrefix && !EditorUtility.IsPersistent(c));
                    if (conflict != null) yield return conflict;
                }
            }
        }

        internal static bool Repair(PosingSystem ps, Issue issue)
        {
            // Re-read the live entry: the Inspector may have been open while a list was reordered or replaced.
            var item = Find(ps).FirstOrDefault(c => c.Repairable && c.Source == issue.Context && c.Issue.Summary == issue.Summary);
            if (item == null) return false;
            var avatar = ps.GetAvatar();
            if (item.Source is VRCExpressionParameters asset)
            {
                if (EditorUtility.IsPersistent(avatar) || !Enum.TryParse<ValueType>(item.Expected.ToString(), out var type)) return false;
                var copy = Object.Instantiate(asset);
                copy.parameters[item.Index].valueType = type;
                var path = AssetDatabase.GenerateUniqueAssetPath("Assets/PosingSystem_ExpressionParameters.asset");
                AssetDatabase.CreateAsset(copy, path);
                if (AssetDatabase.GetAssetPath(copy) != path) return false;
                Undo.RecordObject(avatar, Copy);
                avatar.expressionParameters = copy;
                Changed(avatar);
            }
            else if (item.Source is ModularAvatarParameters ma)
            {
                Undo.RecordObject(ma, Fix);
                var p = ma.parameters[item.Index];
                p.syncType = item.Expected;
                ma.parameters[item.Index] = p;
                Changed(ma);
            }
            else return false;
            PosingSystemHierarchyBadge.InvalidateAll();
            return true;
        }

        private static void Changed(Component component)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorUtility.SetDirty(component);
        }
    }
}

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

namespace jp.unisakistudio.posingsystemeditor
{
    internal static class PosingSystemConflicts
    {
        internal static bool Included(Component item, VRCAvatarDescriptor avatar)
        {
            if (item == null || item.GetComponentInParent<VRCAvatarDescriptor>(true) != avatar) return false;
            for (var t = item.transform; t != null; t = t.parent)
            {
                if (t.CompareTag("EditorOnly")) return false;
                if (t == avatar.transform) return true;
            }
            return false;
        }

        internal static void Collect(PosingSystem ps, VRCAvatarDescriptor avatar, List<Issue> issues)
        {
            string PathOf(Component component) => AnimationUtility.CalculateTransformPath(component.transform, avatar.transform);
            // MA reads inactive children too. Our Resolving pass removes repeated common animators first.
            var replacements = avatar.GetComponentsInChildren<ModularAvatarMergeAnimator>(true)
                .Where(m => m.mergeAnimatorMode == MergeAnimatorMode.Replace && Included(m, avatar));
            foreach (var group in replacements.GroupBy(m => m.layerType))
            {
                var seen = new HashSet<string>();
                var effective = group.Where(m =>
                {
                    var eraser = m.GetComponent<DuplicateEraser>();
                    return eraser == null || PosingSystemHierarchy.InactiveChild(m.transform, avatar.transform) != null ||
                        seen.Add(eraser.ID);
                }).ToList();
                if (effective.Count < 2) continue;
                var target = effective.FirstOrDefault(m => m.GetComponentInParent<PosingSystem>(true) == null) ?? effective.Last();
                issues.Add(new Issue("PS086", "[MA-0012] MA Merge Animator · " + group.Key + " · Replace × " + effective.Count +
                    "\n" + string.Join("\n", effective.Select(PathOf)),
                    "同じレイヤーを置き換える設定は1つだけにしてください。", MessageType.Error, target));
            }
            foreach (var replace in avatar.GetComponentsInChildren<ModularAvatarReplaceObject>(true))
                if (Included(replace, avatar) && replace.targetObject?.Get(replace) == null)
                    issues.Add(new Issue("PS087", "[MA-0008] MA Replace Object → None\n" + PathOf(replace),
                        "置き換え先を指定してください。", MessageType.Error, replace));
            foreach (var armature in avatar.GetComponentsInChildren<ModularAvatarMergeArmature>(true))
            {
                if (!Included(armature, avatar) || armature.mergeTarget == null) continue;
                var target = armature.mergeTargetObject;
                if (target != null && target.transform.IsChildOf(armature.transform))
                    issues.Add(new Issue("PS088", "MA Merge Armature · " + PathOf(armature) + " → " + PathOf(target.transform),
                        "統合先には自分自身や子オブジェクトを指定できません。", MessageType.Error, armature));
            }
        }
    }
}

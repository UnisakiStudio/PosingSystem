using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Pose = jp.unisakistudio.posingsystem.PosingSystem.AnimationDefine;

namespace jp.unisakistudio.posingsystemeditor
{
    internal static class PosingSystemPoseRecovery
    {
        // Look up the product, not a local prefab variant or the common base prefab.
        // A fully unpacked object still has its product component and variant.
        internal static PosingSystem Original(PosingSystem target)
        {
            var guid = target.GetType().FullName switch
            {
                "jp.unisakistudio.kawaiiposing.KawaiiPosing" => "ebbb07b93f9f2a6409f9eb86f5f4a75c",
                "jp.unisakistudio.coolposing.CoolPosing" => "84563ad9369145fa83c96027f436eec9",
                "jp.unisakistudio.chibiposing.ChibiPosing" => "1a92b8a88f821b045941fa0727a1124e",
                "jp.unisakistudio.virtuallove.VirtualLove" => new SerializedObject(target).FindProperty("isBoy")?.boolValue switch
                {
                    true => "3d0690cd5e3cb534d84ad9db0b898076",
                    false => "7ba638e559344a94ab99fba1318ed6ac",
                    _ => null
                },
                _ => null
            };
            if (guid == null) return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return null;
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<PosingSystem>();
            return original && target.GetType() == original.GetType() ? original : null;
        }

        // Shipped entries do not have a stable menuEntryId. Neither list order nor
        // generated parameter values identify a pose after edits.
        private static IEnumerable<(string param, string state, int group, Pose pose)> Rows(PosingSystem system)
        {
            if (system.defines == null) yield break;
            foreach (var layer in system.defines)
            {
                if (layer?.animations == null) continue;
                foreach (var pose in layer.animations)
                    if (pose != null && !string.IsNullOrWhiteSpace(pose.displayName))
                        yield return (layer.paramName, layer.stateMachineName, layer.locomotionTypeValue, pose);
            }
        }

        internal static bool CanEdit(PosingSystem system) =>
            system && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorUtility.IsPersistent(system) &&
            system.gameObject.scene.IsValid() && !EditorSceneManager.IsPreviewScene(system.gameObject.scene);

        private static IEnumerable<(Pose target, Pose source)> Candidates(PosingSystem system)
        {
            if (!CanEdit(system)) yield break;
            var original = Original(system);
            if (!original) yield break;

            var source = Rows(original).ToLookup(r => (r.param, r.state, r.group, r.pose.displayName));
            foreach (var group in Rows(system).GroupBy(r => (r.param, r.state, r.group, r.pose.displayName)))
            {
                // Include disabled rows in the uniqueness test, but never edit them.
                var matches = source[group.Key];
                if (group.Count() != 1 || matches.Count() != 1) continue;
                var pose = group.First().pose;
                var stock = matches.First().pose;
                if (!pose.enabled || !stock.animationClip || stock.isMotionTime != pose.isMotionTime ||
                    (pose.isMotionTime && stock.motionTimeParamName != pose.motionTimeParamName)) continue;
                if (pose.animationClip && pose.animationClip != stock.animationClip) continue;
                if (pose.isRollover && pose.rolloverSideAnimation && pose.rolloverSideAnimation != stock.rolloverSideAnimation) continue;
                if (!pose.animationClip || (pose.isRollover && stock.isRollover &&
                    !pose.rolloverSideAnimation && stock.rolloverSideAnimation))
                    yield return (pose, stock);
            }
        }

        internal static int Count(PosingSystem system) => Candidates(system).Count();

        internal static int Restore(PosingSystem system)
        {
            // The scene or the product can change while the Inspector is open.
            var repairs = Candidates(system).ToList();
            if (repairs.Count == 0) return 0;
            Undo.RecordObject(system, "Restore standard pose animations");
            foreach (var (pose, stock) in repairs)
            {
                if (!pose.animationClip) pose.animationClip = stock.animationClip;
                if (pose.isRollover && stock.isRollover && !pose.rolloverSideAnimation && stock.rolloverSideAnimation)
                    pose.rolloverSideAnimation = stock.rolloverSideAnimation;
            }
            PosingSystemEditorChangeUtility.MarkChanged(system);
            return repairs.Count;
        }
    }
}

using System;
using jp.unisakistudio.posingsystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemAdjustmentOwnershipTests
    {
        private string folder;
        private PosingSystem first;
        private PosingSystem second;

        [SetUp]
        public void SetUp()
        {
            var id = AssetDatabase.CreateFolder("Assets", "AdjustmentOwnership_" + Guid.NewGuid().ToString("N"));
            folder = AssetDatabase.GUIDToAssetPath(id);
            Assert.That(folder, Does.StartWith("Assets/AdjustmentOwnership_"));
            first = new GameObject("SameAvatar").AddComponent<PosingSystem>();
            second = new GameObject("SameAvatar").AddComponent<PosingSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            if (first != null) Object.DestroyImmediate(first.gameObject);
            if (second != null) Object.DestroyImmediate(second.gameObject);
            if (folder != null && folder.StartsWith("Assets/AdjustmentOwnership_", StringComparison.Ordinal))
                AssetDatabase.DeleteAsset(folder);
        }

        private static EditorCurveBinding Knee => EditorCurveBinding.FloatCurve(
            string.Empty, typeof(Animator), HumanTrait.MuscleName[PosingSystemAvatarAdjustmentUtility.LeftKneeMuscleIndex]);

        private AnimationClip Generate(PosingSystem system, float knee)
        {
            var values = new float[HumanTrait.MuscleCount];
            values[PosingSystemAvatarAdjustmentUtility.LeftKneeMuscleIndex] = knee;
            var clip = PosingSystemAvatarAdjustmentUtility.SaveGeneratedClip(system, values, folder);
            Assert.IsTrue(clip != null && EditorUtility.IsPersistent(clip));
            system.avatarSpecificAdjustmentClip = clip;
            return clip;
        }

        [Test]
        public void SameNameAndDuplicatedReferenceDoNotOverwriteExistingOffsets()
        {
            var initial = Generate(first, 0.25f);
            second.avatarSpecificAdjustmentClip = initial;
            var changed = Generate(second, -0.25f);
            Assert.AreNotSame(initial, changed);
            Assert.AreEqual(0.25f, AnimationUtility.GetEditorCurve(initial, Knee).Evaluate(0f));
            Assert.AreEqual(-0.25f, AnimationUtility.GetEditorCurve(changed, Knee).Evaluate(0f));
            second.name = "Renamed";
            Assert.AreSame(changed, Generate(second, -0.25f));
            Assert.AreSame(initial, Generate(second, 0.25f));
            Assert.AreEqual(2, AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }).Length);
        }

        [Test]
        public void MatchingLegacyReferenceSurvivesAndWrongLegacyOffsetsAreReplacedOnlyOnOwner()
        {
            var legacy = new AnimationClip { frameRate = 60f };
            AnimationUtility.SetEditorCurve(legacy, Knee, AnimationCurve.Constant(0f, 1f / 60f, 0.5f));
            AssetDatabase.CreateAsset(legacy, folder + "/AvatarSpecificPoseAdjustment.anim");
            first.avatarSpecificAdjustmentClip = second.avatarSpecificAdjustmentClip = legacy;
            Assert.AreSame(legacy, Generate(first, 0.5f));
            var replacement = Generate(second, 0f);
            Assert.AreNotSame(legacy, replacement);
            Assert.IsEmpty(AnimationUtility.GetCurveBindings(replacement));
            Assert.AreSame(legacy, first.avatarSpecificAdjustmentClip);
            Assert.AreEqual(0.5f, AnimationUtility.GetEditorCurve(legacy, Knee).Evaluate(0f));
        }

        [Test]
        public void EditedFileIsPreservedAndRegenerationReusesTheReplacementAfterReimport()
        {
            var original = Generate(first, 0.125f);
            AnimationUtility.SetEditorCurve(original, Knee, AnimationCurve.Constant(0f, 1f / 60f, 0.75f));
            EditorUtility.SetDirty(original);
            AssetDatabase.SaveAssetIfDirty(original);
            var replacement = Generate(second, 0.125f);
            Assert.AreNotSame(original, replacement);
            Assert.AreEqual(0.75f, AnimationUtility.GetEditorCurve(original, Knee).Evaluate(0f));
            var path = AssetDatabase.GetAssetPath(replacement);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            second.avatarSpecificAdjustmentClip = null;
            Assert.AreEqual(path, AssetDatabase.GetAssetPath(Generate(second, 0.125f)));
            Assert.AreEqual(2, AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }).Length);
        }
    }
}

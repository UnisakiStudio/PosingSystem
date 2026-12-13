using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public partial class PosingSystemHumanoidFeatureTests
    {
        const string ReusablePoseLabel = "ReuseTestPose";

        PosingSystem NewReusablePose(out AnimationClip clip)
        {
            var ps = DefaultIdleSettings(false, false);
            EnsureDefaultIdleTestFolder();
            clip = Clip();
            // Unity can rename the main clip to match its filename during import.
            // The menu label is an independent input, so set it explicitly.
            AssetDatabase.CreateAsset(clip, testFolder + "/Pose.anim");
            ps.defines.Add(new PosingSystem.LayerDefine("Sleep", "Sleep", "SitSleepUp", 30, "Sleep",
                new List<PosingSystem.AnimationDefine> { new() { displayName = ReusablePoseLabel, animationClip = clip } }));
            return ps;
        }

        PosingSystem BuildReusablePose(out AnimationClip clip, out ModularAvatarMenuItem item)
        {
            var ps = NewReusablePose(out clip);
            PrebuildPersistedSettings(ps);
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.True, "A completed ordinary prebuild must be reusable.");
            item = root.GetComponentsInChildren<ModularAvatarMenuItem>(true)
                .Single(m => m.Control?.name == ReusablePoseLabel && m.Control.parameter?.name == "SitSleepUp");
            return ps;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PrebuildReuse_FailedControllerCommitRequiresConversionEvenAfterRevertingSettings(bool prebuilt)
        {
            var ps = NewReusablePose(out var clip);
            if (prebuilt) PrebuildPersistedSettings(ps);
            var original = PosingSystemConverter.GetCommonMergeAnimator(ps).animator;
            var edits = ps.defines[0].animations;
            edits.Add(new PosingSystem.AnimationDefine(clip, "Additional"));
            Assert.That(PosingSystemConverter.IsPosingSystemDataUpdated(ps), Is.True);

            const string failure = "Interrupted controller commit";
            var observer = PosingSystemProfiling.Timed;
            try
            {
                PosingSystemProfiling.Timed = (sample, elapsed) =>
                {
                    if (sample == "Posing: Session.Match") throw new System.InvalidOperationException(failure);
                };
                var error = Assert.Throws<System.InvalidOperationException>(() => PosingSystemEditor.Prebuild(ps));
                Assert.That(error.Message, Is.EqualTo(failure));
            }
            finally { PosingSystemProfiling.Timed = observer; }

            Assert.That(PosingSystemConverter.GetCommonMergeAnimator(ps).animator, Is.SameAs(original));
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False);
            Assert.That(PosingSystemConverter.IsPosingSystemDataUpdated(ps), Is.True);
            Assert.That(PosingSystemConverter.ShouldReportPrebuildUpdateWarning(ps), Is.False,
                "A failed generation must take the automatic conversion path on upload.");
            edits.RemoveAt(edits.Count - 1);
            Assert.That(PosingSystemConverter.IsPosingSystemDataUpdated(ps), Is.True,
                "The old controller was restored but the generated menu still contains the edit.");
            PrebuildPersistedSettings(ps);
            Assert.That(PosingSystemConverter.IsPosingSystemDataUpdated(ps), Is.False);
            Assert.That(root.GetComponentsInChildren<ModularAvatarMenuItem>(true)
                .Any(m => m.Control?.name == "Additional"), Is.False);
        }

        [Test]
        public void PrebuildReuse_IdenticalClickKeepsMenuObjectsButSettingsAndMenuChangesRebuild()
        {
            var ps = BuildReusablePose(out _, out var item);
            var saved = ps.data;
            // Like the image build, inspect the SDK proxy clips before the next click.
            foreach (var motion in PosingSystemConverter.GetCommonMergeAnimator(ps).animator.animationClips)
                if (motion && (motion.name == "proxy_fall_short" || motion.name == "proxy_fall_long"))
                    AnimationUtility.GetCurveBindings(motion);
            PosingSystemEditor.Prebuild(ps);
            Assert.That(item != null, Is.True, "The converter would delete and recreate the menu.");
            Assert.That(ps.data, Is.SameAs(saved));
            item.Control.value++;
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False, "Manual MA menu edit");
            item.Control.value--;
            ps.menuMoves.Add(new PosingSystem.MenuMove { item = "Sleep", parent = "Moved" });
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False, "Menu layout is a prebuild input.");
            ps.menuMoves.Clear();
            ps.defines[0].animations[0].displayName = "Edited";
            PrebuildPersistedSettings(ps);
            Assert.That(item == null, Is.True);
            Assert.That(root.GetComponentsInChildren<ModularAvatarMenuItem>(true)
                .Any(m => m.Control?.name == "Edited" && m.Control.parameter?.name == "SitSleepUp"), Is.True);
        }

        [Test]
        public void PrebuildReuse_DetectsUnsavedEditsToInputAndGeneratedSubassets()
        {
            var ps = BuildReusablePose(out var source, out _);
            var output = (AnimatorController)PosingSystemConverter.GetCommonMergeAnimator(ps).animator;
            var machine = output.layers[0].stateMachine;
            machine.name += "_Manual";
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False, "A state machine was edited in memory.");
            PosingSystemPrebuildReuse.Remember(ps);
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.True);
            AnimationUtility.SetEditorCurve(source, EditorCurveBinding.FloatCurve("", typeof(Animator), "Spine Front-Back"),
                AnimationCurve.Constant(0, 1, .4f));
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False, "A source clip changed before SaveAssets.");
        }

        [Test]
        public void PrebuildReuse_DoesNotReuseAcrossOwnersUndoOrGenerationScopes()
        {
            var ps = BuildReusablePose(out _, out _);
            using (new PosingSystemControllerGeneration.Scope(root, true))
                Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False);
            var copy = Object.Instantiate(root);
            try
            {
                Assert.That(PosingSystemPrebuildReuse.CanReuse(copy.GetComponentInChildren<PosingSystem>()), Is.False);
                Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False, "A duplicate currently shares this output.");
            }
            finally { Object.DestroyImmediate(copy); }
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.True);
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(ps, "Change pose for reuse test");
            ps.isIconDisabled = !ps.isIconDisabled;
            Undo.PerformUndo();
            Assert.That(ps.isIconDisabled, Is.True);
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False);
        }

        [Test]
        public void PrebuildReuse_RefreshesOnlyImageReferencesAfterRendering()
        {
            var ps = BuildReusablePose(out _, out var item);
            var image = new Texture2D(1, 1);
            assets.Add(image);
            item.Control.icon = image;
            ps.defines[0].animations[0].previewImage = image;
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False);
            PosingSystemPrebuildReuse.RememberImages(ps);
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.True);
            Assert.That(item.Control.icon, Is.SameAs(image));
            Assert.That(ps.defines[0].animations[0].previewImage, Is.SameAs(image));
            item.Control.name = "External edit";
            PosingSystemPrebuildReuse.RememberImages(ps);
            Assert.That(PosingSystemPrebuildReuse.CanReuse(ps), Is.False);
        }
    }
}

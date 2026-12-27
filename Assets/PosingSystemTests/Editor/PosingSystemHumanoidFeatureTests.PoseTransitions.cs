using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public partial class PosingSystemHumanoidFeatureTests
    {
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void PoseTransitions_IndependentThresholdsDoNotTrapALowerPose(bool vr, bool optimized)
        {
            var c = CompileSettings(CompilerSettings(), optimized);
            var group = PosingSystemControllerSelectionTests.Group(c);
            int EdgeCount() => group.states.Sum(state => state.state.transitions.Length);
            int before = EdgeCount();
            PosingSystemGeneratedControllers.AddMissingHeightExits(c);
            Assert.AreEqual(before, EdgeCount(), "An update must not append duplicate transitions");
            if (optimized) PosingSystemOneFrameSelection.Apply(c, assets.Add);
            var shallow = CompilerBinding(c, "SitShallow");
            var deep = CompilerBinding(c, "SitDeep");
            var sleep = CompilerBinding(c, "SitSleepUp");
            animator.Rebind();
            using var r = new ControllerCompilerRuntimeProbe(animator, c, true, vr);
            r.Set("SitStand", 0);
            r.Set("SitShallow", shallow.select);
            r.Set("SitDeep", deep.select);
            r.Set("SitSleepUp", sleep.select);
            void Check(float height, int expectedGroup, int sync)
            {
                r.Set("Upright", height);
                r.Tick(120, 60);
                Assert.AreEqual(expectedGroup, r.Playable.GetInteger("LocomotionTypeGroup"), "height=" + height);
                Assert.AreEqual(sync, r.Playable.GetInteger("USSPS_Pose"), "height=" + height);
            }
            r.Set("USSPS_ShallowThreshold", .8f);
            r.Set("USSPS_DeepThreshold", .05f);
            r.Set("USSPS_SleepThreshold", .34f);
            Check(1, 0, 0);
            Check(.6f, 1, shallow.sync);
            Check(.45f, 1, shallow.sync);
            Check(.3f, 3, sleep.sync);
            Check(.1f, 3, sleep.sync);
            Check(.45f, 1, shallow.sync);
            Check(1, 0, 0);
            // Neither sitting posture is active at .3. A direct descent must
            // reach sleep even if the standing exit for shallow is unavailable.
            r.Set("USSPS_ShallowThreshold", .08f);
            Check(.3f, 3, sleep.sync);
            Check(1, 0, 0);
            r.Set("USSPS_DeepThreshold", .59f);
            Check(.45f, 2, deep.sync);
            Check(1, 0, 0);
            r.Set("USSPS_ShallowThreshold", .8f);
            Check(.6f, 1, shallow.sync);
            Check(.45f, 2, deep.sync);
            Check(.3f, 3, sleep.sync);
            Check(1, 0, 0);
        }

        // Verify the sync producer and the local playback separately. A correct height group alone
        // is insufficient: on desktop the direct selector can mask an outdated transmitted pose.
        [TestCase(false)]
        [TestCase(true)]
        public void PoseTransitions_LeavingGroupOwnsTheLastWrite(bool vr)
        {
            var c = CompileSettings(CompilerSettings(), true);
            PosingSystemOneFrameSelection.Apply(c, assets.Add);
            foreach (string menu in new[] { "SitShallow", "SitDeep", "SitSleepUp", "SitSleepDown" })
            foreach (int offset in new[] { 1, 2, 3 })
            {
                animator.Rebind();
                using var r = new ControllerCompilerRuntimeProbe(animator, c, true, vr);
                var binding = CompilerBinding(c, menu);
                r.Set(menu, binding.select);
                r.Set("Upright", menu == "SitShallow" ? .6f : menu == "SitDeep" ? .35f : .1f);
                r.Tick(120, 60);
                Assert.AreEqual(binding.sync, r.Playable.GetInteger("USSPS_Pose"), menu);
                r.Set("Upright", 1);
                r.Tick(offset, 60);
                r.Set(menu, 0);
                r.Tick(180, 60);
                Assert.AreEqual((0, 0, 0), (r.Playable.GetInteger("LocomotionTypeGroup"),
                    r.Playable.GetInteger("LocomotionType"), r.Playable.GetInteger("USSPS_Pose")),
                    $"{menu} cleared after {offset} evaluations");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PoseTransitions_ClearingAPoseNeverVisitsStanding(bool vr)
        {
            var c = CompileSettings(CompilerSettings(), true);
            PosingSystemOneFrameSelection.Apply(c, assets.Add);
            foreach (var item in new[] { ("SitShallow", 12, .6f), ("SitDeep", 22, .35f),
                         ("SitSleepUp", 32, .1f), ("SitSleepDown", 33, .1f) })
            foreach (var mode in new[] { "height", "menu", "shortcut" })
            {
                var (menu, type, height) = item;
                animator.Rebind();
                using var r = new ControllerCompilerRuntimeProbe(animator, c, true, vr);
                var binding = CompilerBinding(c, menu);
                r.Set("Upright", mode == "height" ? height : 1);
                r.Set("USSPS_LastMenu", type);
                r.Set(menu, binding.select);
                r.Set("USSPS_TypeFix", mode == "height" ? 0 : 1);
                r.Tick(120, 60);
                if (mode == "shortcut") { r.Set("USSPS_LastMenu", 0); r.Tick(60, 60); }
                int Pose() => r.Playable.GetInteger("USSPS_Pose");
                string label = menu + " / " + mode;
                Assert.AreEqual(binding.sync, Pose(), label);
                r.Set(menu, 0);
                for (int i = 0; i < 120; i++)
                {
                    r.Tick(1, 60);
                    Assert.AreNotEqual(0, Pose(), label + " frame " + i);
                }
                Assert.AreEqual(type == 12 ? 1 : 2, Pose(), label);
                r.Set(menu, binding.select);
                r.Tick(120, 60);
                Assert.AreEqual(binding.sync, Pose(), label);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PoseTransitions_FixedProneSelectsTheRequestedPoseDirectly(bool vr)
        {
            var c = CompileSettings(CompilerSettings(), true);
            PosingSystemOneFrameSelection.Apply(c, assets.Add);
            using var r = new ControllerCompilerRuntimeProbe(animator, c, true, vr);
            var selected = CompilerBinding(c, "SitSleepDown");
            r.Set("SitSleepDown", selected.select);
            r.Set("USSPS_LastMenu", 33);
            r.Tick(120, 60);
            r.Set("USSPS_TypeFix", 1);
            for (int i = 0; i < 120; i++)
            {
                r.Tick(1, 60);
                Assert.AreNotEqual(2, r.Playable.GetInteger("USSPS_Pose"), "Unexpected default prone at frame " + i);
            }
            Assert.AreEqual(selected.sync, r.Playable.GetInteger("USSPS_Pose"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PoseTransitions_NoDefaultBetweenSelectedSleepingPoses(bool vr)
        {
            var c = CompileSettings(CompilerSettings(), true);
            PosingSystemOneFrameSelection.Apply(c, assets.Add);
            foreach (string current in new[] { "SitSleepUp", "SitSleepDown" })
            foreach (int lead in new[] { 0, 30 })
            {
                animator.Rebind();
                using var r = new ControllerCompilerRuntimeProbe(animator, c, true, vr);
                string target = current == "SitSleepUp" ? "SitSleepDown" : "SitSleepUp";
                var from = CompilerBinding(c, current);
                var to = CompilerBinding(c, target);
                r.Set("Upright", .1f);
                r.Set("KawaiiPosing_IsDown", current == "SitSleepDown" ? 1 : 0);
                r.Set(current, from.select);
                r.Tick(120, 60);
                int Pose() => r.Playable.GetInteger("USSPS_Pose");
                Assert.AreEqual(from.sync, Pose());
                r.Set(target, to.select);
                if (lead > 0) r.Tick(lead, 60);
                Assert.AreEqual(from.sync, Pose());
                r.Set(current, 0);
                for (int i = 0; i < 120; i++)
                {
                    r.Tick(1, 60);
                    int pose = Pose();
                    Assert.IsTrue(pose == from.sync || pose == to.sync,
                        $"{current} lead={lead} frame={i} intermediate pose={pose}");
                }
                Assert.AreEqual(to.sync, Pose());
            }
        }

        [TestCase(32)]
        [TestCase(33)]
        public void PoseTransitions_TurnOnlyDuringStationaryJump(int type)
        {
            var c = CompileSettings(CompilerSettings(), true);
            foreach (float x in new[] { -1f, -.01f, 0, .01f, 1 })
            {
                animator.Rebind();
                using var r = new ControllerCompilerRuntimeProbe(animator, c, true, true);
                foreach (var menu in new[] { "SitSleepUp", "SitSleepDown" })
                    r.Set(menu, CompilerBinding(c, menu).select);
                r.Set("KawaiiPosing_IsDown", type == 33 ? 1 : 0);
                r.Set("Upright", .2f);
                r.Tick(120, 60);
                Assert.AreEqual(type, r.Playable.GetInteger("LocomotionType"));
                r.Set("VelocityX", x);
                r.Tick(15, 60);
                r.Set("VelocityY", 3);
                r.Set("Grounded", 0);
                r.Tick(30, 60);
                r.Set("Grounded", 1);
                r.Set("VelocityY", 0);
                r.Set("VelocityX", 0);
                r.Tick(120, 60);
                Assert.AreEqual(x == 0 ? 65 - type : type, r.Playable.GetInteger("LocomotionType"), "VelocityX=" + x);
            }
        }

        [Test]
        public void PoseTransitions_LocalMuscleMatchesSyncAcrossThresholds()
        {
            var settings = CompilerSettings();
            var marks = new[] { .15f, .4f, -.3f, -.55f, .7f };
            for (int i = 0; i < settings.defines.Count; i++)
            {
                var clip = Clip();
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "Spine Front-Back"),
                    AnimationCurve.Constant(0, 1, marks[i]));
                settings.defines[i].animations[0].animationClip = clip;
            }
            var c = CompileSettings(settings, true);
            PosingSystemOneFrameSelection.Apply(c, assets.Add);
            using var r = new ControllerCompilerRuntimeProbe(animator, c, true, false);
            var bySync = settings.defines.Select((d, i) =>
            {
                var binding = CompilerBinding(c, d.paramName);
                r.Set(d.paramName, binding.select);
                return (binding.sync, mark: marks[i]);
            }).ToDictionary(p => p.sync, p => p.mark);
            using var reader = new HumanPoseHandler(animator.avatar, root.transform);
            int muscle = Array.IndexOf(HumanTrait.MuscleName, "Spine Front-Back");
            var body = new HumanPose();
            r.Tick(120, 60);
            foreach (float height in new[] { .6f, PosingSystemOneFrameSelection.Adjacent(.6f, -1), .35f, 1f })
            foreach (var param in new[] { "USSPS_ShallowThreshold", "USSPS_DeepThreshold", "USSPS_SleepThreshold" })
            {
                if (height == 1 && param != "USSPS_ShallowThreshold" ||
                    height < .5f && param != "USSPS_SleepThreshold" ||
                    height > .5f && param == "USSPS_SleepThreshold") continue;
                r.Set("USSPS_ShallowThreshold", .8f);
                r.Set("USSPS_DeepThreshold", .59f);
                r.Set("USSPS_SleepThreshold", .34f);
                r.Set("Upright", height);
                foreach (float delta in new[] { .01f, .005f, .00498f, .00497f, .004f, .001f, 0, .004f, .01f })
                {
                    r.Set(param, height - delta);
                    r.Tick(120, 60);
                    reader.GetHumanPose(ref body);
                    int sync = r.Playable.GetInteger("USSPS_Pose");
                    Assert.That(body.muscles[muscle], Is.EqualTo(bySync[sync]).Within(.01f),
                        $"{param}={height - delta:R}, height={height:R}, sync={sync}");
                }
            }
        }
    }
}

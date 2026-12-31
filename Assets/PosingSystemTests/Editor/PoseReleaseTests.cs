using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    // Compile beside the existing HumanoidFeatureTests in the release test project only.
    public partial class PosingSystemHumanoidFeatureTests
    {
        static int[] ReleaseMenuValues(AnimatorController graph, string menu) =>
            graph.layers.Single(l => l.name == "USSPS_LocomotionType").stateMachine.entryTransitions
                .SelectMany(t => t.conditions)
                .Where(c => c.parameter == menu && c.mode == AnimatorConditionMode.Equals && c.threshold > 0)
                .Select(c => (int)c.threshold).Distinct().OrderBy(v => v).ToArray();

        [TestCase("SitShallow", "saved")]
        [TestCase("SitDeep", "saved")]
        [TestCase("SitSleepUp", "saved")]
        [TestCase("SitSleepDown", "saved")]
        [TestCase("SitShallow", "off")]
        [TestCase("SitDeep", "off")]
        [TestCase("SitSleepUp", "off")]
        [TestCase("SitSleepDown", "off")]
        [TestCase("SitShallow", "selected")]
        [TestCase("SitDeep", "selected")]
        [TestCase("SitSleepUp", "selected")]
        [TestCase("SitSleepDown", "selected")]
        public void ReleaseCheck_VRBelowStanding(string menu, string scenario)
        {
            // The old selection must come from the previous generated controller.
            // A random out-of-range integer would not exercise the upgrade path.
            var ps = CompilerSettings(10);
            foreach (var d in ps.defines.Where(d => d.paramName != menu))
                d.animations.Last().enabled = false;
            var old = CompileSettings(ps, true);
            var choices = ReleaseMenuValues(old, menu);
            Assert.AreEqual(2, choices.Length, "Fixture needs two selectable items");
            int saved = choices.Last();
            ps.defines.Single(d => d.paramName == menu).animations.Last().enabled = false;
            var next = CompileSettings(ps, true);
            PosingSystemOneFrameSelection.Apply(next, assets.Add);
            var current = ReleaseMenuValues(next, menu);
            Assert.AreEqual(1, current.Length);
            Assert.IsFalse(current.Contains(saved), "Test did not remove the old choice");
            int selected = scenario == "off" ? 0 : scenario == "selected" ? current.Single() : saved;
            var errors = new List<string>();
            int runs = 0;
            foreach (int fps in new[] { 60, 90 })
            {
                animator.Rebind();
                using var r = new ControllerCompilerRuntimeProbe(animator, next, true, true);
                int output = r.Layer("USSPS_Locomotion");
                int sync() => r.Playable.GetInteger("USSPS_Pose");
                int state() => r.Playable.GetCurrentAnimatorStateInfo(output).shortNameHash;
                r.Set("SitStand", 0);
                r.Set("USSPS_ShallowThreshold", .80f);
                r.Set("USSPS_DeepThreshold", .59f);
                r.Set("USSPS_SleepThreshold", .34f);
                r.Set("KawaiiPosing_IsDown", menu == "SitSleepDown" ? 1 : 0);
                r.Set("Upright", 1);
                r.Tick(2*fps, fps);
                int stand = state();
                Assert.AreEqual(0, sync(), "Standing positive control");
                Assert.AreEqual(Animator.StringToHash("Standing"), stand, "Unexpected VR output state");
                string start = menu == "SitShallow" ? "SitDeep" : "SitShallow";
                float startHeight = start == "SitDeep" ? .42f : .64f;
                float target = menu == "SitDeep" ? .58f : menu == "SitShallow" ? .64f : .13f;
                float other = menu == "SitDeep" ? .13f : menu == "SitShallow" ? .13f : .42f;
                var all = new[] { "SitShallow", "SitDeep", "SitSleepUp", "SitSleepDown" };
                var valid = all.ToDictionary(k => k, k => CompilerBinding(next, k));
                foreach (int dwell in new[] { 1, 2, 3, fps })
                foreach (bool repeat in new[] { false, true })
                {
                    foreach (var k in all) r.Set(k, k == menu ? selected : valid[k].select);
                    r.Set("Upright", startHeight);
                    r.Tick(3*fps, fps);
                    Assert.AreEqual(valid[start].sync, sync(), "Incorrect initial pose");
                    Assert.AreNotEqual(stand, state());
                    int frames = 0, first = -1, zero = 0, step = 0;
                    void Sample(float h, int n)
                    {
                        Assert.Less(h, .80f);
                        r.Set("Upright", h);
                        for (int i=0; i<n; ++i, ++step)
                        {
                            r.Tick(1, fps);
                            if (sync() == 0) ++zero;
                            if (state() != stand) continue;
                            if (first < 0) first = step;
                            ++frames;
                        }
                    }
                    Sample(target, dwell);
                    if (repeat)
                    {
                        Sample(startHeight, dwell);
                        Sample(target, dwell);
                    }
                    Sample(other, 2*fps);
                    int expectedEnd = valid[other < .34f ? "SitSleepUp" : "SitDeep"].sync;
                    bool wrongEnd = sync() != expectedEnd;
                    Sample(startHeight, 2*fps);
                    wrongEnd |= sync() != valid[start].sync;
                    string key = $"menu={menu} kind={scenario} old={saved} fps={fps} dwell={dwell} repeat={repeat}";
                    Debug.Log($"RELEASE-POSE {key} standFrames={frames} zero={zero} first={first} wrongEnd={wrongEnd}");
                    if (frames != 0 || zero != 0 || wrongEnd)
                        errors.Add($"{key} standing={frames} syncZero={zero} first={first} wrongEnd={wrongEnd}");
                    ++runs;
                }
                r.Set("Upright", 1);
                r.Tick(3*fps, fps);
                Assert.AreEqual(stand, state(), "Deliberate standing no longer works");
            }
            Assert.AreEqual(16, runs);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [TestCase(60)]
        [TestCase(90)]
        public void ReleaseCheck_VRBoundaries(int fps)
        {
            var ps = CompilerSettings();
            var graph = CompileSettings(ps, true);
            PosingSystemOneFrameSelection.Apply(graph, assets.Add);
            animator.Rebind();
            using var rig = new ControllerCompilerRuntimeProbe(animator, graph, true, true);
            foreach (var d in ps.defines)
                rig.Set(d.paramName, d.paramName == "SitStand" ? 0 : CompilerBinding(graph, d.paramName).select);
            int output = rig.Layer("USSPS_Locomotion");
            int standing = Animator.StringToHash("Standing");
            int pose() => rig.Playable.GetInteger("USSPS_Pose");
            int state() => rig.Playable.GetCurrentAnimatorStateInfo(output).shortNameHash;
            rig.Set("USSPS_ShallowThreshold", .80f);
            rig.Set("USSPS_DeepThreshold", .59f);
            rig.Set("USSPS_SleepThreshold", .34f);
            rig.Set("KawaiiPosing_IsDown", 0);
            rig.Set("Upright", 1f);
            rig.Tick(fps * 2, fps);
            Assert.AreEqual(standing, state());
            var errors = new List<string>();
            foreach (int dwell in new[] {1, 2, 3})
            foreach (bool ascending in new[] {false, true})
            {
                var steps = new[] {.799f, .591f, .589f, .591f, .59f, .589f,
                    .341f, .339f, .341f, .34f, .339f, .13f};
                if (ascending) System.Array.Reverse(steps);
                rig.Set("Upright", ascending ? .13f : .64f);
                rig.Tick(3*fps, fps);
                Assert.AreEqual(CompilerBinding(graph, ascending ? "SitSleepUp" : "SitShallow").sync, pose());
                int bad = 0;
                void Sample(float h, int count)
                {
                    rig.Set("Upright", h);
                    for (int i = 0; i < count; ++i) {
                        rig.Tick(1, fps);
                        if (state() == standing || pose() == 0) ++bad;
                    }
                }
                foreach (var h in steps) Sample(h, dwell);
                Sample(ascending ? .64f : .13f, 3*fps);
                bool wrong = pose() != CompilerBinding(graph, ascending ? "SitShallow" : "SitSleepUp").sync;
                string item = $"fps={fps} dwell={dwell} ascending={ascending} bad={bad} wrongEnd={wrong}";
                Debug.Log("RELEASE-BOUNDARY " + item);
                if (bad > 0 || wrong) errors.Add(item);
            }
            // Deliberately crossing 0.80 is a different input. Measure for review;
            // deciding the acceptable latency involves a tradeoff with intentional standing.
            rig.Set("Upright", .64f);
            rig.Tick(3*fps, fps);
            rig.Set("Upright", .81f);
            rig.Tick(1, fps);
            rig.Set("Upright", .13f);
            int returned = 0;
            for (int i = 0; i < 3*fps; ++i) {
                rig.Tick(1, fps);
                if (state() == standing) ++returned;
            }
            Debug.Log($"RELEASE-REVIEW fps={fps} aboveFrames=1 standingAfter={returned}");
            Assert.AreEqual(CompilerBinding(graph, "SitSleepUp").sync, pose());
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;
using Object = UnityEngine.Object;
using Tracking = VRC.SDKBase.VRC_AnimatorTrackingControl.TrackingType;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    // In 3.3.2–3.3.5 Unity imported the new rollover exit but dropped both older
    // exits. Test the imported graph and the actual SDK writes after each exit.
    public class HeadTrackingReleaseTests
    {
        const string Folder = "Packages/jp.unisakistudio.posingsystem/Resources/";
        const string Auto = "USSPS_AutoLockHead";
        const string Roll = "USSPS_RolloverHeadRelease";
        const string Pose = "LocomotionType";
        const string ManualLayer = "USSPS_HeadTrackingSwitch";
        const string MergedLayer = "Merge_trackingHead";

        static AnimatorController Load(string suffix)
        {
            var path = Folder + "PosingSystem_" + suffix + ".controller";
            var asset = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            Assert.That(asset, Is.Not.Null, path);
            return asset;
        }

        [Test]
        public void ImportedController_PreservesEntryAndAllThreeIndependentExits()
        {
            var machine = Load("AutoLockHead").layers.Single(l => l.name == Auto).stateMachine;
            AnimatorState State(string name) => machine.states.Single(s => s.state.name == name).state;
            var free = State("Tracking");
            var locked = State("Lock");
            var enter = free.transitions.Single(t => t.destinationState == locked);
            Assert.That(enter.conditions.Length, Is.EqualTo(3));
            Check(enter, Auto, AnimatorConditionMode.If);
            Check(enter, Pose, AnimatorConditionMode.Equals, 32);
            Check(enter, Roll, AnimatorConditionMode.IfNot);
            var exits = locked.transitions.Where(t => t.destinationState == free).ToArray();
            Assert.That(exits.Length, Is.EqualTo(3), "Lock → Tracking exits imported by Unity: " +
                string.Join(", ", exits.Select(t => string.Join(" & ", t.conditions.Select(c => c.parameter)))));
            Exit(Pose, AnimatorConditionMode.NotEqual, 32);
            Exit(Auto, AnimatorConditionMode.IfNot);
            Exit(Roll, AnimatorConditionMode.If);
            Assert.That(free.behaviours.OfType<VRCAnimatorTrackingControl>().Single().trackingHead,
                Is.EqualTo(Tracking.Tracking));
            Assert.That(locked.behaviours.OfType<VRCAnimatorTrackingControl>().Single().trackingHead,
                Is.EqualTo(Tracking.Animation));

            void Exit(string parameter, AnimatorConditionMode mode, float threshold = 0)
            {
                var transition = exits.Single(t => t.conditions.Length == 1 && t.conditions[0].parameter == parameter);
                Check(transition, parameter, mode, threshold);
                Assert.That(transition.hasExitTime, Is.False, parameter);
                Assert.That(transition.duration, Is.Zero, parameter);
            }
            void Check(AnimatorStateTransition t, string parameter, AnimatorConditionMode mode, float threshold = 0)
            {
                Assert.That(t.mute, Is.False, parameter);
                var condition = t.conditions.Single(c => c.parameter == parameter);
                Assert.That(condition.mode, Is.EqualTo(mode), parameter);
                if (mode == AnimatorConditionMode.Equals || mode == AnimatorConditionMode.NotEqual)
                    Assert.That(condition.threshold, Is.EqualTo(threshold), parameter);
            }
        }

        [TestCase(0, Pose)]
        [TestCase(1, Pose)]
        [TestCase(0, Auto)]
        [TestCase(1, Auto)]
        [TestCase(0, Roll)]
        [TestCase(1, Roll)]
        public void AutoLock_ReleasesHeadWhenOneConditionChanges(int vrMode, string changed)
        {
            using var run = new HeadRun();
            run.Start(Load("AutoLockHead"), vrMode);
            run.EnterSupine();
            if (changed == Pose) run.Player.SetInteger(Pose, 0);
            else run.Player.SetBool(changed, changed == Roll);
            run.Expect(Tracking.Tracking, changed + " must release the head by itself");
            // The remaining guards must prevent immediate re-entry.
            run.Player.SetInteger(Pose, 32);
            run.Player.SetBool(Auto, true);
            run.Player.SetBool(Roll, false);
            run.Expect(Tracking.Animation, "Return to supine after " + changed);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void TrackingMerge_StandingRestoresHeadAndManualLockStillWorks(int vrMode)
        {
            using var run = new HeadRun();
            run.Start(run.MergeHeadLayers(), vrMode);
            run.EnterSupine();
            run.Player.SetInteger(Pose, 0);
            run.Expect(Tracking.Tracking, "Standing with automatic locking still enabled");
            run.Player.SetBool("HeadTrackingLock", true);
            run.Expect(Tracking.Animation, "Manual lock while standing");
            run.Player.SetBool("HeadTrackingLock", false);
            run.Expect(Tracking.Tracking, "Manual unlock while standing");

            run.EnterSupine();
            run.Player.SetBool("HeadTrackingLock", true);
            run.Expect(Tracking.Animation, "Both locks on");
            run.Player.SetInteger(Pose, 0);
            run.Expect(Tracking.Animation, "Standing must preserve a deliberate manual lock");
            run.Player.SetBool("HeadTrackingLock", false);
            run.Expect(Tracking.Tracking, "Release the last remaining lock");
        }

        // A private preview scene and in-memory controllers only. The test supplies
        // the pose number normally written by the height and pose selectors.
        sealed class HeadRun : IDisposable
        {
            readonly Scene scene = EditorSceneManager.NewPreviewScene();
            readonly GameObject root;
            readonly HashSet<VRC_AnimatorTrackingControl> hooks = new();
            readonly List<AnimatorController> temporary = new();
            readonly PlayableGraph graph = PlayableGraph.Create("Head tracking release");
            Animator animator;
            Tracking lastHeadWrite = Tracking.NoChange;
            internal AnimatorControllerPlayable Player;

            internal HeadRun()
            {
                root = EditorUtility.CreateGameObjectWithHideFlags("Head tracking probe", HideFlags.HideAndDontSave);
                SceneManager.MoveGameObjectToScene(root, scene);
            }

            // Use the product's merge with independent manual and automatic inputs.
            // Play just the relevant layers on a shared parameter set. This excludes
            // unrelated locomotion, VRChat IK, networking and client timing.
            internal AnimatorController MergeHeadLayers()
            {
                var avatar = root.AddComponent<VRCAvatarDescriptor>();
                avatar.baseAnimationLayers = Array.Empty<VRCAvatarDescriptor.CustomAnimLayer>();
                avatar.specialAnimationLayers = Array.Empty<VRCAvatarDescriptor.CustomAnimLayer>();
                var template = Load("Locomotion");
                var manual = new AnimatorController();
                temporary.Add(manual);
                manual.parameters = template.parameters;
                manual.layers = template.layers.Where(l => l.name == ManualLayer).ToArray();
                Add("Manual", manual);
                Add("Automatic", Load("AutoLockHead"));
                var context = new BuildContext(root, null, false);
                try
                {
                    context.ActivateExtensionContextRecursive<AnimatorServicesContext>();
                    var controllers = context.Extension<AnimatorServicesContext>().ControllerContext;
                    var merge = typeof(PosingSystemConverter).GetMethod("MergeTrackingControl",
                        BindingFlags.Static | BindingFlags.NonPublic);
                    Assert.That(merge, Is.Not.Null);
                    merge.Invoke(null, new object[] { avatar, controllers });
                }
                finally { context.DeactivateAllExtensionContexts(); }

                var inputs = root.GetComponentsInChildren<ModularAvatarMergeAnimator>(true)
                    .Select(m => (AnimatorController)m.animator).ToArray();
                var result = new AnimatorController();
                temporary.Add(result);
                result.parameters = inputs.SelectMany(c => c.parameters).GroupBy(p => p.name).Select(g => g.First()).ToArray();
                var layers = inputs.SelectMany(c => c.layers).ToArray();
                result.layers = new[] { ManualLayer, Auto + "_Init", Auto, MergedLayer }
                    .Select(name => layers.Single(l => l.name == name)).ToArray();
                return result;

                void Add(string name, AnimatorController controller)
                {
                    var child = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave);
                    SceneManager.MoveGameObjectToScene(child, scene);
                    child.transform.SetParent(root.transform, false);
                    child.AddComponent<ModularAvatarMergeAnimator>().animator = controller;
                }
            }

            internal void Start(AnimatorController controller, int vrMode)
            {
                animator = root.GetComponent<Animator>();
                if (!animator) animator = root.AddComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                VRC_AvatarParameterDriver.OnApplySettings += Drive;
                VRC_AnimatorTrackingControl.Initialize += Hook;
                Player = AnimatorControllerPlayable.Create(graph, controller);
                AnimationPlayableOutput.Create(graph, "Head", animator).SetSourcePlayable(Player);
                Player.SetInteger("VRMode", vrMode);
                Player.SetInteger(Pose, 0);
                graph.Play();
                graph.Evaluate(0);
                foreach (var control in animator.GetBehaviours<VRC_AnimatorTrackingControl>()) Hook(control);
                Tick(120);
                Player.SetBool(Auto, true);
                Player.SetBool(Roll, false);
            }

            internal void EnterSupine()
            {
                Player.SetInteger(Pose, 32);
                Expect(Tracking.Animation, "Automatic lock in supine pose");
            }

            internal void Expect(Tracking expected, string step)
            {
                Tick(12);
                Assert.That(lastHeadWrite, Is.EqualTo(expected), step + ". States: " +
                    string.Join(", ", Enumerable.Range(0, Player.GetLayerCount()).Select(i =>
                        Player.GetLayerName(i) + "=" + Player.GetCurrentAnimatorStateInfo(i).shortNameHash)));
            }

            void Tick(int frames)
            {
                for (int i = 0; i < frames; i++) graph.Evaluate(1f / 60);
            }

            void Drive(VRC_AvatarParameterDriver driver, Animator target)
            {
                if (target != animator) return;
                foreach (var p in driver.parameters)
                {
                    Assert.That(p.type, Is.EqualTo(VRC_AvatarParameterDriver.ChangeType.Set), p.name);
                    Player.SetBool(p.name, p.value != 0);
                }
            }

            void Hook(VRC_AnimatorTrackingControl control)
            {
                if (hooks.Add(control)) control.ApplySettings += Observe;
            }

            void Observe(VRC_AnimatorTrackingControl control, Animator target)
            {
                if (target == animator && control.trackingHead != Tracking.NoChange)
                    lastHeadWrite = control.trackingHead;
            }

            public void Dispose()
            {
                VRC_AvatarParameterDriver.OnApplySettings -= Drive;
                VRC_AnimatorTrackingControl.Initialize -= Hook;
                foreach (var control in hooks) if (control) control.ApplySettings -= Observe;
                if (graph.IsValid()) graph.Destroy();
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
                foreach (var controller in temporary) if (controller) Object.DestroyImmediate(controller);
            }
        }
    }
}

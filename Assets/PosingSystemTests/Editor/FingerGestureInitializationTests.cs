using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using VRC.SDKBase;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    // Check both the order and the result. If a missing motion delays the menu
    // initialization, the saved preference can be overwritten by its default.
    public sealed class FingerGestureInitializationTests
    {
        const string Path =
            "Packages/jp.unisakistudio.posingsystem/Resources/PosingSystem_FingerGesture.controller";
        const string Prefix = "USSPS_FingerGestureDisable_";
        const string Menu = Prefix + "Menu";
        const string Sync = Prefix + "Sync";

        [TestCase(0, false, 60)]
        [TestCase(0, true, 60)]
        [TestCase(1, false, 60)]
        [TestCase(1, true, 60)]
        [TestCase(1, true, 90)]
        public void SavedGestureSettingSurvivesInitialization(int vrMode, bool saved, int fps)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
            Assert.That(controller, Is.Not.Null);
            var layers = controller.layers;
            var device = vrMode == 1 ? "VR" : "Desktop";
            var active = Prefix + device;
            var other = Prefix + (vrMode == 1 ? "Desktop" : "VR");
            int Index(string parameter) => System.Array.FindIndex(layers, l => l.name == parameter);
            var init = Index(Prefix + "Init");
            var mode = Index(active);
            var sync = Index(Sync);
            Assert.That(new[] { init, mode, sync }.Min(), Is.GreaterThan(0));
            var wait = layers[init].stateMachine.defaultState.motion;
            var label = "FingerGestureInitializationTests " + device + " saved=" + saved + " fps=" + fps +
                " InitWait=" + (wait ? AssetDatabase.GetAssetPath(wait) : "none") +
                " missing=" + layers[init].stateMachine.states.Count(s => !s.state.motion);
            var scene = EditorSceneManager.NewPreviewScene();
            var graph = PlayableGraph.Create("Gesture startup timing");
            Animator animator = null;
            AnimatorControllerPlayable player = default;
            var frame = 0;
            var events = new List<string>();
            var menuFrame = -1;
            var modeFrame = -1;
            var menuAtInit = false;
            try
            {
                var host = EditorUtility.CreateGameObjectWithHideFlags("Finger probe", HideFlags.HideAndDontSave);
                SceneManager.MoveGameObjectToScene(host, scene);
                animator = host.AddComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                VRC_AvatarParameterDriver.OnApplySettings += Drive;
                player = AnimatorControllerPlayable.Create(graph, controller);
                AnimationPlayableOutput.Create(graph, "Output", animator).SetSourcePlayable(player);
                player.SetInteger("VRMode", vrMode);
                player.SetBool(active, saved);
                player.SetBool(other, !saved);
                player.SetBool(Menu, false);
                player.SetBool(Sync, false);
                graph.Play();
                graph.Evaluate(0);
                string previous = null;
                // A missing motion can alter normalized exit times. Allow both
                // a one-frame empty clip and a 10-second fallback to complete.
                for (frame = 1; frame <= 12 * fps; ++frame)
                {
                    graph.Evaluate(1f / fps);
                    var current = State(init) + "/" + State(mode) + "/" + State(sync);
                    if (current != previous || frame == 2 * fps || frame == 12 * fps)
                        events.Add(frame + ":" + current + " menu=" + player.GetBool(Menu) +
                            " saved=" + player.GetBool(active) + " sync=" + player.GetBool(Sync));
                    previous = current;
                }
                var detail = label + " menuFrame=" + menuFrame + " modeFrame=" + modeFrame +
                    " " + string.Join(" | ", events);
                Debug.Log(detail);
                Assert.That(menuFrame >= 0 && menuFrame < modeFrame, Is.True,
                    "Menu initialization should precede the first write to the saved setting. " + detail);
                Assert.That(menuAtInit, Is.EqualTo(saved), detail);
                Assert.That(player.GetBool(Menu), Is.EqualTo(saved), detail);
                Assert.That(player.GetBool(active), Is.EqualTo(saved), detail);
                Assert.That(player.GetBool(other), Is.EqualTo(!saved), detail);
                Assert.That(player.GetBool(Sync), Is.EqualTo(saved), detail);
                Assert.That(State(sync), Is.EqualTo(saved ? "FingerGestureDisable" : "FingerGestureEnable"), detail);
            }
            finally
            {
                VRC_AvatarParameterDriver.OnApplySettings -= Drive;
                if (graph.IsValid()) graph.Destroy();
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            }

            string State(int index)
            {
                var hash = player.GetCurrentAnimatorStateInfo(index).shortNameHash;
                return layers[index].stateMachine.states.Single(s => Animator.StringToHash(s.state.name) == hash).state.name;
            }

            void Drive(VRC_AvatarParameterDriver driver, Animator target)
            {
                if (target != animator) return;
                foreach (var p in driver.parameters)
                {
                    if (p.type != VRC_AvatarParameterDriver.ChangeType.Set) continue;
                    if (p.name == Menu && menuFrame < 0)
                    {
                        menuFrame = frame;
                        menuAtInit = p.value != 0;
                    }
                    if (p.name == active && modeFrame < 0) modeFrame = frame;
                    events.Add(frame + ":write " + p.name + "=" + p.value);
                    player.SetBool(p.name, p.value != 0);
                }
            }
        }
    }
}

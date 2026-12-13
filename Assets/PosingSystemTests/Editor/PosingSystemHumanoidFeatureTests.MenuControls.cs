using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public partial class PosingSystemHumanoidFeatureTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void MenuIcons_IgnoreDisabledPoseAfterValueIsReassigned(bool custom)
        {
            if (UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android)
                Assert.Ignore("Pose icons are disabled on Android.");
            var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            assets.Add(menu);
            root.AddComponent<VRCAvatarDescriptor>().expressionsMenu = menu;
            var child = new GameObject("Settings");
            child.transform.SetParent(root.transform, false);
            var ps = child.AddComponent<PosingSystem>();
            ps.SubmenuRoot = child.transform;
            PosingSystem.AnimationDefine Pose(string label, Texture2D image) => new(null, label)
            {
                isCustomIcon = custom, icon = custom ? image : null, previewImage = custom ? null : image
            };
            var disabled = Pose("Disabled", Texture2D.blackTexture);
            var active = Pose("Active", Texture2D.whiteTexture);
            const string key = "SitSleepUp";
            ps.defines = new() { new("Sleep", "Sleep", key, 30, "Sleep", new() { disabled, active }) };
            PosingSystemConverter.ResetTypeAndSyncedParameter(ps);
            var oldValue = disabled.typeParameterValue;
            Assert.That(active.typeParameterValue, Is.Not.EqualTo(oldValue));
            disabled.enabled = false;
            ps.defines[0].animations.Reverse();
            PosingSystemConverter.ResetTypeAndSyncedParameter(ps);
            Assert.That(active.typeParameterValue, Is.EqualTo(oldValue));
            PosingSystemConverter.CreatePosingMenuObjects(ps);
            var ma = child.GetComponentsInChildren<ModularAvatarMenuItem>(true)
                .Single(i => i.Control.parameter?.name == key).Control;
            Assert.That(ma.name, Is.EqualTo("Active"));
            var sdk = new VRCExpressionsMenu.Control
            {
                type = ma.type, parameter = new() { name = key }, value = oldValue
            };
            menu.controls = new() { sdk };
            PosingSystemConverter.SetMenuIcon(ps);
            Assert.That(ma.icon, Is.SameAs(Texture2D.whiteTexture));
            Assert.That(sdk.icon, Is.SameAs(Texture2D.whiteTexture));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FloorHeight_DerivesActivationFromLocalHeight_AndPhotoExitReleasesFeet(bool isLocal)
        {
            var ps = PersistedBuildSettings();
            PrebuildPersistedSettings(ps);
            var floating = (AnimatorController)ps.GetComponentsInChildren<ModularAvatarMergeAnimator>()
                .Single(m => m.name == "USSPS_FloatActivation").animator;
            var layerIndex = System.Array.FindIndex(floating.layers, l => l.name == "床の高さの有効化");
            var layer = floating.layers[layerIndex];
            var states = layer.stateMachine.states.Select(s => s.state).ToArray();
            Assert.That(floating.parameters.Single(p => p.name == PosingSystemFeatureUtility.FloatHeight).defaultFloat, Is.EqualTo(.5f));
            var parameter = ps.GetComponent<ModularAvatarParameters>().parameters.Single(p => p.nameOrPrefix == PosingSystemFeatureUtility.FloatHeight);
            Assert.That(parameter.defaultValue, Is.EqualTo(.5f));
            Assert.That(parameter.saved, Is.False);
            Assert.That(parameter.localOnly, Is.True);
            var graph = PlayableGraph.Create("FloorHeightActivationTest");
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable = AnimatorControllerPlayable.Create(graph, floating);
                AnimationPlayableOutput.Create(graph, "Test", animator).SetSourcePlayable(playable);
                graph.Play();
                foreach (var height in new[] { .5f, 0f, .25f, .496f, .75f, 1f, .504f, 0f, .5f, 1f, .5f })
                {
                    var localHeight = isLocal ? height : .5f;
                    playable.SetFloat(PosingSystemFeatureUtility.FloatHeight, localHeight);
                    for (var i = 0; i < 4; i++) graph.Evaluate(1f / 60);
                    var state = states.Single(s => playable.GetCurrentAnimatorStateInfo(layerIndex).shortNameHash == Animator.StringToHash(s.name));
                    var driver = state.behaviours.OfType<VRCAvatarParameterDriver>().Single();
                    Assert.That(driver.localOnly, Is.False, "Activation follows the height available on this client");
                    var change = driver.parameters.Single();
                    Assert.That(change.name, Is.EqualTo(PosingSystemFeatureUtility.FloatActive));
                    Assert.That(change.type, Is.EqualTo(VRC_AvatarParameterDriver.ChangeType.Set));
                    // VRChat executes the parameter driver. Test its effect without requiring the client.
                    if (isLocal || !driver.localOnly) playable.SetBool(change.name, change.value != 0);
                    Assert.That(playable.GetBool(PosingSystemFeatureUtility.FloatActive), Is.EqualTo(Mathf.Abs(localHeight - .5f) > .005f), "height=" + height);
                }
            }
            finally { graph.Destroy(); }

            var controller = (AnimatorController)PosingSystemConverter.GetPrebuiltMergeAnimator(ps).animator;
            var reset = controller.layers.Single(l => l.name == "USSPS_PhotoReset").stateMachine.states
                .Select(s => s.state).Single(s => s.behaviours.OfType<VRCAvatarParameterDriver>().Any());
            var resetDriver = reset.behaviours.OfType<VRCAvatarParameterDriver>().Single();
            Assert.That(resetDriver.localOnly, Is.True);
            Assert.That(resetDriver.parameters.Single(p => p.name == "LocomotionLock").value, Is.Zero);
            Assert.That(resetDriver.parameters.Single(p => p.name == PosingSystemFeatureUtility.PhotoDistance).value, Is.Zero);
            Assert.That(resetDriver.parameters.Single(p => p.name == PosingSystemFeatureUtility.PhotoYaw).value, Is.EqualTo(.5f));
            Assert.That(resetDriver.parameters.Select(p => p.name), Does.Not.Contain("HeadTrackingLock"));
            Assert.That(resetDriver.parameters.Select(p => p.name), Does.Not.Contain("HandTrackingLock"));
            Assert.That(reset.transitions.Single().conditions.Single().parameter, Is.EqualTo("USSPS_PhotoReset"));
        }
    }
}

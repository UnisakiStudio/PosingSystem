using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class TesterDecemberRegressionTests
    {
        [Test]
        public void OnlySelectedSupineRollPosesSuspendAutoLockIncludingHighPoseBits()
        {
            var avatar = new GameObject("Avatar");
            string path = "Assets/AutoLockRegression_" + System.Guid.NewGuid().ToString("N") + ".controller";
            try
            {
                avatar.AddComponent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>();
                var tool = new GameObject("Tool");
                tool.transform.SetParent(avatar.transform, false);
                var ps = tool.AddComponent<PosingSystem>();
                ps.features = new PosingSystemFeatureSettings { rollover = true };
                ps.defines.Add(new PosingSystem.LayerDefine("", "Sleep", "Sleep", 32, "Sleep",
                    new List<PosingSystem.AnimationDefine> {
                        new PosingSystem.AnimationDefine(null, "low") { isRollover = true, syncdParameterValue = 4 },
                        new PosingSystem.AnimationDefine(null, "high") { isRollover = true, syncdParameterValue = 260 },
                        new PosingSystem.AnimationDefine(null, "ordinary") { syncdParameterValue = 5 } }));
                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                typeof(PosingSystemConverter).GetMethod("BuildRolloverHeadRelease",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(null, new object[] { ps, new[] { ps }, controller, null });
                var idle = controller.layers.Last().stateMachine.defaultState;
                Assert.That(idle.transitions.Length, Is.EqualTo(2));
                foreach (var transition in idle.transitions)
                {
                    var high = transition.destinationState.name == "Roll 260";
                    Assert.That(transition.conditions.Any(c => c.parameter == "USSPS_Pose" && c.mode == AnimatorConditionMode.Equals && c.threshold == 4));
                    Assert.That(transition.conditions.Any(c => c.parameter == "USSPS_Pose0" && c.mode == (high ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot)));
                    Assert.That(transition.conditions.Any(c => c.parameter == PosingSystemFeatureUtility.RollEffective && c.mode == AnimatorConditionMode.If));
                    Assert.That(transition.destinationState.transitions.Count(t => t.destinationState == idle), Is.EqualTo(3));
                }
            }
            finally { AssetDatabase.DeleteAsset(path); Object.DestroyImmediate(avatar); }
        }

        [Test]
        public void LegacyMoveAndCopiesSurviveRenameAndDuplicateLabels()
        {
            var root = new GameObject("Test product");
            try
            {
                var ps = root.AddComponent<PosingSystem>();
                var installer = root.AddComponent<ModularAvatarMenuInstaller>();
                var menu = root.AddComponent<ModularAvatarMenuItem>();
                menu.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
                menu.MenuSource = SubmenuSource.Children;
                ps.SubmenuRoot = new GameObject("Poses").transform;
                ps.SubmenuRoot.SetParent(root.transform, false);
                var first = new PosingSystem.AnimationDefine(null, "First");
                var second = new PosingSystem.AnimationDefine(null, "Second");
                ps.defines.Add(new PosingSystem.LayerDefine("", "Stand", "ST", 10, "Standing",
                    new List<PosingSystem.AnimationDefine> { first, second }));
                string old = PosingSystemMenuLayout.PoseId("Standing", "ST", "First");
                ps.menuMoves.Add(new PosingSystem.MenuMove { item = old, parent = "" });
                ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "copy", source = old, item = "@placed/copy", parent = "" });
                PosingSystemMenuLayout.PreparePoseIds(ps);
                first.displayName = second.displayName;
                ps.defines[0].animations.Reverse();
                var layout = PosingSystemMenuLayout.Read(ps);
                Assert.That(layout.Root.Children.Count(e => e.Name == "Second"), Is.EqualTo(2));
                var group = layout.Find(PosingSystemMenuLayout.GroupId("Standing"));
                Assert.That(group.Children.Single().Path, Is.EqualTo("@pose/" + second.menuEntryId));
                Assert.That(layout.Find("@pose/" + first.menuEntryId).Parent, Is.SameAs(layout.Root));
                Assert.That(layout.Find("@placed/copy").Name, Is.EqualTo("Second"));
                ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "trash", item = group.Children.Single().Path });
                Assert.That(PosingSystemMenuLayout.Read(ps).Find("@pose/" + second.menuEntryId), Is.Null);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SupineAutoLockHasAnEntryGuardAndAnImmediateRelease()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Packages/jp.unisakistudio.posingsystem/Resources/PosingSystem_AutoLockHead.controller");
            var states = controller.layers.SelectMany(l => l.stateMachine.states).Select(s => s.state);
            var locked = states.Single(s => s.name == "Lock");
            var enter = states.SelectMany(s => s.transitions).Single(t => t.destinationState == locked);
            Assert.That(enter.conditions.Any(c => c.parameter == PosingSystemFeatureUtility.RollHeadRelease && c.mode == AnimatorConditionMode.IfNot));
            var exit = locked.transitions.Single(t => t.conditions.Any(c => c.parameter == PosingSystemFeatureUtility.RollHeadRelease));
            Assert.That(exit.destinationState.name, Is.EqualTo("Tracking"));
            Assert.That(exit.hasExitTime, Is.False);
            Assert.That(exit.conditions.Single().mode, Is.EqualTo(AnimatorConditionMode.If));
        }
    }
}

using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemConflictTests : SharedLanguagePreferenceTestBase
    {
        private GameObject root, other;
        private VRCAvatarDescriptor avatar;
        private PosingSystem ps;
        private ModularAvatarParameters ours;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("ConflictTest");
            avatar = root.AddComponent<VRCAvatarDescriptor>();
            other = new GameObject("External");
            other.transform.SetParent(root.transform);
            var tool = new GameObject("Poses");
            tool.transform.SetParent(root.transform);
            ps = tool.AddComponent<PosingSystem>();
            ours = tool.GetComponent<ModularAvatarParameters>() ?? tool.AddComponent<ModularAvatarParameters>();
            ours.parameters.Add(new ParameterConfig { nameOrPrefix = "SitDeep", syncType = ParameterSyncType.Int });
            Object.Instantiate(PosingSystemDiagnostics.CommonAnimatorTemplate().gameObject, tool.transform);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void KawaiiSittingBaseIsAnErrorInEveryLanguageAndPreventsStaleRepairs()
        {
            var ma = other.AddComponent<ModularAvatarParameters>();
            ma.parameters.Add(new ParameterConfig { nameOrPrefix = "SitDeep", syncType = ParameterSyncType.Float });
            var warning = PosingSystemDiagnostics.Collect(ps).Single(i => i.Code == "PS089");
            var controller = new UnityEditor.Animations.AnimatorController { name = "KawaiiSitting_Locomotion" };
            try
            {
                avatar.baseAnimationLayers = new[] { new VRCAvatarDescriptor.CustomAnimLayer {
                    type = VRCAvatarDescriptor.AnimLayerType.Base, animatorController = controller } };
                var issues = PosingSystemDiagnostics.Collect(ps);
                var issue = issues.Single(i => i.Code == "PS090");
                Assert.AreEqual(MessageType.Error, issue.Severity);
                Assert.IsFalse(issues.Any(i => i.Code == "PS089"));
                Assert.IsFalse(PosingSystemParameterConflicts.Repair(ps, warning));
                Assert.AreEqual(ParameterSyncType.Float, ma.parameters[0].syncType);
                StringAssert.Contains("PS090", issue.Message);
                foreach (var code in PosingSystemLocalization.Codes)
                {
                    EditorPrefs.SetString("jp.unisakistudio.posingsystem.language", code);
                    StringAssert.Contains("Base", issue.Message, code);
                    if (code == "ja") continue;
                    StringAssert.DoesNotContain(issue.Summary, issue.Message, code);
                    StringAssert.DoesNotContain(issue.Action, issue.Message, code);
                }
                controller.name = "Another";
                Assert.IsFalse(PosingSystemDiagnostics.Collect(ps).Any(i => i.Code == "PS090"));
            }
            finally { Object.DestroyImmediate(controller); }
        }

        [Test]
        public void OnlyLinkedSittingMenusCountEvenWhenMenusAreCyclic()
        {
            var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            var nested = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            try
            {
                nested.name = "KawaiiSitting_ExpressionsMenu";
                avatar.expressionsMenu = menu;
                menu.controls = new System.Collections.Generic.List<VRCExpressionsMenu.Control> {
                    new VRCExpressionsMenu.Control { type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = menu }
                };
                Assert.IsFalse(PosingSystemEditor.HasKawaiiSitting(avatar));
                menu.controls.Add(new VRCExpressionsMenu.Control { type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = nested });
                Assert.IsTrue(PosingSystemEditor.HasKawaiiSitting(avatar));
                Assert.Contains("可愛い座りツール", PosingSystemEditor.CheckExistProduct(avatar));
                Assert.AreEqual(MessageType.Error, PosingSystemDiagnostics.Collect(ps).Single(i => i.Code == "PS090").Severity);
            }
            finally { Object.DestroyImmediate(menu); Object.DestroyImmediate(nested); }
        }

        [Test]
        public void OnlyTwoReplacementsOfTheSameLayerBlock()
        {
            var merge = other.AddComponent<ModularAvatarMergeAnimator>();
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.Base;
            merge.mergeAnimatorMode = MergeAnimatorMode.Append;
            Assert.IsFalse(PosingSystemDiagnostics.Collect(ps).Any(i => i.Code == "PS086"));
            merge.mergeAnimatorMode = MergeAnimatorMode.Replace;
            var issue = PosingSystemDiagnostics.Collect(ps).Single(i => i.Code == "PS086");
            Assert.AreEqual(MessageType.Error, issue.Severity);
            Assert.AreSame(merge, issue.Context);
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            Assert.IsFalse(PosingSystemDiagnostics.Collect(ps).Any(i => i.Code == "PS086"));
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.Base;
            other.tag = "EditorOnly";
            Assert.IsFalse(PosingSystemDiagnostics.Collect(ps).Any(i => i.Code == "PS086"));
        }

        [Test]
        public void DuplicateCommonAnimatorsAreRemovedBeforeMA()
        {
            Object.Instantiate(PosingSystemDiagnostics.CommonAnimatorTemplate().gameObject, ps.transform);
            Assert.IsFalse(PosingSystemDiagnostics.Collect(ps).Any(i => i.Code == "PS086"));
        }

        [Test]
        public void ArmatureCannotMergeIntoItsChild()
        {
            var child = new GameObject("Child");
            child.transform.SetParent(other.transform);
            var armature = other.AddComponent<ModularAvatarMergeArmature>();
            armature.mergeTarget.Set(child);
            Assert.AreEqual(MessageType.Error, PosingSystemDiagnostics.Collect(ps).Single(i => i.Code == "PS088").Severity);
            armature.mergeTarget.Set(ps.gameObject);
            Assert.IsFalse(PosingSystemDiagnostics.Collect(ps).Any(i => i.Code == "PS088"));
        }

        [Test]
        public void MissingReplacementIsAnError()
        {
            other.AddComponent<ModularAvatarReplaceObject>();
            Assert.AreEqual(MessageType.Error, PosingSystemDiagnostics.Collect(ps).Single(i => i.Code == "PS087").Severity);
        }

        [Test]
        public void RepairChangesOnlyTheExternalDeclarationAndSupportsUndo()
        {
            var ma = other.AddComponent<ModularAvatarParameters>();
            ma.parameters.Add(new ParameterConfig { nameOrPrefix = "SitDeep", syncType = ParameterSyncType.Float, saved = true });
            var issue = PosingSystemDiagnostics.Collect(ps).Single(i => i.Code == "PS089");
            Assert.AreEqual(MessageType.Warning, issue.Severity);
            Undo.IncrementCurrentGroup();
            Assert.IsTrue(PosingSystemParameterConflicts.Repair(ps, issue));
            Assert.AreEqual(ParameterSyncType.Int, ma.parameters[0].syncType);
            Assert.IsTrue(ma.parameters[0].saved);
            Assert.IsFalse(PosingSystemParameterConflicts.Repair(ps, issue));
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Assert.AreEqual(ParameterSyncType.Float, ma.parameters[0].syncType);
            Assert.AreEqual(ParameterSyncType.Int, ours.parameters[0].syncType);
        }

        [Test]
        public void InternalAndRemappedParametersAreNotSilentlyRewritten()
        {
            var ma = other.AddComponent<ModularAvatarParameters>();
            ma.parameters.Add(new ParameterConfig { nameOrPrefix = "SitDeep", syncType = ParameterSyncType.Float, internalParameter = true });
            ma.parameters.Add(new ParameterConfig { nameOrPrefix = "SitDeep", syncType = ParameterSyncType.Float, remapTo = "Another" });
            Assert.IsEmpty(PosingSystemParameterConflicts.Find(ps));
            ma.parameters.Add(new ParameterConfig { nameOrPrefix = "Another", syncType = ParameterSyncType.Float, remapTo = "SitDeep" });
            Assert.IsFalse(PosingSystemParameterConflicts.Find(ps).Single().Repairable);
        }

        [Test]
        public void RepairCopiesSharedAssetAndPreservesUnrelatedSettings()
        {
            var original = ScriptableObject.CreateInstance<VRCExpressionParameters>();
            original.parameters = new[] {
                new VRCExpressionParameters.Parameter { name = "SitDeep", valueType = VRCExpressionParameters.ValueType.Float },
                new VRCExpressionParameters.Parameter { name = "Unrelated", valueType = VRCExpressionParameters.ValueType.Bool, saved = true }
            };
            avatar.expressionParameters = original;
            try
            {
                var issue = PosingSystemDiagnostics.Collect(ps).Single(i => i.Code == "PS089");
                Assert.IsTrue(PosingSystemParameterConflicts.Repair(ps, issue));
                Assert.AreNotSame(original, avatar.expressionParameters);
                Assert.AreEqual(VRCExpressionParameters.ValueType.Float, original.parameters[0].valueType);
                Assert.AreEqual(VRCExpressionParameters.ValueType.Int, avatar.expressionParameters.parameters[0].valueType);
                Assert.IsTrue(avatar.expressionParameters.parameters[1].saved);
                Assert.IsEmpty(PosingSystemParameterConflicts.Find(ps));
            }
            finally
            {
                if (avatar.expressionParameters != original)
                    AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(avatar.expressionParameters));
                Object.DestroyImmediate(original);
            }
        }
    }
}

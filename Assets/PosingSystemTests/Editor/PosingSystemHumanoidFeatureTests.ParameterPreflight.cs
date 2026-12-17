using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public partial class PosingSystemHumanoidFeatureTests
    {
        private PosingSystem WithoutParameters(string name)
        {
            var system = DefaultIdleSettings(false, false);
            system.name = name;
            Object.DestroyImmediate(system.GetComponent<ModularAvatarParameters>());
            return system;
        }

        [Test]
        public void ParameterPreflight_ReportsEachMissingRootAndStopsBeforeConversion()
        {
            var current = DefaultIdleSettings(false, false);
            current.data = "previous snapshot";
            var first = WithoutParameters("private-missing-one");
            var second = WithoutParameters("private-missing-two");
            var issues = PosingSystemDiagnostics.Collect(current).Where(i => i.Code == "PS015").ToArray();
            Assert.That(issues.Select(i => i.Context), Is.EquivalentTo(new[] { first, second }));
            foreach (var issue in issues)
            {
                Assert.That(issue.Severity, Is.EqualTo(MessageType.Error));
                Assert.That(issue.Message, Does.Contain(root.name + "/" + issue.Context.name));
            }
            var failure = Assert.Throws<PosingSystemDiagnostics.DiagnosticException>(
                () => PosingSystemEditor.Prebuild(current));
            Assert.That(failure.Message, Does.Contain("PS015").And.Contain(first.name).And.Contain(second.name));
            Assert.That(current.data, Is.EqualTo("previous snapshot"));
            var draft = PosingSystemSupportReport.Draft(failure.Message, current);
            Assert.That(draft, Does.Contain("PS015").And.Not.Contain("private-missing"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ParameterPreflight_DirectResetChecksAllTargetsBeforeAnyWrite(bool avatarActive)
        {
            var current = DefaultIdleSettings(false, false);
            var parameters = current.GetComponent<ModularAvatarParameters>();
            parameters.parameters.Add(new ParameterConfig { nameOrPrefix = "USSPS_Pose_Obsolete" });
            var broken = WithoutParameters("Broken");
            root.SetActive(avatarActive);
            var before = EditorJsonUtility.ToJson(parameters);
            var failure = Assert.Throws<PosingSystemDiagnostics.DiagnosticException>(
                () => PosingSystemConverter.ResetParametersWithSyncedParameter(current));
            Assert.That(failure.Code, Is.EqualTo("PS015"));
            Assert.That(failure.Context, Is.SameAs(broken));
            Assert.That(EditorJsonUtility.ToJson(parameters), Is.EqualTo(before));
            Assert.That(broken.GetComponent<ModularAvatarParameters>(), Is.Null);
            broken.gameObject.SetActive(false);
            Assert.That(PosingSystemDiagnostics.Collect(current).Any(i => i.Code == "PS015"), Is.False);
            Assert.DoesNotThrow(() => PosingSystemConverter.ResetParametersWithSyncedParameter(current));
            Assert.That(parameters.parameters.Any(p => p.nameOrPrefix == "USSPS_Pose_Obsolete"), Is.False);
        }

        [Test]
        public void ParameterPreflight_ChecksSelfOnceAndAcceptsRestoredComponent()
        {
            var current = WithoutParameters("Current");
            var other = DefaultIdleSettings(false, false);
            var issue = PosingSystemDiagnostics.Collect(current).Single(i => i.Code == "PS015");
            Assert.That(issue.Context, Is.SameAs(current));
            var failure = Assert.Throws<PosingSystemDiagnostics.DiagnosticException>(
                () => PosingSystemConverter.ResetParametersWithSyncedParameter(current));
            Assert.That(failure.Code, Is.EqualTo("PS015"));
            var restored = current.gameObject.AddComponent<ModularAvatarParameters>();
            EditorUtility.CopySerialized(other.GetComponent<ModularAvatarParameters>(), restored);
            Assert.That(PosingSystemDiagnostics.Collect(other).Any(i => i.Code == "PS015"), Is.False);
            Assert.DoesNotThrow(() => PosingSystemConverter.ResetParametersWithSyncedParameter(other));
        }
    }
}

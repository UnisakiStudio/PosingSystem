using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemWindowFailureTests : SharedLanguagePreferenceTestBase
    {
        private const string View = "UnityException: Win32 could not create GUI view because CreateWindowEx failed: The operation completed successfully.";
        private const string Container = "Win32 could not create container window because CreateWindowEx failed";
        private const string Limit = "Error displaying dialog: 現在のプロセスが Window Manager オブジェクトのハンドルのシステム許容範囲をすべて使用しました。";

        [TestCase(View, "nadena.dev.ndmf.ui.ErrorReportWindow.ShowReport", "guiView=1 container=0", "ndmfConsole=1 furyProgress=0")]
        [TestCase(Container, "VF.VRCFProgressWindow:Create", "guiView=0 container=1", "ndmfConsole=0 furyProgress=1")]
        [TestCase("UnityException: Win32 could not create GUI view becasue CreateWindowEx failed with message: この操作を正しく終了しました。", "VF.VRCFProgressWindow:Create", "guiView=1 container=0", "ndmfConsole=0 furyProgress=1")]
        [TestCase("Win32 could not create container window becasue CreateWindowEx failed", "nadena.dev.ndmf.ui.ErrorReportWindow.ShowReport", "guiView=0 container=1", "ndmfConsole=1 furyProgress=0")]
        public void CreationFailureDoesNotImplyQuotaExhaustion(string text, string frame, string kind, string route)
        {
            var failure = new PosingSystemWindowFailure();
            failure.Observe(text + " private-avatar", frame + " (at Assets/private-project-name/Test.cs:42)");
            Assert.That(failure.WindowFailed, Is.True);
            var line = failure.Technical();
            Assert.That(line, Does.Contain("createWindowEx=1").And.Contain(kind).And.Contain(route));
            Assert.That(line, Does.Contain("userLimit=0 dialog=0").And.Not.Contain("private").And.Not.Contain("Assets"));
            failure.Observe(Limit, null);
            Assert.That(failure.Technical(), Does.Contain("createWindowEx=1").And.Contain("userLimit=1 dialog=1").And.Contain(route));
        }

        [TestCase(Limit)]
        [TestCase("Error displaying dialog: The current process has used all of its system allowance of handles for Window Manager objects.")]
        public void AConfirmedUserLimitIsUsefulEvenWithoutTheFirstException(string message)
        {
            var failure = new PosingSystemWindowFailure();
            failure.Observe(message, "");
            Assert.That(failure.WindowFailed, Is.True);
            Assert.That(failure.Technical(), Does.Contain("createWindowEx=0").And.Contain("userLimit=1 dialog=1"));
        }

        [Test]
        public void CreationFailureWithUnitySpellingSuppressesAnotherDialogWithoutQuotaEvidence()
        {
            const string text = "Win32 could not create GUI view becasue CreateWindowEx failed with message: この操作を正しく終了しました。";
            var target = new GameObject("Test avatar");
            try
            {
                using var log = new PosingSystemPreprocessLog();
                LogAssert.Expect(LogType.Exception, "UnityException: " + text);
                Debug.LogException(new UnityException(text));
                var failure = (PosingSystemDiagnostics.DiagnosticException)log.Failure(target);
                Assert.That(failure.SuppressFailureDialog, Is.True);
                var line = PosingSystemSupportReport.AtFailure(new[] { "PS036" }, target).Single(l => l.Contains("[windows]"));
                Assert.That(line, Does.Contain("createWindowEx=1").And.Contain("userLimit=0 dialog=0"));
            }
            finally { Object.DestroyImmediate(target); }
        }

        [Test]
        public void DialogErrorsAndUnrelatedMessagesDoNotOverrideBuildAdvice()
        {
            var failure = new PosingSystemWindowFailure();
            failure.Observe("Error displaying dialog: invalid parameter", null);
            failure.Observe("Cancelling DisplayDialog: " + View, View);
            failure.Observe("Some unrelated error\n" + Limit, null);
            failure.Observe("Win32 could not create GUI view becasue something else failed", null);
            Assert.That(failure.WindowFailed, Is.False);
            Assert.That(failure.Technical(), Does.Contain("createWindowEx=0").And.Contain("userLimit=0 dialog=1"));
        }

        private static void Emit(string error)
        {
            LogAssert.Expect(LogType.Error, error);
            Debug.LogError(error);
        }

        [Test]
        public void OnlyErrorsOfTheCurrentOperationAreUsedAndTheOriginalErrorStaysVisible()
        {
            PosingSystemLocalization.Select("ja");
            var target = new GameObject("Test avatar");
            try
            {
                using (var log = new PosingSystemPreprocessLog())
                {
                    Emit("Earlier build error");
                    LogAssert.Expect(LogType.Exception, View);
                    Debug.LogException(new UnityException(View.Substring("UnityException: ".Length)));
                    Emit(Limit);
                    var failure = log.Failure(target);
                    Assert.That(((PosingSystemDiagnostics.DiagnosticException)failure).SuppressFailureDialog, Is.True);
                    Assert.That(failure.Message, Does.Contain("PS036").And.Contain("Earlier build error")
                        .And.Contain("CreateWindowEx").And.Contain(PosingSystemPreprocessLog.WindowAction));
                }
                var line = PosingSystemSupportReport.AtFailure(new[] { "PS036" }, target).Single(l => l.Contains("[windows]"));
                Assert.That(line, Does.Contain("createWindowEx=1").And.Contain("userLimit=1 dialog=1"));
                Assert.That(line, Does.Match(@"userBefore=(\d+|na) userAfter=(\d+|na) peakBefore=(\d+|na) peakAfter=(\d+|na)"));
                using (var log = new PosingSystemPreprocessLog())
                {
                    Emit("Unrelated later build failure");
                    var next = (PosingSystemDiagnostics.DiagnosticException)log.Failure(target);
                    Assert.That(next.SuppressFailureDialog, Is.False);
                    Assert.That(next.Message, Does.Not.Contain(PosingSystemPreprocessLog.WindowAction));
                }
                Assert.That(PosingSystemSupportReport.AtFailure(new[] { "PS036" }, target)
                    .Any(l => l.Contains("createWindowEx=1") || l.Contains("userLimit=1")), Is.False);
            }
            finally { Object.DestroyImmediate(target); }
        }

        [Test]
        public void AStudioDiagnosticStillTakesPrecedence()
        {
            using var log = new PosingSystemPreprocessLog();
            var original = PosingSystemDiagnostics.Failure("PS987", "Specific failure", "Specific action", null);
            Emit(original.Message);
            Emit(Limit);
            Assert.That(log.Failure(null), Is.SameAs(original));
        }

        [Test]
        public void WindowAdviceIsTranslatedAndPreservesTheOrigin()
        {
            var entries = new[] { new PosingSystemPreprocessLog.Entry(View,
                "VF.VRCFProgressWindow.Create () (at Packages/com.vrcfury.vrcfury/Editor-Common/VRCFProgressWindow.cs:30)", true) };
            foreach (var language in PosingSystemLocalization.Codes)
            {
                PosingSystemLocalization.Select(language);
                var action = PosingSystemLocalization.Text(PosingSystemPreprocessLog.WindowAction);
                if (language != "ja") Assert.That(action, Is.Not.EqualTo(PosingSystemPreprocessLog.WindowAction), language);
                var message = PosingSystemPreprocessLog.Describe(entries, null, true).Message;
                Assert.That(message, Does.Contain(action).And.Contain("com.vrcfury.vrcfury").And.Contain("CreateWindowEx")
                    .And.Not.Contain(PosingSystemLocalization.Text(PosingSystemPreprocessLog.OtherAction)), language);
            }
        }
    }
}

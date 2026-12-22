using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Tool = jp.unisakistudio.posingsystem.PosingSystem;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    // This probe explicitly replays OnEnable with a selected target state.
    // It does not claim to reproduce the timing of an import or domain reload.
    public sealed class InspectorTargetTests
    {
        static void InvokeCallback(PosingSystemEditor inspector, string name)
        {
            var callback = typeof(PosingSystemEditor).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(callback, name);
            try { callback.Invoke(inspector, null); }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }

        [TestCase("Live", "OnEnable")]
        [TestCase("Destroyed", "OnEnable")]
        [TestCase("Missing", "OnEnable")]
        [TestCase("Destroyed", "OnFeatureUndoRedo")]
        [TestCase("Missing", "OnFeatureUndoRedo")]
        [TestCase("Destroyed", "OnInspectorGUI")]
        [TestCase("Missing", "OnInspectorGUI")]
        public void CallbacksRequireALiveTarget(string scenario, string callback)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var go = new GameObject("InspectorTargetTests", typeof(Tool));
            PosingSystemEditor inspector = null;
            try
            {
                SceneManager.MoveGameObjectToScene(go, scene);
                var tool = go.GetComponent<Tool>();
                var marker = new DateTime(2000, 1, 1);
                tool.previousErrorCheckTime = marker;
                inspector = (PosingSystemEditor)UnityEditor.Editor.CreateEditor(tool, typeof(PosingSystemEditor));
                Assert.AreSame(tool, inspector.target);
                Assert.AreEqual(DateTime.MinValue, tool.previousErrorCheckTime, "Initial valid OnEnable");

                // Balance the initial registration with Undo before replaying the callback.
                if (callback == "OnEnable") InvokeCallback(inspector, "OnDisable");
                tool.previousErrorCheckTime = marker;
                var slots = inspector.targets;
                Assert.AreEqual(1, slots.Length);
                try
                {
                    if (scenario == "Destroyed")
                    {
                        Object.DestroyImmediate(tool);
                        Assert.IsTrue(inspector != null, "Unexpected disposal of the test editor");
                        Assert.IsTrue(tool == null && !ReferenceEquals(tool, null));
                        Assert.IsTrue(inspector.target == null, "The editor target should now be invalid");
                    }
                    else if (scenario == "Missing")
                    {
                        // A managed null is distinct from a destroyed Unity object.
                        slots[0] = null;
                        Assert.IsTrue(ReferenceEquals(inspector.target, null), "Target slot was not cleared");
                    }
                    if (callback == "OnInspectorGUI") inspector.OnInspectorGUI();
                    else InvokeCallback(inspector, callback);
                    // previousErrorCheckTime is a managed field. It should not be reset on a destroyed wrapper.
                    Assert.AreEqual(scenario == "Live" ? DateTime.MinValue : marker,
                        tool.previousErrorCheckTime, "Only live objects may be changed");
                }
                finally
                {
                    if (scenario == "Missing") slots[0] = tool;
                }
            }
            finally
            {
                if (inspector != null) Object.DestroyImmediate(inspector);
                if (go != null) Object.DestroyImmediate(go);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}

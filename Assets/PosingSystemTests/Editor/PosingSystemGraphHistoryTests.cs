using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemGraphHistoryTests
    {
        private string folder;
        private string path;
        private AnimatorController current;
        private PosingSystemGeneratedAsset metadata;
        private AnimationClip external;
        private readonly HashSet<Object> temporary = new HashSet<Object>();

        [SetUp]
        public void SetUp()
        {
            var guid = AssetDatabase.CreateFolder("Assets", "GraphHistory_" + Guid.NewGuid().ToString("N"));
            folder = AssetDatabase.GUIDToAssetPath(guid);
            Assert.That(folder, Does.StartWith("Assets/GraphHistory_"));
            path = folder + "/Owner.controller";
            current = AnimatorController.CreateAnimatorControllerAtPath(path);
            var active = current.layers[0].stateMachine;
            active.name = "Cycle";
            external = new AnimationClip { name = "External" };
            AssetDatabase.CreateAsset(external, folder + "/External.anim");
            Populate(active, 2f);
            metadata = ScriptableObject.CreateInstance<PosingSystemGeneratedAsset>();
            metadata.controllers = new[] { current };
            AssetDatabase.AddObjectToAsset(metadata, current);
            SaveOwnedObjects();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in temporary)
            {
                if (obj == null || EditorUtility.IsPersistent(obj)) continue;
                Undo.ClearUndo(obj);
                Object.DestroyImmediate(obj);
            }
            temporary.Clear();
            if (folder == null || !folder.StartsWith("Assets/GraphHistory_", StringComparison.Ordinal)) return;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                if (obj != null) Undo.ClearUndo(obj);
            AssetDatabase.DeleteAsset(folder);
        }

        private void Populate(AnimatorStateMachine machine, float speed)
        {
            var left = machine.AddState("Left", Vector3.zero);
            var right = machine.AddState("Right", Vector3.right);
            left.speed = speed;
            right.motion = external;
            left.AddTransition(right).duration = 0.25f;
            right.AddTransition(left).duration = 0.5f;
        }

        private void SaveOwnedObjects()
        {
            EditorUtility.SetDirty(metadata);
            AssetDatabase.SaveAssetIfDirty(metadata);
            metadata.generatedLocalIds = AssetDatabase.LoadAllAssetsAtPath(path)
                .Where(PosingSystemControllerGraph.IsGraphObject)
                .Select(obj =>
                {
                    Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long id));
                    return id;
                }).ToArray();
            EditorUtility.SetDirty(metadata);
            AssetDatabase.SaveAssetIfDirty(metadata);
        }

        private AnimatorStateMachine Branch(bool saved)
        {
            var machine = new AnimatorStateMachine { name = "Cycle" };
            Populate(machine, 1f);
            var graph = PosingSystemControllerGraph.Collect(new Object[] { machine },
                obj => PosingSystemControllerGraph.IsGraphObject(obj) && !EditorUtility.IsPersistent(obj));
            if (saved)
            {
                foreach (var obj in graph) AssetDatabase.AddObjectToAsset(obj, current);
                SaveOwnedObjects();
            }
            else temporary.UnionWith(graph);
            return machine;
        }

        private Dictionary<Object, Object> Match()
            => PosingSystemGraphReuse.Match(temporary, metadata, new Dictionary<Object, Object>());

        [Test]
        public void ReturningToOlderSettingsReusesCompleteCycleWithoutChangingActiveNodes()
        {
            var history = Branch(true);
            var fresh = Branch(false);
            var result = Match();
            Assert.AreSame(history, result[fresh]);
            Assert.That(result.Count, Is.EqualTo(temporary.Count));
            Assert.That(result.Values.Distinct().Count(), Is.EqualTo(result.Count));
            Assert.AreEqual(2f, current.layers[0].stateMachine.states[0].state.speed);
            Assert.AreSame(external, history.states[1].state.motion);
            Assert.AreSame(history.states[0].state, history.states[1].state.transitions.Single().destinationState);
        }

        [Test]
        public void RejectedCyclicBranchCannotPartiallyReuseAManualOrAlteredChild()
        {
            var history = Branch(true);
            var fresh = Branch(false);
            var changed = history.states[1].state;
            var ownedIds = metadata.generatedLocalIds;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(changed, out string _, out long id);
            metadata.generatedLocalIds = ownedIds.Where(x => x != id).ToArray();
            Assert.IsFalse(Match().ContainsKey(fresh));
            metadata.generatedLocalIds = ownedIds;
            changed.motion = null;
            EditorUtility.SetDirty(changed);
            AssetDatabase.SaveAssetIfDirty(changed);
            Assert.IsFalse(Match().ContainsKey(fresh));
            Assert.IsNull(changed.motion);
            Assert.AreSame(external, fresh.states[1].state.motion);
        }

        [Test]
        public void TwoIdenticalBranchesCannotClaimTheSameHistoricalObjects()
        {
            var history = Branch(true);
            Branch(false);
            Branch(false);
            var result = Match();
            Assert.AreEqual(1, result.Values.Count(value => value == history));
            Assert.AreEqual(result.Count, result.Values.Distinct().Count());
        }
    }
}

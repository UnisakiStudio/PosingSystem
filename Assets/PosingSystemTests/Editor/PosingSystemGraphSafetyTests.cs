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
    public class PosingSystemGraphSafetyTests
    {
        [Serializable]
        public sealed class Node
        {
            public AnimationClip clip;
            [SerializeReference] public Node next;
        }

        public sealed class GraphHost : ScriptableObject
        {
            [SerializeReference] public Node first;
            [SerializeReference] public Node shared;
            public AnimationClip tail;
        }

        [Test]
        public void WalkAndRemapVisitEachManagedNodeOnceAndContinueAfterACycle()
        {
            var host = ScriptableObject.CreateInstance<GraphHost>();
            var first = new AnimationClip();
            var shared = new AnimationClip();
            var tail = new AnimationClip();
            var replacement = new AnimationClip();
            try
            {
                host.first = new Node { clip = first };
                host.shared = new Node { clip = shared, next = host.first };
                host.first.next = host.shared;
                host.tail = tail;

                // A repeated clip before the cycle back-edge bounds enumeration even on a broken walk.
                var clips = PosingSystemControllerGraph.References(host).OfType<AnimationClip>().Take(4).ToArray();
                Assert.That(clips, Is.EquivalentTo(new[] { first, shared, tail }));

                PosingSystemControllerGraph.Remap(host, new Dictionary<Object, Object>
                {
                    [shared] = replacement,
                    [tail] = first
                });
                Assert.That(host.first.clip, Is.SameAs(first));
                Assert.That(host.first.next, Is.SameAs(host.shared));
                Assert.That(host.shared.next, Is.SameAs(host.first));
                Assert.That(host.shared.clip, Is.SameAs(replacement));
                Assert.That(host.tail, Is.SameAs(first));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(shared);
                Object.DestroyImmediate(tail);
                Object.DestroyImmediate(replacement);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CloningAnAdditiveClipKeepsItsReferenceInsideTheCopy(bool referenceAlsoUsedByState)
        {
            var controller = new AnimatorController();
            var reference = new AnimationClip();
            var additive = new AnimationClip();
            var originals = new List<Object> { controller, reference, additive };
            Dictionary<Object, Object> copies = null;
            try
            {
                var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), "Jaw Left-Right");
                AnimationUtility.SetEditorCurve(reference, binding, AnimationCurve.Linear(0, 0, 1, 0.2f));
                AnimationUtility.SetEditorCurve(additive, binding, AnimationCurve.Constant(0, 1, 0.4f));
                var settings = AnimationUtility.GetAnimationClipSettings(additive);
                settings.hasAdditiveReferencePose = true;
                settings.additiveReferencePoseClip = reference;
                settings.additiveReferencePoseTime = 0.5f;
                AnimationUtility.SetAnimationClipSettings(additive, settings);
                AnimationUtility.SetAdditiveReferencePose(additive, reference, 0.5f);

                controller.AddLayer("Base");
                var machine = controller.layers[0].stateMachine;
                originals.Add(machine);
                var state = machine.AddState("Additive");
                originals.Add(state);
                state.motion = additive;
                if (referenceAlsoUsedByState)
                {
                    var other = machine.AddState("Reference");
                    originals.Add(other);
                    other.motion = reference;
                }

                Assert.That(PosingSystemControllerGraph.HasNoGraphReferences(reference), Is.True);
                Assert.That(PosingSystemControllerGraph.HasNoGraphReferences(additive), Is.False);
                copies = PosingSystemControllerGraph.Clone(new[] { controller });
                Assert.That(copies.ContainsKey(reference), Is.True);
                var copy = AnimationUtility.GetAnimationClipSettings((AnimationClip)copies[additive]);
                Assert.That(copy.additiveReferencePoseClip, Is.SameAs(copies[reference]));
                Assert.That(copy.additiveReferencePoseTime, Is.EqualTo(0.5f).Within(0.0001f));
                Assert.That(AnimationUtility.GetAnimationClipSettings(additive).additiveReferencePoseClip, Is.SameAs(reference));
            }
            finally
            {
                if (copies != null)
                    foreach (var obj in copies.Values)
                        if (obj != null) Object.DestroyImmediate(obj);
                foreach (var obj in originals)
                    if (obj != null) Object.DestroyImmediate(obj);
            }
        }
    }
}

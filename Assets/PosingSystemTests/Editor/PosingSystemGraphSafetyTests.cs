using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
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
    }
}

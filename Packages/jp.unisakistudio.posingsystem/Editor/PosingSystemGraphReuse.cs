#if NDMF && MODULAR_AVATAR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor
{
    // Reuse an unchanged subgraph by reference. A changed node and every parent that
    // points to it get fresh objects, so Undo still sees the complete previous graph.
    internal static class PosingSystemGraphReuse
    {
        internal static bool OwnsControllers(PosingSystemGeneratedAsset previous, AnimatorController main)
        {
            if (previous.controllers == null || !previous.controllers.Contains(main) ||
                previous.generatedLocalIds == null) return false;
            var path = AssetDatabase.GetAssetPath(previous);
            var ids = previous.generatedLocalIds.ToHashSet();
            return previous.controllers.All(c => c != null && AssetDatabase.GetAssetPath(c) == path &&
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long id) && id != 0 && ids.Contains(id));
        }

        // Unity serializes the child-machine transition dictionary in instance-ID order.
        // Pair these transitions in child order, keeping the priority order within each list.
        static IEnumerable<Object> PairingOrder(HashSet<Object> graph)
        {
            var seen = new HashSet<Object>();
            foreach (var machine in graph.OfType<AnimatorStateMachine>())
                foreach (var child in machine.stateMachines)
                    if (child.stateMachine != null)
                        foreach (var transition in machine.GetStateMachineTransitions(child.stateMachine))
                            if (graph.Contains(transition) && seen.Add(transition)) yield return transition;
            foreach (var obj in graph)
                if (!(obj is AnimatorController) && !seen.Contains(obj)) yield return obj;
        }

        internal static Dictionary<Object, Object> Match(HashSet<Object> graph, PosingSystemGeneratedAsset previous,
            Dictionary<Object, Object> controllers)
        {
            var matches = new Dictionary<Object, Object>(controllers);
            if (previous.generatedLocalIds == null || previous.controllers == null) return matches;

            var path = AssetDatabase.GetAssetPath(previous);
            var ids = previous.generatedLocalIds.ToHashSet();
            bool Owned(Object obj) => PosingSystemControllerGraph.IsGraphObject(obj) &&
                AssetDatabase.GetAssetPath(obj) == path &&
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long id) && ids.Contains(id);

            // Pairing by type and name only narrows the search. The full serialized
            // comparison below decides whether the two objects can actually be shared.
            var available = PairingOrder(PosingSystemControllerGraph.Collect(previous.controllers, Owned))
                .GroupBy(o => (o.GetType(), o.name))
                .ToDictionary(g => g.Key, g => new Queue<Object>(g));
            foreach (var obj in PairingOrder(graph))
                if (available.TryGetValue((obj.GetType(), obj.name), out var queue) &&
                    queue.Count != 0) matches.Add(obj, queue.Dequeue());

            var parents = new Dictionary<Object, List<Object>>();
            var changed = new Queue<Object>();
            foreach (var pair in matches)
            {
                if (pair.Key is AnimatorController) continue;
                if (!Equivalent(pair.Key, pair.Value, matches, parents)) changed.Enqueue(pair.Key);
            }

            while (changed.Count != 0)
            {
                var node = changed.Dequeue();
                if (!matches.Remove(node) || !parents.TryGetValue(node, out var incoming)) continue;
                foreach (var parent in incoming) changed.Enqueue(parent);
            }
            return matches;
        }

        private static bool Equivalent(Object fresh, Object original, Dictionary<Object, Object> matches,
            Dictionary<Object, List<Object>> parents)
        {
            using var candidate = new SerializedObject(fresh);
            using var stored = new SerializedObject(original);
            if (!PosingSystemControllerGraph.HasNoGraphReferences(fresh))
            {
                // Substitute references only in the uncommitted SerializedObject snapshot.
                // Neither source nor destination is mutated during the comparison.
                var it = candidate.GetIterator();
                HashSet<long> visited = null;
                var enter = true;
                while (it.Next(enter))
                {
                    enter = PosingSystemControllerGraph.MayHoldReferences(it, ref visited);
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var value = it.objectReferenceValue;
                    if (value == null || !matches.TryGetValue(value, out var old)) continue;
                    it.objectReferenceValue = old;
                    if (!parents.TryGetValue(value, out var incoming)) parents[value] = incoming = new List<Object>();
                    incoming.Add(fresh);
                }
            }
            var a = candidate.GetIterator();
            var b = stored.GetIterator();
            if (!a.Next(true) || !b.Next(true)) return false;
            while (true)
            {
                if (a.name != b.name) return false;
                if (!SerializedProperty.DataEquals(a, b) && !(fresh is AnimatorStateMachine &&
                    a.name == "m_StateMachineTransitions" && SameTransitionMap(a, b))) return false;
                if (!a.Next(false)) break;
                if (!b.Next(false)) return false;
            }
            return !b.Next(false);
        }

        // Compare the complete controller (including the layer and parameter arrays)
        // with the same serialization used for rollback, after mapping all graph IDs.
        internal static bool SameController(AnimatorController fresh, Dictionary<Object, Object> matches)
        {
            var snapshot = new AnimatorController();
            try
            {
                EditorUtility.CopySerialized(fresh, snapshot);
                PosingSystemControllerGraph.Remap(snapshot, matches);
                var candidate = EditorJsonUtility.ToJson(snapshot);
                // Copy both roots to the same temporary object. Only the persistent
                // controller has file IDs for its own layer and parameter back-references.
                EditorUtility.CopySerialized(matches[fresh], snapshot);
                return candidate == EditorJsonUtility.ToJson(snapshot);
            }
            finally { Object.DestroyImmediate(snapshot); }
        }

        static bool SameTransitionMap(SerializedProperty a, SerializedProperty b)
        {
            if (!a.isArray || !b.isArray || a.arraySize != b.arraySize) return false;
            var remaining = Enumerable.Range(0, b.arraySize).Select(b.GetArrayElementAtIndex).ToList();
            for (var i = 0; i < a.arraySize; i++)
            {
                var entry = a.GetArrayElementAtIndex(i);
                int index = remaining.FindIndex(other => SerializedProperty.DataEquals(entry, other));
                if (index < 0) return false;
                remaining.RemoveAt(index);
            }
            return true;
        }
    }
}
#endif

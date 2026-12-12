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
            var current = PosingSystemControllerGraph.Collect(previous.controllers, Owned);
            var available = PairingOrder(current)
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
            if (matches.Count < graph.Count && ids.Count > current.Count)
                MatchHistory(graph, matches, current, AssetDatabase.LoadAllAssetsAtPath(path).Where(Owned));
            return matches;
        }

        // On A -> B -> A the original A may still be needed by Undo. Reattach it read-only
        // when its entire reference graph agrees, including cycles and shared descendants.
        private static void MatchHistory(HashSet<Object> graph, Dictionary<Object, Object> matches,
            HashSet<Object> current, IEnumerable<Object> owned)
        {
            var history = owned.Where(o => !(o is AnimatorController) && !current.Contains(o) &&
                !EditorUtility.IsDirty(o)).ToHashSet();
            if (history.Count == 0) return;
            var available = history.ToLookup(o => (o.GetType(), o.name));
            var pending = new List<Object>();
            // Ambiguous names and long histories must not turn a miss into an exhaustive
            // search. After a few graph passes, unmatched nodes use the normal write path.
            var remaining = Math.Max(64, graph.Count * 4);

            bool Pair(Object fresh, Object old)
            {
                if (!graph.Contains(fresh)) return fresh == old;
                if (matches.TryGetValue(fresh, out var mapped)) return mapped == old;
                if (--remaining < 0 || old == null || fresh.GetType() != old.GetType() || fresh.name != old.name ||
                    !history.Remove(old)) return false;
                matches.Add(fresh, old);
                pending.Add(fresh);
                return true;
            }

            bool TryBranch(Object fresh, Object old)
            {
                pending.Clear();
                if (!Pair(fresh, old)) return false;
                // Reserve a node before following edges so a back edge must agree with
                // its existing pairing. A failed branch releases all reservations.
                for (var i = 0; i < pending.Count; i++)
                {
                    var node = pending[i];
                    if (Equivalent(node, matches[node], matches, null, Pair)) continue;
                    foreach (var added in pending)
                    {
                        history.Add(matches[added]);
                        matches.Remove(added);
                    }
                    return false;
                }
                return true;
            }

            // Prefer owners over their children. Do not search every anonymous transition
            // against every old transition; its parent already supplies the exact slot.
            foreach (var node in graph.Where(o => o is AnimatorStateMachine || o is AnimatorState || o is Motion)
                         .OrderBy(o => o is AnimatorStateMachine ? 0 : o is AnimatorState ? 1 : 2))
            {
                if (matches.ContainsKey(node)) continue;
                foreach (var candidate in available[(node.GetType(), node.name)])
                {
                    if (--remaining < 0) return;
                    if (history.Contains(candidate) && TryBranch(node, candidate)) break;
                }
            }
        }

        private static bool Equivalent(Object fresh, Object original, Dictionary<Object, Object> matches,
            Dictionary<Object, List<Object>> parents, Func<Object, Object, bool> pair = null)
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
                    if (value == null) continue;
                    if (!matches.TryGetValue(value, out var old))
                    {
                        if (pair == null || EditorUtility.IsPersistent(value)) continue;
                        var slot = stored.FindProperty(it.propertyPath);
                        if (slot == null || slot.propertyType != SerializedPropertyType.ObjectReference ||
                            !pair(value, slot.objectReferenceValue)) return false;
                        if (!matches.TryGetValue(value, out old)) continue;
                    }
                    it.objectReferenceValue = old;
                    if (parents == null) continue;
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

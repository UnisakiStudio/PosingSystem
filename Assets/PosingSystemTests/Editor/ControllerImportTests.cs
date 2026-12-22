using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class ControllerImportTests
    {
        // Compare serialized references with the graph Unity actually imported.
        // Inspect attached states, not unused objects left behind by the editor.
        [Test]
        public void ImportedControllersRetainTransitionsAndMotions()
        {
            var problems = new List<string>();
            var controllers = 0;
            var states = 0;
            var transitions = 0;
            var packages = new[] { "posingsystem", "kawaiiposing", "coolposing", "chibiposing",
                "kawaiisitting", "sleeptogether", "virtuallove" };
            foreach (var package in packages.Select(p => "Packages/jp.unisakistudio." + p).Where(Directory.Exists))
            foreach (var file in Directory.GetFiles(package, "*.controller", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                Assert.That(controller, Is.Not.Null, path);
                controllers++;
                var docs = Regex.Split(File.ReadAllText(path).Replace("\r\n", "\n"), @"(?m)^--- !u!\d+ &")
                    .Skip(1).ToDictionary(s => long.Parse(s.Substring(0, s.IndexOf('\n'))));
                var visited = new HashSet<AnimatorStateMachine>();
                CheckChildren(controller, "m_StateMachine", controller.layers.Select(l => l.stateMachine));
                foreach (var layer in controller.layers) Visit(layer.stateMachine);

                void Visit(AnimatorStateMachine machine)
                {
                    Assert.That(machine, Is.Not.Null, path);
                    if (!visited.Add(machine)) return;
                    Check(machine, "m_EntryTransitions", machine.entryTransitions);
                    Check(machine, "m_AnyStateTransitions", machine.anyStateTransitions);
                    CheckChildren(machine, "m_State", machine.states.Select(c => c.state));
                    CheckChildren(machine, "m_StateMachine", machine.stateMachines.Select(c => c.stateMachine));
                    foreach (var child in machine.stateMachines)
                    {
                        var nested = child.stateMachine;
                        Visit(nested);
                        Check(machine, @"- first: \{fileID: " + Id(nested) + @"\}\n +second",
                            machine.GetStateMachineTransitions(nested));
                    }
                    foreach (var child in machine.states)
                    {
                        var state = child.state;
                        Assert.That(state, Is.Not.Null, path + " / " + machine.name);
                        states++;
                        Check(state, "m_Transitions", state.transitions);
                        var motion = Regex.Match(docs[Id(state)], @"(?m)^  m_Motion: \{fileID: (-?\d+)[^\n]*");
                        if (motion.Success && motion.Groups[1].Value != "0" && !state.motion)
                            problems.Add($"{path} / {machine.name} / {state.name} missing {motion.Value.Trim()}");
                    }
                }

                void CheckChildren(Object owner, string field, IEnumerable<Object> children)
                {
                    var ids = Regex.Matches(docs[Id(owner)], @"(?m)^ +" + field + @": \{fileID: (-?\d+)\}")
                        .Cast<Match>().Select(m => long.Parse(m.Groups[1].Value));
                    if (!ids.SequenceEqual(children.Select(Id)))
                        problems.Add($"{path} / {owner.name}.{field} differs after import");
                }

                void Check(Object owner, string field, AnimatorTransitionBase[] imported)
                {
                    string text = docs[Id(owner)];
                    var list = Regex.Match(text, @"(?m)^  " + field + @":[ ]*\n((?: +-[ ]+\{fileID: -?\d+\}[ ]*\n)+)");
                    var expected = Regex.Matches(list.Groups[1].Value, @"fileID: (-?\d+)")
                        .Cast<Match>().Select(m => long.Parse(m.Groups[1].Value)).ToArray();
                    var observed = imported.Select(t => t ? Id(t) : 0).ToArray();
                    transitions += observed.Length;
                    if (observed.Contains(0L) || !expected.SequenceEqual(observed))
                        problems.Add($"{path} / {owner.name}.{field} file=[{string.Join(",", expected)}] Unity=[{string.Join(",", observed)}]");
                }
            }
            Debug.Log($"Checked {controllers} controllers, {states} states, {transitions} transitions.");
            Assert.That(controllers, Is.Positive, "No controller assets tested");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        static long Id(Object obj)
        {
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long id), Is.True, obj.name);
            return id;
        }
    }
}

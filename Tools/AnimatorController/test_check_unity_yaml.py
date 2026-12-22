import contextlib
import io
import tempfile
import unittest
from pathlib import Path

import yaml

import check_unity_yaml as audit


class UnityYamlTests(unittest.TestCase):
    def test_unity_headers_preserve_stripped_and_signed_ids(self):
        text = ("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
                "--- !u!1 &-45 stripped\nGameObject:\n  m_Name: On\n"
                "--- !u!4 &99\nTransform:\n  m_GameObject: {fileID: -45}\n")
        objects = audit.parse_asset(text)
        self.assertEqual(objects["-45"]["GameObject"]["m_Name"], "On")
        self.assertEqual(list(audit.local_refs(objects)), ["-45"])

    def test_misaligned_list_fails_at_original_line(self):
        text = ("--- !u!1102 &11\nAnimatorState:\n  m_Transitions:\n"
                "    - {fileID: 42}\n  - {fileID: 43}\n")
        with self.assertRaises(yaml.YAMLError) as caught:
            audit.parse_asset(text)
        self.assertEqual(caught.exception.problem_mark.line + 1, 5)

    def test_duplicate_field_or_id_fails(self):
        with self.assertRaisesRegex(ValueError, "duplicate key"):
            audit.parse_asset("--- !u!4 &3\nTransform:\n  m_Name: A\n  m_Name: B\n")
        with self.assertRaisesRegex(ValueError, "duplicate object ID"):
            audit.parse_asset("--- !u!4 &3\nTransform: {}\n" * 2)

    def test_external_reference_is_not_local(self):
        objects = {"1": {"AnimatorController": {"other": {"fileID": "5", "guid": "abc"}}}}
        audit.check_controller(objects)
        del objects["1"]["AnimatorController"]["other"]["guid"]
        with self.assertRaisesRegex(ValueError, "unknown local"):
            audit.check_controller(objects)

    def test_valid_yaml_with_detached_or_muted_release_fails(self):
        objects = {"1": {"AnimatorState": {"m_Name": "Tracking"}}}
        exits = []
        objects["2"] = {"AnimatorState": {"m_Name": "Lock", "m_Transitions": exits}}
        for key, parameter, mode, value in [
            ("3", "USSPS_RolloverHeadRelease", "1", "0"),
            ("4", "LocomotionType", "7", "32"),
            ("5", "USSPS_AutoLockHead", "2", "0"),
        ]:
            exits.append({"fileID": key})
            objects[key] = {"AnimatorStateTransition": {
                "m_DstState": {"fileID": "1"}, "m_Mute": "0",
                "m_HasExitTime": "0", "m_TransitionDuration": "0",
                "m_Conditions": [{"m_ConditionEvent": parameter,
                                  "m_ConditionMode": mode, "m_EventTreshold": value}],
            }}
        audit.check_head(objects)
        objects["4"]["AnimatorStateTransition"]["m_Mute"] = "1"
        with self.assertRaisesRegex(ValueError, "LocomotionType"):
            audit.check_head(objects)
        objects["4"]["AnimatorStateTransition"]["m_Mute"] = "0"
        exits.pop()
        with self.assertRaisesRegex(ValueError, "USSPS_AutoLockHead"):
            audit.check_head(objects)

    def test_meta_without_clip_does_not_supply_gesture_motion(self):
        objects = {"1": {"AnimatorStateMachine": {
            "m_Name": "USSPS_FingerGestureDisable_Init",
            "m_ChildStates": [{"m_State": {"fileID": "2"}}]}},
            "2": {"AnimatorState": {"m_Name": "Wait", "m_Motion": {"fileID": "7400000", "guid": "abc"}}}}
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "Wait.anim.meta").write_text("guid: abc\n", "utf-8")
            with self.assertRaisesRegex(ValueError, "absent from package: Wait"):
                audit.check_finger(objects, root)
            (root / "Wait.anim").touch()
            audit.check_finger(objects, root)

    def test_missing_or_empty_input_fails(self):
        with tempfile.TemporaryDirectory() as folder:
            for empty in (False, True):
                if empty:
                    (Path(folder) / "package.json").write_text("{}", "utf-8")
                with contextlib.redirect_stderr(io.StringIO()), self.assertRaises(SystemExit) as caught:
                    audit.main([folder])
                self.assertNotEqual(caught.exception.code, 0)


if __name__ == "__main__":
    unittest.main()

using System;
using System.Collections.Generic;
using UnityEngine;

namespace jp.unisakistudio.posingsystemeditor
{
    // In-memory metadata only. Keep this serialized type so older generated assets remain readable.
    // New catalogs use HideAndDontSave and are never written or assigned to an avatar.
    public sealed class PosingSystemPresetCatalog : ScriptableObject
    {
        public int schemaVersion;
        public string packageVersions;
        public int revision;
        public bool hideBundledPresets;
        public List<Entry> entries = new List<Entry>();

        [Serializable]
        public sealed class Entry
        {
            public string sourceGuid;
            public int sourceIndex;
            public string sourcePath;
            public string avatarName;
            public bool official;
            public string presetGuid;
            public long presetLocalId;
            public List<string> toolGuids = new List<string>();
            public List<string> toolNames = new List<string>();
            public List<string> prefabsHashes = new List<string>();
            public List<string> prefabsNames = new List<string>();

            public string Key => sourceGuid + ":" + sourceIndex;

            public bool MatchesTool(string guid, string name)
            {
                // A filename alone must not override two distinct known product GUIDs.
                if (!string.IsNullOrEmpty(guid) && toolGuids != null && toolGuids.Count > 0)
                    return toolGuids.Contains(guid);
                return !string.IsNullOrEmpty(name) && toolNames != null && toolNames.Contains(name);
            }
        }
    }
}

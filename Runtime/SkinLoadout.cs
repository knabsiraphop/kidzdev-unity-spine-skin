using System;
using System.Collections.Generic;
using UnityEngine;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Serializable category-to-skin-name map - the save-file-friendly staging state for a
    /// <see cref="Spine.SkinComposer"/>. Persistence is injected by the consumer (write/read this object
    /// through whatever save system they already have), matching the ecosystem's "never couple to a save
    /// system" rule.
    /// </summary>
    [Serializable]
    public sealed class SkinLoadout : ISerializationCallbackReceiver
    {
        [SerializeField] private List<string> categories = new List<string>();
        [SerializeField] private List<string> skinNames = new List<string>();

        private readonly Dictionary<string, string> entries = new Dictionary<string, string>(StringComparer.Ordinal);

        public IReadOnlyCollection<string> Categories => entries.Keys;

        public IEnumerable<(string Category, string SkinName)> Entries
        {
            get
            {
                foreach (KeyValuePair<string, string> kv in entries)
                    yield return (kv.Key, kv.Value);
            }
        }

        public void Set(string category, string skinName)
        {
            if (string.IsNullOrEmpty(category))
                throw new ArgumentException("category must not be null or empty", nameof(category));

            if (string.IsNullOrEmpty(skinName))
            {
                Clear(category);
                return;
            }

            entries[category] = skinName;
        }

        public void Clear(string category) => entries.Remove(category);

        public void ClearAll() => entries.Clear();

        public bool TryGet(string category, out string skinName) => entries.TryGetValue(category, out skinName);

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            categories.Clear();
            skinNames.Clear();

            foreach (KeyValuePair<string, string> kv in entries)
            {
                categories.Add(kv.Key);
                skinNames.Add(kv.Value);
            }
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            entries.Clear();

            int count = Math.Min(categories.Count, skinNames.Count);
            for (int i = 0; i < count; i++)
            {
                // Duplicate category entries: last one in the serialized lists wins.
                if (!string.IsNullOrEmpty(categories[i]))
                    entries[categories[i]] = skinNames[i];
            }
        }
    }
}

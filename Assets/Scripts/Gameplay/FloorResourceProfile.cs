using System;
using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    [CreateAssetMenu(menuName = "ODS 14/Floor Resources")]
    public sealed class FloorResourceProfile : ScriptableObject
    {
        [Serializable]
        private struct Slot
        {
            public string id;
            public ResourceAmount contents;
        }

        [SerializeField] private Slot[] slots = Array.Empty<Slot>();

        public IEnumerable<string> ResourceNames
        {
            get
            {
                foreach (var resource in Definitions)
                    yield return resource.DisplayName;
            }
        }

        internal IEnumerable<ResourceDefinition> Definitions
        {
            get
            {
                foreach (var slot in slots)
                    if (slot.contents.IsValid)
                        yield return slot.contents.Resource;
            }
        }

        public bool TryGetContents(string slotId, out ResourceAmount contents)
        {
            contents = default;
            if (string.IsNullOrWhiteSpace(slotId))
                return false;

            foreach (var slot in slots)
            {
                if (slot.id != slotId)
                    continue;

                contents = slot.contents;
                return contents.IsValid;
            }

            return false;
        }
    }
}

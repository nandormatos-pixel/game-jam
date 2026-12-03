using System;
using UnityEngine;

namespace ODS14.Gameplay
{
    [Serializable]
    public struct ResourceAmount
    {
        [SerializeField] private ResourceDefinition resource;
        [SerializeField, Min(1)] private int quantity;
        [SerializeField] private bool refined;

        public ResourceAmount(ResourceDefinition resource, int quantity, bool refined = false)
        {
            this.resource = resource;
            this.quantity = quantity;
            this.refined = refined;
        }

        public ResourceDefinition Resource => resource;
        public int Quantity => quantity;
        public bool IsRefined => refined;
        public string DisplayName => resource == null ? "" : resource.DisplayName +
            (refined ? " refinado" : resource.CanRefine ? " crudo" : "");
        public bool IsValid => resource != null && quantity > 0 && (!refined || resource.CanRefine);
        public long Impact => resource == null ? 0 : (long)quantity * resource.ImpactPerUnit;
        public long ExtractionImpact => resource == null ? 0 : (long)quantity * resource.ExtractionImpactPerUnit;
    }
}

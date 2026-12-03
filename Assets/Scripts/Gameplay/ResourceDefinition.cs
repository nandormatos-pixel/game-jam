using UnityEngine;

namespace ODS14.Gameplay
{
    [CreateAssetMenu(menuName = "ODS 14/Resource")]
    public sealed class ResourceDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Min(0)] private int impactPerUnit;
        [SerializeField, Min(0)] private int extractionImpactPerUnit;
        [SerializeField] private Color pickupColor = Color.white;
        [SerializeField, Min(.01f)] private float pickupScale = 1f;
        [SerializeField, Min(0f)] private float floatAmplitude;
        [SerializeField] private Texture2D pickupSheet;
        [SerializeField] private bool canRefine;
        [SerializeField] private Texture2D refinedSheet;

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public int ImpactPerUnit => Mathf.Max(0, impactPerUnit);
        public int ExtractionImpactPerUnit => Mathf.Max(0, extractionImpactPerUnit);
        public Color PickupColor => pickupColor;
        public float PickupScale => pickupScale;
        public float FloatAmplitude => floatAmplitude;
        internal Texture2D PickupSheet => pickupSheet;
        public bool CanRefine => canRefine;
        internal Texture2D RefinedSheet => refinedSheet;
    }
}

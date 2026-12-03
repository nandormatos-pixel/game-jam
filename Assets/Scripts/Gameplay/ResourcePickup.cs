using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class ResourcePickup : MonoBehaviour
    {
        [SerializeField] private ResourceAmount contents;
        private ResourceSpawnState spawnState;
        private ResourceSpawnKey spawnKey;
        private bool collected;
        private bool isDeposit;
        private Vector3 anchor;
        private Vector3 baseScale;
        private SpriteRenderer visual;
        private Sprite placeholder;
        private Sprite[] frames;
        private Sprite[] worldArtwork;
        private float collectAfter;

        internal bool IsWorldSalvage => worldArtwork != null;
        private bool needsNet;
        internal bool NeedsNet
        {
            get => needsNet;
            set
            {
                needsNet = value;
                if (value && GetComponent<TrashSmoke>() == null)
                    gameObject.AddComponent<TrashSmoke>();
            }
        }
        internal event System.Action Collected;

        private void Awake()
        {
            anchor = transform.localPosition;
            baseScale = transform.localScale;
            visual = GetComponent<SpriteRenderer>();
            placeholder = visual.sprite;
            GetComponent<CircleCollider2D>().isTrigger = true;
        }

        private void OnEnable() => UpdateAppearance();

        internal void Bind(ResourceAmount amount, ResourceSpawnState state, ResourceSpawnKey key, bool deposit = false)
        {
            contents = amount;
            spawnState = state;
            spawnKey = key;
            isDeposit = deposit;
            if (isActiveAndEnabled)
                UpdateAppearance();
        }

        private void UpdateAppearance()
        {
            if (!contents.IsValid)
                return;

            var resource = contents.Resource;
            ApplyFrames(GatheringArt.Material(contents.IsRefined ? resource.RefinedSheet : resource.PickupSheet));
            Vector3 scale = baseScale;
            scale.x *= resource.PickupScale;
            scale.y *= resource.PickupScale;
            if (worldArtwork != null)
            {
                scale.x *= .5f;
                scale.y *= .5f;
            }
            transform.localScale = scale;
        }

        internal void SetWorldArtwork(Sprite[] artwork)
        {
            worldArtwork = artwork;
            UpdateAppearance();
        }

        private void ApplyFrames(Sprite[] sprites)
        {
            frames = worldArtwork ?? sprites;
            visual.sprite = frames.Length == 0 ? placeholder : frames[0];
            visual.color = visual.sprite == placeholder ? contents.Resource.PickupColor : Color.white;
        }

        internal void DelayCollection(float seconds) => collectAfter = Time.time + seconds;

        private void Update()
        {
            if (frames != null && frames.Length > 0)
                visual.sprite = frames[(int)(Time.time * 6f) % frames.Length];
        }

        private void FixedUpdate()
        {
            if (!collected && contents.IsValid && contents.Resource.FloatAmplitude > 0f)
            {
                float offset = Mathf.Sin(Time.fixedTime * 2.5f) * contents.Resource.FloatAmplitude;
                transform.localPosition = anchor + Vector3.up * offset;
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => CollectByContact(other);

        private void OnTriggerStay2D(Collider2D other)
        {
            if (collectAfter > 0f)
                CollectByContact(other);
        }

        private void CollectByContact(Collider2D other)
        {
            if (NeedsNet || collected || Time.time < collectAfter)
                return;

            var inventory = other.GetComponentInParent<ResourceInventory>();
            TryCollect(inventory);
        }

        internal bool TryCollect(ResourceInventory inventory)
        {
            if (collected || Time.time < collectAfter || inventory == null ||
                !inventory.TryGetComponent<PlayerHealth>(out var health) || !health.IsAlive)
                return false;

            bool added = spawnState == null
                ? inventory.TryAdd(contents)
                : spawnState.TryCollect(spawnKey, inventory, contents);
            if (!added)
                return false;

            collected = true;
            if (isDeposit && contents.ExtractionImpact > 0)
                inventory.NotifyExtraction(contents);
            Collected?.Invoke();
            Destroy(gameObject);
            return true;
        }
    }
}

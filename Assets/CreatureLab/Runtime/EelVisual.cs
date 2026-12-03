using UnityEngine;

namespace Abyss.CreatureLab
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [DisallowMultipleComponent]
    public sealed class EelVisual : MonoBehaviour
    {
        [SerializeField] private EelProfile profile;
        [SerializeField] private bool showSpine;

        private readonly EelOrientation orientation = new();
        private readonly EelSpine spine = new();
        private readonly EelMesh geometry = new();
        private readonly CreatureAppendages appendages = new();
        private CreaturePixelation pixelation;
        private Mesh mesh;
        private Vector2 lastPosition;
        private Vector2 velocity;
        private Vector2 lookDirection;
        private float displayScale = 1f;

        public EelProfile Profile => profile;

        // The caller owns the profile instance and its lifetime.
        public void SetRuntimeProfile(EelProfile instance)
        {
            profile = instance;
            ResetPose();
        }
        // A zero vector returns orientation control to measured movement.
        public void SetLookDirection(Vector2 direction) => lookDirection = direction;

        public void SetDisplayScale(float scale) => displayScale = Mathf.Max(.01f, scale);

        public int Facing => orientation.Facing;
        public Vector2 Dorsal => orientation.Up;
        private bool HasTentacles => profile && profile.species == CreatureSpecies.Jellyfish && appendages.Count > 0;
        private int TentaclePoints => appendages.Points(0).Length;
        public int SpinePointCount => HasTentacles ? 1 + appendages.Count * TentaclePoints : spine.Points?.Length ?? 0;
        public Vector2 GetSpinePoint(int index)
        {
            if (!HasTentacles || index == 0) return spine.Points[index];
            index--;
            return appendages.Points(index / TentaclePoints)[index % TentaclePoints];
        }

        private void OnEnable()
        {
            pixelation = GetComponent<CreaturePixelation>();
            mesh = new Mesh { name = "Creature (procedural)", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            ResetPose();
        }

        // Call after an intentional teleport. Ordinary motion preserves the chain's history.
        public void ResetPose()
        {
            if (!profile || !mesh) return;
            lastPosition = transform.position;
            velocity = Vector2.zero;
            spine.Reset(lastPosition, -orientation.LocalForward, profile);
            UpdateAppendages(0f);
            Present();
        }

        private void LateUpdate()
        {
            if (!profile || !mesh) return;
            float elapsed = Time.deltaTime;
            if (elapsed <= 0f) return;

            float dt = Mathf.Min(elapsed, .067f);
            Vector2 position = transform.position;
            Vector2 delta = position - lastPosition;
            if (delta.sqrMagnitude > Mathf.Max(4f, profile.length * profile.length))
            {
                ResetPose();
                return;
            }

            Vector2 measured = delta / elapsed;
            velocity = Vector2.Lerp(velocity, measured, 1f - Mathf.Exp(-22f * dt));
            lastPosition = position;
            if (profile.species != CreatureSpecies.Jellyfish && lookDirection.sqrMagnitude > .0001f)
                orientation.LookTowards(lookDirection, dt, profile);
            else
                orientation.Update(velocity, dt, profile);
            spine.Step(position, velocity, -orientation.LocalForward, profile, dt);
            UpdateAppendages(dt);
            Present();
        }

        private void UpdateAppendages(float dt)
        {
            if (profile.species == CreatureSpecies.Jellyfish)
                appendages.Step(transform.position, velocity, spine, profile, dt);
        }

        private void Present()
        {
            geometry.Draw(mesh, transform, spine, orientation, profile, appendages, displayScale);
            if (pixelation) pixelation.Present(mesh);
        }

        private void OnDisable()
        {
            if (!mesh) return;
            if (pixelation) pixelation.Restore();
            GetComponent<MeshFilter>().sharedMesh = null;
            Destroy(mesh);
            mesh = null;
        }

        private void OnDrawGizmos()
        {
            if (!showSpine || SpinePointCount == 0) return;
            float z = transform.position.z - .05f;
            Vector3 AtDepth(Vector2 position) => new(position.x, position.y, z);
            Gizmos.color = new Color(.92f,.63f,.28f);
            for (int i = 0; i < SpinePointCount; i++)
            {
                Vector3 point = AtDepth(GetSpinePoint(i));
                Gizmos.DrawSphere(point,.026f);
                if (i > 0 && (!HasTentacles || (i-1) % TentaclePoints != 0))
                    Gizmos.DrawLine(AtDepth(GetSpinePoint(i-1)),point);
            }
            Vector3 head = AtDepth(GetSpinePoint(0));
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(head, Dorsal*.52f);
        }
    }
}



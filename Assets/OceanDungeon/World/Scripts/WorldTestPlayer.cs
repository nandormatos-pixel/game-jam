using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace OceanDungeon.World
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class WorldTestPlayer : MonoBehaviour
    {
        [SerializeField] private float speed = 5f;
        private Rigidbody2D body;
        private Vector2 movement;
        private void Awake() { body = GetComponent<Rigidbody2D>(); }
        private void Update()
        {
            movement = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                movement.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                movement.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            movement.x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            movement.y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
#endif
            movement = Vector2.ClampMagnitude(movement,1);
        }
        private void FixedUpdate()
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = movement*speed;
#else
            body.velocity = movement*speed;
#endif
        }
    }
}

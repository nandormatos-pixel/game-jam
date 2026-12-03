using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.CreatureLab
{
    // Used only in CreatureLab.unity. The prefab itself has no input or tracking.
    [RequireComponent(typeof(Camera))]
    public sealed class EelLabDrive : MonoBehaviour
    {
        [SerializeField] private EelVisual eel;
        [SerializeField] private bool automatic = true;
        [SerializeField, Min(.1f)] private float speed = 3.7f;
        [SerializeField, Min(.1f)] private float acceleration = 16f;
        [SerializeField, Min(.1f)] private float brake = 10f;
        private Vector2 velocity;
        private float demoTime;
        private Camera labCamera;
        private float baseCameraSize;

        private static readonly Vector2[] Directions =
        {
            Vector2.right, Vector2.up, new(-1f, 1f), Vector2.left, Vector2.right,
            Vector2.zero, new(1f,-1f), Vector2.down, new(-1f,-1f), Vector2.zero,
        };
        private static readonly float[] Duration = { 1.4f,.8f,.8f,1.25f,1.65f,.85f,.8f,.8f,1.3f,.9f };

        private void Awake()
        {
            labCamera = GetComponent<Camera>();
            baseCameraSize = labCamera.orthographicSize;
        }

        private void Update()
        {
            if (!eel) return;
            var keys = Keyboard.current;
            if (keys != null && keys.spaceKey.wasPressedThisFrame)
            {
                automatic = !automatic;
                if (automatic) demoTime = 0f;
            }

            Vector2 manual = keys == null ? Vector2.zero : ReadDirection(keys);
            if (manual != Vector2.zero) automatic = false;
            Vector2 input = automatic ? DemoDirection(Time.deltaTime) : manual;
            float response = input == Vector2.zero ? brake : acceleration;
            velocity = Vector2.MoveTowards(velocity, input.normalized * speed, response * Time.deltaTime);
            eel.transform.position += (Vector3)(velocity * Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!eel) return;
            Vector2 min = (Vector2)eel.transform.position - Vector2.one*.67f;
            Vector2 max = (Vector2)eel.transform.position + Vector2.one*.67f;
            for (int i = 0; i < eel.SpinePointCount; i++)
            {
                Vector2 point = eel.GetSpinePoint(i);
                min = Vector2.Min(min,point);
                max = Vector2.Max(max,point);
            }
            Vector2 center = (min+max)*.5f;
            float aspect = Mathf.Max(.6f,labCamera.aspect);
            float frameSize = Mathf.Max((max.y-min.y)*.5f, (max.x-min.x)*.5f/aspect) + .5f;
            float blend = 1f-Mathf.Exp(-8f*Time.deltaTime);
            labCamera.orthographicSize = Mathf.Max(frameSize,Mathf.Lerp(labCamera.orthographicSize,baseCameraSize,blend));
            Vector3 current = transform.position;
            Vector2 framed = Vector2.Lerp(current,center,blend);
            Vector2 room = new(labCamera.orthographicSize*aspect-.38f,labCamera.orthographicSize-.38f);
            transform.position = new Vector3(Mathf.Clamp(framed.x,max.x-room.x,min.x+room.x),
                Mathf.Clamp(framed.y,max.y-room.y,min.y+room.y),current.z);
        }

        private Vector2 DemoDirection(float dt)
        {
            demoTime += dt;
            float progress = demoTime;
            for (int i = 0; i < Duration.Length; i++)
            {
                if (progress < Duration[i]) return Directions[i];
                progress -= Duration[i];
            }
            demoTime = progress;
            return Directions[0];
        }

        private static Vector2 ReadDirection(Keyboard keys)
        {
            float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
            return new Vector2(Axis(keys.dKey.isPressed || keys.rightArrowKey.isPressed,
                keys.aKey.isPressed || keys.leftArrowKey.isPressed),
                Axis(keys.wKey.isPressed || keys.upArrowKey.isPressed,
                    keys.sKey.isPressed || keys.downArrowKey.isPressed));
        }
    }
}

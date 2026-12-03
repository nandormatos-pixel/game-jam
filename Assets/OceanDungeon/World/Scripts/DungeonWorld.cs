using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OceanDungeon.World
{
    public interface IFloorTransitionGate
    {
        bool TryDelayDescent(FloorContext current, Action continueDescent);
    }

    internal interface IRoomTransition
    {
        IEnumerator Play(Vector2Int direction, int floor, Action enter);
    }

    [DisallowMultipleComponent]
    public sealed class DungeonWorld : MonoBehaviour
    {
        [Header("Generation")]
        [SerializeField, Range(2,30)] private int roomsPerFloor = 6;
        [SerializeField, Min(1)] private int totalFloors = 3;
        [SerializeField] private bool randomSeed = true;
        [SerializeField] private int seed = 14014;
        [SerializeField] private Vector2 roomSize = new Vector2(16,9);
        [Header("Integration")]
        [SerializeField] private Rigidbody2D player;
        [SerializeField] private Camera roomCamera;
        [SerializeField] private MonoBehaviour rulesProvider;
        [SerializeField] private GameObject decorationPrefab;
        [SerializeField] private bool createTestPlayer = true;
        public FloorLayout Layout { get; private set; }
        public FloorContext Context { get; private set; }
        public RoomView CurrentRoom { get; private set; }
        public Rigidbody2D Player => player;
        public bool Finished { get; private set; }
        public int TotalFloors => totalFloors;
        public int RunSeed { get; private set; }
        // Subscribe in Awake/OnEnable. First entry = instantiate gameplay content once.
        public event Action<FloorContext> FloorStarted;
        public event Action<RoomView, bool> RoomEntered;
        public event Action<RoomView> RoomExited;
        public event Action<FloorContext> FloorCompleted;
        public event Action<FloorContext> RunCompleted;
        private readonly Dictionary<Vector2Int, RoomView> views = new Dictionary<Vector2Int, RoomView>();
        private GameObject floorRoot;
        private Texture2D texture;
        private Sprite sprite;
        private IFloorRules rules;
        private System.Random rng;
        private bool queued, busy;
        private RoomView source;
        private Vector2Int direction;
        private bool descend;
        internal IRoomTransition RoomTransition { get; set; }

        private void Start()
        {
            if (rulesProvider != null)
            {
                rules = rulesProvider as IFloorRules;
                if (rules == null) { Debug.LogError("Rules Provider must implement IFloorRules.", this); enabled = false; return; }
            }
            roomSize = new Vector2(Mathf.Max(6,roomSize.x), Mathf.Max(6,roomSize.y));
            totalFloors = Mathf.Max(1,totalFloors);
            RunSeed = randomSeed ? Guid.NewGuid().GetHashCode() : seed;
            rng = new System.Random(RunSeed);
            texture = new Texture2D(1,1,TextureFormat.RGBA32,false); texture.SetPixel(0,0,Color.white); texture.Apply();
            sprite = Sprite.Create(texture,new Rect(0,0,1,1),new Vector2(.5f,.5f),1f);
            if (player == null && createTestPlayer) CreatePlaceholderPlayer();
            if (player == null) { Debug.LogError("Assign the player's Rigidbody2D to DungeonWorld.",this); enabled = false; return; }
            if (roomCamera == null) roomCamera = Camera.main;
            if (roomCamera == null) roomCamera = new GameObject("World Camera").AddComponent<Camera>();
            roomCamera.orthographic = true;
            roomCamera.clearFlags = CameraClearFlags.SolidColor;
            roomCamera.backgroundColor = new Color(.035f,.075f,.11f);
            var first = rules != null ? rules.CreateFirstFloor() : DefaultFloorRules.ForFloor(1);
            if (!ValidContext(first,1)) { enabled = false; return; }
            BuildFloor(first);
        }
        private bool ValidContext(FloorContext value, int expected)
        {
            if (value != null && value.Floor == expected) return true;
            Debug.LogError("Rules Provider must return a FloorContext for floor " + expected,this); return false;
        }
        private void BuildFloor(FloorContext next)
        {
            busy = true; queued = false;
            if (floorRoot != null) { floorRoot.SetActive(false); Destroy(floorRoot); }
            CurrentRoom = null; views.Clear(); Context = next;
            Layout = DungeonGenerator.Generate(roomsPerFloor,rng.Next());
            floorRoot = new GameObject("Floor " + next.Floor);
            // Keep a real world-space location for each room; only the active room simulates.
            foreach (var pair in Layout.Rooms)
            {
                var go = new GameObject("Room " + pair.Key + " " + pair.Value.Kind);
                go.transform.SetParent(floorRoot.transform,false);
                go.transform.position = new Vector3(pair.Key.x*(roomSize.x+3),pair.Key.y*(roomSize.y+3),0);
                go.SetActive(false);
                var view = go.AddComponent<RoomView>();
                view.Build(this,pair.Value,Layout,roomSize,sprite,decorationPrefab);
                views.Add(pair.Key,view);
            }
            FloorStarted?.Invoke(Context);
            Enter(views[Layout.Start],Vector2Int.zero);
            busy = false;
        }
        private void Enter(RoomView next, Vector2Int fromDirection)
        {
            if (CurrentRoom != null) { RoomExited?.Invoke(CurrentRoom); CurrentRoom.gameObject.SetActive(false); }
            CurrentRoom = next;
            bool first = !next.Data.Visited;
            next.Data.Visited = true;
            next.gameObject.SetActive(true);
            var pos = next.EntryPosition(fromDirection);
            // Move the same player instance, keeping health, resources and upgrades.
            player.position = pos;
            player.transform.position = new Vector3(pos.x,pos.y,player.transform.position.z);
#if UNITY_6000_0_OR_NEWER
            player.linearVelocity = Vector2.zero;
#else
            player.velocity = Vector2.zero;
#endif
            player.angularVelocity = 0;
            Physics2D.SyncTransforms();
            FrameCamera();
            RoomEntered?.Invoke(next,first);
        }
        private void FrameCamera()
        {
            if (CurrentRoom == null || roomCamera == null) return;
            var p = CurrentRoom.transform.position;
            roomCamera.transform.SetPositionAndRotation(new Vector3(p.x,p.y,-10),Quaternion.identity);
            roomCamera.orthographicSize = Mathf.Max((roomSize.y+1.1f)/2,(roomSize.x+1.1f)/(2*Mathf.Max(.1f,roomCamera.aspect)));
        }
        internal Rigidbody2D SecondPlayer { get; set; }
        public bool IsPlayer(Collider2D other) => other.attachedRigidbody != null &&
            (other.attachedRigidbody == player || other.attachedRigidbody == SecondPlayer);
        internal void QueueTransition(RoomView room, Vector2Int move, bool isExit)
        {
            if (busy || queued || Finished || room != CurrentRoom || room.Data.Locked) return;
            source = room; direction = move; descend = isExit; queued = true;
        }
        private void LateUpdate()
        {
            if (queued)
            {
                queued = false;
                if (!busy && !Finished && source == CurrentRoom && !source.Data.Locked)
                {
                    if (descend && source.Data.Kind == RoomKind.Exit) AdvanceFloor();
                    else if (!descend && views.TryGetValue(source.Data.Grid+direction,out var next))
                        StartCoroutine(CrossDoor(next, direction));
                }
            }
            FrameCamera();
        }
        private IEnumerator CrossDoor(RoomView next, Vector2Int move)
        {
            busy = true;
            try
            {
                if (RoomTransition == null)
                    Enter(next, move);
                else
                    yield return RoomTransition.Play(move, Context.Floor, () => Enter(next, move));
            }
            finally { busy = false; }
        }
        private void AdvanceFloor()
        {
            busy = true;
            if (Context.Floor >= totalFloors)
            {
                FloorCompleted?.Invoke(Context); Finished = true; RunCompleted?.Invoke(Context); busy = false; return;
            }
            var previous = Context;
            if (rules is IFloorTransitionGate gate && gate.TryDelayDescent(previous, () => CompleteDescent(previous)))
                return;
            CompleteDescent(previous);
        }
        private void CompleteDescent(FloorContext previous)
        {
            if (this == null || !busy || Context != previous) return;
            FloorCompleted?.Invoke(Context);
            var next = rules != null ? rules.CreateNextFloor(Context) : DefaultFloorRules.ForFloor(Context.Floor+1);
            if (!ValidContext(next,Context.Floor+1)) { Finished = true; busy = false; return; }
            RoomExited?.Invoke(CurrentRoom);
            BuildFloor(next);
        }
        private void CreatePlaceholderPlayer()
        {
            var go = new GameObject("World Test Player");
            go.transform.localScale = new Vector3(.65f,.65f,1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.color = new Color(1,.79f,.27f); sr.sortingOrder = 10;
            go.AddComponent<BoxCollider2D>();
            player = go.AddComponent<Rigidbody2D>(); player.gravityScale = 0; player.freezeRotation = true;
            player.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            go.AddComponent<WorldTestPlayer>();
        }
        private void OnDestroy()
        {
            if (floorRoot != null) Destroy(floorRoot);
            if (sprite != null) Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
namespace OceanDungeon.World
{
    [RequireComponent(typeof(DungeonWorld))]
    [DisallowMultipleComponent]
    public sealed class RoomHazardSpawner : MonoBehaviour
    {
        [SerializeField, Range(0,6)] private int hazardsPerRoom=2;
        [SerializeField] private bool spawnInResourceRooms=true;
        [SerializeField] private bool spawnInExit=false;
        [SerializeField] private bool spawnFishingNets=true;
        [SerializeField] private bool spawnHydrothermalVents=true;
        [SerializeField] private bool scaleWithFloorImpact=true;
        [SerializeField] private bool attachTargetIfMissing=true;
        [SerializeField] private bool showDebugHealth=true;
        [Header("Depth progression (first eligible floor)")]
        [SerializeField, Min(1)] private int currentFromFloor=1;
        [SerializeField, Min(1)] private int mineFromFloor=2;
        [SerializeField, Min(1)] private int netFromFloor=2;
        [SerializeField, Min(1)] private int ventFromFloor=3;
        [SerializeField, Min(1)] private int toxicFromFloor=3;
        [SerializeField, Range(0,2)] private int extraPerDepth=1;
        [SerializeField] private bool prioritizeNewHazards=true;
        [Header("Optional prefabs; empty uses generated placeholders")]
        [SerializeField] private NavalMine minePrefab;
        [SerializeField] private WaterCurrent currentPrefab;
        [SerializeField] private HydrothermalVent ventPrefab;
        [SerializeField] private FishingNet netPrefab;
        [SerializeField] private ToxicLeak toxicPrefab;
        private DungeonWorld world;
        private HazardTarget playerTarget;
        private enum Kind { Mine, Current, Vent, Net, Toxic }
        private void Awake() { world=GetComponent<DungeonWorld>(); }
        private void OnEnable() { if(world==null)world=GetComponent<DungeonWorld>();world.RoomEntered+=OnRoomEntered; }
        private void OnDisable() { if(world!=null)world.RoomEntered-=OnRoomEntered; }
        private void OnRoomEntered(RoomView room,bool firstVisit)
        {
            if(playerTarget==null && world.Player!=null)
            {
                playerTarget=world.Player.GetComponent<HazardTarget>();
                if(playerTarget==null && attachTargetIfMissing)
                {
                    playerTarget=world.Player.gameObject.AddComponent<HazardTarget>();
                    
                }
                if(playerTarget!=null) playerTarget.ConfigureForWorldPlayer();
            }
            if(!firstVisit || room.Data.Kind==RoomKind.Start || (!spawnInExit&&room.Data.Kind==RoomKind.Exit) || (!spawnInResourceRooms&&room.Data.Kind==RoomKind.Resource))return;
            // Stable for this run, floor and grid coordinate; does not consume Unity Random.
            int seed=unchecked(world.RunSeed*397 ^ world.Context.Floor*73856093 ^ room.Data.Grid.x*19349663 ^ room.Data.Grid.y*83492791);
            var rng=new System.Random(seed);
            int floor=world.Context.Floor;
            var available=new List<Kind>();
            var introduced=new List<Kind>();
            foreach(Kind kind in System.Enum.GetValues(typeof(Kind)))
            {
                if ((kind == Kind.Net && !spawnFishingNets) || (kind == Kind.Vent && !spawnHydrothermalVents))
                    continue;
                int unlock=UnlockFloor(kind);
                if(floor>=unlock) available.Add(kind);
                if(floor==unlock) introduced.Add(kind);
            }
            if(available.Count==0 || hazardsPerRoom==0)return;
            int count=Mathf.Clamp(hazardsPerRoom+Mathf.Min(2,(floor-1)*extraPerDepth)+(scaleWithFloorImpact?Mathf.Clamp(world.Context.Impact/25,0,2):0),0,6);
            var occupied=new List<Vector2>();
            var radii=new List<float>();
            var reserved=new List<Vector2>{Vector2.zero,new Vector2(0,room.Size.y*.2f)};
            foreach(var t in room.EnemySpawnPoints) reserved.Add(room.transform.InverseTransformPoint(t.position));
            foreach(var t in room.ResourceSpawnPoints) reserved.Add(room.transform.InverseTransformPoint(t.position));
            reserved.Add(new Vector2(room.Size.x*.5f-1.5f,0));reserved.Add(new Vector2(-room.Size.x*.5f+1.5f,0));
            reserved.Add(new Vector2(0,room.Size.y*.5f-1.5f));reserved.Add(new Vector2(0,-room.Size.y*.5f+1.5f));
            var root=new GameObject("Hazards").transform;root.SetParent(room.Content,false);
            for(int i=0;i<count;i++)
            {
                // Prefer a newly unlocked hazard for the first successful placement.
                // Fall back only to hazards eligible at this depth, never later floors.
                var candidates=new List<Kind>(available);
                Shuffle(candidates,rng);
                if(prioritizeNewHazards && occupied.Count==0 && introduced.Count>0)
                {
                    var first=new List<Kind>(introduced); Shuffle(first,rng);
                    foreach(var item in first) candidates.Remove(item);
                    candidates.InsertRange(0,first);
                }
                foreach(var kind in candidates)
                {
                    // Conservative circular bounds include rotation and default mine blast.
                    float radius=Radius(kind);
                    float xLimit=room.Size.x*.5f-radius-.35f, yLimit=room.Size.y*.5f-radius-.35f;
                    if(xLimit<=0 || yLimit<=0)continue;
                    bool placed=false;
                    for(int attempt=0;attempt<90;attempt++)
                    {
                        var p=new Vector2((float)(rng.NextDouble()*2-1)*xLimit,(float)(rng.NextDouble()*2-1)*yLimit);
                        bool valid=true;
                        foreach(var safe in reserved) if(Vector2.Distance(p,safe)<radius+.40f){valid=false;break;}
                        if(!valid)continue;
                        for(int j=0;j<occupied.Count;j++) if(Vector2.Distance(p,occupied[j])<radius+radii[j]+.2f){valid=false;break;}
                        if(!valid)continue;
                        Create(kind,root,p,rng);occupied.Add(p);radii.Add(radius);placed=true;break;
                    }
                    if(placed)break;
                }
            }
        }
        private int UnlockFloor(Kind kind)
        {
            switch(kind)
            {
                case Kind.Current:return Mathf.Max(1,currentFromFloor);
                case Kind.Mine:return Mathf.Max(1,mineFromFloor);
                case Kind.Net:return Mathf.Max(1,netFromFloor);
                case Kind.Vent:return Mathf.Max(1,ventFromFloor);
                default:return Mathf.Max(1,toxicFromFloor);
            }
        }
        private static void Shuffle<T>(List<T> items,System.Random rng)
        {
            for(int i=items.Count-1;i>0;i--)
            { int j=rng.Next(i+1); T tmp=items[i];items[i]=items[j];items[j]=tmp; }
        }
        private float Radius(Kind kind)
        {
            HazardArea prefab=null;
            switch(kind){case Kind.Mine:prefab=minePrefab;break;case Kind.Current:prefab=currentPrefab;break;case Kind.Vent:prefab=ventPrefab;break;case Kind.Net:prefab=netPrefab;break;case Kind.Toxic:prefab=toxicPrefab;break;}
            if(prefab!=null){var s=prefab.Size;var scale=prefab.transform.localScale;return Mathf.Max(prefab is NavalMine mine?Mathf.Max(mine.BlastRadius,mine.ActivationRadius):0,Vector2.Scale(s,new Vector2(Mathf.Abs(scale.x),Mathf.Abs(scale.y))).magnitude*.5f);}
            return kind==Kind.Mine?1.5f:kind==Kind.Current?1.55f:1.07f;
        }
        private void Create(Kind kind,Transform root,Vector2 p,System.Random rng)
        {
            HazardArea area;
            var angle=kind==Kind.Current?rng.Next(4)*90f:0f;
            var rotation=Quaternion.Euler(0,0,angle);
            switch(kind)
            {
                case Kind.Mine:
                    if(minePrefab!=null)area=Instantiate(minePrefab,root);
                    else {var m=New<NavalMine>(root);m.ConfigureSize(new Vector2(.9f,.9f));area=m;}
                    break;
                case Kind.Current:
                    if(currentPrefab!=null)area=Instantiate(currentPrefab,root);
                    else {var c=New<WaterCurrent>(root);c.ConfigureSize(new Vector2(2.8f,1.2f));area=c;}
                    break;
                case Kind.Vent:area=ventPrefab!=null?Instantiate(ventPrefab,root):New<HydrothermalVent>(root);break;
                case Kind.Net:area=netPrefab!=null?Instantiate(netPrefab,root):New<FishingNet>(root);break;
                default:area=toxicPrefab!=null?Instantiate(toxicPrefab,root):New<ToxicLeak>(root);break;
            }
            area.transform.localPosition=p;area.transform.localRotation=rotation;
        }
        private static T New<T>(Transform parent) where T:HazardArea
        { var go=new GameObject(typeof(T).Name);go.transform.SetParent(parent,false);return go.AddComponent<T>(); }
        private void OnGUI()
        {
            if(!showDebugHealth||playerTarget==null||!playerTarget.UsesDebugHealth)return;
            GUI.Box(new Rect(10,Screen.height-58,225,30),"Hazard test HP: "+Mathf.CeilToInt(playerTarget.DebugHealth)+" / "+Mathf.CeilToInt(playerTarget.DebugMaxHealth));
        }
    }
}

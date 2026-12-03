using System.Collections.Generic;
using UnityEngine;
namespace OceanDungeon.World
{
    public sealed class WorldLayoutCheck : MonoBehaviour
    {
        [ContextMenu("Validate 5800 generated layouts")]
        private void ValidateLayouts()
        {
            int checkedCount=0;
            for(int n=2;n<=30;n++) for(int seed=0;seed<200;seed++)
            {
                var layout=DungeonGenerator.Generate(n,seed);
                if(layout.Rooms.Count!=n || layout.Exit==layout.Start) { Debug.LogError("Invalid layout count or exit"); return; }
                var q=new Queue<Vector2Int>(); var distance=new Dictionary<Vector2Int,int>{{layout.Start,0}}; q.Enqueue(layout.Start); int max=0;
                while(q.Count>0)
                {
                    var p=q.Dequeue(); foreach(var d in DungeonGenerator.Directions)
                    {
                        var next=p+d; if(!layout.HasRoom(next)||distance.ContainsKey(next))continue;
                        distance[next]=distance[p]+1; max=Mathf.Max(max,distance[next]); q.Enqueue(next);
                    }
                }
                if(distance.Count!=n||distance[layout.Exit]!=max||layout.Rooms[layout.Exit].Kind!=RoomKind.Exit) { Debug.LogError($"Invalid seed {seed} count {n}"); return; }
                checkedCount++;
            }
            Debug.Log($"Validated {checkedCount} layouts: connectivity, room count, farthest exit.");
        }
    }
}

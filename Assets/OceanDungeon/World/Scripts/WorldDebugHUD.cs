using UnityEngine;
namespace OceanDungeon.World
{
    [RequireComponent(typeof(DungeonWorld))]
    public sealed class WorldDebugHUD : MonoBehaviour
    {
        [SerializeField] private bool revealAll = true;
        private DungeonWorld world;
        private void Awake() { world = GetComponent<DungeonWorld>(); }
        private void OnGUI()
        {
            if (world.Context == null || world.Layout == null || world.CurrentRoom == null) return;
            var context = world.Context;
            GUI.Box(new Rect(8,8,310,132),"");
            GUI.Label(new Rect(16,12,300,22),$"Piso {context.Floor}/{world.TotalFloors} | Semilla {world.RunSeed}");
            GUI.Label(new Rect(16,33,300,22),$"Cuarto {world.CurrentRoom.Data.Grid} - {world.CurrentRoom.Data.Kind}");
            GUI.Label(new Rect(16,54,300,22),"Recursos: "+string.Join(", ", context.ResourceTypes));
            GUI.Label(new Rect(16,75,300,22),$"Impacto {context.Impact} | Enemigos extra {context.ExtraEnemies}");
            GUI.Label(new Rect(16,96,300,22),"Debuff: "+context.Debuff);
            var test = GetComponent<WorldTestRules>();
            if(test != null) GUI.Label(new Rect(16,117,300,22),"Pendiente: "+test.PendingImpact+" | K +20 / L -10");
            int minX=0,maxX=0,minY=0,maxY=0;
            foreach(var p in world.Layout.Rooms.Keys) { minX=Mathf.Min(minX,p.x); maxX=Mathf.Max(maxX,p.x); minY=Mathf.Min(minY,p.y); maxY=Mathf.Max(maxY,p.y); }
            float cell=Mathf.Min(24f, 170f/(maxX-minX+1), 130f/(maxY-minY+1));
            float left=Screen.width-190, top=12;
            GUI.Box(new Rect(left-5,top-5,185,145),"");
            foreach(var pair in world.Layout.Rooms)
            {
                var data=pair.Value; if (!revealAll&&!data.Visited) continue;
                float x=left+(pair.Key.x-minX)*cell, y=top+(maxY-pair.Key.y)*cell;
                foreach(var d in new[]{Vector2Int.up,Vector2Int.right})
                {
                    if (!world.Layout.Rooms.TryGetValue(pair.Key+d,out var neighbor)||(!revealAll&&!neighbor.Visited)) continue;
                    Paint(d.x!=0?new Rect(x+cell*.5f,y+cell*.42f,cell,cell*.16f):new Rect(x+cell*.42f,y-cell*.5f,cell*.16f,cell),new Color(.4f,.6f,.66f));
                }
            }
            foreach(var pair in world.Layout.Rooms)
            {
                var data=pair.Value; if (!revealAll&&!data.Visited) continue;
                float x=left+(pair.Key.x-minX)*cell, y=top+(maxY-pair.Key.y)*cell;
                var color=data==world.CurrentRoom.Data?Color.yellow:data.Kind==RoomKind.Exit?new Color(.95f,.5f,.2f):data.Kind==RoomKind.Start?new Color(.25f,.8f,.6f):data.Kind==RoomKind.Resource?new Color(.75f,.55f,.9f):data.Visited?new Color(.3f,.65f,.8f):new Color(.25f,.35f,.4f);
                Paint(new Rect(x+cell*.13f,y+cell*.13f,cell*.74f,cell*.74f),color);
            }
            GUI.Label(new Rect(10,Screen.height-28,Screen.width-20,24), world.Finished?"Expedicion terminada | Deten Play para reiniciar":"WASD / flechas | Verde: puerta | Naranja: descender");
        }
        private static void Paint(Rect rect, Color color) { Color old=GUI.color; GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=old; }
    }
}

using UnityEngine;

namespace Abyss.CreatureLab
{
    internal sealed partial class EelMesh
    {
        private static readonly Vector2[] FishBody =
        {
            new(-1.12f,.06f), new(-.85f,.58f), new(-.46f,.94f), new(.08f,1f),
            new(.49f,.8f), new(.77f,.52f), new(.96f,.15f), new(.88f,-.08f),
            new(.7f,-.46f), new(.43f,-.78f), new(-.04f,-.88f), new(-.52f,-.68f), new(-.94f,-.29f),
        };
        private static readonly Vector2[] FishFin =
        {
            new(-.65f,.61f), new(-.4f,1.05f), new(-.22f,1.75f), new(.04f,1.38f), new(.28f,.65f),
        };
        private static readonly Vector2[] Bell =
        {
            new(-1f,-.39f), new(-.94f,.13f), new(-.8f,.51f), new(-.55f,.83f), new(-.27f,.98f),
            new(0f,1.05f), new(.27f,.98f), new(.55f,.83f), new(.8f,.51f), new(.94f,.13f),
            new(1f,-.39f), new(.85f,-.57f), new(.64f,-.61f), new(.45f,-.51f),
            new(.22f,-.65f), new(0f,-.67f), new(-.22f,-.65f), new(-.45f,-.51f), new(-.64f,-.61f), new(-.85f,-.57f)
        };

        private void DrawFish(EelSpine spine)
        {
            float stroke = Mathf.Sin(spine.Phase) * (.06f + spine.Speed * .21f);
            Vector2[] points = spine.Points;
            Ribbon(points,profile.thickness*.46f,.56f,profile.fin,profile.back);
            Vector2 tip = points[^1];
            Vector2 direction = (tip - points[^4]).normalized;
            Vector2 lateral = new(-direction.y,direction.x);
            float fin = profile.finSize * profile.thickness;
            if (fin > .005f)
            {
                int nose = vertices.Count;
                Add(tip - direction*fin*.49f,profile.flank);
                Add(tip + direction*fin*.94f + lateral*fin*(1.18f+stroke),profile.outline);
                Add(tip + direction*fin*.58f,profile.fin);
                Add(tip + direction*fin*.94f - lateral*fin*(1.18f-stroke),profile.outline);
                Triangle(nose,nose+1,nose+2);
                Triangle(nose,nose+2,nose+3);
                Shape(FishFin,new Vector2(-.2f,.65f),new Vector2(.8f + fin*.55f, .08f + profile.finSize*(.55f+stroke)),
                    profile.fin,profile.outline,.021f);
            }
            Shape(FishBody,Vector2.zero,Vector2.one,profile.flank,profile.outline,.026f);
            HeadDisc(-.04f,-.48f,.68f,.25f,Color.Lerp(profile.flank,profile.belly,.78f));
            HeadDisc(-.1f,.51f,.56f,.18f,Color.Lerp(profile.flank,profile.fin,.6f));
            if (fin > .005f)
                Shape(Pectoral,new Vector2(-.36f,-.03f),new Vector2(.42f + fin*.45f, .5f + stroke),
                    profile.fin,profile.back,.013f);
            DrawSimpleEye(.55f,.23f,1f);
            if (profile.glow > 0f)
                for (int i = 0; i < Mathf.Min(5,profile.photophores); i++)
                    HeadDisc(-.68f+i*.12f,-.17f,.031f,.072f,Glow());
        }

        private void DrawJelly(CreatureAppendages appendages)
        {
            forward = Vector2.right;
            up = Vector2.up;
            headScale = appendages.BellWidth;
            float height = appendages.BellHeight;
            for (int i = 0; i < appendages.Count; i++)
            {
                float width = profile.thickness * (.07f + .014f*(i%3));
                Ribbon(appendages.Points(i),width,.17f,Color.Lerp(profile.flank,profile.fin,(i%3)*.36f),profile.back);
            }
            Vector2 bellSize = new(1f,height/profile.thickness);
            Shape(Bell,Vector2.zero,bellSize,profile.flank,profile.outline,.023f);
            Disc(origin + up*height*.23f,forward,up,headScale*.74f,height*.56f,Color.Lerp(profile.back,profile.flank,.54f),30);
            Disc(origin + up*height*.48f-forward*headScale*.16f,forward,up,headScale*.45f,height*.24f,profile.fin,24);
            Disc(origin - up*height*.40f,forward,up,headScale*.89f,height*.135f,profile.belly,28);
            if (profile.glow > 0f)
                for (int i = 0; i < profile.photophores; i++)
                {
                    float x = Mathf.Lerp(-.7f,.7f,i/(float)Mathf.Max(1,profile.photophores-1));
                    HeadDisc(x,-.41f*bellSize.y,.025f,.059f,Glow());
                }
            DrawSimpleEye(-.25f,-.12f,.57f);
            DrawSimpleEye(.25f,-.12f,.57f);
        }

        private void DrawSimpleEye(float x,float y,float size)
        {
            float width = .15f * profile.eyeSize * size;
            float height = .32f * Mathf.Min(1.25f,profile.eyeSize*profile.eyeShape) * size;
            HeadDisc(x,y,width*1.16f,height*1.17f,profile.outline);
            HeadDisc(x,y,width,height,new Color(.98f,.96f,.84f));
            HeadDisc(x+width*.13f,y,width*.73f,height*.85f,profile.iris);
            HeadDisc(x+width*.28f,y,width*.31f,height*.58f,profile.outline);
            HeadDisc(x-width*.28f,y+height*.31f,width*.17f,height*.19f,Color.white);
        }

        private void Ribbon(Vector2[] points,float width,float tipRatio,Color fill,Color edge)
        {
            int count = (points.Length-1)*3;
            int first = vertices.Count;
            for (int i = 0; i <= count; i++)
            {
                Vector2 center = Sample(points,i,count);
                Vector2 tangent = (Sample(points,i+1,count)-Sample(points,i-1,count)).normalized;
                Vector2 normal = new(-tangent.y,tangent.x);
                float radius = width*Mathf.Lerp(1f,tipRatio,i/(float)count);
                Add(center - normal*radius,edge);
                Add(center,fill);
                Add(center + normal*radius,edge);
                if (i == 0) continue;
                int a = first+(i-1)*3, b = a+3;
                Triangle(a,a+1,b+1); Triangle(a,b+1,b);
                Triangle(a+1,a+2,b+2); Triangle(a+1,b+2,b+1);
            }
        }
    }
}


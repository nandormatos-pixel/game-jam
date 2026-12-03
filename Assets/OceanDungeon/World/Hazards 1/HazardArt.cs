using System.Collections.Generic;
using UnityEngine;
namespace OceanDungeon.World
{
    // Placeholder graphics, generated once per play session. Replace with sprites later.
    public static class HazardArt
    {
        public enum Kind { Disc, Current, Mine, Vent, Net, Toxic }
        private static readonly Dictionary<Kind, Sprite> Cache = new Dictionary<Kind, Sprite>();
        public static Sprite Get(Kind kind)
        {
            if (Cache.TryGetValue(kind, out var existing) && existing != null) return existing;
            const int n=64;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false); tex.name="Hazard "+kind; tex.filterMode=FilterMode.Bilinear; tex.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n*2-1, v=(y+.5f)/n*2-1, r=Mathf.Sqrt(u*u+v*v), a=0;
                switch(kind)
                {
                    case Kind.Current:
                        if(Mathf.Abs(u)<.97f && Mathf.Abs(v)<.95f) a=.16f;
                        float q=Mathf.Repeat((u+1)*2.5f,1f);
                        if((q>.15f&&q<.75f&&Mathf.Abs(v)<.075f)||(q>.45f&&q<.8f&&Mathf.Abs(Mathf.Abs(v)-(.8f-q)*1.2f)<.085f)) a=.95f;
                        break;
                    case Kind.Mine:
                        if(r<.54f) a=.95f;
                        if(r<.35f) a=.65f;
                        if(r>.53f&&r<.86f&&Mathf.Abs(Mathf.Sin(Mathf.Atan2(v,u)*4))<.28f) a=1;
                        break;
                    case Kind.Net:
                        if(r<.98f) {a=.18f;if(Mathf.Abs(Mathf.Sin((u+v)*18))<.20f||Mathf.Abs(Mathf.Sin((u-v)*18))<.20f)a=.83f;}
                        break;
                    case Kind.Vent:
                        if(r<.98f)a=.22f;
                        if(r>.78f&&r<.93f)a=.8f;
                        if(Mathf.Abs(u)<.15f&&Mathf.Abs(v)<.55f)a=.9f;
                        break;
                    case Kind.Toxic:
                        if(r<.98f)a=.35f*(1-r*.5f);
                        if(r>.84f&&r<.96f)a=.65f;
                        if(r<.9f&&Mathf.Sin(u*22+v*8)*Mathf.Sin(v*19)>.78f)a=.7f;
                        break;
                    default: if(r<.98f)a=r>.88f?.8f:.3f; break;
                }
                tex.SetPixel(x,y,new Color(1,1,1,a));
            }
            tex.Apply(); var sprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),n); Cache[kind]=sprite; return sprite;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Abyss.CreatureLab
{
    internal sealed partial class EelMesh
    {
        private const int OutlineBand = 8;
        private static readonly float[] Across = { -1f, -.91f, -.71f, -.33f, 0f, .4f, .74f, .91f, 1f };
        private static readonly Vector2[] Skull =
        {
            new(-.64f, .14f), new(-.49f, .69f), new(-.17f, .99f), new(.19f, 1.02f),
            new(.52f, .78f), new(.76f, .45f), new(.86f, .13f), new(.84f, -.09f),
            new(.73f, -.37f), new(.54f, -.66f), new(.23f, -.88f), new(-.15f, -.93f),
            new(-.46f, -.72f), new(-.65f, -.08f),
        };
        private static readonly Vector2[] Jaw =
        {
            new(-.34f, -.55f), new(.08f, -.57f), new(.39f, -.44f), new(.72f, -.23f),
            new(.55f, -.63f), new(.25f, -.81f), new(-.08f, -.83f),
        };
        private static readonly Vector2[] Pectoral =
        {
            new(-.34f, .02f), new(-.54f, -.09f), new(-.84f, -.33f), new(-1.07f, -.61f),
            new(-.76f, -.63f), new(-.46f, -.48f), new(-.28f, -.27f),
        };

        private readonly List<Vector3> vertices = new(1800);
        private readonly List<Color> colors = new(1800);
        private readonly List<int> indices = new(7200);
        private Matrix4x4 worldToLocal;
        private float worldDepth;
        private Vector2 origin;
        private Vector2 forward;
        private Vector2 up;
        private EelProfile profile;
        private bool linearColorSpace;
        private float headScale;
        private float displayScale;

        public void Draw(Mesh mesh, Transform transform, EelSpine spine, EelOrientation pose, EelProfile definition, CreatureAppendages appendages, float size)
        {
            profile = definition;
            displayScale = size;
            vertices.Clear();
            colors.Clear();
            indices.Clear();
            worldToLocal = transform.worldToLocalMatrix;
            worldDepth = transform.position.z;
            linearColorSpace = QualitySettings.activeColorSpace == ColorSpace.Linear;
            uint seed = unchecked((uint)profile.seed * 2246822519u);
            headScale = profile.headLength * Mathf.Lerp(.94f, 1.06f, (seed >> 24) / 255f);
            origin = spine.Points[0];
            forward = pose.LocalForward;
            up = pose.Up;

            switch (profile.species)
            {
                case CreatureSpecies.Fish: DrawFish(spine); break;
                case CreatureSpecies.Jellyfish: DrawJelly(appendages); break;
                default: DrawSpine(spine); DrawHead(spine); break;
            }
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
        }

        private void DrawSpine(EelSpine spine)
        {
            Vector2[] points = spine.Points;
            int sampleCount = (points.Length - 1) * 4;
            Vector2 last = points[0];
            for (int i = 0; i <= sampleCount; i++)
            {
                float along = i / (float)sampleCount;
                Vector2 center = Sample(points, i, sampleCount);
                Vector2 next = Sample(points, i+1, sampleCount);
                Vector2 tangent = (next - last).normalized;
                if (tangent.sqrMagnitude < .5f) tangent = -forward;
                Vector2 normal = new(-tangent.y, tangent.x);
                float dorsal = Mathf.SmoothStep(-1f, 1f, (normal.y + 1f) * .5f);
                float radius = Radius(along);
                float outline = Mathf.Min(.045f, radius * .28f);

                for (int j = 0; j < Across.Length; j++)
                {
                    float across = Across[j];
                    Vector2 point = center + normal * (across * (radius + outline));
                    Color top = Band(across, along, spine.Phase);
                    Color bottom = Band(-across, along, spine.Phase);
                    Add(point, j == 0 || j == OutlineBand ? profile.outline : Color.Lerp(bottom,top,dorsal));
                }
                if (i > 0)
                {
                    int from = (i-1) * Across.Length;
                    int to = i * Across.Length;
                    for (int j = 0; j < OutlineBand; j++)
                    {
                        Triangle(from+j, from+j+1, to+j+1);
                        Triangle(from+j, to+j+1, to+j);
                    }
                }
                last = center;
            }

            // Dots follow the sampling curve so the pattern never slides across the skin.
            for (int i = 0; i < profile.photophores && profile.glow > 0f; i++)
            {
                float along = .20f + .59f * (i / (float)Mathf.Max(1, profile.photophores-1));
                int index = Mathf.RoundToInt(along * sampleCount);
                Vector2 center = Sample(points,index,sampleCount);
                Vector2 tangent = (Sample(points,index+1,sampleCount) - Sample(points,index-1,sampleCount)).normalized;
                Vector2 down = new(tangent.y, -tangent.x);
                if (down.y > 0f) down = -down;
                float radius = Mathf.Min(.036f, Radius(along) * .27f);
                Disc(center + down * (Radius(along) * .37f * Mathf.Abs(down.y)), tangent, down, radius*1.2f,
                    radius, Glow(), 10);
            }
        }

        private float Radius(float along)
        {
            return profile.thickness * (.9f * Mathf.Pow(1f-along, 1.38f) + .09f * Mathf.Sin((1f-along)*Mathf.PI/2f)) + .006f;
        }

        private Color Band(float across, float along, float phase)
        {
            // The top gets a broad highlight and a small dorsal ridge toward the tail.
            if (across > .7f)
            {
                float ridge = profile.finSize * Mathf.Sin(along * Mathf.PI) * (.44f + .09f * Mathf.Sin(phase - along*8f));
                return Color.Lerp(profile.back,profile.fin,ridge);
            }
            if (across > .12f)
                return Color.Lerp(profile.flank, Color.Lerp(profile.flank, profile.belly, .29f),
                    1f - Mathf.Abs(across - .4f)*1.9f);
            return Color.Lerp(profile.flank, profile.belly, Mathf.SmoothStep(0f,1f,-across-.04f));
        }

        private void DrawHead(EelSpine spine)
        {
            float flutter = Mathf.Sin(spine.Phase + .6f) * (.05f + spine.Speed * .16f);
            if (profile.finSize > .01f)
            {
                float fin = profile.finSize;
                Shape(Pectoral, new Vector2(-.28f,-.16f), new Vector2(fin, fin*(1f+flutter)),
                    profile.fin, profile.outline, .021f);
            }
            DrawSkull(spine);
            Shape(Jaw, Vector2.zero, Vector2.one, profile.belly, profile.back, .013f);

            HeadDisc(-.04f, .46f, .31f, .15f, Color.Lerp(profile.flank, profile.belly, .32f));
            HeadDisc(.73f, .13f, .048f, .055f, profile.back);
            float eyeHeight = Mathf.Min(1.22f, profile.eyeSize * profile.eyeShape);
            HeadDisc(.38f, .31f, .22f*profile.eyeSize, .45f*eyeHeight, profile.outline);
            HeadDisc(.39f, .33f, .173f*profile.eyeSize, .365f*eyeHeight, new Color(.97f,.97f,.78f));
            HeadDisc(.41f, .33f, .129f*profile.eyeSize, .318f*eyeHeight, profile.iris);
            HeadDisc(.45f, .33f, .056f*profile.eyeSize, .224f*eyeHeight, profile.outline);
            HeadDisc(.365f, .46f, .036f*profile.eyeSize, .082f*eyeHeight, Color.white);
        }

        private void DrawSkull(EelSpine spine)
        {
            Vector2 center = HeadPoint(new Vector2(.08f,.02f));
            int start = vertices.Count;
            Add(center, profile.flank);
            for (int i = 0; i < Skull.Length; i++)
            {
                Vector2 point = HeadPoint(Skull[i]);
                float backOfSkull = Mathf.InverseLerp(-.06f,-.56f,Skull[i].x);
                float overlap = NeckCoverage(point, spine.Points) * backOfSkull;
                Color pigment = Color.Lerp(Band(Skull[i].y*.91f,0f,spine.Phase),profile.flank,.19f);
                pigment.a = 1f - overlap*.92f;
                Color edge = profile.outline;
                edge.a = 1f - overlap;
                Add(point,pigment);
                Add(point + (point-center).normalized*.032f,edge);
            }
            for (int i = 0; i < Skull.Length; i++)
            {
                int a = start+1+i*2;
                int b = start+1+(i+1)%Skull.Length*2;
                Triangle(start,a,b);
                Triangle(a,a+1,b+1);
                Triangle(a,b+1,b);
            }
        }

        private float NeckCoverage(Vector2 point, Vector2[] spine)
        {
            // Only soften an edge where the underlying neck is visibly present.
            float coverage = 0f;
            int count = Mathf.Min(spine.Length-1,8);
            for (int i = 0; i < count; i++)
            {
                Vector2 span = spine[i+1] - spine[i];
                float t = Mathf.Clamp01(Vector2.Dot(point-spine[i],span) / Mathf.Max(1e-5f,span.sqrMagnitude));
                if (i == 0 && t < .01f) continue;
                float radius = Radius((i+t)/(spine.Length-1));
                float distance = Vector2.Distance(point,spine[i]+span*t);
                coverage = Mathf.Max(coverage,Mathf.InverseLerp(radius+.016f,radius-.075f,distance));
            }
            return coverage;
        }

        private Color Glow()
        {
            return Color.Lerp(profile.flank, profile.emission, Mathf.Clamp01(profile.glow)) *
                new Color(1f + Mathf.Max(0f,profile.glow-1f),1f + Mathf.Max(0f,profile.glow-1f),
                    1f + Mathf.Max(0f,profile.glow-1f),1f);
        }

        private void Shape(Vector2[] contour, Vector2 pivot, Vector2 scale, Color fill, Color edge, float border)
        {
            Vector2 center = Vector2.zero;
            for (int i = 0; i < contour.Length; i++) center += HeadPoint(pivot + Vector2.Scale(contour[i]-pivot, scale));
            center /= contour.Length;

            int start = vertices.Count;
            Add(center, fill);
            for (int i = 0; i < contour.Length; i++)
            {
                Vector2 point = HeadPoint(pivot + Vector2.Scale(contour[i]-pivot, scale));
                Add(point, fill);
                Add(point + (point - center).normalized*border, edge);
            }
            for (int i = 0; i < contour.Length; i++)
            {
                int a = start + 1 + i*2;
                int b = start + 1 + (i+1)%contour.Length*2;
                Triangle(start,a,b);
                Triangle(a,a+1,b+1);
                Triangle(a,b+1,b);
            }
        }

        private void HeadDisc(float x, float y, float rx, float ry, Color color)
        {
            Disc(HeadPoint(new Vector2(x,y)),forward,up,rx*headScale,ry*profile.thickness,color,18);
        }

        private void Disc(Vector2 center, Vector2 x, Vector2 y, float rx, float ry, Color color, int sides)
        {
            int start = vertices.Count;
            Add(center,color);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (Mathf.PI * 2f / sides);
                Add(center + x*(Mathf.Cos(angle)*rx) + y*(Mathf.Sin(angle)*ry),color);
                Triangle(start, start+1+i, start+1+(i+1)%sides);
            }
        }

        private Vector2 HeadPoint(Vector2 point)
        {
            return origin + forward*(point.x*headScale) + up*(point.y*profile.thickness);
        }

        private void Add(Vector2 position, Color color)
        {
            Color display = color;
            if (linearColorSpace)
            {
                display.r = LinearChannel(color.r);
                display.g = LinearChannel(color.g);
                display.b = LinearChannel(color.b);
            }
            Vector2 scaled = origin + (position - origin) * displayScale;
            Vector3 point = worldToLocal.MultiplyPoint3x4(new Vector3(scaled.x, scaled.y, worldDepth));
            vertices.Add(new Vector3(point.x, point.y, 0f));
            colors.Add(display);
        }

        private static float LinearChannel(float channel) => channel > 1f ? channel : Mathf.GammaToLinearSpace(channel);

        private void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        private static Vector2 Sample(Vector2[] points, int sample, int count)
        {
            float position = Mathf.Clamp01(sample / (float)count) * (points.Length-1);
            int i = Mathf.Min(Mathf.FloorToInt(position), points.Length-2);
            float t = position-i;
            Vector2 a = points[i];
            Vector2 b = points[i+1];
            Vector2 m = (b - points[Mathf.Max(0,i-1)])*.5f;
            Vector2 n = (points[Mathf.Min(points.Length-1,i+2)] - a)*.5f;
            float t2 = t*t, t3 = t2*t;
            return a*(2*t3-3*t2+1) + m*(t3-2*t2+t) + b*(3*t2-2*t3) + n*(t3-t2);
        }
    }
}


using UnityEngine;
using UnityEngine.Rendering;

namespace Abyss.CreatureLab
{
    [DisallowMultipleComponent, RequireComponent(typeof(EelVisual))]
    public sealed class CreaturePixelation : MonoBehaviour
    {
        [SerializeField] private bool pixelated = true;
        [SerializeField, Range(4,64)] private int pixelsPerUnit = 16;
        private static readonly int Pixelated = Shader.PropertyToID("_CreaturePixelated");
        private static readonly int Pixels = Shader.PropertyToID("_CreaturePixels");
        private static readonly int RasterMatrix = Shader.PropertyToID("_CreatureRasterMatrix");
        private static readonly int[] Indices = { 0,1,2,0,2,3 };
        private static readonly Vector2[] Uvs = { Vector2.zero,Vector2.right,Vector2.one,Vector2.up };

        private readonly Vector3[] corners = new Vector3[4];
        private MeshFilter filter;
        private MeshRenderer visual;
        private MaterialPropertyBlock properties;
        private MaterialPropertyBlock raster;
        private CommandBuffer commands;
        private RenderTexture target;
        private Mesh source;
        private Mesh quad;

        public bool PixelatedEnabled { get => pixelated; set => pixelated = value; }

        internal void Present(Mesh mesh)
        {
            if (!isActiveAndEnabled || !pixelated)
            {
                Restore();
                return;
            }
            filter ??= GetComponent<MeshFilter>();
            visual ??= GetComponent<MeshRenderer>();
            var material = visual.sharedMaterial;
            int pass = material ? material.FindPass("CreatureRaster") : -1;
            if (pass < 0) { Restore(); return; }
            int density = Mathf.Clamp(pixelsPerUnit,4,64);
            var model = transform.localToWorldMatrix;
            Bounds bounds = mesh.bounds;
            Vector3 center = model.MultiplyPoint3x4(bounds.center);
            Vector3 x = model.MultiplyVector(Vector3.right*bounds.extents.x);
            Vector3 y = model.MultiplyVector(Vector3.up*bounds.extents.y);
            Vector2 extent = new(Mathf.Abs(x.x)+Mathf.Abs(y.x),Mathf.Abs(x.y)+Mathf.Abs(y.y));
            Vector2Int min = Vector2Int.FloorToInt(((Vector2)center-extent)*density) - Vector2Int.one;
            Vector2Int max = Vector2Int.CeilToInt(((Vector2)center+extent)*density) + Vector2Int.one;
            Vector2Int size = max-min;
            if (size.x > 1024 || size.y > 1024) { Restore(); return; }

            // Rasterize the completed geometry in a world-aligned crop using no extra camera.
            // A padded allocation avoids recreating textures when the crop changes by a pixel.
            EnsureResources(size);
            float left = min.x/(float)density, bottom = min.y/(float)density;
            float right = left+target.width/(float)density, top = bottom+target.height/(float)density;
            var projection = Matrix4x4.Ortho(left,right,bottom,top,-1f,1f);
            var flatten = Matrix4x4.Scale(new Vector3(1f,1f,0f));
            raster.SetMatrix(RasterMatrix,GL.GetGPUProjectionMatrix(projection,true)*flatten*model);
            commands.Clear();
            commands.SetRenderTarget(target);
            commands.SetViewport(new Rect(0,0,target.width,target.height));
            commands.ClearRenderTarget(false,true,Color.clear);
            commands.DrawMesh(mesh,model,material,0,pass,raster);
            RenderTexture previous = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(commands);
            RenderTexture.active = previous;

            var inverse = transform.worldToLocalMatrix;
            corners[0] = inverse.MultiplyPoint3x4(new Vector3(left,bottom,center.z));
            corners[1] = inverse.MultiplyPoint3x4(new Vector3(right,bottom,center.z));
            corners[2] = inverse.MultiplyPoint3x4(new Vector3(right,top,center.z));
            corners[3] = inverse.MultiplyPoint3x4(new Vector3(left,top,center.z));
            quad.vertices = corners;
            quad.RecalculateBounds();
            visual.GetPropertyBlock(properties);
            properties.SetFloat(Pixelated,1f);
            properties.SetTexture(Pixels,target);
            visual.SetPropertyBlock(properties);
            source = mesh;
            filter.sharedMesh = quad;
        }

        private void EnsureResources(Vector2Int size)
        {
            properties ??= new MaterialPropertyBlock();
            raster ??= new MaterialPropertyBlock();
            commands ??= new CommandBuffer { name = "CreatureLab pixelation" };
            if (!quad)
            {
                quad = new Mesh { name = "Creature pixels", hideFlags = HideFlags.DontSave };
                quad.MarkDynamic();
                quad.vertices = corners;
                quad.uv = Uvs;
                quad.triangles = Indices;
            }
            if (target && target.width >= size.x && target.height >= size.y) return;
            int width = Mathf.NextPowerOfTwo(Mathf.Max(size.x,target ? target.width : 0));
            int height = Mathf.NextPowerOfTwo(Mathf.Max(size.y,target ? target.height : 0));
            ReleaseTarget();
            target = new RenderTexture(width,height,0,RenderTextureFormat.ARGBHalf)
            {
                name = "Creature pixels (Point)", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            target.Create();
        }

        internal void Restore()
        {
            if (!source) return;
            if (filter && filter.sharedMesh == quad) filter.sharedMesh = source;
            if (visual)
            {
                visual.GetPropertyBlock(properties);
                properties.SetFloat(Pixelated,0f);
                visual.SetPropertyBlock(properties);
            }
            source = null;
        }

        private void OnDisable()
        {
            Restore();
            ReleaseTarget();
            if (quad) Destroy(quad);
            quad = null;
            commands?.Dispose();
            commands = null;
        }

        private void ReleaseTarget()
        {
            if (!target) return;
            target.Release();
            Destroy(target);
            target = null;
        }
    }
}

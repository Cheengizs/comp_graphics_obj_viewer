using System.Collections.Generic;
using ObjViewer.Math;
using ObjViewer.Models;

namespace ObjViewer.Graphics
{
    public class Renderer
    {
        private Rasterizer _rasterizer;
        private Camera _camera;
        private Light _light;
        private int _width;
        private int _height;
        
        private Vector4[] _worldVertices;
        private Vector4[] _projectedVertices;

        public RenderMode CurrentRenderMode { get; set; } = RenderMode.Wireframe;

        public Renderer(Rasterizer rasterizer, Camera camera, Light light, int width, int height)
        {
            _rasterizer = rasterizer;
            _camera = camera;
            _light = light;
            _width = width;
            _height = height;
        }

        public void Render(Model3D model, Matrix4x4 modelMatrix)
        {
            _rasterizer.Clear();

            float aspect = (float)_width / _height;
            
            Matrix4x4 viewMatrix = _camera.GetViewMatrix();
            Matrix4x4 projectionMatrix = _camera.GetProjectionMatrix(aspect);
            Matrix4x4 viewportMatrix = Matrix4x4.CreateViewport(_width, _height, 0, 0);

            Matrix4x4 viewProjectionViewport = viewportMatrix * projectionMatrix * viewMatrix;

            int vertexCount = model.Vertices.Count;
            if (_worldVertices == null || _worldVertices.Length < vertexCount)
            {
                _worldVertices = new Vector4[vertexCount];
                _projectedVertices = new Vector4[vertexCount];
            }

            for (int i = 0; i < vertexCount; i++)
            {
                Vector4 worldPos = modelMatrix * model.Vertices[i];
                _worldVertices[i] = worldPos;

                Vector4 viewPos = viewMatrix * worldPos;

                // Отсечение по ближней плоскости (Z-clipping)
                if (viewPos.Z >= -0.1f)
                {
                    _projectedVertices[i] = new Vector4(0, 0, 0, -1.0f); // Помечаем вершину как невалидную
                    continue;
                }

                Vector4 projected = viewProjectionViewport * worldPos;
                
                float invW = 1.0f / projected.W;
                projected.X *= invW;
                projected.Y *= invW;
                projected.Z *= invW;
                
                _projectedVertices[i] = projected;
            }

            Vector4 lightDirInverse = Vector4.Multiply(_light.Direction, -1);

            int faceCount = model.Faces.Count;
            for (int f = 0; f < faceCount; f++)
            {
                int[] face = model.Faces[f];
                if (face.Length < 3) continue;

                Vector4 p0 = _projectedVertices[face[0]];
                Vector4 p1 = _projectedVertices[face[1]];
                Vector4 p2 = _projectedVertices[face[2]];

                // Пропускаем полигон, если хотя бы одна вершина за камерой
                if (p0.W <= 0 || p1.W <= 0 || p2.W <= 0) continue;

                Vector4 w0 = _worldVertices[face[0]];
                Vector4 w1 = _worldVertices[face[1]];
                Vector4 w2 = _worldVertices[face[2]];

                Vector4 edge1 = Vector4.Subtract(w1, w0);
                Vector4 edge2 = Vector4.Subtract(w2, w0);
                
                Vector4 normal = Vector4.Normalize(Vector4.Cross(edge1, edge2));
                Vector4 viewDir = Vector4.Normalize(Vector4.Subtract(_camera.Eye, w0));

                // Backface culling
                if (Vector4.Dot(normal, viewDir) <= 0) continue;

                int color = unchecked((int)0xFFFFFFFF);

                if (CurrentRenderMode == RenderMode.FlatShaded)
                {
                    float intensity = Vector4.Dot(normal, lightDirInverse);
                    intensity = System.Math.Max(0.2f, System.Math.Min(1.0f, intensity));
                    
                    byte r = (byte)(220 * intensity);
                    byte g = (byte)(220 * intensity);
                    byte b = (byte)(220 * intensity);
                    
                    color = (255 << 24) | (r << 16) | (g << 8) | b;
                    
                    for (int i = 1; i < face.Length - 1; i++)
                    {
                        Vector4 pI = _projectedVertices[face[i]];
                        Vector4 pNext = _projectedVertices[face[i + 1]];
                        
                        // Дополнительная проверка W для веера треугольников
                        if (pI.W <= 0 || pNext.W <= 0) continue;

                        _rasterizer.DrawTriangle(p0, pI, pNext, color);
                    }
                }
                else
                {
                    for (int i = 0; i < face.Length; i++)
                    {
                        Vector4 v1 = _projectedVertices[face[i]];
                        Vector4 v2 = _projectedVertices[face[(i + 1) % face.Length]];

                        // ФИКС: Проверяем W каждой вершины ребра. 
                        // Если W <= 0, значит вершина была отсечена и её координаты (0,0), рисовать нельзя.
                        if (v1.W <= 0 || v2.W <= 0) continue;

                        _rasterizer.DrawLine((int)v1.X, (int)v1.Y, (int)v2.X, (int)v2.Y, color);
                    }
                }
            }

            _rasterizer.Present();
        }
    }
}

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
        private Vector4[] _vertexNormals;

        public RenderMode CurrentRenderMode { get; set; } = RenderMode.Wireframe;

        public Renderer(Rasterizer rasterizer, Camera camera, Light light, int width, int height)
        {
            _rasterizer = rasterizer;
            _camera = camera;
            _light = light;
            _width = width;
            _height = height;
        }

        private void ComputeVertexNormals(Model3D model)
        {
            _vertexNormals = new Vector4[model.Vertices.Count];
            for (int i = 0; i < _vertexNormals.Length; i++)
                _vertexNormals[i] = new Vector4(0, 0, 0, 0);

            foreach (var face in model.Faces)
            {
                Vector4 v0 = model.Vertices[face[0]];
                Vector4 v1 = model.Vertices[face[1]];
                Vector4 v2 = model.Vertices[face[2]];
                Vector4 normal = Vector4.Cross(Vector4.Subtract(v1, v0), Vector4.Subtract(v2, v0));
                foreach (int idx in face)
                    _vertexNormals[idx] = Vector4.Add(_vertexNormals[idx], normal);
            }

            for (int i = 0; i < _vertexNormals.Length; i++)
                _vertexNormals[i] = Vector4.Normalize(_vertexNormals[i]);
        }

        public void Render(Model3D model, Matrix4x4 modelMatrix)
        {
            _rasterizer.Clear();
            if (_vertexNormals == null || _vertexNormals.Length != model.Vertices.Count)
                ComputeVertexNormals(model);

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

                if (viewPos.Z >= -0.1f)
                {
                    _projectedVertices[i] = new Vector4(0, 0, 0, -1.0f);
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

            foreach (var face in model.Faces)
            {
                if (face.Length < 3) continue;
                Vector4 p0 = _projectedVertices[face[0]];
                Vector4 p1 = _projectedVertices[face[1]];
                Vector4 p2 = _projectedVertices[face[2]];

                if (p0.W <= 0 || p1.W <= 0 || p2.W <= 0) continue;

                Vector4 w0 = _worldVertices[face[0]];
                Vector4 w1 = _worldVertices[face[1]];
                Vector4 w2 = _worldVertices[face[2]];
                Vector4 normal = Vector4.Normalize(Vector4.Cross(Vector4.Subtract(w1, w0), Vector4.Subtract(w2, w0)));
                Vector4 viewDir = Vector4.Normalize(Vector4.Subtract(_camera.Eye, w0));

                if (Vector4.Dot(normal, viewDir) <= 0) continue;

                if (CurrentRenderMode == RenderMode.PhongShaded)
                {
                    for (int i = 1; i < face.Length - 1; i++)
                    {
                        _rasterizer.DrawTrianglePhong(
                            new Rasterizer.Vertex { Position = _projectedVertices[face[0]], WorldPos = _worldVertices[face[0]], Normal = _vertexNormals[face[0]] },
                            new Rasterizer.Vertex { Position = _projectedVertices[face[i]], WorldPos = _worldVertices[face[i]], Normal = _vertexNormals[face[i]] },
                            new Rasterizer.Vertex { Position = _projectedVertices[face[i + 1]], WorldPos = _worldVertices[face[i + 1]], Normal = _vertexNormals[face[i + 1]] },
                            _light, _camera.Eye);
                    }
                }
                else if (CurrentRenderMode == RenderMode.FlatShaded)
                {
                    float intensity = System.Math.Max(0.2f, Vector4.Dot(normal, lightDirInverse));
                    byte c = (byte)(intensity * 220);
                    int color = (255 << 24) | (c << 16) | (c << 8) | c;
                    for (int i = 1; i < face.Length - 1; i++)
                        _rasterizer.DrawTriangle(p0, _projectedVertices[face[i]], _projectedVertices[face[i + 1]], color);
                }
                else
                {
                    for (int i = 0; i < face.Length; i++)
                    {
                        Vector4 v1 = _projectedVertices[face[i]];
                        Vector4 v2 = _projectedVertices[face[(i + 1) % face.Length]];
                        if (v1.W > 0 && v2.W > 0)
                            _rasterizer.DrawLine((int)v1.X, (int)v1.Y, (int)v2.X, (int)v2.Y, unchecked((int)0xFFFFFFFF));
                    }
                }
            }
            _rasterizer.Present();
        }
    }
}

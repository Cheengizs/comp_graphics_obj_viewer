using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ObjViewer.Graphics
{
    public class Rasterizer
    {
        private WriteableBitmap _bitmap;
        private int _width;
        private int _height;
        private float[] _zBuffer;
        private int[] _backBuffer;

        public Rasterizer(int width, int height)
        {
            _width = width;
            _height = height;
            _bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            _zBuffer = new float[width * height];
            _backBuffer = new int[width * height];
        }

        public WriteableBitmap Bitmap => _bitmap;
        public int Width => _width;
        public int Height => _height;

        public void Clear()
        {
            int count = _width * _height;
            Array.Clear(_backBuffer, 0, count);
            for (int i = 0; i < count; i++)
                _zBuffer[i] = float.MaxValue;
        }

        public void Present()
        {
            _bitmap.Lock();
            unsafe
            {
                fixed (int* src = _backBuffer)
                    Buffer.MemoryCopy(src, (void*)_bitmap.BackBuffer, _backBuffer.Length * 4L, _backBuffer.Length * 4L);
            }
            _bitmap.AddDirtyRect(new Int32Rect(0, 0, _width, _height));
            _bitmap.Unlock();
        }

        public void DrawLine(int x0, int y0, int x1, int y1, int color)
        {
            int dx = System.Math.Abs(x1 - x0);
            int dy = System.Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            int w = _width, h = _height;

            while (true)
            {
                if ((uint)x0 < (uint)w && (uint)y0 < (uint)h)
                    _backBuffer[y0 * w + x0] = color;

                if (x0 == x1 && y0 == y1) break;
                int e2 = err << 1;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        public struct Vertex
        {
            public Math.Vector4 Position;
            public Math.Vector4 WorldPos;
            public Math.Vector4 Normal;
        }

        public unsafe void DrawTrianglePhong(Vertex v0, Vertex v1, Vertex v2, Light light, Math.Vector4 cameraPos)
        {
            if (v0.Position.Y > v1.Position.Y) { var t = v0; v0 = v1; v1 = t; }
            if (v0.Position.Y > v2.Position.Y) { var t = v0; v0 = v2; v2 = t; }
            if (v1.Position.Y > v2.Position.Y) { var t = v1; v1 = v2; v2 = t; }

            int yStart = (int)System.Math.Ceiling(v0.Position.Y);
            int yEnd = (int)System.Math.Ceiling(v2.Position.Y);
            if (yStart >= yEnd) return;

            float invTotalHeight = 1f / (v2.Position.Y - v0.Position.Y);
            
            // Кэшируем параметры света
            float lx = -light.Direction.X, ly = -light.Direction.Y, lz = -light.Direction.Z;
            float ambK = light.AmbientK, diffK = light.DiffuseK, specK = light.SpecularK, shin = light.Shininess;
            float camX = cameraPos.X, camY = cameraPos.Y, camZ = cameraPos.Z;

            fixed (int* pBack = _backBuffer)
            fixed (float* pZ = _zBuffer)
            {
                for (int y = yStart; y < yEnd; y++)
                {
                    if ((uint)y >= (uint)_height) continue;

                    bool secondHalf = y > v1.Position.Y || v0.Position.Y == v1.Position.Y;
                    float segmentHeight = secondHalf ? v2.Position.Y - v1.Position.Y : v1.Position.Y - v0.Position.Y;
                    if (segmentHeight <= 0) segmentHeight = 1;

                    float alpha = (y - v0.Position.Y) * invTotalHeight;
                    float beta = (y - (secondHalf ? v1.Position.Y : v0.Position.Y)) / segmentHeight;

                    // Интерполяция левой границы (v0 -> v2)
                    float ax = v0.Position.X + (v2.Position.X - v0.Position.X) * alpha;
                    float az = v0.Position.Z + (v2.Position.Z - v0.Position.Z) * alpha;
                    float anx = v0.Normal.X + (v2.Normal.X - v0.Normal.X) * alpha;
                    float any = v0.Normal.Y + (v2.Normal.Y - v0.Normal.Y) * alpha;
                    float anz = v0.Normal.Z + (v2.Normal.Z - v0.Normal.Z) * alpha;
                    float awx = v0.WorldPos.X + (v2.WorldPos.X - v0.WorldPos.X) * alpha;
                    float awy = v0.WorldPos.Y + (v2.WorldPos.Y - v0.WorldPos.Y) * alpha;
                    float awz = v0.WorldPos.Z + (v2.WorldPos.Z - v0.WorldPos.Z) * alpha;

                    // Интерполяция правой границы (v0 -> v1 или v1 -> v2)
                    float bx, bz, bnx, bny, bnz, bwx, bwy, bwz;
                    if (!secondHalf)
                    {
                        bx = v0.Position.X + (v1.Position.X - v0.Position.X) * beta;
                        bz = v0.Position.Z + (v1.Position.Z - v0.Position.Z) * beta;
                        bnx = v0.Normal.X + (v1.Normal.X - v0.Normal.X) * beta;
                        bny = v0.Normal.Y + (v1.Normal.Y - v0.Normal.Y) * beta;
                        bnz = v0.Normal.Z + (v1.Normal.Z - v0.Normal.Z) * beta;
                        bwx = v0.WorldPos.X + (v1.WorldPos.X - v0.WorldPos.X) * beta;
                        bwy = v0.WorldPos.Y + (v1.WorldPos.Y - v0.WorldPos.Y) * beta;
                        bwz = v0.WorldPos.Z + (v1.WorldPos.Z - v0.WorldPos.Z) * beta;
                    }
                    else
                    {
                        bx = v1.Position.X + (v2.Position.X - v1.Position.X) * beta;
                        bz = v1.Position.Z + (v2.Position.Z - v1.Position.Z) * beta;
                        bnx = v1.Normal.X + (v2.Normal.X - v1.Normal.X) * beta;
                        bny = v1.Normal.Y + (v2.Normal.Y - v1.Normal.Y) * beta;
                        bnz = v1.Normal.Z + (v2.Normal.Z - v1.Normal.Z) * beta;
                        bwx = v1.WorldPos.X + (v2.WorldPos.X - v1.WorldPos.X) * beta;
                        bwy = v1.WorldPos.Y + (v2.WorldPos.Y - v1.WorldPos.Y) * beta;
                        bwz = v1.WorldPos.Z + (v2.WorldPos.Z - v1.WorldPos.Z) * beta;
                    }

                    if (ax > bx)
                    {
                        (ax, bx) = (bx, ax); (az, bz) = (bz, az);
                        (anx, bnx) = (bnx, anx); (any, bny) = (bny, any); (anz, bnz) = (bnz, anz);
                        (awx, bwx) = (bwx, awx); (awy, bwy) = (bwy, awy); (awz, bwz) = (bwz, awz);
                    }

                    int xS = (int)System.Math.Max(0, System.Math.Ceiling(ax));
                    int xE = (int)System.Math.Min(_width - 1, System.Math.Floor(bx));
                    float rowWidth = bx - ax;
                    if (rowWidth <= 0) continue;

                    float invRow = 1.0f / rowWidth;
                    float stepZ = (bz - az) * invRow;
                    float stepNx = (bnx - anx) * invRow; float stepNy = (bny - any) * invRow; float stepNz = (bnz - anz) * invRow;
                    float stepWx = (bwx - awx) * invRow; float stepWy = (bwy - awy) * invRow; float stepWz = (bwz - awz) * invRow;

                    float prestep = xS - ax;
                    float curZ = az + stepZ * prestep;
                    float curNx = anx + stepNx * prestep; float curNy = any + stepNy * prestep; float curNz = anz + stepNz * prestep;
                    float curWx = awx + stepWx * prestep; float curWy = awy + stepWy * prestep; float curWz = awz + stepWz * prestep;

                    int offset = y * _width + xS;
                    for (int x = xS; x <= xE; x++)
                    {
                        if (curZ < pZ[offset])
                        {
                            pZ[offset] = curZ;

                            // Нормализация нормали (самая дорогая часть)
                            float invLen = 1.0f / (float)System.Math.Sqrt(curNx * curNx + curNy * curNy + curNz * curNz);
                            float nx = curNx * invLen; float ny = curNy * invLen; float nz = curNz * invLen;

                            // Diffuse (Рассеянное)
                            float nDotL = nx * lx + ny * ly + nz * lz;
                            float diff = nDotL > 0 ? nDotL : 0;

                            float spec = 0;
                            if (nDotL > 0)
                            {
                                // Вектор взгляда V
                                float vx = camX - curWx; float vy = camY - curWy; float vz = camZ - curWz;
                                float invVLen = 1.0f / (float)System.Math.Sqrt(vx * vx + vy * vy + vz * vz);
                                vx *= invVLen; vy *= invVLen; vz *= invVLen;

                                // Вектор отражения R = 2*(N.L)*N - L
                                float rx = 2f * nDotL * nx - lx;
                                float ry = 2f * nDotL * ny - ly;
                                float rz = 2f * nDotL * nz - lz;

                                float rDotV = rx * vx + ry * vy + rz * vz;
                                if (rDotV > 0)
                                    spec = (float)System.Math.Pow(rDotV, shin);
                            }

                            float intensity = ambK + (diffK * diff) + (specK * spec);
                            byte c = (byte)(intensity > 1.0f ? 255 : intensity * 255);
                            pBack[offset] = (255 << 24) | (c << 16) | (c << 8) | c;
                        }
                        curZ += stepZ;
                        curNx += stepNx; curNy += stepNy; curNz += stepNz;
                        curWx += stepWx; curWy += stepWy; curWz += stepWz;
                        offset++;
                    }
                }
            }
        }

        public void DrawTriangle(Math.Vector4 v0, Math.Vector4 v1, Math.Vector4 v2, int color)
        {
            if (v0.Y > v1.Y) { var t = v0; v0 = v1; v1 = t; }
            if (v0.Y > v2.Y) { var t = v0; v0 = v2; v2 = t; }
            if (v1.Y > v2.Y) { var t = v1; v1 = v2; v2 = t; }

            int yStart = (int)System.Math.Ceiling(v0.Y);
            int yEnd = (int)System.Math.Ceiling(v2.Y);
            if (yStart >= yEnd) return;

            int w = _width, h = _height;
            float invTotal = 1f / (v2.Y - v0.Y);
            float invTop = (v1.Y - v0.Y) > 0 ? 1f / (v1.Y - v0.Y) : 0f;
            float invBot = (v2.Y - v1.Y) > 0 ? 1f / (v2.Y - v1.Y) : 0f;

            for (int y = yStart; y < yEnd; y++)
            {
                if ((uint)y >= (uint)h) continue;

                float alpha = (y - v0.Y) * invTotal;
                float ax = v0.X + (v2.X - v0.X) * alpha;
                float az = v0.Z + (v2.Z - v0.Z) * alpha;

                float bx, bz;
                if (y < (int)System.Math.Ceiling(v1.Y))
                {
                    float ab = (y - v0.Y) * invTop;
                    bx = v0.X + (v1.X - v0.X) * ab;
                    bz = v0.Z + (v1.Z - v0.Z) * ab;
                }
                else
                {
                    float ab = (y - v1.Y) * invBot;
                    bx = v1.X + (v2.X - v1.X) * ab;
                    bz = v1.Z + (v2.Z - v1.Z) * ab;
                }

                if (ax > bx) { (ax, bx) = (bx, ax); (az, bz) = (bz, az); }

                int xStart = (int)System.Math.Max(0, System.Math.Ceiling(ax));
                int xEnd = (int)System.Math.Min(w - 1, System.Math.Floor(bx));
                if (xStart > xEnd) continue;

                float rowWidth = bx - ax;
                float dzStep = rowWidth > 0 ? (bz - az) / rowWidth : 0f;
                float z = az + (xStart - ax) * dzStep;
                int rowOffset = y * w;

                for (int x = xStart; x <= xEnd; x++, z += dzStep)
                {
                    int idx = rowOffset + x;
                    if (z < _zBuffer[idx])
                    {
                        _zBuffer[idx] = z;
                        _backBuffer[idx] = color;
                    }
                }
            }
        }
    }
}

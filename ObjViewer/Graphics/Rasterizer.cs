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
            int[] buf = _backBuffer;

            while (true)
            {
                if ((uint)x0 < (uint)w && (uint)y0 < (uint)h)
                    buf[y0 * w + x0] = color;

                if (x0 == x1 && y0 == y1) break;
                int e2 = err << 1;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }

                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        public struct Vertex
        {
            public Math.Vector4 Position; // Экранные (X, Y для цикла)
            public Math.Vector4 WorldPos; // Для вектора взгляда V [cite: 356]
            public Math.Vector4 Normal; // Для интерполяции [cite: 278]
        }

        public void DrawTrianglePhong(Vertex v0, Vertex v1, Vertex v2, Light light, Math.Vector4 cameraPos)
        {
            if (v0.Position.Y > v1.Position.Y)
            {
                var t = v0;
                v0 = v1;
                v1 = t;
            }

            if (v0.Position.Y > v2.Position.Y)
            {
                var t = v0;
                v0 = v2;
                v2 = t;
            }

            if (v1.Position.Y > v2.Position.Y)
            {
                var t = v1;
                v1 = v2;
                v2 = t;
            }

            int yStart = (int)System.Math.Ceiling(v0.Position.Y);
            int yEnd = (int)System.Math.Ceiling(v2.Position.Y);
            if (yStart >= yEnd) return;

            float invTotal = 1f / (v2.Position.Y - v0.Position.Y);
            float invTop = (v1.Position.Y - v0.Position.Y) > 0 ? 1f / (v1.Position.Y - v0.Position.Y) : 0f;
            float invBot = (v2.Position.Y - v1.Position.Y) > 0 ? 1f / (v2.Position.Y - v1.Position.Y) : 0f;

            for (int y = yStart; y < yEnd; y++)
            {
                if ((uint)y >= (uint)_height) continue;
                float alpha = (y - v0.Position.Y) * invTotal;
                Math.Vector4 pA = Math.Vector4.Add(v0.Position,
                    Math.Vector4.Multiply(Math.Vector4.Subtract(v2.Position, v0.Position), alpha));
                Math.Vector4 nA = Math.Vector4.Add(v0.Normal,
                    Math.Vector4.Multiply(Math.Vector4.Subtract(v2.Normal, v0.Normal), alpha));
                Math.Vector4 wA = Math.Vector4.Add(v0.WorldPos,
                    Math.Vector4.Multiply(Math.Vector4.Subtract(v2.WorldPos, v0.WorldPos), alpha));

                Math.Vector4 pB, nB, wB;
                if (y < (int)System.Math.Ceiling(v1.Position.Y))
                {
                    float ratio = (y - v0.Position.Y) * invTop;
                    pB = Math.Vector4.Add(v0.Position,
                        Math.Vector4.Multiply(Math.Vector4.Subtract(v1.Position, v0.Position), ratio));
                    nB = Math.Vector4.Add(v0.Normal,
                        Math.Vector4.Multiply(Math.Vector4.Subtract(v1.Normal, v0.Normal), ratio));
                    wB = Math.Vector4.Add(v0.WorldPos,
                        Math.Vector4.Multiply(Math.Vector4.Subtract(v1.WorldPos, v0.WorldPos), ratio));
                }
                else
                {
                    float ratio = (y - v1.Position.Y) * invBot;
                    pB = Math.Vector4.Add(v1.Position,
                        Math.Vector4.Multiply(Math.Vector4.Subtract(v2.Position, v1.Position), ratio));
                    nB = Math.Vector4.Add(v1.Normal,
                        Math.Vector4.Multiply(Math.Vector4.Subtract(v2.Normal, v1.Normal), ratio));
                    wB = Math.Vector4.Add(v1.WorldPos,
                        Math.Vector4.Multiply(Math.Vector4.Subtract(v2.WorldPos, v1.WorldPos), ratio));
                }

                if (pA.X > pB.X)
                {
                    (pA, pB) = (pB, pA);
                    (nA, nB) = (nB, nA);
                    (wA, wB) = (wB, wA);
                }

                int xS = (int)System.Math.Max(0, System.Math.Ceiling(pA.X));
                int xE = (int)System.Math.Min(_width - 1, System.Math.Floor(pB.X));
                float rowDX = pB.X - pA.X;
                int rowOffset = y * _width;

                for (int x = xS; x <= xE; x++)
                {
                    float t = rowDX > 0 ? (x - pA.X) / rowDX : 0;
                    float z = pA.Z + (pB.Z - pA.Z) * t;
                    if (z < _zBuffer[rowOffset + x])
                    {
                        _zBuffer[rowOffset + x] = z;

                        Math.Vector4 normal = Math.Vector4.Normalize(Math.Vector4.Add(nA,
                            Math.Vector4.Multiply(Math.Vector4.Subtract(nB, nA), t)));
                        Math.Vector4 worldPos =
                            Math.Vector4.Add(wA, Math.Vector4.Multiply(Math.Vector4.Subtract(wB, wA), t));

                        Math.Vector4 L = Math.Vector4.Multiply(light.Direction, -1f); // К источнику света
                        float nDotL = Math.Vector4.Dot(normal, L);
                        float diff = System.Math.Max(0, nDotL); // Рассеянная составляющая [cite: 335, 340]

                        float spec = 0f;
                        if (nDotL > 0)
                        {
                            Math.Vector4 V = Math.Vector4.Normalize(Math.Vector4.Subtract(cameraPos, worldPos));

                            Math.Vector4 R = Math.Vector4.Subtract(Math.Vector4.Multiply(normal, 2f * nDotL), L);

                            spec = (float)System.Math.Pow(System.Math.Max(0, Math.Vector4.Dot(R, V)), light.Shininess);
                        }

                        float intensity = light.AmbientK + (light.DiffuseK * diff) + (light.SpecularK * spec);

                        byte c = (byte)(System.Math.Min(1f, intensity) * 255);
                        _backBuffer[rowOffset + x] = (255 << 24) | (c << 16) | (c << 8) | c;
                    }
                }
            }
        }

        public void DrawTriangle(Math.Vector4 v0, Math.Vector4 v1, Math.Vector4 v2, int color)
        {
            if (v0.Y > v1.Y)
            {
                var t = v0;
                v0 = v1;
                v1 = t;
            }

            if (v0.Y > v2.Y)
            {
                var t = v0;
                v0 = v2;
                v2 = t;
            }

            if (v1.Y > v2.Y)
            {
                var t = v1;
                v1 = v2;
                v2 = t;
            }

            int yStart = (int)System.Math.Ceiling(v0.Y);
            int yEnd = (int)System.Math.Ceiling(v2.Y);
            if (yStart >= yEnd) return;

            int w = _width, h = _height;
            float[] zBuf = _zBuffer;
            int[] buf = _backBuffer;

            float totalDY = v2.Y - v0.Y;
            float topDY = v1.Y - v0.Y;
            float botDY = v2.Y - v1.Y;

            float invTotal = totalDY > 0 ? 1f / totalDY : 0f;
            float invTop = topDY > 0 ? 1f / topDY : 0f;
            float invBot = botDY > 0 ? 1f / botDY : 0f;

            float dx02 = v2.X - v0.X, dz02 = v2.Z - v0.Z;
            float dx01 = v1.X - v0.X, dz01 = v1.Z - v0.Z;
            float dx12 = v2.X - v1.X, dz12 = v2.Z - v1.Z;
            int yMid = (int)System.Math.Ceiling(v1.Y);

            for (int y = yStart; y < yEnd; y++)
            {
                if ((uint)y >= (uint)h) continue;

                float alphaA = (y - v0.Y) * invTotal;
                float ax = v0.X + dx02 * alphaA;
                float az = v0.Z + dz02 * alphaA;

                float bx, bz;
                if (y < yMid)
                {
                    float ab = (y - v0.Y) * invTop;
                    bx = v0.X + dx01 * ab;
                    bz = v0.Z + dz01 * ab;
                }
                else
                {
                    float ab = (y - v1.Y) * invBot;
                    bx = v1.X + dx12 * ab;
                    bz = v1.Z + dz12 * ab;
                }

                if (ax > bx)
                {
                    float tmp = ax;
                    ax = bx;
                    bx = tmp;
                    tmp = az;
                    az = bz;
                    bz = tmp;
                }

                int xStart = (int)System.Math.Ceiling(ax);
                int xEnd = (int)System.Math.Floor(bx);

                if (xStart > xEnd || xStart >= w || xEnd < 0) continue;
                if (xStart < 0) xStart = 0;
                if (xEnd >= w) xEnd = w - 1;

                float dzStep = (xEnd > xStart) ? (bz - az) / (bx - ax) : 0f;
                float z = az + (xStart - ax) * dzStep;
                int row = y * w;

                for (int x = xStart; x <= xEnd; x++, z += dzStep)
                {
                    int idx = row + x;
                    if (z < zBuf[idx])
                    {
                        zBuf[idx] = z;
                        buf[idx] = color;
                    }
                }
            }
        }
    }
}

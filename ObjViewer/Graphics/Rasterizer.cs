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
            _width  = width;
            _height = height;
            _bitmap     = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            _zBuffer    = new float[width * height];
            _backBuffer = new int[width * height];
        }

        public WriteableBitmap Bitmap => _bitmap;
        public int Width  => _width;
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
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx)  { err += dx; y0 += sy; }
            }
        }

        public void DrawTriangle(Math.Vector4 v0, Math.Vector4 v1, Math.Vector4 v2, int color)
        {
            if (v0.Y > v1.Y) { var t = v0; v0 = v1; v1 = t; }
            if (v0.Y > v2.Y) { var t = v0; v0 = v2; v2 = t; }
            if (v1.Y > v2.Y) { var t = v1; v1 = v2; v2 = t; }

            int yStart = (int)System.Math.Ceiling(v0.Y);
            int yEnd   = (int)System.Math.Ceiling(v2.Y);
            if (yStart >= yEnd) return;

            int w = _width, h = _height;
            float[] zBuf = _zBuffer;
            int[]   buf  = _backBuffer;

            float totalDY = v2.Y - v0.Y;
            float topDY   = v1.Y - v0.Y;
            float botDY   = v2.Y - v1.Y;

            float invTotal = totalDY > 0 ? 1f / totalDY : 0f;
            float invTop   = topDY   > 0 ? 1f / topDY   : 0f;
            float invBot   = botDY   > 0 ? 1f / botDY   : 0f;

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

                if (ax > bx) { float tmp = ax; ax = bx; bx = tmp; tmp = az; az = bz; bz = tmp; }

                int xStart = (int)System.Math.Ceiling(ax);
                int xEnd   = (int)System.Math.Floor(bx);

                if (xStart > xEnd || xStart >= w || xEnd < 0) continue;
                if (xStart < 0) xStart = 0;
                if (xEnd >= w)  xEnd   = w - 1;

                float dzStep = (xEnd > xStart) ? (bz - az) / (bx - ax) : 0f;
                float z = az + (xStart - ax) * dzStep;
                int row = y * w;

                for (int x = xStart; x <= xEnd; x++, z += dzStep)
                {
                    int idx = row + x;
                    if (z < zBuf[idx])
                    {
                        zBuf[idx] = z;
                        buf[idx]  = color;
                    }
                }
            }
        }
    }
}

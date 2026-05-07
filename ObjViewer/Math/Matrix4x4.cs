namespace ObjViewer.Math
{
    public class Matrix4x4
    {
        public float[,] Data { get; private set; }

        public Matrix4x4()
        {
            Data = new float[4, 4];
            Data[0, 0] = Data[1, 1] = Data[2, 2] = Data[3, 3] = 1f;
        }

        private Matrix4x4(float[,] data)
        {
            Data = data;
        }

        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
        {
            float[,] ad = a.Data, bd = b.Data;
            float[,] rd = new float[4, 4];

            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
            {
                float s = 0;
                for (int k = 0; k < 4; k++)
                    s += ad[i, k] * bd[k, j];
                rd[i, j] = s;
            }
            return new Matrix4x4(rd);
        }

        public static Vector4 operator *(Matrix4x4 m, Vector4 v)
        {
            float[,] d = m.Data;
            return new Vector4(
                d[0, 0] * v.X + d[0, 1] * v.Y + d[0, 2] * v.Z + d[0, 3] * v.W,
                d[1, 0] * v.X + d[1, 1] * v.Y + d[1, 2] * v.Z + d[1, 3] * v.W,
                d[2, 0] * v.X + d[2, 1] * v.Y + d[2, 2] * v.Z + d[2, 3] * v.W,
                d[3, 0] * v.X + d[3, 1] * v.Y + d[3, 2] * v.Z + d[3, 3] * v.W
            );
        }

        public static Matrix4x4 CreateTranslation(float x, float y, float z)
        {
            var d = new float[4, 4];
            d[0, 0] = d[1, 1] = d[2, 2] = d[3, 3] = 1f;
            d[0, 3] = x; d[1, 3] = y; d[2, 3] = z;
            return new Matrix4x4(d);
        }

        public static Matrix4x4 CreateScale(float x, float y, float z)
        {
            var d = new float[4, 4];
            d[0, 0] = x; d[1, 1] = y; d[2, 2] = z; d[3, 3] = 1f;
            return new Matrix4x4(d);
        }

        public static Matrix4x4 CreateRotationX(float angle)
        {
            float cos = (float)System.Math.Cos(angle);
            float sin = (float)System.Math.Sin(angle);
            var d = new float[4, 4];
            d[0, 0] = 1f; d[3, 3] = 1f;
            d[1, 1] = cos; d[1, 2] = -sin;
            d[2, 1] = sin; d[2, 2] = cos;
            return new Matrix4x4(d);
        }

        public static Matrix4x4 CreateRotationY(float angle)
        {
            float cos = (float)System.Math.Cos(angle);
            float sin = (float)System.Math.Sin(angle);
            var d = new float[4, 4];
            d[1, 1] = 1f; d[3, 3] = 1f;
            d[0, 0] = cos; d[0, 2] = sin;
            d[2, 0] = -sin; d[2, 2] = cos;
            return new Matrix4x4(d);
        }

        public static Matrix4x4 CreateRotationZ(float angle)
        {
            float cos = (float)System.Math.Cos(angle);
            float sin = (float)System.Math.Sin(angle);
            var d = new float[4, 4];
            d[2, 2] = 1f; d[3, 3] = 1f;
            d[0, 0] = cos; d[0, 1] = -sin;
            d[1, 0] = sin; d[1, 1] = cos;
            return new Matrix4x4(d);
        }

        public static Matrix4x4 CreateView(Vector4 eye, Vector4 target, Vector4 up)
        {
            Vector4 zAxis = Vector4.Normalize(Vector4.Subtract(eye, target));
            Vector4 xAxis = Vector4.Normalize(Vector4.Cross(up, zAxis));
            Vector4 yAxis = Vector4.Cross(zAxis, xAxis);

            var d = new float[4, 4];
            d[0, 0] = xAxis.X; d[0, 1] = xAxis.Y; d[0, 2] = xAxis.Z; d[0, 3] = -Vector4.Dot(xAxis, eye);
            d[1, 0] = yAxis.X; d[1, 1] = yAxis.Y; d[1, 2] = yAxis.Z; d[1, 3] = -Vector4.Dot(yAxis, eye);
            d[2, 0] = zAxis.X; d[2, 1] = zAxis.Y; d[2, 2] = zAxis.Z; d[2, 3] = -Vector4.Dot(zAxis, eye);
            d[3, 3] = 1f;
            return new Matrix4x4(d);
        }

        public static Matrix4x4 CreatePerspective(float fov, float aspect, float zNear, float zFar)
        {
            float tanHalf = (float)System.Math.Tan(fov / 2.0);
            var d = new float[4, 4];
            d[0, 0] = 1f / (aspect * tanHalf);
            d[1, 1] = 1f / tanHalf;
            d[2, 2] = zFar / (zNear - zFar);
            d[2, 3] = (zNear * zFar) / (zNear - zFar);
            d[3, 2] = -1f;
            return new Matrix4x4(d);
        }

        public static Matrix4x4 CreateViewport(float width, float height, float xMin, float yMin)
        {
            var d = new float[4, 4];
            d[0, 0] = width  / 2f;
            d[0, 3] = xMin + width  / 2f;
            d[1, 1] = -height / 2f;
            d[1, 3] = yMin + height / 2f;
            d[2, 2] = 1f;
            d[3, 3] = 1f;
            return new Matrix4x4(d);
        }
    }
}

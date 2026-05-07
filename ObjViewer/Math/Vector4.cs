using System;

namespace ObjViewer.Math;

public struct Vector4
{
    public float X;
    public float Y;
    public float Z;
    public float W;

    public Vector4(float x, float y, float z, float w = 1.0f)
    {
        X = x;
        Y = y;
        Z = z;
        W = w;
    }

    public static float Dot(Vector4 a, Vector4 b)
    {
        return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    public static Vector4 Cross(Vector4 a, Vector4 b)
    {
        return new Vector4(
            a.Y * b.Z - a.Z * b.Y,
            a.Z * b.X - a.X * b.Z,
            a.X * b.Y - a.Y * b.X,
            0.0f
        );
    }

    public static Vector4 Normalize(Vector4 v)
    {
        float length = (float)System.Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
        if (length == 0) return new Vector4(0, 0, 0, v.W);
        return new Vector4(v.X / length, v.Y / length, v.Z / length, v.W);
    }

    public static Vector4 Subtract(Vector4 a, Vector4 b)
    {
        return new Vector4(a.X - b.X, a.Y - b.Y, a.Z - b.Z, a.W);
    }

    public static Vector4 Add(Vector4 a, Vector4 b)
    {
        return new Vector4(a.X + b.X, a.Y + b.Y, a.Z + b.Z, a.W);
    }

    public static Vector4 Multiply(Vector4 v, float scalar)
    {
        return new Vector4(v.X * scalar, v.Y * scalar, v.Z * scalar, v.W);
    }

    public static Vector4 Reflect(Vector4 L, Vector4 N)
    {
        // Формула: R = L - 2 * (L * N) * N
        float dot = Dot(L, N);
        return Subtract(L, Multiply(N, 2.0f * dot));
    }
}

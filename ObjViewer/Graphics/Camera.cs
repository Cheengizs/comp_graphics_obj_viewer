using ObjViewer.Math;

namespace ObjViewer.Graphics
{
    public class Camera
    {
        public Vector4 Eye { get; set; } = new Vector4(0, 0, 5);
        public Vector4 Target { get; set; } = new Vector4(0, 0, 0);
        public Vector4 Up { get; set; } = new Vector4(0, 1, 0);
        
        public float Fov { get; set; } = (float)(System.Math.PI / 4.0);
        public float ZNear { get; set; } = 0.1f;
        public float ZFar { get; set; } = 100.0f;

        public Matrix4x4 GetViewMatrix()
        {
            return Matrix4x4.CreateView(Eye, Target, Up);
        }

        public Matrix4x4 GetProjectionMatrix(float aspect)
        {
            return Matrix4x4.CreatePerspective(Fov, aspect, ZNear, ZFar);
        }

        public void Move(Vector4 direction, float amount)
        {
            Vector4 offset = Vector4.Multiply(direction, amount);
            Eye = Vector4.Add(Eye, offset);
            Target = Vector4.Add(Target, offset);
        }

        public Vector4 GetForward()
        {
            return Vector4.Normalize(Vector4.Subtract(Target, Eye));
        }

        public Vector4 GetRight()
        {
            return Vector4.Normalize(Vector4.Cross(GetForward(), Up));
        }
    }
}

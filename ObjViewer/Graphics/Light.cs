using ObjViewer.Math;

namespace ObjViewer.Graphics
{
    public class Light
    {
        public Vector4 Direction { get; set; }
        public float Intensity { get; set; }

        public Light(Vector4 direction, float intensity = 1.0f)
        {
            Direction = Vector4.Normalize(direction);
            Intensity = intensity;
        }
    }
}

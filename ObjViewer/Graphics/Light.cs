using ObjViewer.Math;

namespace ObjViewer.Graphics
{
    public class Light
    {
        public Vector4 Direction { get; set; }
        public float AmbientK { get; set; } = 0.2f; // ka [cite: 314]
        public float DiffuseK { get; set; } = 0.6f; // kd [cite: 336]
        public float SpecularK { get; set; } = 0.5f; // ks [cite: 365]
        public float Shininess { get; set; } = 32.0f; // α (блеск) [cite: 367]

        public Light(Vector4 direction)
        {
            Direction = Vector4.Normalize(direction);
        }
    }
}

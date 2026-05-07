
using ObjViewer.Math;

namespace ObjViewer.Models;

public class Model3D
{
    public List<Vector4> Vertices { get; set; } = new List<Vector4>();
    
    public List<int[]> Faces { get; set; } = new List<int[]>();
}

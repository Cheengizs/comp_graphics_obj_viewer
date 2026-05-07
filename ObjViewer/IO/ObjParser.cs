using System.Globalization;
using System.IO;
using ObjViewer.Math;
using ObjViewer.Models;

namespace ObjViewer.IO;

public class ObjParser
{
    public static Model3D Parse(string filePath)
    {
        var model = new Model3D();
        var lines = File.ReadAllLines(filePath);

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;

            if (parts[0] == "v")
            {
                float x = float.Parse(parts[1], CultureInfo.InvariantCulture);
                float y = float.Parse(parts[2], CultureInfo.InvariantCulture);
                float z = float.Parse(parts[3], CultureInfo.InvariantCulture);
                
                model.Vertices.Add(new Vector4(x, y, z, 1.0f)); 
            }
            else if (parts[0] == "f")
            {
                var faceIndices = new int[parts.Length - 1];
                for (int i = 1; i < parts.Length; i++)
                {
                    var vertexData = parts[i].Split('/');
                    
                    int vertexIndex = int.Parse(vertexData[0]) - 1;
                    faceIndices[i - 1] = vertexIndex;
                }
                model.Faces.Add(faceIndices);
            }
        }

        return model;
    }
}

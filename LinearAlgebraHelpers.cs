using UnityEngine;

public static class LinearAlgebraHelpers
{
    public static Vector3Int Rotate90(Vector3Int vector, Vector3Int axis, bool clockwise)
    {
        //not using unity's built in cross/dot product because they don't have them for Vector3Int
        Vector3Int cross = CrossVector3Int(axis, vector);
        if (!clockwise)
        {
            cross = -cross;
        }
        int dot = DotVector3Int(axis, vector);
        return cross + axis * dot;
    }

    public static Vector3Int CrossVector3Int(Vector3Int a, Vector3Int b)
    {
        Vector3Int cross = new Vector3Int(a.y * b.z - a.z * b.y,
                                         a.z * b.x - a.x * b.z,
                                         a.x * b.y - a.y * b.x);
        return cross;
    }

    public static int DotVector3Int(Vector3Int a, Vector3Int b)
    {
        int dot = a.x * b.x + a.y * b.y + a.z * b.z;
        return dot;
    }
}

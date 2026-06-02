using System;
using UnityEngine;

public struct CubeLayer
{
    public Axis axis;
    public int offset;
    public CubeLayer(Axis axis, int offset)
    {
        this.axis = axis;
        this.offset = offset;
    }

    public Vector3 GetAxisVector()
    {
        Vector3 axisVector = axis switch
        {
            Axis.X => new Vector3(1, 0, 0),
            Axis.Y => new Vector3(0, 1, 0),
            Axis.Z => new Vector3(0, 0, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "")
        };
        return axisVector;
    }

    public Vector3Int GetAxisVectorInt()
    {
        Vector3Int axisVector = axis switch
        {
            Axis.X => new Vector3Int(1, 0, 0),
            Axis.Y => new Vector3Int(0, 1, 0),
            Axis.Z => new Vector3Int(0, 0, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "")
        };
        return axisVector;
    }

    public Vector3Int[] GetOtherAxisVectors()
    {
        if (axis == Axis.X)
        {
            return new Vector3Int[] { Vector3Int.up, Vector3Int.down, Vector3Int.forward, Vector3Int.back };
        }
        if(axis == Axis.Y)
        {
            return new Vector3Int[] { Vector3Int.right, Vector3Int.left, Vector3Int.forward, Vector3Int.back };
        }
        return new Vector3Int[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down };
    }
}

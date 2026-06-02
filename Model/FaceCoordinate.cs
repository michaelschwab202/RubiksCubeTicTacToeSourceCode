using System;
using UnityEngine;
/***********
 * FACE COORDINATE
 * 
 * A Face coordinate is a way to describe the position of a tile on CubeBoard.
 * It has a 2D and 3D component-- a Vector2Int coordinate, and Vector3Int faceNormal.
 * A face coordinate's faceNormal describes the normal vector of the face the tile sits on.
 * The Vector2Int coordinate describes its position in the 2D grid that the CubeBoard's face makes.
 * 
 * Besides the specification of the coordinate object, this class also has a 
 * collection of helper methods to bridge the gap between FaceCoordinate and CubeBoard
 * When you'd rather be using face coordinates than Cube Coordinates, these methods will be helpful
 * in converting between the two and in retrieving tokens from tiles
 */
public struct FaceCoordinate
{
    public Vector3Int faceNormal;
    public Vector2Int coordinate;

    public FaceCoordinate(Vector3Int faceNormal, Vector2Int coordinate)
    {
        this.faceNormal = faceNormal;
        this.coordinate = coordinate;
    }

    public static bool IsInBounds(CubeBoard cubeBoard, FaceCoordinate coordinate)
    {
        int n = cubeBoard.n;
        return coordinate.coordinate.x >= 0 && coordinate.coordinate.x < n && coordinate.coordinate.y >= 0 && coordinate.coordinate.y < n;
    }

    public static Token GetToken(CubeBoard cubeBoard, FaceCoordinate coordinate)
    {
        Vector3Int cubeCoordinate = ToCubeCoordinate(cubeBoard, coordinate.coordinate, coordinate.faceNormal);
        Token token = cubeBoard.GetSubCube(cubeCoordinate).GetToken(coordinate.faceNormal);
        return token;
    }

    public static Vector3Int ToCubeCoordinate(CubeBoard cubeBoard, Vector2Int coordinate, Vector3Int faceNormal)
    {
        int n = cubeBoard.n;
        int fixedAxisValue = faceNormal.x == -1 || faceNormal.y == -1 || faceNormal.z == -1 ? 0 : n - 1;
        Axis fixedAxis = faceNormal.x != 0 ? Axis.X : (faceNormal.y != 0 ? Axis.Y : Axis.Z);
        switch (fixedAxis)
        {
            case Axis.X:
                return new Vector3Int(fixedAxisValue, coordinate.x, coordinate.y);
            case Axis.Y:
                return new Vector3Int(coordinate.x, fixedAxisValue, coordinate.y);
            case Axis.Z:
                return new Vector3Int(coordinate.x, coordinate.y, fixedAxisValue);
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    public static FaceCoordinate ToFaceCoordinate(Vector3Int cubeCoordinate, Vector3Int faceNormal)
    {
        Vector2Int coordinate;
        if (faceNormal.x == 1 || faceNormal.x == -1)
        {
            coordinate = new Vector2Int(cubeCoordinate.y, cubeCoordinate.z);
        }
        else if (faceNormal.y == 1 || faceNormal.y == -1)
        {
            coordinate = new Vector2Int(cubeCoordinate.x, cubeCoordinate.z);
        }
        else
        {
            coordinate = new Vector2Int(cubeCoordinate.x, cubeCoordinate.y);
        }

        return new FaceCoordinate(faceNormal, coordinate);
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * CubeBoard — geometry, terminology, coordinates.
 *
 * GEOMETRY
 * Six Faces, each an n × n grid of sub-cubes. A Face rotates clockwise/counter-clockwise,
 * permuting which sub-cubes sit on it — a Face always shows n × n sub-cubes, but which
 * ones changes as the board is twisted.
 * In total, there's n^3 - (n-2)^3 subcubes
 *
 * TERMINOLOGY
 *   Face  -- one of the six sides of the CubeBoard.
 *   Tile  -- one side of a sub-cube (where a token sits). A sub-cube is itself a cube with
 *             6 tiles, but only outward-facing ones are playable: 3 on a corner, 2 on an
 *             edge, 1 on a center. Inward-facing tiles are never used.
 *   Twist -- a rotation of a Face of the CubeBoard
 *   Layer -- a collection of subcubes that are part of the same "twistable" set
 *                  Defined by an Axis enum and an offset
 *                    a layer's subcubes will one fixed component, defined by its axis
 *                    and the value of that fixed component is equal to the offset
 *                  e.g. layer with axis X and offset = 1 will have all subcubes with coordinates (1,y,z)
 *                  
 *
 * COORDINATES
 *   There's two different types of coordinates used and it can get tricky.
 *   Cube Coordinate 
 *      A 3D position within the cube, with origin (0,0,0) at the cube's min-corner.
 *      These are how we designate positions of subcubes
 *   Face Coordinate
 *      A 2.5D position of a tile on the cube.
 *      The FaceCoordinate system is actually specified in a separate class, called FaceCoordinate,
 *          however its worth knowing about them here as well
 *      -Has a normal vector (x,y,z) which designates which face the coordinate is on.
 *      -And a 2d coordinate (x,y), which specifies the tile on that face
 *   
 *   We also designate each of the 6 Faces of CubeBoard with 3d vectors (x,y,z)
 *   Top side is (0,1,0), front side is (0,0,1), left side is (-1,0,0), etc.
 */
/// <summary>
/// A cube-shaped game board that twists like a Rubik's Cube: six rotatable faces of
/// sub-cubes. Twisting a face shuffles the sub-cubes — and any tokens on them — into
/// new positions.
/// </summary>
public class CubeBoard
{
    //Coordinate vector (x,y,z) gives the subcube object at that position on the cube
    //We use this rather than a 3d array because the BoardCube is "hollow", an nxnxn array would have wasted space
    Dictionary<Vector3Int, SubCube> subCubes;
    Dictionary<SubCube, Vector3Int> subCubeCoordinates;
    public int n { get; private set; }
    public IReadOnlyCollection<SubCube> SubCubeValues => subCubes.Values;
    public CubeBoard(int n)
    {
        this.n = n;
        subCubes = new Dictionary<Vector3Int, SubCube>();
        subCubeCoordinates = new Dictionary<SubCube, Vector3Int>();

        List<Vector3Int> generatedSubCubeCoordinates = GenerateSubCubeCoordinates(n);
        foreach(Vector3Int subCubeCoordinate in generatedSubCubeCoordinates)
        {
            List<Vector3Int> validTileDirections = new List<Vector3Int>();

            if(subCubeCoordinate.x == 0)
            {
                validTileDirections.Add(new Vector3Int(-1, 0, 0));
            }
            else if(subCubeCoordinate.x == n-1)
            {
                validTileDirections.Add(new Vector3Int(1, 0, 0));
            }
            if (subCubeCoordinate.y == 0)
            {
                validTileDirections.Add(new Vector3Int(0, -1, 0));
            }
            else if (subCubeCoordinate.y == n - 1)
            {
                validTileDirections.Add(new Vector3Int(0, 1, 0));
            }

            if (subCubeCoordinate.z == 0)
            {
                validTileDirections.Add(new Vector3Int(0, 0, -1));
            }
            else if (subCubeCoordinate.z == n - 1)
            {
                validTileDirections.Add(new Vector3Int(0, 0, 1));
            }
            SubCube newSubCube = new SubCube(validTileDirections);
            subCubes[subCubeCoordinate] = newSubCube;
            subCubeCoordinates[newSubCube] = subCubeCoordinate;
        }
    }
 
    //Twisting a Face of the CubeBoard in clockwise/counterclockwise direction around its axis by 90 degrees
    //We select the subcubes in a layer, and rotate their coordinates 90 degrees in a direction
        //To do this, we first transform  the subcube coordinate so that the cubeBoard's center is considered the origin
        //Then, after doing the rotation, we transform the coordinate back into the typical Cube Coordinate system
    public void Twist(CubeLayer layer, bool clockwise)
    {
        List<Vector3Int> layerCoordinates = GetLayerCoordinates(layer);
        List<Vector3Int> transformedCoordinates = new List<Vector3Int>();
        Vector3Int axisOfRotation = layer.axis == Axis.X ? new Vector3Int(1, 0, 0) : (layer.axis == Axis.Y ? new Vector3Int(0, 1, 0) : new Vector3Int(0, 0, 1));
        for(int i = 0; i < layerCoordinates.Count; i++)
        { 
            //Here, we are rotating the coordinate of a subcube
            //we first transform it to a different coordinate space where the center of the cube is the origin,
            //rather than the min-corner of the cube
            Vector3Int transformedCoordinate = layerCoordinates[i];
            //doubling coordinate so we keep it as integers
            transformedCoordinate *= 2;
            transformedCoordinate -= new Vector3Int(n - 1, n - 1, n - 1);
            //doing the rotation
            transformedCoordinate = LinearAlgebraHelpers.Rotate90(transformedCoordinate, axisOfRotation, clockwise);
            //transforming back to our standard coordinate space
            transformedCoordinate += new Vector3Int(n - 1, n - 1, n - 1);
            transformedCoordinate /= 2;

            //finally, we record the rotated coordinate for later
            transformedCoordinates.Add(transformedCoordinate);
        }

        //we have the rotated coordinates, now we actually use them to rotate the subcubes
        List<SubCube> subcubesToMove = new List<SubCube>();
        for(int i = 0; i < layerCoordinates.Count; i++)
        {
            subcubesToMove.Add(subCubes[layerCoordinates[i]]);
        }
        for (int i = 0; i < transformedCoordinates.Count; i++)
        {
            subCubes[transformedCoordinates[i]] = subcubesToMove[i];
            //Although we've already rotated the coordinates of the subcube, the subcube object itself needs to rotate its tiles.
            subCubes[transformedCoordinates[i]].Rotate(layer.axis, clockwise);
            subCubeCoordinates[subcubesToMove[i]] = transformedCoordinates[i];
        }
    }

    //Returns all subcubes in a given layer
    public List<SubCube> GetLayerSubCubes(CubeLayer layer)
    {
        List<SubCube> layerSubCubes = new List<SubCube>();
        List<Vector3Int> coordinates = GetLayerCoordinates(layer);
        foreach(Vector3Int coordinate in coordinates)
        {
            layerSubCubes.Add(subCubes[coordinate]);
        }
        return layerSubCubes;
    }

    //Returns the coordinates of all subcubes in a given layer
    //TODO: this doesnt need to be re-calculated over and over, calculate once
    List<Vector3Int> GetLayerCoordinates(CubeLayer cubeLayer)
    {
        Axis axis = cubeLayer.axis;
        int offset = cubeLayer.offset;
        List<Vector3Int> layer = new List<Vector3Int>();

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                Vector3Int coordinate = axis switch
                {
                    Axis.X => new Vector3Int(offset, i, j),
                    Axis.Y => new Vector3Int(i, offset, j),
                    Axis.Z => new Vector3Int(i, j, offset),
                    _ => throw new ArgumentOutOfRangeException(nameof(axis))
                };
                if(subCubes.ContainsKey(coordinate))
                {
                    layer.Add(coordinate);
                }
            }
        }
        return layer;
    }

    //given n, generates the coordinates for all subcubes
    //TODO: this is needlessly inefficient, O(n^3) time
    private static List<Vector3Int> GenerateSubCubeCoordinates(int n)
    {
        List<Vector3Int> coordinates = new List<Vector3Int>();
        for (int x = 0; x < n; x++)
        {
            for (int y = 0; y < n; y++)
            {
                for (int z = 0; z < n; z++)
                {
                    bool onSurface = x == 0 || x == n - 1 ||
                                     y == 0 || y == n - 1 ||
                                     z == 0 || z == n - 1;
                    if (onSurface)
                    {
                        coordinates.Add(new Vector3Int(x, y, z));
                    }
                }
            }
        }
        return coordinates;
    }

    //Given a coordinate, returns the coordinate at that subcube
    //Note, does not check if subcube exists at that coordinate
    public SubCube GetSubCube(Vector3Int coordinate)
    {
        return subCubes[coordinate];
    }

    //Given a subcube, returns the cube coordinate for where that subcube is in the cubeboard
    public Vector3Int GetSubCubeCoordinate(SubCube subCube)
    {
        return subCubeCoordinates[subCube];
    }
}



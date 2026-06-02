using UnityEngine;

/**
 * CUBE BOARD WORLD SPECIFICATION
 * For a cube board, provides further specification not detailed in the CubeBoard model regarding world Transform. 
 * Specifically, it details world scale and positioning.
 */
public struct CubeBoardWorldSpecification
{
    //The size of the cubeboard, i.e., one face of a cube board is 3x3 subcubes
    public int n;

    //Scalar for subcubes to calculate world scale
    public float subCubeScalar;

    //How big is the gap between each subcube?
    public float subCubeOffset;

    //Holds position of a subcube in the world
    public Vector3 cubeCenter;

    public CubeBoardWorldSpecification(int n, float subCubeScalar, float subCubeOffset, Vector3 cubeCenter)
    {
        this.n = n;
        this.subCubeScalar = subCubeScalar;
        this.cubeCenter = cubeCenter;
        this.subCubeOffset = subCubeOffset;
    }

    public Vector3 CubeCoordinateToWorldCoordinate(Vector3 cubeCoordinate)
    {
        float spacing = subCubeScalar * subCubeOffset;
        float half = (n - 1) / 2f;
        return (cubeCoordinate - new Vector3(half, half, half)) * spacing + cubeCenter;
    }
}

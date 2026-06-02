using System.Collections.Generic;
using System;
using UnityEngine;

public class SubCube
{
    //gives the token of a tile facing in a cardinal direction
    //Vector3Int is the direction the tile is facing
    //Token is the token placed on that tile
    Dictionary<Vector3Int, Token> tiles;

    public SubCube(List<Vector3Int> validTileDirections)
    {
        tiles = new Dictionary<Vector3Int, Token>();
        foreach (Vector3Int direction in validTileDirections)
        {
            tiles[direction] = Token.EMPTY;
        }
    }

    //We rotate clockwise/counterclockwise by 90 degrees along the given axis, denoted by the direction enum
    public void Rotate(Axis rotationAxis, bool clockwise)
    {
        Vector3Int axisOfRotation = rotationAxis == Axis.X ? new Vector3Int(1, 0, 0) : (rotationAxis == Axis.Y ? new Vector3Int(0, 1, 0) : new Vector3Int(0, 0, 1));
        Dictionary<Vector3Int, Token> newTiles = new Dictionary<Vector3Int, Token>();
        foreach(var (normal, token) in tiles)
        {
            newTiles[LinearAlgebraHelpers.Rotate90(normal, axisOfRotation, clockwise)] = token;
        }
        tiles = newTiles;
    }

    public bool IsTokenPlacedOnThisTile(Vector3Int normal)
    {
        return tiles.ContainsKey(normal) && tiles[normal] != Token.EMPTY;
    }

    public void SetToken(Vector3Int normal, Token token)
    {
        if(!tiles.ContainsKey(normal))
        {
            throw new ArgumentOutOfRangeException(nameof(normal), normal, "New tiles may not be added with SetToken function.");
        }
        tiles[normal] = token;
    }

    public Token GetToken(Vector3Int normal)
    {
        Token token;
        if(tiles.TryGetValue(normal, out token))
        {
            return token;
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(normal), normal, "");
        }
    }
    
    public bool IsValidTile(Vector3Int normal)
    {
        return tiles.ContainsKey(normal);
    }

    public bool IsTileOccupied(Vector3Int normal)
    {
        return tiles[normal] != Token.EMPTY;
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/********************************
 * GAME CONTROL
 * 
 * The control layer in our model-view-control system. 
 * Acts as arbiter between model and view, and controls game logic like win detection and player turns
 * For more information about terminology regarding cube boards, subcubes, etc., 
 *      please look at the documentation at the top of CubeBoard.cs
 * 
 * GENERAL FLOW OF GAME CONTROL
 *  At any point, it is one player's turn. We wait for an event from view layer.
 *  There's three main events from view layer: placing a token, starting the twist of the cube board, and finishing the twist of the cube board
 *      When a token placement event happens, we update the model and go to next player's turn, again waiting for events
 *      When a twist start is requested, if conditions are right, we allow the twist to happen on view layer
 *      When a twist finish happens, we apply the twist to the model layer, and check for win
 *          When a twist finishes, we go to next player's turn if the rules of the game are configured
 *              such that a twist counts as a player's turn
 *              (game rules are found in the static Instance of GameConfiguration)
 *  After either a token placement or twist finish, we check for a game win/draw
 *      If there is a win/draw, we call view to show the game over screen
 *      
 *  Example Game flows
 *  Start()->RequestPlaceToken()->PlaceToken()->CheckTileForWin()->NextPlayerTurn()...
 *  
 *  Start()->RequestTwistStart()->TwistFinish()->TwistModel()->CheckForWinAfterTwistFinish() ->NextPlayerTurn()
 *                                                                                        OR
 *                                                                                           ->[wait for next event]
 *********************************/
public class GameControl : MonoBehaviour
{
    public ViewManager viewManager;
    public CubeBoardView cubeBoardView;
    public TwistHandleManager twistHandleManager;
    Dictionary<SubCubeView, SubCube> subCubeViewToModel;
    Dictionary<SubCube, SubCubeView> subCubeModelToView;
    CubeBoard cubeBoard;

    public GameObject subCubeViewPrefab;
    [SerializeField] private CameraControl cameraControl;
    [Header("Game Rules")]
    public int n;
    public int numToWin;
    public bool doesTwistCountAsTurn;
    public bool clockWiseTwistsOnly;

    public Vector3 cubeCenter;
    public float subCubeScalar;
    public float subCubeOffset;

    public Camera cam;



    [SerializeField] private Token[] playerTokens;
    [SerializeField] private GameObject[] playerTokenObjects;

    public int totalPlayers;
    private int currentPlayer = 0;

    //Used if something went wrong in creating GameConfiguration
    private int defaultN = 3;
    private int defaultNumToWin = 3;
    private bool defaultDoesTwistCountAsTurn = true;
    private bool defaultClockwiseTwistOnly = true;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if(totalPlayers != playerTokenObjects.Length)
        {
            Debug.LogError("Total number of players does not equal token array length! Logic will break!");
        }
        if(totalPlayers != playerTokens.Length)
        {
            Debug.LogError("Total number of players does not equal token objects array length! Logic will break!");
        }

        //Reading from Game Configuration to set game rules
        n = GameConfiguration.Instance != null ? GameConfiguration.Instance.boardSize : defaultN;
        numToWin = GameConfiguration.Instance != null ? GameConfiguration.Instance.numToWin : defaultNumToWin;
        doesTwistCountAsTurn = GameConfiguration.Instance != null ? GameConfiguration.Instance.twistCountsAsTurn : defaultDoesTwistCountAsTurn;
        clockWiseTwistsOnly = GameConfiguration.Instance != null ? GameConfiguration.Instance.clockwiseTwistsOnly : defaultClockwiseTwistOnly;

        cubeBoard = new CubeBoard(n);
        subCubeModelToView = new Dictionary<SubCube, SubCubeView>();
        subCubeViewToModel = new Dictionary<SubCubeView, SubCube>();

        CubeBoardWorldSpecification boardSpecification = new CubeBoardWorldSpecification(n, subCubeScalar, subCubeOffset, cubeCenter);
        cameraControl.SetPosition(boardSpecification);

        //linking the subCubeViews to subCubeModels
        foreach (SubCube subCubeModel in cubeBoard.SubCubeValues)
        {
            Vector3Int subCubeIndex = cubeBoard.GetSubCubeCoordinate(subCubeModel);
            Vector3 subCubeWorldPosition = boardSpecification.CubeCoordinateToWorldCoordinate(subCubeIndex);
            SubCubeView subCubeView = Instantiate(subCubeViewPrefab, subCubeWorldPosition, Quaternion.identity).GetComponent<SubCubeView>();

            subCubeView.transform.localScale = new Vector3(boardSpecification.subCubeScalar, boardSpecification.subCubeScalar, boardSpecification.subCubeScalar);
            subCubeView.OnClick += RequestPlaceToken;
            subCubeViewToModel[subCubeView] = subCubeModel;
            subCubeModelToView[subCubeModel] = subCubeView;
            subCubeView.specification = boardSpecification;
        }

        //Creating the TwistHandles
        twistHandleManager.CreateTwistHandles(boardSpecification, clockWiseTwistsOnly);

        //subscribing to twistHandle click events
        List<TwistHandle> twistHandles = twistHandleManager.GetTwistHandles();
        foreach(TwistHandle twistHandle in twistHandles)
        {
            twistHandle.OnClick += RequestTwistStart;
        }
        cubeBoardView.OnFinishTwist += TwistFinish;
        twistHandleManager.ShowTwistHandles();
    }

    /******************************************/
    /***** HANDLING EVENTS FROM VIEW LAYER ****/
    /******************************************/

    //For when a player tries to place a token
    public void RequestPlaceToken(SubCubeView subCubeView, Vector3 clickPosition)
    {
        SubCube subCubeModel;
        Vector3 direction = clickPosition - subCubeView.transform.position;
        Vector3 axis = FindNearestAxis(direction);
        Vector3Int tileNormal = new Vector3Int(Mathf.FloorToInt(axis.x), Mathf.FloorToInt(axis.y), Mathf.FloorToInt(axis.z));

        //early exit: could not find subCubeModel from given subCubeView
        if (!subCubeViewToModel.TryGetValue(subCubeView, out subCubeModel))
        {
            Debug.LogWarning("Could not find subCubeView's model equivalent.");
            return;
        }
        //early exit: tile at given subcube with given normal does not exist
        if (!subCubeModel.IsValidTile(tileNormal))
        {
            Debug.LogWarning($"Invalid tile normal passed for placing token. Normal given: {tileNormal}");
            return;
        }
        //early exit: cube is in middle of twisting or tile is already occupied
        if (cubeBoardView.IsTwisting || subCubeModel.IsTileOccupied(tileNormal))
        {
            return;
        }
        //place token, check for win, then move to next player's turn
        PlaceToken(subCubeView, subCubeModel, tileNormal);
        if (CheckTileForWin(subCubeViewToModel[subCubeView], tileNormal))
        {
            PlayerWin(playerTokens[currentPlayer]);
        }
        NextPlayerTurn();
    }

    //For when a player tries to twist a layer of the cubeBoard
    //This only triggers the view's twist. We twist on the model layer
    //After view calls back to us
    public void RequestTwistStart(CubeLayer layer, bool clockwise)
    {
        if (cubeBoardView.IsTwisting) return;
        List<SubCube> subCubeModels = cubeBoard.GetLayerSubCubes(layer);
        List<SubCubeView> subCubeViews = new List<SubCubeView>();
        foreach (SubCube model in subCubeModels)
        {
            subCubeViews.Add(subCubeModelToView[model]);
        }
        cubeBoardView.StartTwist(subCubeViews, layer, clockwise);
    }

    void TwistFinish(CubeLayer twistLayer, bool twistClockwise)
    {
        TwistModel(twistLayer, twistClockwise);
        //Now see if any players won off that twist
        List<Token> winners = CheckForWinAfterTwist(twistLayer);
        if (winners.Count > 0)
        {
            if (winners.Count == totalPlayers)
            {
                Draw();
            }
            else if (winners.Count == 1)
            {
                PlayerWin(winners[0]);
            }
            else
            {
                MultiplePlayersWin(winners.ToArray());
            }
        }

        //Go to next player's turn, if that's this game's rules
        if(doesTwistCountAsTurn)
        {
            NextPlayerTurn();
        }
    }
    void NextPlayerTurn()
    {
        currentPlayer++;
        currentPlayer = currentPlayer % totalPlayers;
        viewManager.SetTurnMessage(playerTokens[currentPlayer]);
    }

    /***************************************/
    /**** MODIFYING MODEL LAYER ************/
    /***************************************/

    //Placing the current player's token on the subcube they chose, on that subcube's tile which has the normal vector tileNormal
    private void PlaceToken(SubCubeView view, SubCube model, Vector3Int tileNormal)
    {
        view.PlaceToken(playerTokenObjects[currentPlayer], tileNormal);
        model.SetToken(tileNormal, playerTokens[currentPlayer]);
    }

    //Calling for a twist of a layer of cubeBoard, either clockwise or counter clockwise
    void TwistModel(CubeLayer twistLayer, bool twistClockwise)
    {
        cubeBoard.Twist(twistLayer, twistClockwise);  // commit to model
    }

    /**************************/
    /*** HANDLING GAME OVER ***/
    /**************************/
    
    //Player with given token won, and he alone won
    private void PlayerWin(Token token)
    {
        viewManager.ShowGameOverMenu();
        viewManager.SetGameOverMessage($"{token} WINS!");
    }
    
    //Multiple players can win if a twist results in a win for multiple players
    //This is different than a draw where ALL players win...
    //Here, at least 2 players won, but not all players won
    private void MultiplePlayersWin(Token[] tokens)
    {
        string gameOverMessage = "";
        foreach(Token token in tokens)
        {
            gameOverMessage += $"{token} WINS!\n";
        }
        viewManager.ShowGameOverMenu();
        viewManager.SetGameOverMessage(gameOverMessage);
    }
    //For when two players win at the same time, only possible with a twist
    private void Draw()
    {
        viewManager.ShowGameOverMenu();
        viewManager.SetGameOverMessage("DRAW!");
    }
    
    /*************************/
    /*** WIN DETECTION *******/
    /*************************/
    
    //Check to see if a token placed on a subCube on the tile with normal tileNormal resulted in a win for that player
    //Should only be called after a token placement, use other win detection method for after a twist
    bool CheckTileForWin(SubCube subCube, Vector3Int tileNormal)
    {
        FaceCoordinate faceCoordinate = FaceCoordinate.ToFaceCoordinate(cubeBoard.GetSubCubeCoordinate(subCube), tileNormal);
        //we check each way this tile could result in a win, and return true if we found at least 1 win
        return CheckLine(faceCoordinate, new Vector2Int(1, 0))        //horizontal
               || CheckLine(faceCoordinate, new Vector2Int(0, 1))     //vertical
               || CheckLine(faceCoordinate, new Vector2Int(1, 1))     //diagonal
               || CheckLine(faceCoordinate, new Vector2Int(1, -1));   //diagonal
    }

    bool CheckTileForWin(FaceCoordinate faceCoordinate)
    {
        //we check each way this tile could result in a win, and return true if we found at least 1 win
        return CheckLine(faceCoordinate, new Vector2Int(1, 0))        //horizontal
               || CheckLine(faceCoordinate, new Vector2Int(0, 1))     //vertical
               || CheckLine(faceCoordinate, new Vector2Int(1, 1))     //diagonal
               || CheckLine(faceCoordinate, new Vector2Int(1, -1));   //diagonal
    }

    //Checks all relevant tiles in a layer to see if they resulted in a win
    //Returns a list of tokens because multiple players can win as result of twist
    List<Token> CheckForWinAfterTwist(CubeLayer layer)
    {
        Vector3Int[] relevantAxes = layer.GetOtherAxisVectors();
        List<Token> winners = new List<Token>();
        foreach (Vector3Int axis in relevantAxes)
        {
            int sliceValue = axis.x > 0 || axis.y > 0 || axis.z > 0 ? n - 1 : 0;
            Vector3Int basisVector = layer.offset * layer.GetAxisVectorInt() + axis * sliceValue;
            Vector3Int layerAxis = layer.GetAxisVectorInt();
            Vector3Int cross = new Vector3Int(
                layerAxis.y * axis.z - layerAxis.z * axis.y,
                layerAxis.z * axis.x - layerAxis.x * axis.z,
                layerAxis.x * axis.y - layerAxis.y * axis.x);
            Vector3Int variableVector = new Vector3Int(
                Mathf.Abs(cross.x), Mathf.Abs(cross.y), Mathf.Abs(cross.z));
            List<Vector3Int> subCubeCoordinates = new List<Vector3Int>();
            for (int i = 0; i < n; i++)
            {
                subCubeCoordinates.Add(basisVector + (variableVector * i));
            }
            List<Token> theseWinners = CheckForWinAfterTwistHelper(subCubeCoordinates, axis);
            foreach (Token token in theseWinners)
            {
                if (!winners.Contains(token))
                {
                    winners.Add(token);
                }
            }
        }
        return winners;
    }
    //Helper for CheckForWinAfterTwist. Takes one subset of the tiles that changed after a twist, and checks to see if any of them resulted in a win
    List<Token> CheckForWinAfterTwistHelper(List<Vector3Int> subCubeCoordinates, Vector3Int normalAxis)
    {
        List<FaceCoordinate> faceCoordinates = new List<FaceCoordinate>();
        foreach (Vector3Int subCubeCoordinate in subCubeCoordinates)
        {
            faceCoordinates.Add(FaceCoordinate.ToFaceCoordinate(subCubeCoordinate, normalAxis));
        }

        List<Token> winners = new List<Token>();
        HashSet<Token> visitedWinners = new HashSet<Token>();

        foreach (FaceCoordinate faceCoordinate in faceCoordinates)
        {
            bool isWinner = CheckTileForWin(faceCoordinate);
            if (isWinner)
            {
                winners.Add(FaceCoordinate.GetToken(cubeBoard, faceCoordinate));
                visitedWinners.Add(FaceCoordinate.GetToken(cubeBoard, faceCoordinate));
            }
        }
        return winners;
    }

    //Helper for win detection methods
    bool CheckLine(FaceCoordinate origin, Vector2Int step)
    {
        Token token = FaceCoordinate.GetToken(cubeBoard, origin);
        if (token == Token.EMPTY) return false;
        int count = 1
                  + CountDirection(origin, token, step)
                  + CountDirection(origin, token, -step);
        return count >= numToWin;
    }

    //Helper for CheckLine, which itself is a helper for win detection methods
    int CountDirection(FaceCoordinate origin, Token token, Vector2Int step)
    {
        int n = 0;
        var c = new FaceCoordinate(origin.faceNormal, origin.coordinate + step);
        while (FaceCoordinate.IsInBounds(cubeBoard,c) && FaceCoordinate.GetToken(cubeBoard,c) == token)
        {
            n++;
            c = new FaceCoordinate(origin.faceNormal, c.coordinate + step);
        }
        return n;
    }
    
    /****************************/
    /*** OTHER HELPER METHODS ***/
    /****************************/
    Vector3 FindNearestAxis(Vector3 direction)
    {
        Vector3[] axes = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        //finding the maximum dot product between camera's forward and the 6 axes will tell us the closest axis
        Vector3 bestAxis = Vector3.up;
        float maxDotProduct = -Mathf.Infinity;
        foreach (Vector3 axis in axes)
        {
            float thisDotProduct = Vector3.Dot(axis, direction);
            if (thisDotProduct > maxDotProduct)
            {
                bestAxis = axis;
                maxDotProduct = thisDotProduct;
            }
        }
        return bestAxis;
    }
}

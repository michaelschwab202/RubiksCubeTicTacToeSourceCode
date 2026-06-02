using UnityEngine;

public class GameConfiguration : MonoBehaviour
{
    public static GameConfiguration Instance { get; private set; }
    public int boardSize = 3;
    public int numToWin = 3;
    public bool twistCountsAsTurn = true;
    public bool clockwiseTwistsOnly = true;
    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}

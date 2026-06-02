using System.Collections.Generic;
using UnityEngine;



public class TwistHandleManager : MonoBehaviour
{
    [SerializeField] private GameObject twistHandlePrefab;
    int n;
    Dictionary<Vector3Int, List<GameObject>> twistHandles;

    Vector3Int cameraAxis;
    [SerializeField] private CameraControl cameraControl;
    private void Awake()
    {
        twistHandles = new Dictionary<Vector3Int, List<GameObject>>();
        cameraControl.OnLock += ShowTwistHandles;
        cameraControl.OnUnlock += HideTwistHandles;
    }

    public void CreateTwistHandles(CubeBoardWorldSpecification specification, bool clockwiseOnly)
    {
        this.n = specification.n;
        Axis[] axes = { Axis.X, Axis.Y, Axis.Z };
        Vector3Int[] nonXAxes = { new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
        Vector3Int[] nonYAxes = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
        Vector3Int[] nonZAxes = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0) };

        //in this loop, we create the twist handles for each layer. Each layer has a twist handle 1.For each axis x,y,z and 2.For each direction clockwise/counterclockwise
        //Each layer already has an axis that defines it. This is called the fixed axis.
        //  Then, we can choose an axis in which we are "facing"-the facing axis.
        //  Finally, we take the cross product of the two to get our final axis, the derivedAxis
        //  With these 3 axes, we can then define the position of the twistHandle in world space
        //      The position coordinate that correlates with the fixedAxis is equal to the layer's offset
        //      The position coordinate that correlates with the facingAxis equals n-1 if facingAxis is a positive vector, 0 otherwise
        //      The position coordinate that correlates with the derivedAxis equals n if derivedAxis is a positive vector, -1 otherwise
        // The above is for the clockwise twisthandle. For the counterclockwise twist handle, we do the same steps, except for the derived axis:
        //      (for counterclockwise)
        //      The position coordiante that correlates with the derivedAxis equals -1 if derivedAxis is a positive vector, n otherwise
        for (int i = 0; i < axes.Length; i++)
        {
            for (int offset = 0; offset < n; offset++)
            {
                Axis axis = axes[i];
                CubeLayer layer = new CubeLayer(axis, offset);
                Vector3Int fixedAxis = layer.GetAxisVectorInt();
                Vector3Int[] otherAxes = axis == Axis.X ? nonXAxes : (axis == Axis.Y ? nonYAxes : nonZAxes);
                foreach (Vector3Int facingAxis in otherAxes)
                {
                    Vector3Int positionCubeSpace = Vector3Int.zero;
                    positionCubeSpace += fixedAxis * layer.offset;

                    int facingAxisValue = facingAxis.x == 1 || facingAxis.y == 1 || facingAxis.z == 1 ? n - 1 : 0;
                    Vector3Int facingAxisAbs = new Vector3Int(Mathf.Abs(facingAxis.x), Mathf.Abs(facingAxis.y), Mathf.Abs(facingAxis.z));
                    positionCubeSpace += facingAxisAbs * facingAxisValue;

                    //cross product of fixedAxis and facingAxis
                    Vector3Int derivedAxis = new Vector3Int(fixedAxis.y * facingAxis.z - fixedAxis.z * facingAxis.y,
                                          fixedAxis.z * facingAxis.x - fixedAxis.x * facingAxis.z,
                                          fixedAxis.x * facingAxis.y - fixedAxis.y * facingAxis.x);

                    int derivedAxisValue = derivedAxis.x == 1 || derivedAxis.y == 1 || derivedAxis.z == 1 ? n : -1;
                    Vector3Int derivedAxisAbs = new Vector3Int(Mathf.Abs(derivedAxis.x), Mathf.Abs(derivedAxis.y), Mathf.Abs(derivedAxis.z));
                    positionCubeSpace += derivedAxisAbs * derivedAxisValue;

                    Vector3 positionWorldSpace = specification.CubeCoordinateToWorldCoordinate(positionCubeSpace);
                    Quaternion rotation = Quaternion.LookRotation(facingAxis, fixedAxis);
                    GameObject newTwistHandle = TwistHandleFactory(positionWorldSpace, rotation, layer, true);
                    if (!twistHandles.ContainsKey(facingAxis))
                    {
                        twistHandles[facingAxis] = new List<GameObject>();
                    }
                    twistHandles[facingAxis].Add(newTwistHandle);
                    newTwistHandle.SetActive(false);

                    //create the counterclockwise twist handle only if flag is false
                    if (clockwiseOnly) continue;
                    positionCubeSpace = Vector3Int.zero;
                    positionCubeSpace += fixedAxis * layer.offset;
                    positionCubeSpace += facingAxisAbs * facingAxisValue;
                    derivedAxisValue = derivedAxisValue == n ? -1 : n;
                    positionCubeSpace += derivedAxisAbs * derivedAxisValue;

                    Vector3 counterClockwisePositionWorldSpace = specification.CubeCoordinateToWorldCoordinate(positionCubeSpace);
                    Quaternion counterClockwiseRotation = Quaternion.LookRotation(facingAxis, -fixedAxis);
                    GameObject counterClockwiseTwistHandle = TwistHandleFactory(counterClockwisePositionWorldSpace, counterClockwiseRotation, layer, false);
                    twistHandles[facingAxis].Add(counterClockwiseTwistHandle);
                    counterClockwiseTwistHandle.SetActive(false);
                }
            }
        }
    }


    GameObject TwistHandleFactory(Vector3 position, Quaternion rotation, CubeLayer layer, bool clockwise)
    {
        GameObject newTwistHandle = Instantiate(twistHandlePrefab, position, rotation);
        TwistHandle handleComponent = newTwistHandle.GetComponent<TwistHandle>();
        handleComponent.cubeLayer = layer;
        handleComponent.isClockwise = clockwise;
        return newTwistHandle;
    }

    public void ShowTwistHandles()
    {
        Vector3 axis = cameraControl.GetCurrentAxis();
        Vector3Int axisInt = new Vector3Int(Mathf.FloorToInt(axis.x), Mathf.FloorToInt(axis.y), Mathf.FloorToInt(axis.z));
        axisInt = -axisInt;
        foreach (GameObject twistHandle in twistHandles[axisInt])
        {
            twistHandle.SetActive(true);
        }
        cameraAxis = axisInt;
    }

    public void HideTwistHandles()
    {
        if (!twistHandles.ContainsKey(cameraAxis)) return;
        foreach (GameObject twistHandle in twistHandles[cameraAxis])
        {
            twistHandle.SetActive(false);
        }
    }

    public List<TwistHandle> GetTwistHandles()
    {
        List<TwistHandle> handles = new List<TwistHandle>();
        foreach((Vector3Int coordinate, List<GameObject> handleObjects) in twistHandles)
        {
            foreach(GameObject handleObject in handleObjects)
            {
                handles.Add(handleObject.GetComponent<TwistHandle>());
            }
        }

        return handles;
    }
}

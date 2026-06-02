using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraControl : MonoBehaviour
{
    public event Action OnLock;
    public event Action OnUnlock;

    private Vector3 currentAxis;
    [SerializeField] private float sensitivity;

    [SerializeField] private Transform anchor;
    [SerializeField] private InputActionReference lookAction;
    [SerializeField] private InputActionReference unlockCameraAction;
    [SerializeField] private Transform cameraTransform;

    private bool isCameraLocked;
    Vector3[] cardinalAxes = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

    //members for slerp rotation when camera is locked
    private Quaternion startRotation;
    private Quaternion targetRotation;
    private float slerpTimeCount;
    [SerializeField] private float slerpRotationSpeed;

    private void Awake()
    {
        isCameraLocked = true;
        slerpTimeCount = 0f;
        currentAxis = FindNearestAxis(anchor.position - cameraTransform.position, new List<Vector3>(cardinalAxes));
    }

    // Update is called once per frame
    void Update()
    {
        if (unlockCameraAction.action.WasPressedThisFrame())
        {
            isCameraLocked = false;
            OnUnlock?.Invoke();
        }
        else if(unlockCameraAction.action.WasReleasedThisFrame())
        {
            List<Vector3> axes = new List<Vector3>(cardinalAxes);
            isCameraLocked = true;

            //we find a cardinal axis as our new forward axis, so that our camera faces a side of the cube head on
            Vector3 targetForwardAxis = FindNearestAxis(anchor.forward, axes);
            currentAxis = targetForwardAxis;
            OnLock?.Invoke();

            //now we find a cardinal axis for our right axis, which must be normal to whatever forward axis we found above
            List<Vector3> candidateRightAxes = new List<Vector3>();
            foreach(Vector3 axis in axes)
            {
                if(Vector3.Dot(axis, targetForwardAxis) == 0)
                {
                    candidateRightAxes.Add(axis);
                }
            }
            Vector3 targetRightAxis = FindNearestAxis(anchor.right, candidateRightAxes);
            
            slerpTimeCount = 0f;
            startRotation = anchor.rotation;
            Vector3 up = Vector3.Cross(targetForwardAxis, targetRightAxis);
            targetRotation = Quaternion.LookRotation(targetForwardAxis, up);
        }
        
        //If camera is unlocked, allow free rotation of camera
        if (!isCameraLocked)
        {
            Vector2 mousePositionDelta = lookAction.action.ReadValue<Vector2>();
            Quaternion yaw = Quaternion.AngleAxis(mousePositionDelta.x * sensitivity, Vector3.up);
            anchor.rotation = yaw * anchor.rotation;

            Quaternion pitch = Quaternion.AngleAxis(mousePositionDelta.y * sensitivity, anchor.right);
            anchor.rotation = pitch * anchor.rotation;
        }
        //When camera is locked, smoothly rotate to align camera with target axis
        else
        {
            anchor.rotation = Quaternion.Slerp(startRotation, targetRotation, slerpTimeCount);
            slerpTimeCount += Time.deltaTime * slerpRotationSpeed;
        }
    }

    Vector3 FindNearestAxis(Vector3 direction, List<Vector3> axes)
    {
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

    public Vector3 GetCurrentAxis()
    {
        return currentAxis;
    }

    public void SetPosition(CubeBoardWorldSpecification specification)
    {
        //TODO:magic number
        transform.position = specification.cubeCenter + (Vector3.back * specification.n) - new Vector3(0,0,1);
    }
}

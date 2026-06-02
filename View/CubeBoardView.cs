using System;
using System.Collections.Generic;
using UnityEngine;

public class CubeBoardView : MonoBehaviour
{
    public Transform twistAnchor;
    public bool IsTwisting { get; private set; }
    float twistElapsed;
    Quaternion twistStartRotation;
    Quaternion twistTargetRotation;
    List<SubCubeView> twistingViews;
    CubeLayer twistLayer;
    bool twistClockwise;
    public Vector3 cubeCenter;
    [SerializeField] Transform cubeRoot;      // original parent of the views
    [SerializeField] float twistDuration = 0.25f;

    public event Action<CubeLayer, bool> OnFinishTwist;
    // Update is called once per frame
    void Update()
    {
        if (!IsTwisting) return;

        twistElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(twistElapsed / twistDuration);
        t = Mathf.SmoothStep(0f, 1f, t);
        twistAnchor.rotation = Quaternion.Slerp(twistStartRotation, twistTargetRotation, t);

        if (twistElapsed >= twistDuration)
            FinishTwist();
    }

    public void StartTwist(List<SubCubeView> subCubeViews, CubeLayer layer, bool clockwise)
    {
        Vector3 averagePosition = Vector3.zero;
        foreach (SubCubeView subCubeView in subCubeViews)
        {
            averagePosition += subCubeView.transform.position;
        }
        averagePosition /= subCubeViews.Count;

        twistAnchor.position = averagePosition;
        twistAnchor.rotation = Quaternion.identity;
        //parenting all the views to the twistAnchor
        foreach (SubCubeView view in subCubeViews)
        {
            view.transform.parent = twistAnchor;
        }

        //Now we start the SLERP which will continue in Update()
        // axis perpendicular to the layer, in world space
        Vector3 axis = layer.GetAxisVector();
        float angle = clockwise ? 90f : -90f;
        twistStartRotation = Quaternion.identity;
        twistTargetRotation = Quaternion.AngleAxis(angle, axis);
        twistElapsed = 0f;
        twistingViews = subCubeViews;
        twistLayer = layer;
        twistClockwise = clockwise;
        IsTwisting = true;
    }

    public void FinishTwist()
    {
        twistAnchor.rotation = twistTargetRotation;   // snap to exact 90°
        foreach (SubCubeView view in twistingViews)
            view.transform.parent = cubeRoot;         // unparent back
        IsTwisting = false;
        twistingViews = null;
        //notify subscribers that twist is done
        OnFinishTwist.Invoke(twistLayer, twistClockwise);
    }
}

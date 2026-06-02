using System;
using UnityEngine;

public class SubCubeView : Widget
{
    public CubeBoardWorldSpecification specification;
    public event Action<SubCubeView, Vector3> OnClick;
    private Material material;
    [SerializeField] private Color regularColor;
    [SerializeField] private Color hoverColor;
    private void Awake()
    {
        material = GetComponent<Renderer>().material;
    }
    /// <summary>
    /// Instantiates a token gameobject, places it at an appropiate position and parents it to this gameObject's transform
    /// </summary>
    /// <param name="token"></param>
    /// <param name="faceNormal"></param>
    public void PlaceToken(GameObject token, Vector3 faceNormal)
    {
        
        GameObject tokenObject = Instantiate(token,transform);
        tokenObject.transform.position = transform.position + (faceNormal * specification.subCubeScalar / 2f);
        tokenObject.transform.forward = tokenObject.transform.position - transform.position;
    }

    public override void Click(Vector3 clickPosition)
    {
        OnClick?.Invoke(this, clickPosition);
    }

    public override void MouseHover()
    {
        material.color = hoverColor;
    }

    public override void MouseUnHover()
    {
        material.color = regularColor;
    }
}

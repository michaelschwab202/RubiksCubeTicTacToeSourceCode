using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class TwistHandle : Widget
{
    [SerializeField] private Color hoverColor;
    [SerializeField] private Color regularColor;
    private SpriteRenderer sprite;
    public CubeLayer cubeLayer;
    public bool isClockwise;
    public event Action<CubeLayer, bool> OnClick;
    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }
    private void Start()
    {
        
    }

    public override void MouseHover()
    {
        sprite.color = hoverColor;
    }
    public override void MouseUnHover()
    {
        sprite.color = regularColor;
    }
    public override void Click(Vector3 clickPosition)
    {
        OnClick?.Invoke(cubeLayer, isClockwise);
    }
}

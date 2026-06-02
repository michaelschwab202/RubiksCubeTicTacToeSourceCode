using UnityEngine;

public abstract class Widget : MonoBehaviour
{
    public abstract void Click(Vector3 clickPosition);
    public abstract void MouseHover();
    public abstract void MouseUnHover();
}

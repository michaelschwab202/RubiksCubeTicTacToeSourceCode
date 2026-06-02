using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
public class ViewManager : MonoBehaviour
{
    public Camera cam;
    public GameObject gameOverMenu;

    [SerializeField] private TextMeshProUGUI turnMessage;
    [SerializeField] private TextMeshProUGUI gameOverMessage;

    Widget lastHoveredWidget;
    // Update is called once per frame
    void Update()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(mousePos);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider.GetComponent<Widget>() != null)
        {
            Widget widget = hit.collider.GetComponent<Widget>();
            //MOUSE CLICK EVENTS
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                widget.Click(hit.point);
            }
            //MOUSE HOVER EVENTS
            if (lastHoveredWidget != null)
            {
                lastHoveredWidget.MouseUnHover();
            }
            widget.MouseHover();
            lastHoveredWidget = widget;
        }
        //Mouse raycast hits nothing
        else
        {
            if (lastHoveredWidget == null) return;
            lastHoveredWidget.MouseUnHover();
            lastHoveredWidget = null;
        }
    }

    public void ShowGameOverMenu()
    {
        gameOverMenu.SetActive(true);
    }
    public void SetGameOverMessage(string message)
    {
        gameOverMessage.text = message;  
    }
    public void SetTurnMessage(Token token)
    {
        turnMessage.text = $"{token}'s Turn";
    }
}

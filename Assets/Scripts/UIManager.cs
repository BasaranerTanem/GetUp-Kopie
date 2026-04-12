using UnityEngine;
    
public class UIManager : MonoBehaviour
{
    public GameObject[] panels;

    public void ShowPanel(GameObject panelToShow)
    {
        // hide all
        foreach (GameObject p in panels)
        {
            p.SetActive(false);
        }

        // show selected
        panelToShow.SetActive(true);
    }
}


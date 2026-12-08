using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoverAPlanet : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public int planetNumber;
    public ShipOrbit orbit;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Vector3 save = new Vector3();
        save = transform.position;
        transform.SetParent(GameObject.Find("Planet Selection UI").transform);
        transform.position = save;
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        print("entered: " + planetNumber);
        if (!orbit.going)
        {
            if (planetNumber == 1)
            {
                orbit.call2 = true;
                LevelTracker.level = "Level 1";
            }

            if (planetNumber == 2)
            {
                orbit.call1 = true;
                LevelTracker.level = "Level 1";
            }

            if (planetNumber == 3)
            {
                orbit.call3 = true;
                LevelTracker.level = "Level 1";
            }

            if (planetNumber == 4)
            {
                orbit.call4 = true;
                LevelTracker.level = "Level 1";
            }

            if (planetNumber == 5)
            {
                orbit.call5 = true;
                LevelTracker.level = "Level 1";
            }
        }

        
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        LevelTracker.level = "Level 1";
    }
}

using UnityEngine;

public class checkInWall : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnTriggerStay(Collider other)
    {
        if (other.name == "back")
        {
            Move3Dnew.inWall = true;
            print("Back in");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.name == "back")
        {
            Move3Dnew.inWall = false;
        }
    }
}

using UnityEngine;

public class CombineUI : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Vector3 save = new Vector3();
        save = transform.position;
        transform.SetParent(GameObject.Find("UI").transform);
        transform.position = save;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public class CleanText : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Scene currentScene = SceneManager.GetActiveScene();

        if ((currentScene.name == "Forest level") || (currentScene.name == "Desert level"))
        {
            this.gameObject.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

using Unity.VisualScripting;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class RescuePerson : MonoBehaviour
{
    public GameObject player;
    public GameObject person;

    public float timer;
    public float checkpoints;

    public float lastDistance;

    public float slider;

    public float victoryAmount;

    public bool done = false;

    public GameObject[] people;

    public RectTransform progressBar;

    public GameObject progressBack;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //timer += Time.deltaTime;
        if (checkpoints >= victoryAmount && !done)
        {
            Collected();
            done = true;
        }
    }
    void OnTriggerStay(Collider other)
    {
        progressBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, (checkpoints * 64f));
        
        if (other != null && other.name == "Space Ship") 
        {
            progressBack.gameObject.SetActive(true);
            timer += Time.deltaTime;
            if (timer > 1)
            {
                timer = 0;
                //print(timer % 1);
                
                print("checkpoint: " + checkpoints + "Distance: " + Vector3.Distance(other.transform.position, transform.position));

                
                if (lastDistance == Vector3.Distance(other.transform.position, transform.position))
                {
                    if (checkpoints < victoryAmount)
                    {
                        checkpoints += 1;
                    }
                    
                    //progressBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, (checkpoints * 64f));
                }
                lastDistance = Vector3.Distance(other.transform.position, transform.position);
            }
            progressBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, (checkpoints * 64f));
        }
    }

    private void OnTriggerExit(Collider other)
    {
       
        if (other.name == "Space Ship")
        {
            progressBack.gameObject.SetActive(false);
            print(other.name);
        }
            
    }

    public void Collected()
    {
        //Destroy(person);
        person.GetComponent<MeshRenderer>().enabled = false;
        ObjectiveCheck.peopleRescued++;
    }

}

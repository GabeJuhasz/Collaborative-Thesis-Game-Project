using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class BossAI : MonoBehaviour
{
    public GameObject player;

    public GameObject bullet;

    public GameObject Missile;

    public float hp;
    public float atk;

    public GameObject[] checkpoints;


    public float atCheckpoint;

    public float speed;

    public GameObject goingTowards;

    public bool going;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        atCheckpoint = 0f;
    }

    // Update is called once per frame
    void Update()
    {
        if (Vector3.Distance(goingTowards.transform.position, transform.position) > 0.1f)
        {
            going = true;
            speed = 50;
            transform.LookAt(goingTowards.transform.position);
            transform.Translate(Vector3.forward * speed * Time.deltaTime);
        }
        else
        {
            going = false;
            speed = 0f;
            transform.LookAt(player.transform.position);
        }
        


        if (hp < 70)
        {
            Phase2();
        }

        if (hp < 30)
        {
            Phase3();
        }
    }

    public void MoveCheckpoints()
    {
       float pick = Random.Range(0f, 100f);

        if (pick < 50f)
        {
            //go to +1
            if (atCheckpoint == checkpoints.Length)
            { //go to last back one
                goingTowards = checkpoints[checkpoints.Length - 1];
            }
            else
            {//go up one
                goingTowards = checkpoints[(int)atCheckpoint + (int)1f];
            }
        }
        else
        {
            //go to -1
            if (atCheckpoint == 0)
            {//go from 0 to 1

            }
            else
            {//go down one

            }
        }
    }

    public void Phase2()
    {

    }

    public void Phase3()
    {

    }

}

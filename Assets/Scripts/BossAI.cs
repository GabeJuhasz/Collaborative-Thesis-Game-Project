using System.Reflection;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class BossAI : MonoBehaviour
{
    public GameObject player;

    public GameObject bullet;

    public GameObject missile;

    public GameObject explosion;

    public float hp;
    public float atk;

    public GameObject[] checkpoints;


    public float atCheckpoint;

    public float speed;

    public GameObject goingTowards;

    public float toggle;

    public bool going;

    public float waitTime;

    public float waitProgress;

    public bool atPlace;

    public RectTransform HPBar;

    public GameObject HPBorder;

    public GameObject HPBAR;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        atCheckpoint = 0f;

        HPBAR.SetActive(true);
        HPBorder.SetActive(true);
    }

    // Update is called once per frame
    void Update()
    {
        if (!going)
        {
            waitProgress += Time.deltaTime;
        }

        HPBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, (hp * 8f));

        if (waitProgress >= waitTime)
        {
            for (int i =0; i < 3; i++)
            {
                Vector3 spawnPosition = transform.position;
                spawnPosition.x += Random.Range(-5f, 5f);
                spawnPosition.y += Random.Range(-5f, 5f);
                spawnPosition.z += Random.Range(-5f, 5f);
                GameObject newmissile = Instantiate(missile, spawnPosition, Quaternion.identity);
            }
            
            MoveCheckpoints();
            waitProgress = 0f;
            atPlace = false;
            
        }

        if ((Vector3.Distance(goingTowards.transform.position, transform.position) > toggle) && !atPlace)
        {
            going = true;
            speed = 50;
            transform.LookAt(goingTowards.transform.position);
            transform.Translate(Vector3.forward * speed * Time.deltaTime);
        }
        else
        {
            going = false;
            atPlace = true;
            speed = 0f;
            transform.LookAt(player.transform.position);
            transform.position = checkpoints[(int)atCheckpoint].transform.position;
        }

        if (Input.GetKeyDown("o"))
        {
            MoveCheckpoints();
        }

        if (hp < 70)
        {
            Phase2();
        }

        if (hp < 30)
        {
            Phase3();
        }

        if (hp <= 0)
        {
            Die();
        }
    }

    public void Die()
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 spawnPosition = transform.position;
            spawnPosition.x += Random.Range(-5f, 5f);
            spawnPosition.y += Random.Range(-5f, 5f);
            spawnPosition.z += Random.Range(-5f, 5f);
            GameObject newexplosion = Instantiate(explosion, spawnPosition, Quaternion.identity);
        }
        Destroy(gameObject);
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
                atCheckpoint = checkpoints.Length - 1;
            }
            else
            {//go up one
                goingTowards = checkpoints[(int)atCheckpoint + (int)1f];
                atCheckpoint += 1;
            }
        }
        else
        {
            //go to -1
            if (atCheckpoint == 0)
            {//go from 0 to 1
                goingTowards = checkpoints[1];
                atCheckpoint = 1;
            }
            else
            {//go down one
                goingTowards = checkpoints[(int)atCheckpoint - (int)1f];
                atCheckpoint -= 1;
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

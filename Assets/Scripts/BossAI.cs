using UnityEngine;

public class BossAI : MonoBehaviour
{
    public GameObject player;

    public GameObject bullet;

    public GameObject Missile;

    public float hp;
    public float atk;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (hp < 70)
        {
            Phase2();
        }

        if (hp < 30)
        {
            Phase3();
        }
    }

    public void Phase2()
    {

    }

    public void Phase3()
    {

    }

using UnityEngine;

public class EnemyExplosion : MonoBehaviour
{
    public float damage;

    public GameObject player;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Invoke("Pop", 0.1f);
        player = GameObject.FindWithTag("Player");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void Pop()
    {
        

        if (Vector3.Distance(player.transform.position, transform.position) < 2)
        {
            if (HpAndShieldBars.shield > 0f)
            {
                HpAndShieldBars.shield -= damage;
            }
            else
            {
                HpAndShieldBars.hp -= damage;
            }
        }

        Destroy(gameObject);


    }
}

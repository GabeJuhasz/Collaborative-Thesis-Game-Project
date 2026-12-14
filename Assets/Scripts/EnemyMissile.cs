using UnityEngine;

public class EnemyMissile : MonoBehaviour
{
    public float timeAlive = 0f;
    public float speed = 10f;
    public GameObject target;
    public GameObject explosion;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        target = GameObject.FindWithTag("Player");
        speed = 15f;
    }

    // Update is called once per frame
    void Update()
    {
        timeAlive += Time.deltaTime;
        speed += 0.1f + Time.deltaTime;
        if (timeAlive > 3f)
        {
            Vector3 spawnPosition = transform.position;
            Instantiate(explosion, spawnPosition, Quaternion.identity);
            Destroy(gameObject);
        }

        transform.LookAt(target.transform.position);
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
        
        if (Vector3.Distance(target.transform.position, transform.position) < .1f)
        {
            Vector3 spawnPosition = transform.position;
            Instantiate(explosion, spawnPosition, Quaternion.identity);
            Destroy(gameObject);
        }

    }
}

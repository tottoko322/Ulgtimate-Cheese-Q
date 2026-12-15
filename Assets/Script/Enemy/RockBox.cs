using UnityEngine;

public class RockBox : MonoBehaviour
{
    public bool isCreaking{get ; private set;}
    [SerializeField] private float popRockTiming;
    private float passTimeGenerated;
    [SerializeField] private BoxCollider2D col;
    [SerializeField] private SpriteRenderer sr;

    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Collider2D hit = Physics2D.OverlapBox(transform.position,col.size,0f);
        if(hit != null){Destroy(gameObject);}
        isCreaking = true;
    }

    // Update is called once per frame
    void Update()
    {
        if(isCreaking)
        {
            passTimeGenerated += Time.deltaTime;
            if(passTimeGenerated >= popRockTiming)
            {
                isCreaking = false;
            }
        }
        else
        {
            Rock();
        }
    }

    void Creaking(){}
    void Rock(){}
}

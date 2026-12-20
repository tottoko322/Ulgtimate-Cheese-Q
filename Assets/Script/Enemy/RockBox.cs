using UnityEngine;

public class RockBox : MonoBehaviour
{
    public bool isCreaking{get ; private set;}
    [SerializeField] private float popRockTiming;
    private float passTimeGenerated;
    [SerializeField] private float groundMinOffset;
    [SerializeField] private float groundMaxOffset;
    [SerializeField] private Vector3 rayOffset;
    [SerializeField] private float rayLength;
    [SerializeField] private Vector2 boundForce;
    [SerializeField] private BoxCollider2D col;
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private LayerMask playerlayer;
    [SerializeField] private LayerMask groundlayer;

    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, groundMaxOffset, groundlayer);
        /*Collider2D hit = Physics2D.OverlapBox(transform.position,col.size,0f);
        if(hit != null)
        {
            Debug.Log("ひびの生成に失敗しました");
            Destroy(gameObject);
        }
        isCreaking = true;
        Debug.Log("ひびの生成に成功しました");*/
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
                Debug.Log("岩が出現します");
            }
        }
        else
        {
            Rock();
        }
    }

    void Rock()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position + rayOffset, Vector2.up, rayLength, playerlayer);
        if(hit)
        {
            hit.rigidbody.AddForce(boundForce,ForceMode2D.Impulse);
        }
        else
        {
            hit = Physics2D.Raycast(transform.position + Vector3.Scale(rayOffset,new Vector3(-1,1,1)) , Vector2.up, rayLength, playerlayer);
        }
    }
}

using UnityEngine;

public class RockBox : MonoBehaviour, IDamageReceiver
{
    [Header("岩の設定値")]
    [SerializeField] private float rockHP;
    [SerializeField] private float popRockTiming;
    [SerializeField] private float disappearTiming;
    [SerializeField] private float centerTall;
    [SerializeField] private float groundMaxOffset;
    [SerializeField] private Vector3 rayOffset;
    [SerializeField] private float rayLength;
    [SerializeField] private Vector2 boundForce;
    [Header("現在値の確認")]
    [SerializeField] private float currentHP;
    public bool isCreaking{get ; private set;}
    private float passTimeGenerated;
    private float groundDistance;
    private Vector2 fixedPosition;
    [Header("Component等取得")]
    [SerializeField] private BoxCollider2D col;
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private LayerMask playerlayer;
    [SerializeField] private LayerMask groundlayer;

    

    void Start()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, groundMaxOffset, groundlayer);
        if(!hit)
        {
            Debug.Log("地面がないため生成を中止します");
            Destroy(gameObject);
        }
        else
        {
            groundDistance = centerTall - hit.distance;
            transform.position += new Vector3(0,groundDistance,0);
            fixedPosition = transform.position;
        }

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
        passTimeGenerated += Time.deltaTime;
        if(isCreaking)
        {
            transform.position = fixedPosition;
            if(passTimeGenerated >= popRockTiming)
            {
                isCreaking = false;
                Debug.Log("岩が出現します");
            }
        }
        else
        {
            transform.position = fixedPosition;
            Rock();
        }
        if(passTimeGenerated >= disappearTiming)
        {
            Destroy(gameObject);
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
            if(hit)
            {
                hit.rigidbody.AddForce(boundForce*new Vector2(-1,0),ForceMode2D.Impulse);
            }
        }
    }

    public void OnDamaged(float damage, Vector2 knockback)
    {
        currentHP -= damage;
        if(currentHP <= 0)
        {
            Destroy(gameObject);
        }
    }
}

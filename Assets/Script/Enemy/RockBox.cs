using UnityEngine;

public class RockBox : MonoBehaviour, IDamageReceiver
{
    [Header("岩の設定値")]
    [SerializeField] private float rockHP;
    [SerializeField] private float popRockTiming;
    [SerializeField] private float popTime;
    [SerializeField] private float disappearTiming;
    [SerializeField] private float centerTall;
    [SerializeField] private float wideHalf;
    [SerializeField] private float groundMaxOffset;
    [SerializeField] private Vector3 rayOffset;
    [SerializeField] private float rayLength;
    [SerializeField] private Vector2 boundForce;
    [Header("現在値の確認")]
    [SerializeField] private float currentHP;
    public bool isCreaking{get ; private set;}
    public bool isPoping{get; private set;}
    private bool canCheck = true;
    public bool canBroken = false;
    private float passTimeGenerated;
    private float passTimePop;
    private float groundDistance;
    private Vector2 fixedPosition;
    [Header("Component等取得")]
    [SerializeField] private BoxCollider2D col;
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private Animator anim;
    [SerializeField] private ParticleSystem psCreak;
    [SerializeField] private ParticleSystem psDestroy;
    [SerializeField] private EffectManager effectman;
    [SerializeField] private LayerMask playerlayer;
    [SerializeField] private LayerMask groundlayer;

    


    // Update is called once per frame
    void Update()
    {
        BreakRock();
        passTimeGenerated += Time.deltaTime;
        if(isCreaking)
        {
            transform.position = fixedPosition;
            if(passTimeGenerated >= popRockTiming)
            {
                isCreaking = false;
                Debug.Log("岩が出現します");
                anim.SetBool("canPopRock",true);
                anim.SetBool("canReStart",false);
            }
        }
        else
        {
            transform.position = fixedPosition;
            if(isPoping)Pop();
            else Rock();
        }
        if(passTimeGenerated >= disappearTiming)
        {
            Debug.Log("時間経過で岩が消失します");
            InitializeRock();
            gameObject.SetActive(false);
        }
    }

    void Pop()//攻撃判定はここに。
    {
        passTimePop += Time.deltaTime;
        if(passTimePop>=popTime)isPoping=false;
    }
    void Rock()//あれ？FixedUpdateに入れるべきでは？.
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
    public void CheckCanGenerate()
    {
        if(!canCheck)return;
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, groundMaxOffset, groundlayer);
        if(!hit)
        {
            Debug.Log("地面がないため生成を中止します");
            InitializeRock();
            gameObject.SetActive(false);
            return;
        }
        else
        {
            groundDistance = centerTall - hit.distance;
            transform.position += new Vector3(0,groundDistance,0);
            fixedPosition = transform.position;
        }
        RaycastHit2D hit2 = Physics2D.Raycast(transform.position, Vector2.right, wideHalf, groundlayer);
        if(hit2)
        {
            Debug.Log("壁があるから生成失敗");
            InitializeRock();
            gameObject.SetActive(false);
            return;
        }
        hit2 = Physics2D.Raycast(transform.position, Vector2.left, wideHalf, groundlayer);
        if(hit2)
        {
            Debug.Log("壁があるから生成失敗");
            InitializeRock();
            gameObject.SetActive(false);
            return;
        }
        canCheck = false;
        isCreaking = true;
        //effectman.PlayCrackEffect(transform); 
        psCreak.Play();
        Debug.Log("ひびの生成に成功しました");
    }
    public void InitializeRock()//壊す前の挙動.
    {
        Debug.Log("岩を初期化します");
        canCheck = true;
        canBroken = false;
        isCreaking = false;//いらないと思うけど一応.
        isPoping = false;
        anim.SetBool("canPopRock",false);
        anim.SetBool("canReStart",true);
        passTimeGenerated = 0;
        passTimePop = 0;
        currentHP = rockHP;
        groundDistance = 0;//いらないと思うけど一応.
    }
    //消滅エフェクト用のメソッド.
    public void BreakRock()
    {
        if(!canBroken)return;
        if(isCreaking)
        {
            canBroken = false;
            gameObject.SetActive(false);
            return;
        }
        //effectman.PlayEnemyDeathEffect(transform.position);
        psDestroy.Play();
        canBroken = false;
        Debug.Log("壊すね");
        gameObject.SetActive(false);
    }

    public void OnDamaged(float damage, Vector2 knockback)
    {
        currentHP -= damage;
        if(currentHP <= 0)
        {
            InitializeRock();
            Debug.Log("壊す許しを出そう");
            canBroken = true;
        }
    }
}

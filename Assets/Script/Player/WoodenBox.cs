using UnityEngine;

public class WoodenBox : MonoBehaviour, IDamageReceiver
{
    public PolygonCollider2D col;

    [SerializeField] 
    [Tooltip("耐久値(木箱のHP)")]
    private float woodenBoxHp;
    [SerializeField] 
    [Tooltip("木箱が破壊可能か否か")]
    private bool canDestroy;
    [SerializeField] 
    [Tooltip("木箱が押せるか否か(移動可能か否か)")]
    private bool canPush;
    [SerializeField] 
    [Tooltip("木箱に当たり判定があるか否か")]
    private bool canPassingThrough;

    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        CanPush();
    }

    void FixedUpdate()
    {
        DestroyWoodenBox();
    }

    void CanPush() //プレイヤーとの衝突の有無
    {
        if (canPush) //衝突、移動あり
        {
            col.enabled = true;
        }
        else if (!canPush && !canPassingThrough) //衝突あり
        {
            rb.bodyType = RigidbodyType2D.Static;
        }
        else //衝突、移動なし
        {
            col.enabled = false;
            rb.gravityScale = 0f;
        }
    }

    public void OnDamaged(float damage, Vector2 knockBack)
    {
        if (!canDestroy)
        {
            return;
        }

        woodenBoxHp -= damage;
        Debug.Log("木箱へダメージ");

        if (woodenBoxHp > 0f)
        {
            Debug.Log("木箱がノックバック");
            rb.AddForce(knockBack, ForceMode2D.Impulse);
        }

    }

    void DestroyWoodenBox() //木箱を壊す
    {
        if (!canDestroy)
        {
            return;
        }

        else if (canDestroy && woodenBoxHp <= 0f)
        {
            this.gameObject.SetActive(false);
        }
    }
}

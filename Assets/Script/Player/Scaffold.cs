using System;
using Unity.VisualScripting;
using UnityEngine;

public class Scaffold : MonoBehaviour
{
    SpriteRenderer activeScaffold;

    [SerializeField] 
    [Tooltip("移動時のスプライト")]
    Sprite movePavementOn;
    [SerializeField] 
    [Tooltip("停止時のスプライト")]
    Sprite movePavementOff;

    [SerializeField]
    [Tooltip("プレイヤーが乗ったら動くor自動に動く")]
    private bool isPassive;
    [SerializeField] 
    [Tooltip("円軌道or直線軌道")]
    private bool isCircularOrbit;
    [SerializeField] 
    [Tooltip("初め、右向き(または右回転)に移動する")]
    private bool startRightMove;

    [Header("PassiveScaffold")]
    [SerializeField] 
    [Tooltip("プレイヤーが足場に乗った(離れた)後、動き始めるまでの時間")]
    private float timeUntilMove;
    [SerializeField] 
    [Tooltip("プレイヤーが足場に乗った後、向かう目的地")]
    private Vector2 destination;

    [Header("CircularOrbit")] //円軌道の変数
    [SerializeField] 
    [Tooltip("円軌道の中心の座標")]
    private Vector2 center;
    [SerializeField] 
    [Tooltip("半径の大きさ")]
    private float radius; 
    [SerializeField] 
    [Tooltip("回転するスピード")]
    private float rotationSpeed; 

    [Header("StraightOrbit")] //直線軌道の変数
    [SerializeField] 
    [Tooltip("横方向の移動距離")]
    private float horizontalDistance; 
    [SerializeField] 
    [Tooltip("縦方向の移動距離")]
    private float verticalDistance; 
    [SerializeField] 
    [Tooltip("直線移動する際のスピード")]
    private float moveSpeed; 

    private bool isBack;
    private bool movePassiveScaffold;
    private bool exitPassiveScaffold;
    private bool stopPassiveScaffold = true;

    private float angle;
    private float moveTime;
    private int moveDirection;
    private Vector3 startPosition;
    private Vector3 endPosition;

    void Start()
    {
        startPosition = transform.position;

        if (startRightMove)
        {
            moveDirection = 1;
        }
        else
        {
            moveDirection = -1;
        }

        endPosition = startPosition + new Vector3(moveDirection * horizontalDistance, verticalDistance, 0f);

        activeScaffold = gameObject.GetComponent<SpriteRenderer>();
    }

    void FixedUpdate()
    {
        if (isPassive)
        {
            if (isBack)
            {
                backPassiveScaffold();
            }
            else if (!isBack)
            {
                goPassiveScaffold();
            }
        }
        else
        {
            ActiveScaffold();
        }
    }

    void backPassiveScaffold() //プレイヤーが離れたら動く足場の処理(帰り)
    {
        if (!exitPassiveScaffold)
        {
            return;
        }
        moveTime += Time.fixedDeltaTime;

        if (timeUntilMove - moveTime <= 0f)
        {
            stopPassiveScaffold = false;
            activeScaffold.sprite = movePavementOn;

            float pathLength = Vector3.Distance(startPosition, destination);
            if (pathLength <= Mathf.Epsilon || moveSpeed <= 0f)
            {
                return;
            }
            float distanceRatio = moveSpeed * (moveTime - timeUntilMove);
            float progress = distanceRatio / pathLength; //進んだ具合

            transform.position = Vector3.Lerp(destination, startPosition, progress);

            if (progress >= 1f)
            {
                activeScaffold.sprite = movePavementOff;

                movePassiveScaffold = false;
                stopPassiveScaffold = true;
                exitPassiveScaffold = false;

                isBack = false;
                moveTime = 0f;
            }
        }
    }

    void goPassiveScaffold() //プレイヤーが乗ったら動く足場の処理(行き)
    {
        if (!movePassiveScaffold)
        {
            return;
        }
        moveTime += Time.fixedDeltaTime;

        if (timeUntilMove - moveTime <= 0f) //プレイヤーが乗って、少しの時間が経った後から動く
        {
            stopPassiveScaffold = false;
            activeScaffold.sprite = movePavementOn;

            float pathLength = Vector3.Distance(startPosition, destination);
            if (pathLength <= Mathf.Epsilon || moveSpeed <= 0f)
            {
                return;
            }
            float distanceRatio = moveSpeed * (moveTime - timeUntilMove);
            float progress = distanceRatio / pathLength; //進んだ具合

            transform.position = Vector3.Lerp(startPosition, destination, progress);

            if (progress >= 1f) //停止したら元の状態に戻す
            {
                activeScaffold.sprite = movePavementOff;

                movePassiveScaffold = false;
                stopPassiveScaffold = true;

                isBack = true;

                moveTime = 0f;
            }
        }
    }

    void ActiveScaffold() //自動で動く足場の処理
    {
        if (isCircularOrbit) //円形に動く
        {
            angle += -moveDirection * rotationSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime;

            float xPosition = radius * Mathf.Cos(angle) + center.x;
            float yPosition = radius * Mathf.Sin(angle) + center.y;

            transform.position = new Vector3(xPosition, yPosition, transform.position.z);
        }
        else //一直線に往復で移動
        {
            moveTime += Time.fixedDeltaTime;

            float pathLength = Vector3.Distance(startPosition, endPosition);
            if (pathLength <= Mathf.Epsilon)
            {
                return;
            }
            float distanceRatio = Mathf.PingPong(moveTime * moveSpeed, pathLength);

            float progress = distanceRatio / pathLength; //進んだ具合(0~1の値)

            transform.position = Vector3.Lerp(startPosition, endPosition, progress);
        }
    }

    //足場上面に乗ったらプレイヤーを子オブジェクトへ
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.name == "Player")
        {
            collision.gameObject.transform.SetParent(transform, true);

            movePassiveScaffold = true;
            if (!isBack)
            {
                exitPassiveScaffold = false;
            }
        }
    }

    //足場上面から離れたらプレイヤーを子オブジェクトから外す
    private void OnTriggerExit2D(Collider2D collision)
    {
        if(collision.gameObject.name == "Player")
        {
            collision.gameObject.transform.SetParent(null);

            exitPassiveScaffold = true;
        }
    }
}

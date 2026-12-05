using System;
using UnityEngine;

public class Scaffold : MonoBehaviour
{
    [SerializeField] private bool isPassive;
    [SerializeField] private bool isCircularOrbit;
    [SerializeField] private bool startRightMove; //初め、右向き(または右回転)に移動する

    [Header("CircularOrbit")] //円軌道の際の変数
    [SerializeField] private Vector2 center; //円軌道の中心の座標
    [SerializeField] private float radius; //半径の大きさ
    [SerializeField] private float rotationSpeed; //回転するスピード

    [Header("StraightOrbit")] //直線軌道の際の変数
    [SerializeField] private float horizontalDistance; //横方向の移動距離
    [SerializeField] private float verticalDistance; //縦方向の移動距離
    [SerializeField] private float linearSpeed; //直線移動する際のスピード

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
    }

    void FixedUpdate()
    {
        if (isPassive)
        {
            PassiveScaffold();
        }
    }

    void PassiveScaffold() //乗ったら動く足場の処理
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
            float distanceRatio = Mathf.PingPong(moveTime * linearSpeed, pathLength);

            float progress = distanceRatio / pathLength;

            transform.position = Vector3.Lerp(startPosition, endPosition, progress);
        }
    }

    //足場上面に乗ったらプレイヤーを子オブジェクトへ
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.name == "Player")
        {
            collision.gameObject.transform.SetParent(transform, true);
        }
    }

    //足場上面から離れたらプレイヤーを子オブジェクトから外す
    private void OnTriggerExit2D(Collider2D collision)
    {
        if(collision.gameObject.name == "Player")
        {
            collision.gameObject.transform.SetParent(null);
        }
    }
}

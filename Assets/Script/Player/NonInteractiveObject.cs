using UnityEngine;

public class NonInteractiveObject : MonoBehaviour
{
    [Header("AutoScroll")]
    [SerializeField] 
    [Tooltip("横スクロールか否か")]
    private bool isSideAutoScroll;
    [SerializeField] 
    [Tooltip("横スクロールの速度")]
    private float sideAutoScrollSpeed;

    [SerializeField] 
    [Tooltip("縦スクロールか否か")]
    private bool isVerticalAutoScroll;
    [SerializeField] 
    [Tooltip("縦スクロールの速度")]
    private float verticalAutoScrollSpeed;
    
    [Header("FollowingScroll")]
    [SerializeField] 
    [Tooltip("プレイヤーを追従するか否か")]
    private bool isfollowingPlayer;
    [SerializeField] 
    [Tooltip("プレイヤーを追従する速度")]
    private float followingSpeed;
    [SerializeField, Range(0f, 1f)] 
    [Tooltip("X軸について、カメラ移動に対する背景の移動割合")]
    private float parallaxRatioX;
    [SerializeField, Range(0f, 1f)] 
    [Tooltip("Y軸について、カメラ移動に対する背景の移動割合")]
    private float parallaxRatioY;
    

    [Header("Appearance")]
    [SerializeField] 
    [Tooltip("オブジェクトの色を指定")]
    private Color tint = Color.white; 
    [SerializeField, Range(0f,1f)]
    [Tooltip("オブジェクトの透明度")]
    private float opacity;

    private Transform mainCamera;

    private Vector3 startObjectPosition;
    private Vector3 startCameraPosition;

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        mainCamera = Camera.main.transform;

        startObjectPosition = transform.position;
        startCameraPosition = mainCamera.position;

        spriteRenderer = GetComponent<SpriteRenderer>();

        UpdateApearance();
    }

    void LateUpdate()
    {
        IsAutoScroll();
        ScrollSpeed();
    }

    void UpdateApearance() //色の塗りつぶし具合、透明度
    {
        tint.a = opacity;
        spriteRenderer.color = tint;
    }

    void IsAutoScroll()
    {
        Vector3 autoMove = Vector3.zero;
        if (isSideAutoScroll)
        {
            autoMove.x -= sideAutoScrollSpeed;
        }

        if (isVerticalAutoScroll)
        {
            autoMove.y += verticalAutoScrollSpeed;
        }
        transform.position += autoMove * Time.deltaTime;
    }

    void ScrollSpeed() //視差
    {
        if (isSideAutoScroll || isVerticalAutoScroll || !isfollowingPlayer)
        {
            return;
        }

        Vector3 cameraMovement = mainCamera.position - startCameraPosition;

        Vector3 targetPosition = startObjectPosition + new Vector3(cameraMovement.x * parallaxRatioX, cameraMovement.y * parallaxRatioY, 0f);

        transform.position = Vector3.MoveTowards(transform.position, targetPosition, followingSpeed * Time.deltaTime);
    }
}

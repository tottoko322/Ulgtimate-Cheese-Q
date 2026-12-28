using JetBrains.Annotations;
using Unity.VisualScripting;

//using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Haptics;

public class PlayerController : MonoBehaviour, IDamageReceiver
{
    public enum LocomotionState
    {
        Grounded,
        Airborne,
        WallCling,
        ClimbingLedge
    }

    public enum ActionState
    {
        Nomal,
        Attacking,
        Hurt,
        Dead
    }

    public LocomotionState CurrentLocomotionState { get; private set; } = LocomotionState.Grounded;
    public ActionState CurrentActionState { get; private set; } = ActionState.Nomal;

    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private DialogueManager DiaMana;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask climbableWallLayer;
    [SerializeField] private LayerMask enemyLayer;
    
    [Header("Ground Movement")]
    [SerializeField]
    [Tooltip("地上での左右移動の速度")]
    private float groundMoveSpeed; 

    [Header("Jump")]
    [SerializeField]
    [Tooltip("ジャンプ時に上向きに加える力の大きさ")]
    private float jumpPower;
    [SerializeField]
    [Tooltip("空中ジャンプ時に上向きに加える力の大きさ")]
    private float airJumpPower;
    [SerializeField]
    [Tooltip("ジャンプボタンを離したときに下向きに加える力の大きさ")]
    private float fallPower;
    [SerializeField]
    [Tooltip("ジャンプの高さ調節時に上向きに力を与え続ける時間(値が大きいと高く、長く飛ぶ)")]
    private float maxJumpHoldTime;
    [SerializeField]
    [Tooltip("ジャンプの高さ調節時に上向きに加える力の大きさ")]
    private float jumpHoldForce;
    [SerializeField]
    [Tooltip("地上ジャンプの受け入れためのbox(プレイヤーの下面から出ている)の大きさ")]
    private float boxRayLength;

    private float jumpHoldTimer = 0f;
    //private float ledgeJumpTimer = 0f;

    [Header("Air Movement")]
    [SerializeField]
    [Tooltip("空中でのmax移動速度")]
    private float airMoveSpeed;
    [SerializeField]
    [Tooltip("max移動速度への加速度")]
    private float airAcceleration;
    [SerializeField]
    [Tooltip("空気抵抗、慣性みたいなもの")]
    private float airDeceleration;

    [Header("Fast Fall")]
    [SerializeField]
    [Tooltip("急降下時の速度")]
    private float fastFallSpeed;
    [SerializeField, Range(0, 1)]
    [Tooltip("急降下キャンセル時の速度の落とし具合(0~1の値。1でそのままの速度)")]
    private float slowDownFallMultiplier;

    [Header("Wall")]
    [SerializeField]
    [Tooltip("壁での上下移動の速度")]
    private float wallMoveSpeed;
    [SerializeField]
    [Tooltip("壁から離れるときに与える力の大きさ")]
    private float wallDetachForce;
    [SerializeField]
    [Tooltip("壁キック時に上向きに与える力の大きさ")]
    private float wallKickForce;
    [SerializeField]
    [Tooltip("壁キックを受け入れるためのrayの長さ")]
    private float wallRayLength;
    [SerializeField, Range(0, 1)]
    [Tooltip("壁から離れるときのプレイヤーのy方向の速度の落とし具合(0~1の値。1でそのままの速度)")]
    private float detachWallMultiplier;

    [Header("Ledge Climb")]
    [SerializeField]
    [Tooltip("崖のぼりの時に上向きに加える力の大きさ")]
    private float ledgeClimbUpSpeed;
    [SerializeField]
    [Tooltip("崖のぼりの時に横向きに加える力の大きさ")]
    private float ledgeClimbForwardSpeed;
    [SerializeField]
    [Tooltip("崖のぼりの時の上昇する時間")]
    private float ledgeJumpUpTime;
    [SerializeField]
    [Tooltip("崖のぼりの時の横向きに移動する時間")]
    private float ledgeJumpHorizontalTime;

    private float ledgeClimbDuration;

    [Header("Ledge Jump")]
    [SerializeField]
    [Tooltip("崖のぼりキャンセル時に上向きに加える力の大きさ")]
    private float ledgeJumpPower;
    //[SerializeField]
    //[Tooltip("ledgejumpの受け入れ時間")]
    //private float ledgeJumpInputWindow;

    [Header("Attack")]
    [SerializeField]
    [Tooltip("攻撃中の移動速度")]
    private float moveSpeedUntillAttack1;

    [Header("Attack1")]
    [SerializeField]
    [Tooltip("1段目の攻撃でプレイヤーが与えるダメージの大きさ")]
    private float playerAttack1Damage;
    [SerializeField]
    [Tooltip("1段目の攻撃でプレイヤーが与えるノックバックの大きさ")]
    private Vector2 playerGiveKnockBack1;
    [SerializeField]
    [Tooltip("1段目の攻撃でプレイヤーが与える無敵時間")]
    private float playerAttack1InvincibleTime;
    [SerializeField]
    [Tooltip("1段目の攻撃範囲(円)の半径の大きさ")]
    private float attack1Range;
    [SerializeField]
    [Tooltip("1段目の攻撃の範囲(円)の中心位置")]
    private Vector2 attack1Position;

    [Header("Attack2")]
    [SerializeField]
    [Tooltip("2段目の攻撃でプレイヤーが与えるダメージの大きさ")]
    private float playerAttack2Damage;
    [SerializeField]
    [Tooltip("2段目の攻撃でプレイヤーが与えるノックバック")]
    private Vector2 playerGiveKnockBack2;
    [SerializeField]
    [Tooltip("2段目の攻撃でプレイヤーが与える無敵時間")]
    private float playerAttack2InvincibleTime;
    [SerializeField]
    [Tooltip("2段目の攻撃範囲(円)の半径の大きさ")]
    private float attack2Range;
    [SerializeField]
    [Tooltip("2段目の攻撃の範囲(円)の中心位置")]
    private Vector2 attack2Position;
    [SerializeField]
    [Tooltip("2段階目の攻撃の連打の受付時間")]
    private float timeUntillAttack2;
    [SerializeField]
    [Tooltip("2段目の攻撃が出るまでの連打の回数")]
    private int hitNumberUntllAttack2;

    [Header("Attack3")]
    [SerializeField]
    [Tooltip("3段目の攻撃でプレイヤーが与えるダメージの大きさ")]
    private float playerAttack3Damage;
    [SerializeField]
    [Tooltip("3段目の攻撃でプレイヤーが与えるノックバック")]
    private Vector2 playerGiveKnockBack3;
    [SerializeField]
    [Tooltip("3段目の攻撃でプレイヤーが与える無敵時間")]
    private float playerAttack3InvincibleTime;
    [SerializeField]
    [Tooltip("3段目の攻撃範囲(円)の半径の大きさ")]
    private float attack3Range;
    [SerializeField]
    [Tooltip("3段目の攻撃の範囲(円)の中心位置")]
    private Vector2 attack3Position; 
    [SerializeField]
    [Tooltip("3段目の攻撃までの溜め時間")]
    private float chargingTimeUntillAttack3;
    [SerializeField]
    [Tooltip("3段目の攻撃の無敵時間の大きさ")]
    private float invincibleTime;

    [Header("Hurt")]
    [SerializeField]
    [Tooltip("被弾の時間")]
    private float hurtTime;
    [SerializeField]
    [Tooltip("プレイヤーのHP")]
    private float playerHp; 

    [Header("Evasion")]
    [SerializeField]
    [Tooltip("回避の距離")]
    private float evasionDistance;
    [SerializeField]
    [Tooltip("回避の時間")]
    private float evasionTime;
    [SerializeField]
    [Tooltip("回避の無敵時間(無敵の開始直後からの時間)")]
    private float evasionInvicibleTime;
    [SerializeField]
    [Tooltip("壁にとても近い位置から壁に向かっての回避の際、少なくとも回避で進む距離(0.12より小さくしないように)")]
    private float minimumEvasionDistance;

    private int wallDirection = 0;

    private Vector2 moveInput;
    private int moveInputX = 1; //アニメーション、回避で使用

    private bool jumpPressed;
    private bool jumpReleased;
    private bool canGroundJump;
    private bool jumpHeld;
    private bool hasUsedAirJump;
    private bool hasUsedAirJumpAnimation;
    private bool airJumpStateBeforeFastFalling;
    private bool isFastFalling;
    private bool stopFastFalling;
    private bool isAtLeftLedge;
    private bool isAtRightLedge;

    private bool isGrounded;
    private bool isRightTouchingWall;
    private bool isLeftTouchingWall;

    private bool canLedgeClimb;
    private bool hasLedgeJumped;
    private bool canLedgeJump;

    private bool isWallKick;
    private bool canWallKick;
    private bool wallKickRange;

    private bool playerDamaged;
    private float hurtTimer;
    private bool isAttack;
    private bool canAttack;
    private float directionBeforeAttack1;
    private bool fixedPlayerDirection;

    private float attack2Timer;
    private int hitNumber = 0;
    private bool chargingLevel2;
    private bool canAttack2;

    private bool chargingForAttack3;
    private float charging3Timer;
    private bool chargingLevel3;
    private bool canAttack3;
    private bool isInvincibleTimeInAttack3;
    private float invincibleTimerInAttack3;

    private bool isEvasion;
    private bool startEvasionInWalling;
    private bool isEvasionInvicible;
    private float evasionInvicibleTimer;
    private bool finishEvasionInvicibleTime;
    private bool canEvasion = true;
    //private bool reEvasion;
    private float evasionRemaining;
    //private LocomotionState beforeEvasionState;

    private Rigidbody2D rb;
    private InputActionMap keyControl;

    private InputAction attack;
    private InputAction moveRight;
    private InputAction moveLeft;
    private InputAction jump;
    private InputAction wallUp;
    private InputAction wallDown;
    private InputAction wallKick;
    private InputAction fastFall;
    private InputAction stopFastFall;
    private InputAction evasion;

    private Animator anim;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        anim = GetComponent<Animator>();

        keyControl = inputActions.FindActionMap("KeyControl", true);

        attack = keyControl.FindAction("Attack", true);
        moveRight = keyControl.FindAction("MoveRight", true);
        moveLeft = keyControl.FindAction("MoveLeft", true);
        jump = keyControl.FindAction("Jump", true);
        wallUp = keyControl.FindAction("WallUp", true);
        wallDown = keyControl.FindAction("WallDown", true);
        wallKick = keyControl.FindAction("WallKick", true);
        fastFall = keyControl.FindAction("FastFall", true);
        stopFastFall = keyControl.FindAction("StopFastFall", true);
        evasion = keyControl.FindAction("Evasion", true);

        evasionRemaining = evasionDistance;
    }

    void Update()
    {
        ReadInput();
    }

    void FixedUpdate()
    {
        if (GameTimeController.IsGameplayBlocked)
            return;
        UpdateGroundState();
        UpdateWallState();
        UpdateLocomotionState();

        UpdateActionState();

        PlayerDeathOrDamaged();

        Jump();
        StartFastFall();

        EnterWallCling();
        HandleWallMovement();
        DetachFromWall();

        StartLedgeClimb();
        HandleLedgeClimb();
        CompleteLedgeClimb();
        StartLedgeJump();

        Charging2();
        Charging3();

        StartAttack();
        Attack3InvincibleTimer();

        Evasion();

        HandleGroundedMovement();
        HandleAirMovement();

        //Debug.Log(hasUsedAirJumpAnimation);

        UpdateAnimation();

        //Debug.Log($"isAttack: {isAttack}, ActionState: {CurrentActionState}");
        //Debug.Log(CurrentLocomotionState);
        //Debug.Log(CurrentActionState);
        //Debug.Log(previousState);
        //Debug.Log(wallDirection);
        //Debug.Log(isAtLeftLedge);
        //Debug.Log(canGroundJump);
        //Debug.Log(isAttack);
        //Debug.Log(hitNumber);
        //Debug.Log(chargingLevel2);
        //Debug.Log(doAttack3);
        //Debug.Log(chargingLevel3);
        //Debug.Log(hitNumber);
        //Debug.Log(isEvasion);
        //Debug.Log(charging3Timer);
        //Debug.Log(isEvasionInvicible);
        //Debug.Log(evasionInvicibleTimer);
        //Debug.Log(canEvasion);
        //Debug.Log(moveInputX);
    }

    public void ClearPendingInput()
    {
        moveInput = Vector2.zero;
        jumpPressed = false;
        jumpHeld = false;
        jumpReleased = false;
        isWallKick = false;
        canWallKick = false;
        stopFastFalling = false;
        if (CurrentActionState != ActionState.Attacking)
            isAttack = false;
    }

    private void ReadInput() //入力取得
    {
        if (GameTimeController.IsGameplayBlocked || (DiaMana != null && DiaMana.isDialogue))
        {
            ClearPendingInput();
            return;
        }

        if (CurrentActionState == ActionState.Dead || CurrentActionState == ActionState.Hurt || isEvasion) //死亡orノックバックor回避中で入力できない
        {
            return;
        }

        //アタックの入力
        if (attack.WasPressedThisFrame() && canAttack && CurrentLocomotionState != LocomotionState.ClimbingLedge)
        {
            isAttack = true;

            hitNumber ++;
        }

        if (attack.IsPressed() && isAttack) //アタック３の溜め
        {
            chargingForAttack3 = true;
        }
        else
        {
            chargingForAttack3 = false;

            charging3Timer = 0f;
        }

        //回避の入力
        if (evasion.WasPressedThisFrame() && canEvasion)
        {
            Debug.Log("回避開始");
            isEvasion = true;
            //beforeEvasionState = CurrentLocomotionState;
        }

        //壁キックの入力
        if (wallKick.WasPressedThisFrame() && CurrentLocomotionState == LocomotionState.WallCling)
        {
            isWallKick = true;
        }
        if (wallKick.WasPressedThisFrame() && CurrentLocomotionState == LocomotionState.Airborne && wallKickRange)
        {
            Debug.Log("canWallKick");
            canWallKick = true;
        }

        //ジャンプの入力
        if ((canGroundJump || CurrentLocomotionState == LocomotionState.Airborne || CurrentLocomotionState == LocomotionState.ClimbingLedge) && CurrentActionState != ActionState.Attacking)
        {
            if (jump.WasPressedThisFrame())
            {
                jumpPressed = true;

                //Debug.Log("ジャンプ入力");
            }

            jumpHeld = jump.IsPressed();

            if (jump.WasReleasedThisFrame())
            {
                jumpReleased = true;
            }
        }

        //左右移動、壁離れの入力
        moveInput = Vector2.zero;
        if (moveRight.IsPressed())
        {
            moveInput.x += 1;
            moveInputX = 1;
        }
        if (moveLeft.IsPressed())
        {
            moveInput.x -= 1;
            moveInputX = -1;
        }
        if (wallUp.IsPressed())
        {
            moveInput.y += 1;
        }
        if (wallDown.IsPressed())
        {
            moveInput.y -= 1;
        }

        //急降下の入力
        if (fastFall.WasPressedThisFrame() && CurrentActionState != ActionState.Attacking)
        {
            isFastFalling = true;
            airJumpStateBeforeFastFalling = hasUsedAirJump; //急降下前の空中ジャンプの使用の有無の記録
        }
        if (stopFastFall.WasPressedThisFrame() && isFastFalling)
        {
            stopFastFalling = true;
        }
    }

    private void UpdateGroundState() //接地判定
    {
        Vector2 leftRayOrigin = new Vector2(transform.position.x -0.5f, transform.position.y -0.5f);
        Vector2 rightRayOrigin = new Vector2(transform.position.x +0.5f, transform.position.y -0.5f);

        RaycastHit2D leftHit = Physics2D.Raycast(leftRayOrigin, Vector2.down, 0.1f, groundLayer);
        RaycastHit2D rightHit = Physics2D.Raycast(rightRayOrigin, Vector2.down, 0.1f, groundLayer); //下面から下向きに2本

        isGrounded = leftHit.collider != null || rightHit.collider != null; //どちらか片方が接地すると地面


        RaycastHit2D groundhit = Physics2D.BoxCast(transform.position, new Vector2(1f, 1f), 0f, Vector2.down, boxRayLength, groundLayer);
        //地上ジャンプの受け入れに使用
        canGroundJump = groundhit.collider != null;
    }

    private void UpdateWallState() //壁の接触判定
    {
        Vector2 topLeftRayOrigin = new Vector2(transform.position.x -0.5f, transform.position.y +0.5f); //左上
        Vector2 topRightRayOrigin = new Vector2(transform.position.x +0.5f, transform.position.y +0.5f); //右上
        Vector2 bottomLeftRayOrigin = new Vector2(transform.position.x -0.5f, transform.position.y -0.5f); //左下
        Vector2 bottomRightRayOrigin = new Vector2(transform.position.x +0.5f, transform.position.y -0.5f); //右下

        RaycastHit2D topLeftHit = Physics2D.Raycast(topLeftRayOrigin, Vector2.left, 0.1f, climbableWallLayer); //左上から左へ
        RaycastHit2D topRightHit = Physics2D.Raycast(topRightRayOrigin, Vector2.right, 0.1f, climbableWallLayer); //右上から右へ
        RaycastHit2D bottomLeftHit = Physics2D.Raycast(bottomLeftRayOrigin, Vector2.left, 0.1f, climbableWallLayer); //左下から左へ
        RaycastHit2D bottomRightHit = Physics2D.Raycast(bottomRightRayOrigin, Vector2.right, 0.1f, climbableWallLayer); //右下から右へ

        Vector2 halfRayOrigin = new Vector2(transform.position.x +0.5f * wallDirection, transform.position.y);
        RaycastHit2D halftHit = Physics2D.Raycast(halfRayOrigin, Vector2.right * wallDirection, wallRayLength, climbableWallLayer);

        wallKickRange = halftHit.collider != null;

        isRightTouchingWall = (topRightHit.collider != null && bottomRightHit.collider != null);
        isLeftTouchingWall = (topLeftHit.collider != null && bottomLeftHit.collider != null);

        isAtLeftLedge = topLeftHit.collider == null && bottomLeftHit.collider != null;
        isAtRightLedge = topRightHit.collider == null && bottomRightHit.collider != null;
        //上端が壁に当たっていないかつ下端が壁に当たっているならば、壁上端
    }

    private void UpdateLocomotionState() //足場状態更新
    {
        if (isGrounded || CurrentActionState == ActionState.Dead) //接地ならば足場状態Groundedへ
        {
            CurrentLocomotionState = LocomotionState.Grounded;
            hasUsedAirJump = false; //空中ジャンプの復活
            isFastFalling = false; //急降下の復活
            //wallDirection = 0;

            canAttack = true;
        }
        else if (CurrentActionState == ActionState.Hurt)
        {
            CurrentLocomotionState = LocomotionState.Airborne;
        }
        else if (isRightTouchingWall || isLeftTouchingWall) //isTouchingWallがtrueならば足場状態WallClingへ
        {
            CurrentLocomotionState = LocomotionState.WallCling;
            //Debug.Log("壁張り付き");

            canAttack = true;
        }
        else if (canLedgeClimb)
        {
            CurrentLocomotionState = LocomotionState.ClimbingLedge;

            canAttack = false;
        }
        else //isGrounded,isTouchingWallがfalseならば足場状態Airborneへ
        {
            CurrentLocomotionState = LocomotionState.Airborne;

            canAttack = true;
        }
    }

    private void UpdateActionState() //行動状態更新
    {
        if (playerHp <= 0) //死亡
        {
            CurrentActionState = ActionState.Dead;
            Debug.Log("死亡");
        }
        else if (playerDamaged) //被弾
        {
            CurrentActionState = ActionState.Hurt;

            hurtTimer += Time.fixedDeltaTime;

            if (hurtTimer > hurtTime)
            {
                Debug.Log("hurt解除");
                playerDamaged = false;
            }
        }
        else if (isAttack || canAttack2 || canAttack3) //攻撃
        {
            CurrentActionState = ActionState.Attacking;
        }
        else //通常
        {
            CurrentActionState = ActionState.Nomal;

            hurtTimer = 0f;
        }
    }

    private void UpdateAnimation() //アニメーションの更新
    {
        //死亡
        if (CurrentActionState == ActionState.Dead)
        {
            anim.SetBool("Death", true);
        }

        //地上での走り
        if (moveInput.x != 0 && CurrentLocomotionState == LocomotionState.Grounded)
        {
            transform.localScale = new Vector3(moveInput.x, 1, 1);
            anim.SetBool("Run", true);
        }
        else if (CurrentActionState != ActionState.Attacking)//スタンド
        {
            transform.localScale = new Vector3(moveInputX, 1, 1);
            anim.SetBool("Run", false);
            anim.SetBool("WallSlide", false);
        }
        
        //壁ずり、壁待機、上下移動
        if (isAtLeftLedge || isAtRightLedge)
        {
            transform.localScale = new Vector3(-wallDirection, 1, 1);
            anim.SetBool("WallSlide", true);
        }
        else if (moveInput.y == 0 && CurrentLocomotionState == LocomotionState.WallCling)
        {
            transform.localScale = new Vector3(-wallDirection, 1, 1);
            anim.SetBool("WallSlide", false);
            anim.SetBool("Wall", true);
            anim.SetBool("WallRun", false);
        }
        else if (moveInput.y > 0 && CurrentLocomotionState == LocomotionState.WallCling)
        {
            transform.localScale = new Vector3(-wallDirection, 1, 1);
            anim.SetBool("WallRun", true);
        }
        else if (moveInput.y < 0 && CurrentLocomotionState == LocomotionState.WallCling)
        {
            transform.localScale = new Vector3(-wallDirection, 1, 1);
            anim.SetBool("WallSlide", true);
        }
        else
        {
            anim.SetBool("WallRun", false);
            anim.SetBool("Wall", false);
        }

        //崖上がり
        if (CurrentLocomotionState == LocomotionState.ClimbingLedge)
        {
            transform.localScale = new Vector3(wallDirection, 1, 1);
            anim.SetBool("WallUp", true);
        }
        else
        {
            anim.SetBool("WallUp", false);
        }

        //ジャンプ後、落下
        if (rb.linearVelocityY > 0 && CurrentLocomotionState == LocomotionState.Airborne)
        {
            anim.SetBool("Jump", true);
            anim.SetBool("Fall", false);
            anim.SetBool("WallSlide", false);
        }
        else if (rb.linearVelocityY <= 0 && CurrentLocomotionState == LocomotionState.Airborne && (!isAtLeftLedge && !isAtRightLedge))
        {
            anim.SetBool("Fall", true);
        }
        else
        {
            anim.SetBool("Jump", false);
            anim.SetBool("AirJump", false);
            anim.SetBool("Fall", false);
        }

        if (hasUsedAirJumpAnimation)
        {
            anim.SetBool("AirJump", true);

            hasUsedAirJumpAnimation = false;
        }
        else
        {
            anim.SetBool("AirJump", false);
        }

        //急落下
        if (isFastFalling && CurrentLocomotionState == LocomotionState.Airborne)
        {
            anim.SetBool("FastFall", true);
        }
        else
        {
            anim.SetBool("FastFall", false);
        }

        //回避
        if (isEvasion/* && !chargingLevel2*/)
        {
            //Debug.Log("回避アニメーション開始");
            if (startEvasionInWalling)
            {
                transform.localScale = new Vector3(-wallDirection, 1, 1);
            }
            else
            {
                transform.localScale = new Vector3(moveInputX, 1, 1);
            }

            //anim.SetBool("Attack1", false);
            anim.SetBool("Dash", true);
        }
        else
        {
            anim.SetBool("Dash", false);
        }

        //アタック１
        if (isAttack && canAttack && CurrentActionState != ActionState.Hurt)
        {
            //Debug.Log("アタック１アニメーション開始");
            anim.SetBool("Attack1", true);

            if (fixedPlayerDirection)
            {
                return;
            }
            else if (CurrentLocomotionState == LocomotionState.WallCling)
            {
                moveInputX = -wallDirection;
                transform.localScale = new Vector3(-moveInputX, 1f, 1f); //壁張り付き中に攻撃初段を出したときの向きの調整

                transform.position += new Vector3(-wallDirection * 0.3f, 0f, 0f); //壁から離れた後に攻撃初段
                Debug.Log("壁張り付き中に攻撃初段");
            }
            else
            {
                directionBeforeAttack1 = moveInputX;
                transform.localScale = new Vector3(directionBeforeAttack1, 1f, 1f);
                Debug.Log("壁以外で攻撃");
                fixedPlayerDirection = true;
            }
        }
        else
        {
            anim.SetBool("Attack1", false);
        }

        //アタック２
        if (canAttack2 && CurrentActionState != ActionState.Hurt)
        {
            //Debug.Log("アタック２アニメーション開始");
            anim.SetBool("Attack2", true);

            transform.localScale = new Vector3(moveInputX, 1f, 1f);
        }
        else
        {
            anim.SetBool("Attack2", false);
        }

        //アタック３
        if (canAttack3 && CurrentActionState != ActionState.Hurt)
        {
            Debug.Log("アタック３アニメーション");
            transform.localScale = new Vector3(moveInputX, 1f, 1f);
            anim.SetBool("Attack3", true);
            anim.SetBool("Attack2", false);
        }
        else
        {
            anim.SetBool("Attack3", false);
        }

        //被弾
        if (CurrentActionState == ActionState.Hurt)
        {
            anim.SetBool("Hurt", true);
        }
        else
        {
            anim.SetBool("Hurt", false);
        }
    }

    private void PlayerDeathOrDamaged() //プレイヤーが死んだときや被弾したとき、移動や状態をリセット
    {
        if (CurrentActionState == ActionState.Dead || CurrentActionState == ActionState.Hurt) //被弾すると攻撃に関する変数を初期化
        {
            moveInput = Vector2.zero;

            rb.gravityScale = 1f;

            //アタック１の変数の初期化
            isAttack = false;

            //アタック２の変数の初期化
            canAttack2 = false;
            attack2Timer = 0f;
            hitNumber = 0;
            chargingLevel2 = false;

            //アタック３の変数の初期化
            canAttack3 = false;
            chargingForAttack3 = false;
            charging3Timer = 0f;
            chargingLevel3 = false;
            isInvincibleTimeInAttack3 = false;

            //回避の変数の初期化
            isEvasion = false;
            //reEvasion = false;
            startEvasionInWalling = false;
            isEvasionInvicible = false;
            finishEvasionInvicibleTime = false;
            evasionInvicibleTimer = 0f;
            evasionRemaining = evasionDistance;
        }
    }

    private void Charging2() //アタック２のためのチャージ処理
    {
        if (hitNumber <= 0)
        {
            return;
        }

        attack2Timer += Time.fixedDeltaTime;

        if (timeUntillAttack2 - attack2Timer >= 0f && hitNumberUntllAttack2 - hitNumber <= 0) //時間内に一定回数以上の連打
        {
            chargingLevel2 = true;
            Debug.Log("チャージ２完了");

            hitNumber = 0;
            attack2Timer = 0f;
        }
        else if (timeUntillAttack2 - attack2Timer < 0f)
        {
            hitNumber = 0;
            attack2Timer = 0f;
        }
    }

    private void Charging3() //アタック３のためのチャージ処理
    {
        if (chargingForAttack3)
        {
            charging3Timer += Time.fixedDeltaTime;
        }

        if (chargingTimeUntillAttack3 - charging3Timer <= 0f)
        {
            chargingLevel3 = true;
            Debug.Log("チャージ３完了");
        }
    }

    private void StartAttack() //攻撃中の移動制限
    {
        if (CurrentActionState != ActionState.Attacking)
        {
            return;
        }

        rb.gravityScale = 0f;

        if (canAttack3 || canAttack2)
        {
            rb.linearVelocity = new Vector2(moveSpeedUntillAttack1 * moveInput.x, 0f);
        }
        else if (directionBeforeAttack1 == 1 && moveInput.x == 1)
        {
            rb.linearVelocity = new Vector2(moveSpeedUntillAttack1, 0f);
        }
        else if (directionBeforeAttack1 == -1 && moveInput.x == -1)
        {
            rb.linearVelocity = new Vector2(-moveSpeedUntillAttack1, 0f);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, 0f);
        }

        //Debug.Log("攻撃時の移動制限中");
    }

    private void Attack1() //アタック１の判定を出す(アタック１のアニメーションの途中で呼び出される)
    {
        Debug.Log("アタック１");

        Collider2D hit1 = Physics2D.OverlapCircle(new Vector2(transform.position.x + attack1Position.x * moveInputX, transform.position.y + attack1Position.y), attack1Range, enemyLayer);

        if (hit1 != null)
        {
            Damageable target = hit1.GetComponentInParent<Damageable>();
            if (target != null)
            {
                Vector2 knockBack = new Vector2(Mathf.Abs(playerGiveKnockBack1.x) * moveInputX, playerGiveKnockBack1.y);
                target.TakeDamage(playerAttack1Damage, knockBack, playerAttack1InvincibleTime);
            }
        }
    }

    private void Attack2() //アタック２の判定を出す(アタック２のアニメーションの途中で呼び出される)
    {
        if (!chargingLevel2 || CurrentActionState == ActionState.Hurt)
        {
            return;
        }

        Debug.Log("アタック２");
        Collider2D hit2 = Physics2D.OverlapCircle(new Vector2(transform.position.x + attack2Position.x * moveInputX, transform.position.y + attack2Position.y), attack2Range, enemyLayer);

        if (hit2 != null)
        {
            Damageable target = hit2.GetComponentInParent<Damageable>();
            if (target != null)
            {
                Vector2 knockBack = new Vector2(Mathf.Abs(playerGiveKnockBack2.x) * moveInputX, playerGiveKnockBack2.y);
                target.TakeDamage(playerAttack2Damage, knockBack, playerAttack2InvincibleTime);
                Debug.Log(playerAttack2Damage);
            }
        }
    }

    private void Attack3() //アタック３の判定を出す(アタック３のアニメーションの途中で呼び出される)
    {
        Debug.Log("アタック３");
        Collider2D hit3 = Physics2D.OverlapCircle(new Vector2(transform.position.x + attack3Position.x * moveInputX, transform.position.y + attack3Position.y), attack3Range, enemyLayer);
        chargingForAttack3 = false;

        if (hit3 != null)
        {
            Damageable target = hit3.GetComponentInParent<Damageable>();
            if (target != null)
            {
                Vector2 knockBack = new Vector2(Mathf.Abs(playerGiveKnockBack3.x) * moveInputX, playerGiveKnockBack3.y);
                target.TakeDamage(playerAttack3Damage, knockBack, playerAttack3InvincibleTime);

                Debug.Log("アタック３成功");
            }
        }
        else
        {
            Debug.Log("アタック３失敗");
        }
    }

    private void StartInvincibleTimeInAttack3() //三段目の攻撃の無敵時間の開始
    {
        isInvincibleTimeInAttack3 = true;
        Debug.Log("三段目の攻撃中の無敵時間開始");
    }

    private void Attack3InvincibleTimer() //無敵時間のタイマーの処理
    {
        if (!isInvincibleTimeInAttack3)
        {
            return;
        }

        invincibleTimerInAttack3 += Time.fixedDeltaTime;

        if (invincibleTime - invincibleTimerInAttack3 <= 0f)
        {
            isInvincibleTimeInAttack3 = false;
            invincibleTimerInAttack3 = 0f;
            Debug.Log("三段目の攻撃中の無敵時間終了");
        }
    }

    private void afterAttack1()
    {
        Debug.Log("アタック１アニメーション終了");
        isAttack = false;
        fixedPlayerDirection = false;

        //アタック３への派生
        if (chargingLevel3)
        {
            canAttack3 = true;
        }
        //アタック２への派生
        /*else if (chargingLevel2 && isEvasion) //アタック２ではなく回避
        {
            chargingLevel2 = false;
            canAttack2 = false;

            hitNumber = 0;
            attack2Timer = 0f;

            Debug.Log("アタック２ではなく回避に派生");
        }*/
        else if (chargingLevel2) //アタック２へ
        {
            canAttack2 = true;
            Debug.Log("攻撃２可能");
        }
    }
    private void afterAttack2()
    {
        Debug.Log("アタック２アニメーション終了");
        hitNumber = 0;
        attack2Timer = 0f;

        chargingLevel2 = false;
        canAttack2 = false;
        isAttack = false; //攻撃キーの連打でアタック１が出ないようにするため
        isEvasion = false; //アタック２中の回避入力を無効にする
    }
    private void afterAtack3()
    {
        Debug.Log("アタック３アニメーション終了");
        canAttack3 = false;
        chargingLevel3 = false;
        chargingLevel2 = false; //アタック３中にチャージ２完了しても無効
        charging3Timer = 0f;

        isAttack = false;
    }

    private void OnDrawGizmosSelected() //攻撃範囲の図示
     { 
        Gizmos.DrawWireSphere( new Vector2(transform.position.x + attack1Position.x * moveInputX, transform.position.y + attack1Position.y), attack1Range );
        Gizmos.DrawWireSphere( new Vector2(transform.position.x + attack2Position.x * moveInputX, transform.position.y + attack2Position.y), attack2Range );
        Gizmos.DrawWireSphere( new Vector2(transform.position.x + attack3Position.x * moveInputX, transform.position.y + attack3Position.y), attack3Range );
     }

    private void HandleGroundedMovement() //地面での左右移動
    {
        if (CurrentActionState == ActionState.Hurt|| CurrentActionState == ActionState.Attacking || isEvasion)
        {
            return;
        }

        if (CurrentLocomotionState == LocomotionState.Grounded)
        {
            rb.linearVelocity = new Vector2(groundMoveSpeed * moveInput.x, rb.linearVelocity.y);
        }
    }

    private void HandleAirMovement() //空中移動
    {
        if (CurrentActionState == ActionState.Hurt || CurrentActionState == ActionState.Attacking)
        {
            return;
        }

        if (CurrentLocomotionState == LocomotionState.Airborne)
        {
            switch(moveInput.x)
            {
                case -1:
                rb.linearVelocity = new Vector2(Mathf.MoveTowards(rb.linearVelocity.x, -airMoveSpeed, airAcceleration * Time.fixedDeltaTime), rb.linearVelocity.y);
                break;

                case 0:
                rb.linearVelocity = new Vector2(Mathf.MoveTowards(rb.linearVelocity.x, 0f, airDeceleration * Time.fixedDeltaTime), rb.linearVelocity.y);
                break;

                case 1:
                rb.linearVelocity = new Vector2(Mathf.MoveTowards(rb.linearVelocity.x, airMoveSpeed, airAcceleration * Time.fixedDeltaTime), rb.linearVelocity.y);
                break;
            }

            if (jumpReleased && !isFastFalling && rb.linearVelocityY > 0) //落下速度の調節
            {
                rb.AddForce(Vector2.down * fallPower, ForceMode2D.Impulse);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -fastFallSpeed));

                //Debug.Log("落下調節");

                jumpReleased = false;
            }
        }
        else
        {
            jumpReleased = false;
        }
    }

    private void Jump() //ジャンプ
    {
        if (CurrentActionState == ActionState.Hurt || CurrentLocomotionState == LocomotionState.ClimbingLedge)
        {
            return;
        }

        if (canGroundJump || CurrentLocomotionState == LocomotionState.Airborne)
        {
            if (jumpPressed)
            {
                if (canGroundJump)
                {
                    //Debug.Log("地上ジャンプ");
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpPower);

                    jumpHoldTimer = 0f;
                    jumpPressed = false;
                }

                else if (!canGroundJump && CurrentLocomotionState == LocomotionState.Airborne)
                {
                    if (hasUsedAirJump == false && !wallKickRange) //二回目のジャンプ
                    {
                        if (isFastFalling) //空中ジャンプのとき、急降下中なら解除
                        {
                            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * slowDownFallMultiplier);

                            isFastFalling = false;
                            return;
                        }

                        rb.linearVelocity = new Vector2(rb.linearVelocity.x, airJumpPower);

                        jumpHoldTimer = 0f;
                        jumpPressed = false;
                        hasUsedAirJump = true;
                        hasUsedAirJumpAnimation = true;
                        canWallKick = false;

                        //ledgeJumpTimer = 0f;
                    }
                    else
                    {
                        jumpPressed = false;
                        //canWallKick = false;
                    }
                }
            }

            if (jumpHeld && jumpHoldTimer < maxJumpHoldTime && rb.linearVelocity.y > 0 && CurrentLocomotionState != LocomotionState.ClimbingLedge) //高さ調節
            {
                //Debug.Log("高さ調節");
                rb.AddForce(Vector2.up * jumpHoldForce, ForceMode2D.Force);
                jumpHoldTimer += Time.fixedDeltaTime;
            }
        }
    }

    private void StartFastFall() //急降下について
    {
        if (CurrentActionState == ActionState.Hurt)
        {
            return;
        }

        //Debug.Log(stopFastFalling);
        if (isFastFalling && CurrentLocomotionState == LocomotionState.Airborne) //急降下
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Min(rb.linearVelocity.y, -fastFallSpeed));
            //hasUsedAirJump = true;//急降下中のジャンプを無くす

            //Debug.Log(stopFastFalling);

            if (stopFastFalling) //急降下の解除
            {
                //Debug.Log("stopFastFalling");
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * slowDownFallMultiplier);

                isFastFalling = false;
                stopFastFalling = false;

                if (airJumpStateBeforeFastFalling == false) //空中ジャンプが使用されていないとき、空中ジャンプの回復
                {
                    hasUsedAirJump = false;
                    //Debug.Log("ジャンプ回復");
                }
            }
        }
    }

    private void EnterWallCling() //重力操作、壁張り付きで空中ジャンプと急降下回復
    {
        if (CurrentLocomotionState == LocomotionState.WallCling && CurrentActionState != ActionState.Hurt)
        {
            rb.gravityScale = 0f;
            hasUsedAirJump = false; //空中ジャンプ回復
            isFastFalling = false; //急降下回復
            canWallKick = false;

            //Debug.Log("重力ゼロ");
        }
        else if (CurrentActionState != ActionState.Attacking)
        {
            rb.gravityScale = 1f;
            //Debug.Log("重力１");
        }

        if (isRightTouchingWall || isAtRightLedge) //右の壁なら1
        {
            wallDirection = 1;
        }
        if (isLeftTouchingWall || isAtLeftLedge) //左の壁なら-1
        {
            wallDirection = -1;
        }
    }

    private void HandleWallMovement() //壁での上下移動
    {
        if (CurrentLocomotionState == LocomotionState.WallCling && CurrentActionState != ActionState.Hurt)
        {
            float velocityY = moveInput.y * wallMoveSpeed;
            rb.linearVelocity = new Vector2(0f, velocityY);
            //Debug.Log("壁での上下移動");
        }
    }

    private void DetachFromWall() //壁から離れるor壁キック
    {
        if (CurrentLocomotionState == LocomotionState.WallCling && moveInput.x == -wallDirection) //壁から離れる
        {
            float velocityX = moveInput.x * wallDetachForce;
            rb.linearVelocity = new Vector2(velocityX, rb.linearVelocity.y * detachWallMultiplier);
        }

        if ((isWallKick && moveInput.y >= 0) || canWallKick) //壁キック
        {
            Debug.Log("壁キック");
            float velocityX = -wallDirection * wallDetachForce;
            rb.linearVelocity = new Vector2(velocityX, wallKickForce);

            isWallKick = false;
            canWallKick = false;
        }
        else if (isWallKick && moveInput.y < 0)
        {
            isWallKick = false;
        }
    }

    private void StartLedgeClimb() //ClimbongLedgeへ状態変化
    {
        if ((isAtLeftLedge||isAtRightLedge) && moveInput.y > 0)
        {
            canLedgeClimb = true;
            //Debug.Log("崖上がり");
        }
    }

    private void HandleLedgeClimb() //崖上がり
    {
        if (CurrentLocomotionState != LocomotionState.ClimbingLedge || hasLedgeJumped)
        {
            return;
        }

        ledgeClimbDuration += Time.fixedDeltaTime; //上方向に速度を加える時間のタイマー
 
        if (ledgeClimbDuration < ledgeJumpUpTime) //ある一定時間まで上方向に上昇
        {
            rb.linearVelocity = new Vector2(0f, ledgeClimbUpSpeed);
            //Debug.Log("縦");
        }
        else if (ledgeJumpUpTime <= ledgeClimbDuration && ledgeClimbDuration < ledgeJumpHorizontalTime)
        {
            rb.linearVelocity = new Vector2(wallDirection * ledgeClimbForwardSpeed, 0f);
            //hasLedgeJumped = true;
            //Debug.Log("横方向");
        }
    }

    private void CompleteLedgeClimb()
    {
        if (CurrentLocomotionState == LocomotionState.Grounded || CurrentLocomotionState == LocomotionState.WallCling)
        {
            canLedgeClimb = false; //壁よじ登りの終わり
            hasLedgeJumped = false; //ledgejumpの回復
            ledgeClimbDuration = 0f; //壁よじ登りのタイマー0へ
            //Debug.Log("回復");
        }
    }

    private void StartLedgeJump()
    {
        if (CurrentLocomotionState == LocomotionState.ClimbingLedge)
        {
            if (jumpPressed)
            {
                canLedgeJump = true;
            }
            //ledgeJumpTimer += Time.fixedDeltaTime;
        }
        else if (CurrentLocomotionState == LocomotionState.Grounded && canLedgeJump)
        {
            rb.linearVelocityY = ledgeJumpPower;
            Debug.Log("崖上がりジャンプ");

            jumpPressed = false;
            jumpHeld = false;
            canLedgeJump = false;
        }

        //if (ledgeJumpTimer < ledgeJumpInputWindow && jumpPressed)
        //{
        //    Debug.Log("崖上がりジャンプキー");


        //    rb.linearVelocity = new Vector2(rb.linearVelocityX, ledgeJumpPower);

        //    ledgeClimbDuration = 0f;
        //    ledgeJumpTimer = 0f;
        //}
    }

    public void OnDamaged(float damage, Vector2 knockBack) //被弾処理
    {
        if (CurrentActionState == ActionState.Dead || isEvasionInvicible || isInvincibleTimeInAttack3)
        {
            Debug.Log("三段目の攻撃の無敵");
            return;
        }

        playerDamaged = true;

        if (playerDamaged)
        {
            playerHp -= damage;

            if (playerHp > 0)
            {
                Debug.Log("被ノックバック");
                rb.AddForce(knockBack, ForceMode2D.Impulse);
            }
        }
    }

    public void Evasion() //回避
    {
        //攻撃、被弾、死亡中、崖のぼり小ジャンプ中は使えない
        if (isEvasion && CurrentLocomotionState != LocomotionState.ClimbingLedge && CurrentActionState == ActionState.Nomal)
        {
            canEvasion = false;

            evasionInvicibleTimer += Time.fixedDeltaTime;

            if (evasionInvicibleTime - evasionInvicibleTimer >= 0f && !finishEvasionInvicibleTime)
            {
                isEvasionInvicible = true;
                //Debug.Log("無敵時間開始");
            }
            else if (evasionInvicibleTime - evasionInvicibleTimer <= 0f)
            {
                isEvasionInvicible = false;
                finishEvasionInvicibleTime = true;
                evasionInvicibleTimer = 0f;
                //Debug.Log("無敵時間終了");
            }

            //回避の残りの距離
            evasionRemaining -= evasionDistance * Time.fixedDeltaTime / evasionTime;
            //Debug.Log(evasionRemaining);

            //回避の開始したとき、壁に張り付いている状態または(Airborneだけど)ピンの下半分のみが壁に引っ付いているとき
            if (CurrentLocomotionState == LocomotionState.WallCling || isAtLeftLedge || isAtRightLedge || startEvasionInWalling)
            {
                rb.linearVelocity = new Vector2(-wallDirection * evasionDistance / evasionTime, 0f);

                startEvasionInWalling = true;
                //Debug.Log("回避（壁からスタート）");
            }
            else
            {
                rb.linearVelocity = new Vector2(moveInputX * evasionDistance / evasionTime, 0f);
                //Debug.Log("回避（壁以外からスタート）");
            }

            //指定のマス進むor一定距離以上進み壁に張り付くと終了(一定以上進まないと、壁に張り付いた状態から回避すると、壁に張り付いたままになってしまう)
            if (evasionRemaining <= 0f ||
            (evasionDistance - evasionRemaining >= minimumEvasionDistance && (CurrentLocomotionState == LocomotionState.WallCling || isAtLeftLedge || isAtRightLedge)))
            {
                Debug.Log("回避終了");

                isEvasion = false;
                //reEvasion = false;
                startEvasionInWalling = false;
                finishEvasionInvicibleTime = false;
                isEvasionInvicible = false;

                evasionInvicibleTimer = 0f;

                evasionRemaining = evasionDistance;

                rb.linearVelocityX = 0f;
            }
        }
        else if (!chargingLevel2) //２段目の攻撃ではなく、回避に派生するため
        {
            isEvasion = false;
        }

        //回避の再使用
        if (canEvasion)
        {
            return;
        }

        if (CurrentLocomotionState == LocomotionState.Grounded || CurrentLocomotionState == LocomotionState.WallCling)
        {
            canEvasion = true;
            Debug.Log("回避の再使用可能");
        }

        /*if ((beforeEvasionState == LocomotionState.Airborne || beforeEvasionState == LocomotionState.WallCling) && CurrentLocomotionState == LocomotionState.Grounded)
        {
            canEvasion = true;
        }
        else if (beforeEvasionState == LocomotionState.Grounded && CurrentLocomotionState != LocomotionState.Grounded)
        {
            reEvasion = true;
            //Debug.Log("reEvasion");
        }
        else if (reEvasion && CurrentLocomotionState == LocomotionState.Grounded)
        {
            canEvasion = true;
            //Debug.Log("evasion復活");
        }*/
    }
}

using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class EnemyController : MonoBehaviour, IDamageReceiver
{
    [Header("Componentなどの取得(変更非推奨)")]
    [SerializeField] EnemyData dataofenemy;
    [SerializeField] Transform playertransform;
    [SerializeField] private Rigidbody2D enemyrb;
    //private SpriteRenderer sr;
    [SerializeField] private Animator enemyanim;
    [SerializeField] LayerMask playerLayer;
    [SerializeField] LayerMask groundLayer;
    [Tooltip("赤敵の爪。攻撃クリップのイベントで判定を開閉します。")]
    [SerializeField] private Hitbox clawHitbox;
    private readonly AttackData clawAttack = new AttackData();

    [Header("状態確認(変更非推奨)")]
    public EnemyStatusBox EnemyCurrentStatus{get; private set;}
    public EnemyStatusBox EnemyLatestStatu;
    [SerializeField] private float currentHP;


    //全体制御。
    public enum EnemyStatusBox
    {
        Stay,
        Detect,
        Chase,
        Back,
        Attack,
        Hurt,
        Dead
    }
    private bool canChangeStatus;

    //移動制御。
    private float distanceX;
    private float distanceY;
    private float passTimeAfterDetect;

    //攻撃制御.
    private bool isInCoolTime;
    public bool hasHitedEnemyAttack;
    private int adjustFace=-1;//1or-1。
    private int attackActionPhase;
    private float attackActionTime;
    private float passTimeAfterAttackFixed;
    private float passTimeAfterAttackCool;
    private float passTimeAfterAttackHit;
    //BlueAttack(),YellowAttack().
    private float passTimeAfterAttackGenarate;
    private bool hadGenerate = false;

    //被弾死亡制御。
    private float passTimeAfterHurtFixed;
    private float passTimeAfterDead;


    //アニメーション用
    /*private int viewMoveSpriteNumber;
    private int viewAttackSpriteNumber;
    private int viewStaySpriteNumber;
    private int viewHurtSpriteNumber;
    private int viewDeadSpriteNumber;
    private float viewTimeMoveSprite;
    private float viewTimeAttackSprite;
    private float viewTimeStaySprite;
    private float viewTimeHurtSprite;
    private float viewTimeDeadSprite;*/
    //被弾、死亡用
    //public bool isDamaged;
    //private bool canBeDamaged;
    //private float passTimeAfterHurtNonDamage;
    //private bool canBeRemoved;
    //private bool isInKnockBack;

    [Header("デバック用(プレイヤーの攻撃システムが有る場合debugenmyは空に)")]
    [SerializeField] Damageable debugenmy; 
    [SerializeField] private float damage;
    [SerializeField] private Vector2 knockBack;
    [SerializeField] private float invincible;


    //処理
    void Start()
    {
        //sr = GetComponent<SpriteRenderer>();
        EnemyCurrentStatus = EnemyStatusBox.Stay;
        EnemyLatestStatu = EnemyStatusBox.Stay;
        //sr.sprite = dataofenemy.enemyStayAnimationSprites[0];
        canChangeStatus = true;
        isInCoolTime = false;
        //isDamaged = false;
        //canBeDamaged = true;
        //canBeRemoved = false;
        //isInKnockBack = false;
        currentHP = dataofenemy.enemyHp;
        hasHitedEnemyAttack = false;
        if(dataofenemy.enemyAttackActionForce.Length != dataofenemy.enemyAttackActionInterval.Length)
        {
            Debug.LogWarning("EnemyDataの攻撃アニメーション時の力の調整で要素数不一致が起きています");
        }
        if(playertransform == null)
        {
            GameObject Player= GameObject.FindWithTag("Player");
            if (Player == null)
            {
                Debug.LogWarning("Playerが見つかりません", this);
                enabled = false;
                return;
            }

            playertransform = Player.transform;
            Debug.Log("PlayerのTransformを自動取得しました");
        }
    }
    void Update()
    {
        if (GameTimeController.IsGameplayBlocked)
            return;
        if (clawHitbox != null && EnemyCurrentStatus == EnemyStatusBox.Attack && canChangeStatus)
            EndClaw();
        if(canChangeStatus)
        {
            BeforeDead();
            CheckDistance();
        }
        //CheckDamage();
        CheckTime();
        ControlAnimation();
        Damage();
        Attack();
        //Dead();
    }
    void FixedUpdate()
    {
        if (GameTimeController.IsGameplayBlocked)
            return;
        ChasePlayer();
        AttackAction();
        //KnockBack();
    }



    //関数
    void CheckDistance()//Stay,Detect,Chase,Attackへの変更
    {
        if(EnemyCurrentStatus != EnemyStatusBox.Dead)
        {
            distanceX = playertransform.position.x - transform.position.x;
            distanceY = playertransform.position.y - transform.position.y;
            //索敵範囲内か
            if(distanceX*distanceX + distanceY*distanceY < dataofenemy.enemySearchRange*dataofenemy.enemySearchRange)
            {
                if(EnemyCurrentStatus == EnemyStatusBox.Stay)
                {
                    passTimeAfterDetect = 0f;
                    EnemyCurrentStatus = EnemyStatusBox.Detect;
                    canChangeStatus = false;
                }
                else
                {
                    EnemyCurrentStatus = EnemyStatusBox.Chase;
                    canChangeStatus = true;
                }
            }
            else if(EnemyCurrentStatus == EnemyStatusBox.Detect)
            {
                EnemyCurrentStatus = EnemyStatusBox.Chase;
                canChangeStatus = true;
            }
            if(distanceX*distanceX + distanceY*distanceY < dataofenemy.enemyAttackRange*dataofenemy.enemyAttackRange && EnemyCurrentStatus != EnemyStatusBox.Stay && EnemyCurrentStatus != EnemyStatusBox.Detect)
            {
                if(!isInCoolTime)
                {
                    enemyrb.linearVelocityX = 0f;
                    EnemyCurrentStatus = EnemyStatusBox.Attack;
                    InitializeAttack();
                    ResetAttackObj();
                    /*viewAttackSpriteNumber = 0;
                    viewTimeAttackSprite = 0f;
                    attackActionPhase = -1;//初回のアクションを起こすため
                    attackActionTime = 0f;*/
                }
            }
            if(distanceX*distanceX + distanceY*distanceY > dataofenemy.enemyChaseRange*dataofenemy.enemyChaseRange)//追跡範囲内か
            {
                enemyrb.linearVelocityX = 0f;
                EnemyCurrentStatus = EnemyStatusBox.Stay;
                canChangeStatus = true;
            }
            if(distanceX*distanceX + distanceY*distanceY < dataofenemy.enemyBackRange * dataofenemy.enemyBackRange && dataofenemy.EnemyCurrentColor == EnemyData.EnemyColor.Yellow)
            {
                EnemyCurrentStatus = EnemyStatusBox.Back;
                canChangeStatus = false;
            }
        }
    }
    void ControlStatus()
    {
        switch (EnemyCurrentStatus)
        {
            case EnemyStatusBox.Back:
                canChangeStatus = true;
                break;
            default:
                Debug.LogWarning("変わらないといけないStatusが変更されていません");
                break;
        }
    }
    void CheckTime()
    {
        if(EnemyCurrentStatus == EnemyStatusBox.Detect)
        {
            passTimeAfterDetect += Time.deltaTime;
            if(passTimeAfterDetect >= dataofenemy.enemyDetectAnimationTime)
            {
                canChangeStatus = true;
            }
        }
        if(isInCoolTime)//硬直やクールタイムがアニメーションの表示時間より短い場合のでバックログを追加予定
        {
            passTimeAfterAttackCool += Time.deltaTime;
            if(passTimeAfterAttackCool >= dataofenemy.enemyCooltime)
            {
                isInCoolTime = false;
            }
        }
        if(EnemyCurrentStatus == EnemyStatusBox.Attack)
        {
            passTimeAfterAttackFixed += Time.deltaTime;
            if(passTimeAfterAttackFixed >= dataofenemy.enemyAttackAnimationTime)
            {
                canChangeStatus = true;
            }
        }
        if(EnemyCurrentStatus == EnemyStatusBox.Hurt)
        {
            passTimeAfterHurtFixed += Time.deltaTime;
            if(passTimeAfterHurtFixed >= dataofenemy.enemyHurtAnimationTime)
            {
                canChangeStatus = true;
            }
        }
        /*if(!canBeDamaged)
        {
            if(passTimeAfterHurtNonDamage >= dataofenemy.enemyNondamageTime)
            {
                canBeDamaged = true;
            }
        }*/
    }
    void ControlAnimation()
    {
        if(EnemyLatestStatu != EnemyCurrentStatus)
        {
            string enemyAnimationTrigger = EnemyCurrentStatus switch
            {
                EnemyStatusBox.Stay => "StayTrigger",
                EnemyStatusBox.Detect => "DetectTrigger",
                EnemyStatusBox.Chase => "ChaseTrigger",
                EnemyStatusBox.Back => "BackTrigger",
                EnemyStatusBox.Attack => "AttackTrigger",
                EnemyStatusBox.Hurt => "HurtTrigger",
                EnemyStatusBox.Dead => "DeadTrigger",
                _ => "ChaseStatus"//趣味。バグったときは動いていてほしい()
            };
            if (EnemyCurrentStatus == EnemyStatusBox.Attack && clawHitbox != null
                && dataofenemy.EnemyCurrentColor == EnemyData.EnemyColor.Red)
            {
                // 近距離でChaseを経由しない場合も、突進と爪を同じ開始点にそろえる。
                enemyanim.Play("Base Layer.EnemyAnimationAttack", 0, 0f);
            }
            else
            {
                enemyanim.SetTrigger(enemyAnimationTrigger);
            }
            EnemyLatestStatu = EnemyCurrentStatus;
            Debug.Log(enemyAnimationTrigger);
            Debug.Log("AnimationのSetTriggerが上記に変更されました");
        }
    }
    private void FacePlayer()
    {
        if (distanceX != 0f)
            adjustFace = distanceX > 0f ? 1 : -1;
        Vector3 scale = transform.localScale;
        scale.x = -adjustFace * Mathf.Abs(scale.x); // 元のスプライトは左向き
        transform.localScale = scale;
    }

    void ChasePlayer()
    {
        if (EnemyCurrentStatus != EnemyStatusBox.Chase || distanceX == 0f) return;
        FacePlayer();
        enemyrb.linearVelocityX = dataofenemy.enemySpeed * adjustFace;
    }
    void BackMotion()
    {
        Collider2D hit = Physics2D.OverlapBox(dataofenemy.enemyCheckBackOffset,dataofenemy.enemyCheckBackBox,0,groundLayer);
        if(!hit)canChangeStatus = true;
        enemyrb.AddForce(dataofenemy.backForce,ForceMode2D.Impulse);
    }
    void AttackAction()
    {
        if(EnemyCurrentStatus == EnemyStatusBox.Attack && attackActionPhase < dataofenemy.enemyAttackActionInterval.Length - 1)
        {
            if(attackActionPhase == -1)
            {
                attackActionPhase ++ ;
                enemyrb.AddForce(dataofenemy.enemyAttackActionForce[0]*adjustFace,ForceMode2D.Impulse);
            }
            attackActionTime += Time.fixedDeltaTime;
            if(attackActionTime >= dataofenemy.enemyAttackActionInterval[attackActionPhase])
            {
                attackActionPhase ++ ;
                enemyrb.AddForce(dataofenemy.enemyAttackActionForce[attackActionPhase]*adjustFace,ForceMode2D.Impulse);
                attackActionTime = 0f;
            }
        }
    }
    void Attack()
    {
        if(EnemyCurrentStatus == EnemyStatusBox.Attack)
        {
            switch(dataofenemy.EnemyCurrentColor)
            {
                case EnemyData.EnemyColor.Red:
                    if (clawHitbox == null) DebugAttack();
                    return;
                case EnemyData.EnemyColor.Blue:
                    BlueAttack();
                    return;
                case EnemyData.EnemyColor.Yellow:
                    YellowAttack();
                    return;
                default:
                    DebugAttack();
                    return;
            }
        }
    }
    void BeforeDead()
    {
        if(currentHP <= 0)
        {
            EnemyCurrentStatus = EnemyStatusBox.Dead;
            ResetAttackObj();
        }
        if(EnemyCurrentStatus == EnemyStatusBox.Dead)
        {
            passTimeAfterDead += Time.deltaTime;
            if(passTimeAfterDead >= dataofenemy.enemyDeadAnimationTime)
            {
                Dead();
            }
        }
    }
    void Dead()
    {
        Debug.Log("enemyDie");
        EndClaw();
        gameObject.SetActive(false);//Destroy()の方がいい説.
    }
    public void OnDamaged(float dama, Vector2 knock)
    {
        if(EnemyCurrentStatus != EnemyStatusBox.Dead)
        {
            EndClaw();
            enemyrb.linearVelocityX = 0f;
            EnemyCurrentStatus = EnemyStatusBox.Hurt;
            //何かでdamageの値を取得する(damagesystemからの取得を想定)
            currentHP -= dama;
            enemyrb.AddForce(knock,ForceMode2D.Impulse);
            //canBeDamaged = false;
            passTimeAfterHurtFixed = 0f;
            //passTimeAfterHurtNonDamage = 0f;
            /*viewHurtSpriteNumber = 0;
            viewTimeHurtSprite = 0f;*/
            canChangeStatus = false;

            //オブジェクト生成の中断.
            switch (dataofenemy.EnemyCurrentColor)
            {
                case EnemyData.EnemyColor.Red:
                    Debug.LogWarning("まだ作ってない挙動だよ");
                    break;
                case EnemyData.EnemyColor.Blue:
                    for(int i = 0; i < dataofenemy.enemyAttackObj.Length; i++)
                    {
                        if(dataofenemy.blueRockcs[i].isCreaking)
                        {
                            Debug.Log("岩の生成を中断します");
                            dataofenemy.blueRockcs[i].InitializeRock();
                            dataofenemy.enemyAttackObj[i].SetActive(false);
                        }
                    }
                    break;
                case EnemyData.EnemyColor.Yellow:
                    ResetAttackObj();
                    break;
                default:
                    Debug.LogWarning("まだ作ってない挙動だよ");
                    break;
            }
        }
    }

    //Attack()の各種メソッド.
    void InitializeAttack()
    {
        isInCoolTime = true;
        canChangeStatus = false;
        hasHitedEnemyAttack = false;
        attackActionPhase = -1;
        attackActionTime = 0f;
        passTimeAfterAttackFixed = 0f;
        passTimeAfterAttackCool = 0f;
        passTimeAfterAttackHit = 0f;
        passTimeAfterAttackGenarate = 0f;
        hadGenerate = false;
        if (dataofenemy.EnemyCurrentColor == EnemyData.EnemyColor.Red)
        {
            EndClaw();
            FacePlayer();
        }
    }
    void ResetAttackObj()
    {
        switch (dataofenemy.EnemyCurrentColor)
        {
            case EnemyData.EnemyColor.Red:
                Debug.LogWarning("まだ作ってない挙動だよ");
                break;
            case EnemyData.EnemyColor.Blue:
                for(int i = 0; i < dataofenemy.enemyAttackObj.Length; i++)
                {
                    dataofenemy.blueRockcs[i].InitializeRock();
                    Debug.Log("壊す許しを出そう");
                    dataofenemy.blueRockcs[i].canBroken = true;
                }
                break;
            case EnemyData.EnemyColor.Yellow:
                for(int i = 0; i < dataofenemy.enemyAttackObj.Length; i++)
                {
                    dataofenemy.flyRockcs[i].FadeOut();
                    Debug.Log("壊します");
                }
                break;
            default:
                Debug.LogWarning("まだ作ってない挙動だよ");
                break;
        }
    }
    // 赤敵の爪が伸びるフレームと戻るフレームに対応するAnimation Event。
    private void BeginClaw()
    {
        if (clawHitbox == null || EnemyCurrentStatus != EnemyStatusBox.Attack
            || dataofenemy.EnemyCurrentColor != EnemyData.EnemyColor.Red
            || currentHP <= 0f || GameTimeController.IsGameplayBlocked)
            return;

        clawAttack.stage = AttackStage.Normal;
        clawAttack.damage = dataofenemy.enemyAttack;
        clawAttack.knockBack = dataofenemy.enemyGiveKnockBack;
        clawAttack.invincibleTime = dataofenemy.enemyAttackInvincibleTime;
        clawHitbox.BeginAttack(adjustFace, clawAttack);
    }
    private void EndClaw()
    {
        if (clawHitbox != null)
            clawHitbox.EndAttack();
    }
    private void OnDisable()
    {
        EndClaw();
    }

    void BlueAttack()
    {
        if(dataofenemy.enemyAttackObj.Length == 0 || dataofenemy.enemyObjPopOffsetFromPlayer.Length == 0)//!=2とかにして固定化しても？マジックナンバーがすぎる？.
        {
            Debug.LogWarning("EnemyAttackの出現オブジェクト設定を見直して下さい");
            return;
        }
        if(dataofenemy.enemyAttackObj.Length != dataofenemy.enemyObjPopOffsetFromPlayer.Length /*|| enemyObjPopOffsetFromPlayer.Length != enemyObjPopTiming.Length*/)
        {
            Debug.LogWarning("EnemyDataの出現オブジェクト設定で要素数の不一致が起きています");
            return;
        }
        if(playertransform == null)
        {
            Debug.LogWarning("PlayerのLayerを確認して下さい");
            return;
        }
        if(hadGenerate)return;

        passTimeAfterAttackGenarate += Time.deltaTime;

        if(passTimeAfterAttackGenarate >= dataofenemy.enemyObjPopTiming)
        {
            for(int i = 0; i < dataofenemy.enemyAttackObj.Length; i++)
            {
                Debug.Log("オブジェクトの生成を開始します");
                dataofenemy.blueRockcs[i].canBroken = false;
                dataofenemy.enemyAttackObj[i].SetActive(true);
                dataofenemy.enemyAttackObj[i].transform.position = playertransform.position + dataofenemy.enemyObjPopOffsetFromPlayer[i];
                dataofenemy.blueRockcs[i].CheckCanGenerate();
            }
            hadGenerate = true;
            passTimeAfterAttackGenarate = 0f;
        }
    }
    void YellowAttack()//Blueとは、Offsetのみが違う.
    {
        if(dataofenemy.enemyAttackObj.Length == 0 || dataofenemy.enemyObjPopOffsetFromEnemy.Length == 0)
        {
            Debug.LogWarning("EnemyDataの出現オブジェクト設定を見直して下さい");
            return;
        }
        if(dataofenemy.enemyAttackObj.Length != dataofenemy.enemyObjPopOffsetFromEnemy.Length)
        {
            Debug.LogWarning("EnemyDataの出現オブジェクト設定で要素数の不一致が起きています");
            return;
        }
        if(playertransform == null)
        {
            Debug.LogWarning("PlayerのLayerを確認して下さい");
            return;
        }
        if(hadGenerate)return;

        passTimeAfterAttackGenarate += Time.deltaTime;

        if(passTimeAfterAttackGenarate >= dataofenemy.enemyObjPopTiming)
        {
            for(int i = 0; i < dataofenemy.enemyAttackObj.Length; i++)
            {
                distanceX = playertransform.position.x - transform.position.x;
                distanceY = playertransform.position.y - transform.position.y;
                Debug.Log("オブジェクトの生成を開始します");
                dataofenemy.enemyAttackObj[i].SetActive(true);
                dataofenemy.enemyAttackObj[i].transform.position = transform.position + dataofenemy.enemyObjPopOffsetFromEnemy[i];
                dataofenemy.flyRockcs[i].ShotRock(new Vector2(distanceX-dataofenemy.enemyObjPopOffsetFromEnemy[i].x,distanceY-dataofenemy.enemyObjPopOffsetFromEnemy[i].y));
            }
            hadGenerate = true;
            passTimeAfterAttackGenarate = 0f;
        }
    }
    void DebugAttack()
    {
        if(passTimeAfterAttackHit < dataofenemy.enemyHitTime)
        {
                passTimeAfterAttackHit += Time.deltaTime;
        }
        else if(!hasHitedEnemyAttack)
        {
            Collider2D hit = Physics2D.OverlapCircle(transform.position,dataofenemy.enemyHitRange,playerLayer);
            distanceX = playertransform.position.x - transform.position.x;
            if(hit != null && Vector2.Angle(transform.right,playertransform.position - transform.position) <= dataofenemy.enemyHitAngle)
            {
                hasHitedEnemyAttack = true;
            }
            if(hasHitedEnemyAttack)
            {
                Damageable target = hit.GetComponentInParent<Damageable>();
                if(target != null)
                {
                    target.TakeDamage(dataofenemy.enemyAttack, dataofenemy.enemyGiveKnockBack*new Vector2(adjustFace,1),dataofenemy.enemyAttackInvincibleTime);
                    Debug.Log("AttackSuccsess");
                }
            }
        }
        else
        {
            hasHitedEnemyAttack = true;
        }
    }

    //debug用
    void Damage()
    {
        if(debugenmy == null)return;
        if(Keyboard.current.mKey.wasPressedThisFrame)
        {
            //isDamaged = true;
            debugenmy.TakeDamage(damage,knockBack*-adjustFace,invincible);
        }
    }

    //産廃
    /*void ChangeSprite()
    {
        if(EnemyCurrentStatus == EnemyStatusBox.Chase)//追跡アニメーション
        {
            if(viewTimeMoveSprite >= dataofenemy.enemyChangeMoveSpritesInterval)
            {
                if(viewMoveSpriteNumber == dataofenemy.enemyMoveAnimationSprites.Length - 1)
                {
                    viewMoveSpriteNumber = 0;
                }
                else
                {
                    viewMoveSpriteNumber ++;
                }
                sr.sprite = dataofenemy.enemyMoveAnimationSprites[viewMoveSpriteNumber];
                if(distanceX < 0f)
                {
                    sr.flipX = true;//右向き素材想定。左向きのときfalse
                }
                else
                {
                    sr.flipX = false;//右向き素材前提
                }
                viewTimeMoveSprite = 0f;
            }
            else
            {
                viewTimeMoveSprite += Time.deltaTime;
            }
        }
        else if(EnemyCurrentStatus == EnemyStatusBox.Attack)//攻撃アニメーション
        {
            if(viewAttackSpriteNumber < dataofenemy.enemyAttackAnimationSprites.Length - 1)
            {
                if(viewTimeAttackSprite >= dataofenemy.enemyChangeAttackSpritesInterval)
                {
                    viewAttackSpriteNumber ++;
                    viewTimeAttackSprite = 0f;
                }
                else
                {
                    viewTimeAttackSprite += Time.deltaTime;
                }
                sr.sprite = dataofenemy.enemyAttackAnimationSprites[viewAttackSpriteNumber];
            }
        }
        else if(EnemyCurrentStatus == EnemyStatusBox.Hurt)//被弾アニメーション
        {
            if(viewHurtSpriteNumber < dataofenemy.enemyHurtAnimationSprites.Length - 1)
            {
                if(viewTimeHurtSprite >= dataofenemy.enemyChangeHurtSpritesInterval)
                {
                    viewHurtSpriteNumber ++;
                    viewTimeHurtSprite = 0f;
                }
                else
                {
                    viewTimeHurtSprite += Time.deltaTime;
                }
                sr.sprite = dataofenemy.enemyHurtAnimationSprites[viewHurtSpriteNumber];
            }
        }
        else if(EnemyCurrentStatus == EnemyStatusBox.Stay)//待機アニメーション
        {
            if(viewTimeStaySprite >= dataofenemy.enemyChangeStaySpritesInterval)
            {
                if(viewStaySpriteNumber == dataofenemy.enemyStayAnimationSprites.Length - 1)
                {
                    viewStaySpriteNumber = 0;
                }
                else
                {
                    viewStaySpriteNumber ++;
                }
                sr.sprite = dataofenemy.enemyStayAnimationSprites[viewStaySpriteNumber];
                viewTimeStaySprite = 0f;
            }
            else
            {
                viewTimeStaySprite += Time.deltaTime;
            }
        }
        else if(EnemyCurrentStatus == EnemyStatusBox.Dead)//被弾アニメーション
        {
            if(viewDeadSpriteNumber < dataofenemy.enemyDeadAnimationSprites.Length - 1)
            {
                if(viewTimeDeadSprite >= dataofenemy.enemyChangeDeadSpritesInterval)
                {
                    viewDeadSpriteNumber ++;
                    viewTimeDeadSprite = 0f;
                }
                else
                {
                    viewTimeDeadSprite += Time.deltaTime;
                }
                sr.sprite = dataofenemy.enemyDeadAnimationSprites[viewDeadSpriteNumber];
            }
            else if(viewDeadSpriteNumber == dataofenemy.enemyDeadAnimationSprites.Length - 1)
            {
                canBeRemoved = true;
            }
        }
    }*/
    /*void CheckDamage()
    {
        if(isDamaged && EnemyCurrentStatus != EnemyStatusBox.Dead) //&& canBeDamaged)
        {
            EnemyCurrentStatus = EnemyStatusBox.Hurt;
            //何かでdamageの値を取得する(damagesystemからの取得を想定)
            currentHP -= damage;
            isDamaged = false;
            //canBeDamaged = false;
            isInKnockBack = true;
            passTimeAfterHurtFixed = 0f;
            //passTimeAfterHurtNonDamage = 0f;
            viewHurtSpriteNumber = 0;
            viewTimeHurtSprite = 0f;
            canChangeStatus = false;
        }
    }*/
    /*void KnockBack()
    {
        if(isInKnockBack)
        {
            enemyrb.AddForce(knockBack,ForceMode2D.Impulse);
            isInKnockBack = false;
        }
    }*/
}

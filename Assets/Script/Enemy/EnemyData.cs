using UnityEngine;

public class EnemyData : MonoBehaviour
{
    //Enemyの種類。
    public enum EnemyColor
    {
        Red,
        Blue,
        Yellow
    }
    //能力値。
    [Header("能力値。基本的に固定値")]
    public EnemyColor EnemyCurrentColor{get; private set;}
    public float enemyHp{get; private set;}
    public float enemySpeed{get; private set;}
    public float enemyAttack{get; private set;}
    public Vector2 enemyGiveKnockBack{get; private set;}
    public float enemyAttackInvincibleTime{get; private set;}
    [Header("行動決定のための範囲設定")]
    public float enemySearchRange{get; private set;}
    public float enemyChaseRange{get; private set;}
    public float enemyAttackRange{get; private set;}
    [Header("攻撃の当たり判定")]
    public float enemyHitRange{get; private set;}
    public float enemyHitAngle{get; private set;}
    public float enemyHitTime{get; private set;}
    [Header("クールタイム")]
    public float enemyCooltime{get; private set;}

    //Attack()用.
    [Header("出現オブジェクト設定")]
    public GameObject[] enemyAttackObj{get; private set;}
    public Vector3[] enemyObjPopOffsetFromPlayer{get; private set;}
    public Vector3[] enemyObjPopOffsetFromEnemy{get; private set;}
    public float enemyObjPopTiming{get; private set;}

    //アニメーション設定。
    [Header("アニメーション時間をそのまま入れる")]
    public float enemyDetectAnimationTime{get; private set;}
    public float enemyAttackAnimationTime{get; private set;}
    public float enemyHurtAnimationTime{get; private set;}
    public float enemyDeadAnimationTime{get; private set;}
    [Header("攻撃アニメーション時の力の調整")]
    public Vector2[] enemyAttackActionForce{get; private set;}
    public float[] enemyAttackActionInterval{get; private set;}


    //public float enemyFixedTimeAttack;
    //public float enemyFixedTimeHurt;
    //public float enemyNondamageTime;
    
    /*public float enemyChangeMoveSpritesInterval;
    public float enemyChangeAttackSpritesInterval;
    public float enemyChangeStaySpritesInterval;
    public float enemyChangeHurtSpritesInterval;
    public float enemyChangeDeadSpritesInterval;
    public Sprite[] enemyMoveAnimationSprites;
    public Sprite[] enemyAttackAnimationSprites;
    public Sprite[] enemyStayAnimationSprites;
    public Sprite[] enemyHurtAnimationSprites;
    public Sprite[] enemyDeadAnimationSprites;*/
}
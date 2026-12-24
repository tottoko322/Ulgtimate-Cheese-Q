using UnityEngine;

// 回避などで被弾を拒否した場合は、被弾後の無敵時間も発生させない。
public interface IDamageGuard
{
    bool CanReceiveDamage { get; }
}

public class Damageable : MonoBehaviour
{
    [Tooltip("受け付ける攻撃。通常はAll、3段目だけ有効にする場合はThirdを指定します。")]
    [SerializeField] private AttackStageMask acceptedAttackStages = AttackStageMask.All;

    private float invincibleTimer;
    private IDamageReceiver receiver;

#if UNITY_EDITOR
    public bool IsDamageBlocked => invincibleTimer > 0f
        || (receiver is IDamageGuard guard && !guard.CanReceiveDamage);
#endif

    private void Awake()
    {
        receiver = GetComponent<IDamageReceiver>();

        if (receiver == null)
        {
            Debug.LogError("IDamageReceiverが見つかりません", this);
        }
    }

    private void Update()
    {
        if (invincibleTimer > 0f)
        {
            invincibleTimer = Mathf.Max(0f, invincibleTimer - Time.deltaTime);
        }
    }

    public void TakeDamage(float damage, Vector2 knockBack, float invincibleTime)
    {
        TakeDamage(damage, knockBack, invincibleTime, AttackStage.Normal);
    }

    public void TakeDamage(float damage, Vector2 knockBack, float invincibleTime, AttackStage stage)
    {
        TryTakeDamage(damage, knockBack, invincibleTime, stage);
    }

    public bool TryTakeDamage(float damage, Vector2 knockBack, float invincibleTime, AttackStage stage)
    {
        if (!isActiveAndEnabled || receiver == null || invincibleTimer > 0f
            || !acceptedAttackStages.Allows(stage)
            || (receiver is IDamageGuard guard && !guard.CanReceiveDamage))
        {
            return false;
        }

        receiver.OnDamaged(damage, knockBack);

        invincibleTimer = Mathf.Max(0f, invincibleTime);
        return true;
    }    
    
}

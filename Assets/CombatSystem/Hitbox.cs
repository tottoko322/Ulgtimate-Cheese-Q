using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class Hitbox : MonoBehaviour
{
    [SerializeField] private Damageable owner;
    [SerializeField] private AttackData attackData = new AttackData();
    [SerializeField] private LayerMask targetLayers = 0;
    [Tooltip("攻撃中だけ有効にする手足や武器の食らい判定")]
    [SerializeField] private Hurtbox extendedHurtbox;
    [Tooltip("移行中のシーンで、Hurtboxが未配置の相手も攻撃対象にする")]
    [SerializeField] private bool includeLegacyTargets;

    private Collider2D hitCollider;
    private readonly List<Collider2D> overlaps = new List<Collider2D>();
    private readonly HashSet<Damageable> hitTargets = new HashSet<Damageable>();
    private bool isAttacking;
    private AttackStage attackStage;
    private float damage;
    private float invincibleTime;
    private Vector2 knockBack;

    public bool IsAttacking => isAttacking;

#if UNITY_EDITOR
    public AttackStage ActiveStage => attackStage;
    public Hurtbox ExtendedHurtbox => extendedHurtbox;
#endif

    private void Awake()
    {
        hitCollider = GetComponent<Collider2D>();
        hitCollider.isTrigger = true;
        hitCollider.enabled = false;
        if (owner == null)
        {
            owner = GetComponentInParent<Damageable>();
        }
    }

    // Call once when the attack's active window begins. Facing is -1 or 1.
    public void BeginAttack(int facing)
    {
        BeginAttack(facing, attackData);
    }

    // A shared hitbox can use different settings for each step of a combo.
    public void BeginAttack(int facing, AttackData data)
    {
        if (!isActiveAndEnabled || hitCollider == null)
        {
            return;
        }
        if (owner == null || !owner.isActiveAndEnabled || data == null || facing == 0)
        {
            Debug.LogWarning("攻撃の持ち主・設定・方向を確認してください", this);
            return;
        }

        attackStage = data.stage;
        damage = Mathf.Max(0f, data.damage);
        invincibleTime = Mathf.Max(0f, data.invincibleTime);
        knockBack = new Vector2(
            Mathf.Abs(data.knockBack.x) * (facing < 0 ? -1 : 1),
            data.knockBack.y);
        hitTargets.Clear();
        isAttacking = true;
        hitCollider.enabled = true;
        if (extendedHurtbox != null)
            extendedHurtbox.SetReceiving(true);
    }

    public void EndAttack()
    {
        isAttacking = false;
        if (extendedHurtbox != null)
            extendedHurtbox.SetReceiving(false);
        if (hitCollider != null)
        {
            hitCollider.enabled = false;
        }
        overlaps.Clear();
        hitTargets.Clear();
    }

    private void FixedUpdate()
    {
        if (!isAttacking || GameTimeController.IsGameplayBlocked)
        {
            return;
        }
        if (owner == null || !owner.isActiveAndEnabled)
        {
            EndAttack();
            return;
        }

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(targetLayers);
        filter.useTriggers = true;
        overlaps.Clear();
        hitCollider.Overlap(filter, overlaps);

        for (int i = 0; i < overlaps.Count && isAttacking; i++)
        {
            Collider2D other = overlaps[i];
            if (other == null || !other.enabled || !other.gameObject.activeInHierarchy)
            {
                continue;
            }

            Damageable target = FindReceiver(other);
            if (target == null || target == owner || hitTargets.Contains(target))
            {
                continue;
            }

            if (target.TryTakeDamage(damage, knockBack, invincibleTime, attackStage))
            {
                hitTargets.Add(target);
            }
        }
    }

    private Damageable FindReceiver(Collider2D other)
    {
        if (other.TryGetComponent(out Hurtbox hurtbox))
            return hurtbox.IsReceiving ? hurtbox.Receiver : null;

        // 専用の食らい判定を持つ相手は、物理衝突用の本体から被弾させない。
        if (!includeLegacyTargets || other.TryGetComponent<Hitbox>(out _))
            return null;
        Damageable target = other.GetComponentInParent<Damageable>();
        return target != null && target.GetComponentInChildren<Hurtbox>(true) == null
            ? target : null;
    }

    private void OnDisable()
    {
        EndAttack();
    }
}


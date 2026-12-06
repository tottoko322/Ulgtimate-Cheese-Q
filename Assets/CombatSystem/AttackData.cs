using UnityEngine;

[System.Serializable]
public class AttackData
{
    [Tooltip("プレイヤーの連続攻撃はFirst・Second・Third、段数のない攻撃はNormalを指定します。")]
    public AttackStage stage = AttackStage.Normal;
    [Min(0f)] public float damage;
    public Vector2 knockBack;
    [Min(0f)] public float invincibleTime;
}


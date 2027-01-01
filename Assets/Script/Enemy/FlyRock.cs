using System;
using UnityEngine;

public class FlyRock : MonoBehaviour
{
    [Header("設定値")]
    [SerializeField] private float shotForce;
    [SerializeField] private float fadeOutTime;
    private float passTimePop;
    [Header("コンポーネント取得")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private ParticleSystem fadeoutps;
    
    void Update()
    {
        passTimePop += Time.deltaTime;
        if(passTimePop >= fadeOutTime)FadeOut();
    }

    public void ShotRock(Vector2 pltr)//生成時呼び出し.
    {
        rb.linearVelocity = Vector2.zero;
        rb.AddForce(pltr.normalized*shotForce,ForceMode2D.Impulse);
    }
    public void FadeOut()//消滅時呼び出し.
    {
        passTimePop = 0;
        fadeoutps.Play();
        gameObject.SetActive(false);
    }
}

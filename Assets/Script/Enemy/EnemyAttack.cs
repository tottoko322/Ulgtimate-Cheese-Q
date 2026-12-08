using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("Component取得")]
    [SerializeField] Transform playerTR;
    //[SerializeField] EnemyController enemycontrs;

    [Header("出現オブジェクト設定")]
    public GameObject[] enemyAttackObj;
    public Vector3[] enemyObjPopOffsetFromPlayer;
    public float enemyObjPopTiming;
    private float passTimeAfterAttack;
    private bool hadGenerate = false;


    void Start()
    {
        if(playerTR == null)
        {
            GameObject Player= GameObject.FindWithTag("Player");
            playerTR = Player.transform;
        }
        /*if(enemycontrs == null)
        {
            enemycontrs = GetComponent<EnemyController>();
        }*/
    }

    public void RedAttack()
    {
        
    }

    public void BlueAttack()
    {
        if(enemyAttackObj == null || enemyObjPopOffsetFromPlayer == null)
        {
            Debug.Log("EnemyAttackの出現オブジェクト設定を見直して下さい");
            return;
        }
        if(enemyAttackObj.Length != enemyObjPopOffsetFromPlayer.Length /*|| enemyObjPopOffsetFromPlayer.Length != enemyObjPopTiming.Length*/)
        {
            Debug.Log("EnemyAttackで要素数の不一致が起きています");
            return;
        }
        if(playerTR == null)
        {
            Debug.Log("Playerのレイヤー設定を確認して下さい");
            return;
        }
        /*if(enemycontrs == null)
        {
            Debug.Log("EnemyControllerが見つかりません");
            return;
        }*/
        if(hadGenerate)return;

        passTimeAfterAttack += Time.deltaTime;

        if(passTimeAfterAttack >= enemyObjPopTiming)
        {
            for(int i = 0; i < enemyAttackObj.Length; i++)
            {
                Instantiate(enemyAttackObj[i],playerTR.position + enemyObjPopOffsetFromPlayer[i],Quaternion.identity);
            }
            hadGenerate = true;
            passTimeAfterAttack = 0f;
        }

        /*for(int i = 0; i < enemyAttackObj.Length; i++)
        {
            StartCoroutine(PopTiming(enemyObjPopTiming[i],i));
        }*/
    }

    public void YellowAttack()
    {
        
    }

    public void InitializeAttack()
    {
        passTimeAfterAttack = 0f;
        hadGenerate= false;
    }


    /*IEnumerator PopTiming(float duration, int index)
    {
        yield return new WaitForSeconds(duration);
        if(enemycontrs.EnemyCurrentStatus != EnemyController.EnemyStatusBox.Attack)
        {
            yield break;
        }
        Instantiate(enemyAttackObj[index],playerTR.position + enemyObjPopOffsetFromPlayer[index],Quaternion.identity);
    }*/
}

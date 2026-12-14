using UnityEngine;

public class SignScript : MonoBehaviour
{
    public bool storyDialogue;
    public bool beginDialogueAfterInFrontOfSign;
    public bool isFrontSign;
    public bool startDialogueAfterBotton;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (beginDialogueAfterInFrontOfSign)
            {
                isFrontSign = true;

                return;
            }
            startDialogueAfterBotton = true;
            Debug.Log("看板に接触");
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (beginDialogueAfterInFrontOfSign)
            {
                isFrontSign = false;

                return;
            }
            startDialogueAfterBotton = false;
            Debug.Log("看板から離れる");
        }
    }
}

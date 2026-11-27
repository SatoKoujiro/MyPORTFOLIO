using TMPro;
using UnityEngine;

public class StealthHud : MonoBehaviour
{
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text resultText;

    private string currentMessage;
    private bool isAlerted;

    public void Setup(TMP_Text objective, TMP_Text message, TMP_Text result)
    {
        objectiveText = objective;
        messageText = message;
        resultText = result;
        Refresh();
    }

    public void SetKeycardCollected(bool collected)
    {
        objectiveText.text = collected
            ? "OBJECTIVE  回収地点へ"
            : "OBJECTIVE  黄色いカードを回収";
    }

    public void ShowMessage(string message)
    {
        currentMessage = message;
        Refresh();
    }

    public void SetAlert(bool alerted)
    {
        isAlerted = alerted;
        Refresh();
    }

    public void ShowResult(string result)
    {
        objectiveText.gameObject.SetActive(false);
        messageText.gameObject.SetActive(false);
        resultText.text = result;
        resultText.gameObject.SetActive(true);
    }

    public void ResetResult()
    {
        currentMessage = string.Empty;
        isAlerted = false;
        objectiveText.gameObject.SetActive(true);
        messageText.gameObject.SetActive(true);
        resultText.gameObject.SetActive(false);
        Refresh();
    }

    private void Refresh()
    {
        if (messageText == null)
        {
            return;
        }

        messageText.text = isAlerted ? "警戒中！  " + currentMessage : currentMessage;
        messageText.color = isAlerted ? new Color(1f, 0.35f, 0.25f) : Color.white;
    }
}

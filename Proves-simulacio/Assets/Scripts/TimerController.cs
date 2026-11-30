using TMPro;
using UnityEngine;

public class TimerController : MonoBehaviour
{
    [SerializeField] private float maxTime;
    private float currentTime;
    private bool isTimerRunning = false;
    public TextMeshProUGUI timerText;

    void Start()
    {
        StartTimer();
    }

    void Update()
    {
        if (isTimerRunning)
        {
            ChangeTime();
        }

        int hours = Mathf.FloorToInt(currentTime / 3600);
        int minutes = Mathf.FloorToInt((currentTime % 3600) / 60);
        int seconds = Mathf.FloorToInt(currentTime % 60);

        timerText.text = string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, seconds);
    }

    private void StartTimer()
    {
        isTimerRunning = true;
        currentTime = maxTime;
    }

    private void ChangeTime()
    {
        currentTime -= Time.deltaTime;

        if (currentTime <= 0)
        {
            currentTime = 0;
            isTimerRunning = false;
            Debug.Log("Time's up!");
            //ResetTimer();
        }
    }

    private void ResetTimer()
    {
        currentTime = maxTime;
    }

    public float GetCurrentTime()
    {
        return currentTime;
    }

    public void SetCurrentTime(float time)
    {
        currentTime = time;
    }
}
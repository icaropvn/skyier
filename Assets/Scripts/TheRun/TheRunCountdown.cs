using TMPro;
using UnityEngine;

public sealed class TheRunCountdown : MonoBehaviour
{
    [SerializeField, Min(1)] private int durationSeconds = 75;
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Text startLabel;

    public int DurationSeconds => durationSeconds;
    public TMP_FontAsset Font => label.font;

    private System.Func<double> raceClock;
    private double deadline;
    private int displayedSeconds = -1;
    private int displayedStartSecond;

    public void UseRaceClock(System.Func<double> clock) => raceClock = clock;

    public void ShowStartSeconds(double remaining)
    {
        int seconds = remaining > 0 && remaining <= 3 ? Mathf.CeilToInt((float)remaining) : 0;
        if (seconds == displayedStartSecond)
            return;

        displayedStartSecond = seconds;
        startLabel.gameObject.SetActive(seconds > 0);
        if (seconds > 0)
            startLabel.text = seconds.ToString();
    }

    private void Start()
    {
        deadline = Time.timeAsDouble + durationSeconds;
        Update();
    }

    private void Update()
    {
        double remaining = raceClock?.Invoke() ?? deadline - Time.timeAsDouble;
        int seconds = Mathf.Max(0, Mathf.CeilToInt((float)remaining));
        if (seconds == displayedSeconds)
            return;

        displayedSeconds = seconds;
        label.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
}

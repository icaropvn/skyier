using System;
using UnityEngine;

[Serializable]
public sealed class TheRunRaceResult
{
    [Serializable]
    public sealed class Entry
    {
        public int player;
        public string name;
        public int position;
    }

    private static readonly int[] PointsByPosition = { 50, 25, 10, 5 };
    private const string ProgressKey = "TheRunProgress";

    [Serializable]
    private sealed class Progress
    {
        public int points;
        public string lastRace;
    }

    public string raceId;
    public Entry[] entries;

    public static int TotalPoints => ReadProgress().points;

    public static int PointsFor(int position) =>
        position > 0 && position <= PointsByPosition.Length ? PointsByPosition[position - 1] : 0;

    public Entry FindPlayer(int player) => Array.Find(entries, entry => entry.player == player);

    public void SavePoints(int localPlayer)
    {
        var progress = ReadProgress();
        if (progress.lastRace == raceId)
            return;

        progress.lastRace = raceId;
        int earned = PointsFor(FindPlayer(localPlayer)?.position ?? 0);
        progress.points = (int)Math.Min(int.MaxValue, (long)progress.points + earned);
        PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(progress));
        PlayerPrefs.Save();
    }

    private static Progress ReadProgress()
    {
        string stored = PlayerPrefs.GetString(ProgressKey, "");
        return string.IsNullOrEmpty(stored) ? new Progress() : JsonUtility.FromJson<Progress>(stored) ?? new Progress();
    }
}

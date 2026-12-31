using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Runs the race: timer, gates, penalties and the best time on this device.</summary>
[DefaultExecutionOrder(50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(RaceHud))]
public class RaceManager : MonoBehaviour
{
    public SkierController skier;
    public SnowCorridor course;
    [Tooltip("Middle of the start line, blue arrow downhill.")]
    public Transform startLine;
    public float startWidth = 10f;
    [Tooltip("Middle of the finish line, blue arrow downhill.")]
    public Transform finishLine;
    public float finishWidth = 15f;
    [Tooltip("Seconds added for every missed gate.")]
    public float missedGatePenalty = 3f;

    RaceLogic race;
    RaceHud hud;
    Vector3 previous;
    string saveKey;
    float bestTime;
    float[] bestGateTimes;
    int splitEvery;

    void Start()
    {
        hud = GetComponent<RaceHud>();
        List<RaceLine> gates = new List<RaceLine>();
        int hash = 17;
        foreach (RaceGate gate in course.GatesInOrder())
        {
            RaceLine line = new RaceLine(gate.leftFlag.position, gate.rightFlag.position);
            gates.Add(line);
            // Moving a gate makes a new course, with its own best time.
            hash = hash * 31 + Mathf.RoundToInt(line.Middle.x);
            hash = hash * 31 + Mathf.RoundToInt(line.Middle.z);
        }
        race = new RaceLogic(gates, Line(startLine, startWidth), Line(finishLine, finishWidth), missedGatePenalty);
        splitEvery = Mathf.Max(1, gates.Count / 4);
        saveKey = "SkiRace." + hash.ToString(CultureInfo.InvariantCulture);
        LoadBest();
        skier.Restarted += Restart;
        Restart();
    }

    void OnDestroy()
    {
        if (skier != null)
            skier.Restarted -= Restart;
    }

    static RaceLine Line(Transform line, float width)
    {
        return new RaceLine(line.position - line.right * (width * 0.5f), line.position + line.right * (width * 0.5f));
    }

    void Restart()
    {
        race.Reset();
        previous = skier.transform.position;
        hud.ShowReady(bestTime, race.GateCount);
    }

    void LateUpdate()
    {
        if (race.State == RaceState.Finished && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            skier.Restart();
            return;
        }

        Vector3 now = skier.transform.position;
        RaceEvent happened = race.Step(previous, now, Time.deltaTime);
        previous = now;

        switch (happened)
        {
            case RaceEvent.Started:
                hud.ShowMessage("GO!", RaceHud.Good, 1f);
                break;
            case RaceEvent.GateMissed:
                hud.ShowMessage("MISSED GATE  +" + missedGatePenalty.ToString("0.0", CultureInfo.InvariantCulture), RaceHud.Bad, 1.6f);
                break;
            case RaceEvent.GatePassed:
                ShowSplit(race.NextGate);
                break;
            case RaceEvent.Finished:
                Finish();
                break;
        }
        hud.Refresh(race, skier.speedKmh);
    }

    void ShowSplit(int gate)
    {
        // Three intermediate times, compared with the best run.
        if (bestGateTimes == null || gate % splitEvery != 0 || gate >= race.GateCount)
            return;
        float difference = race.GateTimes[gate - 1] - bestGateTimes[gate - 1];
        hud.ShowMessage(RaceHud.Signed(difference), difference <= 0f ? RaceHud.Good : RaceHud.Bad, 2f);
    }

    void Finish()
    {
        bool record = bestTime <= 0f || race.Total < bestTime;
        hud.ShowResult(race, bestTime, record);
        if (!record)
            return;
        bestTime = race.Total;
        bestGateTimes = (float[])race.GateTimes.Clone();
        SaveBest();
    }

    void SaveBest()
    {
        StringBuilder text = new StringBuilder();
        foreach (float time in bestGateTimes)
            text.Append(time.ToString("0.000", CultureInfo.InvariantCulture)).Append(';');
        PlayerPrefs.SetFloat(saveKey, bestTime);
        PlayerPrefs.SetString(saveKey + ".Gates", text.ToString());
        PlayerPrefs.Save();
    }

    void LoadBest()
    {
        bestTime = PlayerPrefs.GetFloat(saveKey, 0f);
        bestGateTimes = null;
        string[] parts = PlayerPrefs.GetString(saveKey + ".Gates", "").Split(';');
        if (bestTime <= 0f || parts.Length != race.GateCount + 1)
            return;
        float[] times = new float[race.GateCount];
        for (int i = 0; i < times.Length; i++)
            if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out times[i]))
                return;
        bestGateTimes = times;
    }

    [ContextMenu("Forget Best Time")]
    void ForgetBest()
    {
        if (saveKey == null)
            return;
        PlayerPrefs.DeleteKey(saveKey);
        PlayerPrefs.DeleteKey(saveKey + ".Gates");
        LoadBest();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        if (startLine != null)
            Gizmos.DrawLine(startLine.position - startLine.right * (startWidth * 0.5f), startLine.position + startLine.right * (startWidth * 0.5f));
        if (finishLine != null)
            Gizmos.DrawLine(finishLine.position - finishLine.right * (finishWidth * 0.5f), finishLine.position + finishLine.right * (finishWidth * 0.5f));
    }
}

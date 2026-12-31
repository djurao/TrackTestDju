using System.Collections.Generic;
using UnityEngine;

public enum RaceState { Waiting, Running, Finished }

public enum RaceEvent { None, Started, GatePassed, GateMissed, Finished }

/// <summary>A line on the snow between two points: a gate, the start or the finish.</summary>
public struct RaceLine
{
    public Vector3 left;
    public Vector3 right;

    public RaceLine(Vector3 left, Vector3 right)
    {
        this.left = left;
        this.right = right;
    }

    public Vector3 Middle
    {
        get { return (left + right) * 0.5f; }
    }
}

/// <summary>
/// Giant slalom rules: time runs from start to finish line, every gate has to be passed
/// between its flags, and each missed gate adds a penalty.
/// </summary>
public class RaceLogic
{
    const float FlagMargin = 0.35f;  // brushing a flag still counts
    const float LineReach = 90f;     // how far beside a gate its line still counts as crossed

    readonly List<RaceLine> gates;
    readonly Vector3[] directions;
    readonly RaceLine start;
    readonly RaceLine finish;
    readonly Vector3 startDirection;
    readonly Vector3 finishDirection;
    readonly float penalty;

    public RaceState State { get; private set; }
    public float Time { get; private set; }
    public int NextGate { get; private set; }
    public int Missed { get; private set; }
    /// <summary>Race time at each gate, penalties included.</summary>
    public readonly float[] GateTimes;

    public int GateCount
    {
        get { return gates.Count; }
    }

    public float Penalty
    {
        get { return Missed * penalty; }
    }

    public float Total
    {
        get { return Time + Penalty; }
    }

    public RaceLogic(List<RaceLine> gates, RaceLine start, RaceLine finish, float penalty)
    {
        this.gates = gates;
        this.start = start;
        this.finish = finish;
        this.penalty = penalty;
        GateTimes = new float[gates.Count];
        directions = new Vector3[gates.Count];
        for (int i = 0; i < gates.Count; i++)
        {
            Vector3 from = i > 0 ? gates[i - 1].Middle : start.Middle;
            Vector3 to = i + 1 < gates.Count ? gates[i + 1].Middle : finish.Middle;
            directions[i] = Direction(gates[i], to - from);
        }
        Vector3 first = gates.Count > 0 ? gates[0].Middle : finish.Middle;
        Vector3 last = gates.Count > 0 ? gates[gates.Count - 1].Middle : start.Middle;
        startDirection = Direction(start, first - start.Middle);
        finishDirection = Direction(finish, finish.Middle - last);
        Reset();
    }

    public void Reset()
    {
        State = RaceState.Waiting;
        Time = 0f;
        NextGate = 0;
        Missed = 0;
    }

    /// <summary>Call once per frame with where the skier was and is.</summary>
    public RaceEvent Step(Vector3 from, Vector3 to, float dt)
    {
        float part, side, half;
        if (State == RaceState.Waiting)
        {
            if (!Crosses(start, startDirection, from, to, out part, out side, out half))
                return RaceEvent.None;
            State = RaceState.Running;
            Time = (1f - part) * dt;
            return RaceEvent.Started;
        }
        if (State == RaceState.Finished)
            return RaceEvent.None;

        if (Crosses(finish, finishDirection, from, to, out part, out side, out half) && Mathf.Abs(side) <= half + 1f)
        {
            Time += part * dt;
            Missed += gates.Count - NextGate;
            for (; NextGate < gates.Count; NextGate++)
                GateTimes[NextGate] = Total;
            State = RaceState.Finished;
            return RaceEvent.Finished;
        }

        Time += dt;
        if (NextGate >= gates.Count)
            return RaceEvent.None;

        bool crossed = Crosses(gates[NextGate], directions[NextGate], from, to, out part, out side, out half);
        if (crossed && Mathf.Abs(side) <= half + FlagMargin)
            return Count(false);
        // Went past beside the flags, or cut the corner so far that the following gate is already behind.
        if (crossed || SkippedTo(NextGate + 1, to))
            return Count(true);
        return RaceEvent.None;
    }

    RaceEvent Count(bool missed)
    {
        if (missed)
            Missed++;
        GateTimes[NextGate] = Total;
        NextGate++;
        return missed ? RaceEvent.GateMissed : RaceEvent.GatePassed;
    }

    bool SkippedTo(int gate, Vector3 at)
    {
        if (gate >= gates.Count)
            return false;
        Vector3 offset = at - gates[gate].Middle;
        offset.y = 0f;
        return offset.sqrMagnitude < 400f
            && Vector3.Dot(offset, directions[gate]) > 0f
            && Vector3.Dot(at - gates[gate - 1].Middle, directions[gate - 1]) > 0f;
    }

    static Vector3 Direction(RaceLine line, Vector3 downhill)
    {
        Vector3 across = line.right - line.left;
        Vector3 direction = new Vector3(-across.z, 0f, across.x).normalized;
        return Vector3.Dot(direction, downhill) < 0f ? direction * -1f : direction;
    }

    static bool Crosses(RaceLine line, Vector3 direction, Vector3 from, Vector3 to, out float part, out float side, out float half)
    {
        Vector3 middle = line.Middle;
        float before = Vector3.Dot(from - middle, direction);
        float after = Vector3.Dot(to - middle, direction);
        part = side = half = 0f;
        if (before >= 0f || after < 0f)
            return false;
        part = before / (before - after);
        Vector3 across = line.right - line.left;
        across.y = 0f;
        half = across.magnitude * 0.5f;
        side = Vector3.Dot(from + (to - from) * part - middle, across.normalized);
        return Mathf.Abs(side) < LineReach;
    }
}

using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>On-screen time, speed, gates and result. Builds its own canvas when the game starts.</summary>
[DisallowMultipleComponent]
public class RaceHud : MonoBehaviour
{
    public static readonly Color Good = new Color(0.45f, 1f, 0.55f, 1f);
    public static readonly Color Bad = new Color(1f, 0.38f, 0.30f, 1f);

    [Tooltip("Leave empty for Unity's built-in font.")]
    public Font font;

    Text timeText, gateText, bestText, speedText, messageText, resultText;
    GameObject resultPanel;
    float messageUntil;
    int shownSpeed = -1, shownGate = -1, shownMissed = -1;

    void Awake()
    {
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject root = new GameObject("Race HUD");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        root.transform.SetParent(transform, false);

        Vector2 top = new Vector2(0.5f, 1f), topLeft = new Vector2(0f, 1f), bottomRight = new Vector2(1f, 0f), center = new Vector2(0.5f, 0.5f);
        timeText = Label(root.transform, "Time", top, new Vector2(0f, -30f), new Vector2(700f, 110f), 84, TextAnchor.UpperCenter);
        gateText = Label(root.transform, "Gates", topLeft, new Vector2(60f, -36f), new Vector2(700f, 60f), 44, TextAnchor.UpperLeft);
        bestText = Label(root.transform, "Best", topLeft, new Vector2(60f, -94f), new Vector2(700f, 50f), 34, TextAnchor.UpperLeft);
        speedText = Label(root.transform, "Speed", bottomRight, new Vector2(-60f, 40f), new Vector2(600f, 100f), 72, TextAnchor.LowerRight);
        messageText = Label(root.transform, "Message", top, new Vector2(0f, -170f), new Vector2(1400f, 100f), 66, TextAnchor.UpperCenter);

        resultPanel = new GameObject("Result");
        resultPanel.transform.SetParent(root.transform, false);
        Image background = resultPanel.AddComponent<Image>();
        background.color = new Color(0.04f, 0.09f, 0.18f, 0.82f);
        background.raycastTarget = false;
        Place(background.rectTransform, center, Vector2.zero, new Vector2(900f, 600f));
        resultText = Label(resultPanel.transform, "Text", center, Vector2.zero, new Vector2(820f, 540f), 50, TextAnchor.MiddleCenter);
        resultText.supportRichText = true;
        resultPanel.SetActive(false);
    }

    Text Label(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        GameObject child = new GameObject(label);
        child.transform.SetParent(parent, false);
        Text text = child.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        // White snow behind white letters needs a dark edge.
        Outline outline = child.AddComponent<Outline>();
        outline.effectColor = new Color(0.03f, 0.08f, 0.18f, 0.85f);
        outline.effectDistance = new Vector2(2.5f, -2.5f);
        Place(text.rectTransform, anchor, position, size);
        return text;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static string Clock(float seconds)
    {
        int hundredths = Mathf.RoundToInt(seconds * 100f);
        return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}.{2:00}", hundredths / 6000, hundredths / 100 % 60, hundredths % 100);
    }

    public static string Signed(float seconds)
    {
        return (seconds < 0f ? "-" : "+") + Mathf.Abs(seconds).ToString("0.00", CultureInfo.InvariantCulture);
    }

    public void ShowReady(float best, int gates)
    {
        resultPanel.SetActive(false);
        messageText.text = "";
        messageUntil = 0f;
        shownGate = shownMissed = -1;
        timeText.text = Clock(0f);
        bestText.text = best > 0f ? "BEST  " + Clock(best) : "";
    }

    public void ShowMessage(string message, Color color, float seconds)
    {
        messageText.text = message;
        messageText.color = color;
        messageUntil = Time.time + seconds;
    }

    public void Refresh(RaceLogic race, float speedKmh)
    {
        if (race.State == RaceState.Running)
            timeText.text = Clock(race.Total);
        if (messageUntil > 0f && Time.time > messageUntil)
        {
            messageText.text = "";
            messageUntil = 0f;
        }
        int speed = Mathf.RoundToInt(speedKmh);
        if (speed != shownSpeed)
        {
            shownSpeed = speed;
            speedText.text = speed + " km/h";
        }
        if (race.NextGate != shownGate || race.Missed != shownMissed)
        {
            shownGate = race.NextGate;
            shownMissed = race.Missed;
            gateText.text = "GATE  " + shownGate + " / " + race.GateCount + (shownMissed > 0 ? "    MISSED  " + shownMissed : "");
            gateText.color = shownMissed > 0 ? Bad : Color.white;
        }
    }

    public void ShowResult(RaceLogic race, float previousBest, bool record)
    {
        timeText.text = Clock(race.Total);
        messageText.text = "";
        messageUntil = 0f;
        string text = "<size=78>" + Clock(race.Total) + "</size>\n\n";
        text += race.Missed == 0
            ? "Clean run, all " + race.GateCount + " gates\n"
            : "Skiing " + Clock(race.Time) + "\n" + race.Missed + " missed  +" + race.Penalty.ToString("0.0", CultureInfo.InvariantCulture) + " s\n";
        if (record)
            text += "<color=#73FF8C>NEW BEST TIME</color>\n";
        else
            text += "Best " + Clock(previousBest) + "   (" + Signed(race.Total - previousBest) + ")\n";
        text += "\n<size=36>Press R or tap to race again</size>";
        resultText.text = text;
        resultPanel.SetActive(true);
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BoardroomAgenda : MonoBehaviour
{
    private sealed class Meeting
    {
        public readonly string Time, Title, Lead, Agenda, Outcome;
        public readonly int Minutes;
        public Meeting(string time, string title, string lead, string agenda, string outcome, int minutes)
        { Time = time; Title = title; Lead = lead; Agenda = agenda; Outcome = outcome; Minutes = minutes; }
    }

    private static readonly Meeting[] Schedule =
    {
        new Meeting("09:00", "Project Kickoff", "Ari · Project lead",
            "01   Confirm scope and success criteria\n02   Assign owners and milestones\n03   Review dependencies and risks",
            "Agree on the first milestone and its owner.", 25),
        new Meeting("11:30", "Design Review", "Jules · Design lead",
            "01   Walk through the prototype\n02   Review accessibility and comfort\n03   Decide what to revise",
            "Record the approved direction and open questions.", 30),
        new Meeting("14:00", "Delivery Checkpoint", "Sam · Delivery lead",
            "01   Review progress against milestones\n02   Resolve blockers\n03   Confirm next steps and due dates",
            "Leave with an owner and due date for each action.", 20)
    };

    private int selected, shownSeconds = -1;
    private float startedAt = -1;
    private Text title, details, agenda, outcome, schedule, timer;
    private RectTransform timerFill;

    private void Start()
    {
        var board = new GameObject("Meeting schedule and agenda", typeof(RectTransform), typeof(Canvas));
        var rect = board.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.localPosition = new Vector3(3.83f, 1.66f, 0);
        rect.localRotation = Quaternion.Euler(0, 90, 0);
        rect.localScale = Vector3.one * 0.0023f;
        rect.sizeDelta = new Vector2(960, 560);
        board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Color ink = new Color32(15, 26, 35, 255), panel = new Color32(24, 42, 54, 255);
        Color accent = new Color32(249, 196, 120, 255), white = new Color32(246, 248, 249, 255);
        Color muted = new Color32(191, 209, 219, 255);
        Box(rect, "Backdrop", 0, 0, 960, 560, ink);
        Box(rect, "Accent", 0, 277, 960, 6, accent);
        Box(rect, "Schedule panel", -308, 0, 280, 470, panel);
        Label(rect, font, "DEMO SCHEDULE", -423, 204, 238, 36, 23, accent);
        schedule = Label(rect, font, "", -423, 150, 238, 270, 24, white);
        Label(rect, font, "BOARDROOM  /  AGENDA", -140, 230, 575, 30, 22, accent);
        title = Label(rect, font, "", -140, 181, 575, 58, 47, white);
        details = Label(rect, font, "", -140, 111, 575, 38, 24, muted);
        agenda = Label(rect, font, "", -140, 51, 575, 145, 27, white);
        outcome = Label(rect, font, "", -140, -105, 575, 68, 24, accent);
        timer = Label(rect, font, "", -140, -180, 575, 30, 22, white);
        var track = Box(rect, "Timer track", 144, -218, 568, 8, panel);
        timerFill = Box(track, "Timer fill", -284, 0, 568, 8, accent);
        timerFill.pivot = new Vector2(0, .5f);
        timerFill.anchoredPosition = new Vector2(-284, 0);
        Label(rect, font, "Right stick click: next meeting   •   Left stick click: timer   |   Keyboard: M / T",
            -423, -248, 865, 27, 18, muted);
        RefreshMeeting();
    }

    private void Update()
    {
        if (timer == null) return;
        var keys = Keyboard.current;
        if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.RTouch) || (keys != null && keys.mKey.wasPressedThisFrame))
        {
            selected = (selected + 1) % Schedule.Length;
            startedAt = -1;
            RefreshMeeting();
        }
        if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch) || (keys != null && keys.tKey.wasPressedThisFrame))
        {
            startedAt = startedAt < 0 ? Time.unscaledTime : -1;
            shownSeconds = -1;
        }
        RefreshTimer();
    }

    private void RefreshMeeting()
    {
        var meeting = Schedule[selected];
        title.text = meeting.Title;
        details.text = $"{meeting.Time}   /   {meeting.Minutes} min   /   {meeting.Lead}";
        agenda.text = meeting.Agenda;
        outcome.text = "OUTCOME  /  " + meeting.Outcome;
        schedule.text = "";
        for (int i = 0; i < Schedule.Length; i++)
            schedule.text += $"{(i == selected ? "› " : "  ")}{Schedule[i].Time}\n   {Schedule[i].Title}\n\n";
        shownSeconds = -1;
        RefreshTimer();
    }

    private void RefreshTimer()
    {
        int total = Schedule[selected].Minutes * 60;
        int remaining = startedAt < 0 ? total : Mathf.Max(0, total - Mathf.FloorToInt(Time.unscaledTime - startedAt));
        if (remaining == shownSeconds) return;
        shownSeconds = remaining;
        string state = startedAt < 0 ? "READY" : remaining == 0 ? "TIME UP" : "IN PROGRESS";
        timer.text = $"{state}   /   {remaining / 60:00}:{remaining % 60:00}";
        timerFill.sizeDelta = new Vector2(568f * remaining / total, 8);
    }

    private static RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h, Color color)
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        var image = item.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return rect;
    }

    private static Text Label(RectTransform parent, Font font, string value, float x, float y, float w, float h, int size, Color color)
    {
        var item = new GameObject("Agenda label", typeof(RectTransform), typeof(Text));
        var rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h);
        var text = item.GetComponent<Text>();
        text.font = font; text.fontSize = size; text.color = color;
        text.alignment = TextAnchor.UpperLeft; text.raycastTarget = false; text.text = value;
        return text;
    }
}


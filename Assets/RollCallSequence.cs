using System;
using UnityEngine;
using UnityEngine.InputSystem;

// An interactive roll call: the teacher calls each name, observes the room, and chooses a mark.
internal sealed class RollCallSequence
{
    private readonly Camera camera;
    private readonly StudentComputer[] stations;
    private readonly ClassroomSession session;
    private readonly Font font;
    private readonly Action refresh;
    private readonly Action<string> callStudent;
    private readonly Action stopSpeech;
    private int index;
    private float questionAt, startFov;
    private Pose original, from, target;
    private GUIStyle label, bold;
    private const float Travel = .55f, Response = 1.65f;
    internal bool Active { get; private set; }
    private bool Finished => index >= session.Students.Length;
    private bool Ready => Time.unscaledTime - questionAt >= (Finished ? Travel : Response);
    private float Scale => Mathf.Clamp(Screen.height / 720f, .6f, 1.65f);
    private Rect Offer => new((Screen.width - Mathf.Min(310*Scale, Screen.width-24))*.5f, 80*Scale, Mathf.Min(310*Scale, Screen.width-24), 38*Scale);
    private Rect Card
    {
        get
        {
            float w = Mathf.Min(520*Scale, Screen.width-20);
            float h = (Finished ? 202 : 180)*Scale;
            return new Rect((Screen.width-w)*.5f, Finished ? (Screen.height-h)*.5f : Screen.height-h-22*Scale, w, h);
        }
    }
    private Rect Left => new(Card.x+12*Scale, Card.yMax-47*Scale, (Card.width-32*Scale)*.5f, 35*Scale);
    private Rect Right => new(Card.center.x+4*Scale, Left.y, Left.width, Left.height);

    internal RollCallSequence(Camera camera, StudentComputer[] stations, ClassroomSession session, Font font, Action refresh, Action<string> callStudent, Action stopSpeech)
    {
        this.camera = camera; this.stations = stations; this.session = session; this.font = font; this.refresh = refresh;
        this.callStudent = callStudent; this.stopSpeech = stopSpeech;
    }

    internal void Start()
    {
        if (Active || session.Students.Length == 0) return;
        original = new Pose(camera.transform.position, camera.transform.rotation);
        startFov = camera.fieldOfView;
        Active = true;
        index = 0;
        Question();
    }

    private void Question()
    {
        from = new Pose(camera.transform.position, camera.transform.rotation);
        questionAt = Time.unscaledTime;
        if (!Finished) callStudent?.Invoke(session.Students[index].Name.Split(' ')[0]);
        if (Finished || index >= stations.Length)
        {
            target = original;
            return;
        }
        StudentComputer station = stations[index];
        Vector3 look = station.SeatPosition + Vector3.up * .95f;
        // Look over the shoulder from the aisle, not through the monitor or the wall.
        Vector3 eye = look - station.transform.forward * .85f + Vector3.up * .74f + station.transform.right * .3f;
        target = new Pose(eye, Quaternion.LookRotation(look-eye, Vector3.up));
    }

    internal void Tick()
    {
        if (!Active) return;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime-questionAt)/Travel));
        camera.transform.SetPositionAndRotation(Vector3.Lerp(from.position, target.position, t),
            Quaternion.Slerp(from.rotation, target.rotation, t));
        camera.fieldOfView = startFov;
        if (!Finished && Ready && session.Students[index].IsPresent)
            session.Students[index].RollCallUntil = Time.time + .25f;
    }

    private void Answer(bool present)
    {
        if (!Active || Finished || !Ready) return;
        session.Students[index].RollCallUntil = 0;
        session.SetAttendance(index, present ? ClassroomSession.Attendance.Present : ClassroomSession.Attendance.Absent);
        index++;
        if (Finished) session.CheckAttendance();
        refresh?.Invoke();
        Question();
    }

    internal void Cancel()
    {
        if (!Active) return;
        if (!Finished) session.Students[index].RollCallUntil = 0;
        stopSpeech?.Invoke();
        camera.transform.SetPositionAndRotation(original.position, original.rotation);
        camera.fieldOfView = startFov;
        Active = false;
    }

    internal bool HandlePointer(Vector2 mouse, bool pressed, bool canStart)
    {
        Vector2 p = new(mouse.x, Screen.height-mouse.y);
        if (!Active)
        {
            if (session.AttendanceComplete || !Offer.Contains(p)) return false;
            if (pressed && canStart) Start();
            return true;
        }
        if (pressed && Ready)
        {
            if (Left.Contains(p))
            {
                if (Finished) Cancel(); else Answer(true);
            }
            else if (Right.Contains(p))
            {
                if (Finished) { index = 0; Question(); } else Answer(false);
            }
        }
        return true;
    }

    internal void KeyboardInput(Keyboard keyboard)
    {
        if (!Active || !Ready || keyboard == null) return;
        if (keyboard.digit1Key.wasPressedThisFrame)
        { if (Finished) Cancel(); else Answer(true); }
        else if (keyboard.digit2Key.wasPressedThisFrame)
        { if (Finished) { index = 0; Question(); } else Answer(false); }
    }

    internal void Draw(Vector2 mouse)
    {
        Vector2 p = new(mouse.x, Screen.height-mouse.y);
        if (!Active)
        {
            if (!session.AttendanceComplete)
                Button(Offer, "Начать перекличку", p, true, false);
            return;
        }
        Rect r = Card;
        Fill(new Rect(r.x, r.y+3*Scale, r.width, r.height), new Color32(0,0,0,90));
        Fill(r, new Color32(19,31,40,248));
        if (Finished)
        {
            int present = Array.FindAll(session.Students, s => s.Mark == ClassroomSession.Attendance.Present).Length;
            var summary = session.AttendanceSummary;
            Text(new Rect(r.x, r.y+8*Scale,r.width,35*Scale), summary.Mistakes == 0 ? "Перекличка завершена" : "Нужно перепроверить", 23, true);
            Text(new Rect(r.x,r.y+46*Scale,r.width,33*Scale), $"Отмечено: {present} есть · {session.Students.Length-present} нет", 19);
            Text(new Rect(r.x,r.y+84*Scale,r.width,29*Scale), summary.Mistakes == 0 ? "Все отметки совпали. Журнал заполнен." : $"Ошибок: {summary.Mistakes}. Можно повторить перекличку.", 16);
            Button(Left, "К уроку  [1]", p, Ready, false);
            Button(Right, "Повторить  [2]", p, Ready, false);
            return;
        }
        float bar = (float)index / session.Students.Length;
        Fill(new Rect(r.x,r.y,r.width,3*Scale), new Color32(55,69,74,255));
        Fill(new Rect(r.x,r.y,r.width*bar,3*Scale), new Color32(103,220,193,255));
        Text(new Rect(r.x,r.y+7*Scale,r.width,24*Scale), $"Перекличка · {index+1} / {session.Students.Length}     Esc — выйти", 14);
        Text(new Rect(r.x,r.y+31*Scale,r.width,36*Scale), session.Students[index].Name, 27, true);
        string clue = !Ready ? "Вызов студента…" : session.Students[index].IsPresent ? "Ответ: «Здесь!»" : "Ответа нет";
        Text(new Rect(r.x,r.y+74*Scale,r.width,27*Scale), clue, 18, true);
        Text(new Rect(r.x,r.y+101*Scale,r.width,23*Scale), index < stations.Length ? $"Место ПК-{index+1:00}" : "Место не назначено", 14);
        Button(Left,"Есть  [1]",p,Ready,false);
        Button(Right,"Нет  [2]",p,Ready,true);
    }

    private void Button(Rect r,string caption,Vector2 point,bool enabled,bool negative)
    {
        Color32 color = !enabled ? new Color32(65,75,80,255) : negative ? new Color32(110,63,61,255) : new Color32(39,112,100,255);
        if (enabled && r.Contains(point)) color = negative ? new Color32(154,77,73,255) : new Color32(52,147,130,255);
        Fill(r,color);
        Text(r,caption,17,true);
    }
    private void Text(Rect r,string value,int size,bool emphasis = false)
    {
        label ??= new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        bold ??= new GUIStyle(label) { fontStyle = FontStyle.Bold };
        GUIStyle style = emphasis ? bold : label;
        style.fontSize = Mathf.RoundToInt(size*Scale);
        GUI.Label(r,value,style);
    }
    private static void Fill(Rect r,Color color)
    {
        Color old = GUI.color; GUI.color = color; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color = old;
    }
}

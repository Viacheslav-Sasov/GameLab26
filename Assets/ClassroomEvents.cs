using System;
using System.Collections.Generic;
using UnityEngine;

// A small in-room event queue, independent of the teacher's computer.
internal sealed class ClassroomEvents
{
    private readonly ClassroomSession session;
    private readonly Font font;
    private readonly Action refresh;
    private readonly AudioSource music, noise, alert;
    private readonly AudioClip tune, chatter, eventCue;
    private readonly AudioClip[] playlist;
    private readonly ClassroomSpeech speech;
    private int track;
    private bool musicRequested, musicStarted;
    private int lab, eventIndex, student = -1, announcementVersion;
    private float lessonTime, eventUntil, announcementUntil, rollCallSpeechUntil;
    private GUIStyle label, strong;
    private readonly ClassroomEventPlan plan;
    private IReadOnlyList<ClassroomEventPlan.Incident> schedule;
    private int currentKind;
    private static readonly string[] Reasons = { "Кофта с капюшоном", "Вход не с той ноги", "Шум в кабинете" };
    private static readonly Color32 Dark = new(22, 42, 52, 245);
    private static readonly Color32 Green = new(41, 117, 110, 255);
    private float S => Mathf.Clamp(Screen.height / 720f, .65f, 1.5f);
    private Rect EventRect => new(Screen.width - 302*S, 84*S, 290*S, 136*S);
    private Rect AcceptRect => new(EventRect.x+9*S, EventRect.y+94*S, 158*S, 32*S);
    private Rect SkipRect => new(EventRect.x+175*S, EventRect.y+94*S, 106*S, 32*S);

    internal ClassroomEvents(ClassroomSession session, Font font, GameObject owner, Action refresh, AudioClip[] configuredMusic = null)
    {
        this.session = session;
        this.font = font;
        this.refresh = refresh;
        speech = new ClassroomSpeech(owner);
        plan = new ClassroomEventPlan(session, Guid.NewGuid().GetHashCode());
        music = owner.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.volume = .32f;
        static bool Usable(AudioClip clip) => clip && clip.samples > 0 && clip.frequency > 0 &&
            clip.loadState != AudioDataLoadState.Failed;
        playlist = configuredMusic == null ? Array.Empty<AudioClip>() : Array.FindAll(configuredMusic, Usable);
        if (playlist.Length == 0)
        {
            playlist = Array.FindAll(Resources.LoadAll<AudioClip>("Music"), Usable);
            Array.Sort(playlist, (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        }
        if (playlist.Length == 0)
        {
            tune = MakeMusic();
            playlist = new[] { tune };
        }
        music.clip = playlist[0];
        music.loop = playlist.Length == 1;
        noise = owner.AddComponent<AudioSource>();
        noise.playOnAwake = false;
        noise.volume = .65f;
        chatter = MakeNoise();
        alert = owner.AddComponent<AudioSource>();
        alert.playOnAwake = false;
        alert.volume = .48f;
        eventCue = MakeEventCue();
    }

    internal void CallStudent(string surname)
    {
        if (string.IsNullOrWhiteSpace(surname)) return;
        rollCallSpeechUntil = Time.unscaledTime + 1.8f;
        speech.Speak(surname + "?");
    }

    internal void StopRollCallSpeech()
    {
        rollCallSpeechUntil = 0;
        speech.Stop();
    }

    internal int Track => track;
    internal int TrackCount => playlist.Length;
    internal bool Playing => musicRequested;
    internal float Position => music.timeSamples / (float)music.clip.frequency;
    internal AudioClip Clip(int index) => playlist[index];

    internal void PlayTrack(int index)
    {
        track = (index + playlist.Length) % playlist.Length;
        music.Stop();
        music.clip = playlist[track];
        music.Play();
        musicRequested = musicStarted = true;
    }

    internal void ToggleMusic()
    {
        if (!musicStarted) PlayTrack(track);
        else if (musicRequested) { music.Pause(); musicRequested = false; }
        else { music.UnPause(); musicRequested = true; }
    }

    internal void Seek(float fraction)
    {
        if (!musicStarted) PlayTrack(track);
        music.timeSamples = Mathf.Clamp(Mathf.RoundToInt(fraction * music.clip.samples), 0, music.clip.samples - 1);
    }

    internal void Tick(bool suspended)
    {
        speech.Tick();
        if (musicRequested && !music.isPlaying && music.clip.loadState == AudioDataLoadState.Loaded)
            PlayTrack(track + 1);
        music.volume = Time.unscaledTime < Mathf.Max(announcementUntil, rollCallSpeechUntil) ? .13f : .32f;
        if (announcementVersion != session.AnnouncementVersion)
        {
            announcementVersion = session.AnnouncementVersion;
            announcementUntil = Time.unscaledTime + 4f;
            speech.Speak(session.SpokenAnnouncement, session.AnnouncementVoiceKey);
            foreach (var student in session.Students)
                if (student.IsPresent) student.AttentionUntil = Time.time + 4f;
            refresh?.Invoke();
        }
        if (lab != session.Lab)
        {
            if (student >= 0) session.Students[student].NoiseUntil = 0;
            noise.Stop();
            lab = session.Lab;
            schedule = plan.ForLab(lab);
            lessonTime = 0;
            eventIndex = 0;
            student = -1;
            alert.PlayOneShot(eventCue);
        }
        if (suspended || session.Preparing) return;
        lessonTime += Time.unscaledDeltaTime;
        if (student >= 0 && lessonTime > eventUntil) Resolve(false);
        if (student < 0 && eventIndex < schedule.Count && lessonTime >= schedule[eventIndex].At)
        {
            var incident = schedule[eventIndex];
            student = incident.Student;
            currentKind = incident.Kind;
            eventUntil = lessonTime + 17f;
            alert.PlayOneShot(eventCue);
            if (currentKind == 2)
            {
                session.Students[student].NoiseUntil = Time.time + 10f;
                noise.PlayOneShot(chatter);
            }
        }
    }

    private void Resolve(bool penalize)
    {
        if (student < 0) return;
        if (penalize) session.ReportClassroomEvent(student, currentKind, Time.timeSinceLevelLoad);
        session.Students[student].NoiseUntil = 0;
        noise.Stop();
        student = -1;
        eventIndex++;
        refresh?.Invoke();
    }

    internal bool HandlePointer(Vector2 pointer, bool pressed, bool enabled)
    {
        Vector2 p = new(pointer.x, Screen.height - pointer.y);
        if (student < 0 || !EventRect.Contains(p)) return false;
        if (pressed && enabled)
        {
            if (AcceptRect.Contains(p)) Resolve(true);
            else if (SkipRect.Contains(p)) Resolve(false);
        }
        return true;
    }

    internal void Draw(Vector2 pointer)
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter };
            strong = new GUIStyle(label) { fontStyle = FontStyle.Bold };
        }
        Vector2 p = new(pointer.x, Screen.height - pointer.y);
        if (student >= 0)
        {
            Rect r = EventRect;
            Box(r, Dark);
            Box(new Rect(r.x, r.y, 4*S, r.height), new Color32(220, 159, 88, 255));
            Text(new Rect(r.x+9*S,r.y+4*S,r.width-18*S,29*S), Reasons[currentKind], strong, 16);
            Text(new Rect(r.x+9*S,r.y+34*S,r.width-18*S,25*S), session.Students[student].Name, label, 16);
            string hint = currentKind == 1 ? "Замечено при входе в кабинет" : $"Реагируйте · {Mathf.CeilToInt(eventUntil-lessonTime)} с";
            Text(new Rect(r.x+9*S,r.y+59*S,r.width-18*S,29*S), hint, label, 13);
            Button(AcceptRect, "Доп. вариант", p, 15);
            Button(SkipRect, "Пропустить", p, 14);
        }
        if (Time.unscaledTime < announcementUntil)
        {
            float w = Mathf.Min(Screen.width - 32, 490*S);
            Rect r = new((Screen.width-w)/2, Screen.height-112*S, w, 58*S);
            Box(r, new Color32(22,26,29,222));
            Text(new Rect(r.x+10*S,r.y+1*S,w-20*S,19*S), "Кислюк А. П.", strong, 12);
            label.wordWrap = true;
            Text(new Rect(r.x+10*S,r.y+20*S,w-20*S,36*S), session.Announcement, label, 13);
            label.wordWrap = false;
        }
    }

    private void Button(Rect rect, string text, Vector2 pointer, int size)
    {
        Box(rect, rect.Contains(pointer) ? new Color32(58, 151, 137, 255) : Green);
        Text(rect, text, strong, size);
    }
    private void Text(Rect r, string text, GUIStyle style, int size)
    {
        style.fontSize = Mathf.RoundToInt(S*size);
        style.normal.textColor = Color.white;
        GUI.Label(r, text, style);
    }
    private static void Box(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    // Short two-note notification for newly available classroom actions.
    private static AudioClip MakeEventCue()
    {
        const int rate = 22050;
        float[] samples = new float[(int)(rate * .32f)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i/rate;
            float local = t < .145f ? t : t-.145f;
            float f = t < .145f ? 660f : 880f;
            float env = Mathf.Clamp01(local/.012f)*Mathf.Exp(-local*22f)*Mathf.Clamp01((.145f-local)/.028f);
            samples[i] = .32f*env*(Mathf.Sin(2*Mathf.PI*f*local)+.18f*Mathf.Sin(4*Mathf.PI*f*local));
        }
        AudioClip clip = AudioClip.Create("Уведомление о событии",samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    // Original quiet instrumental loop, no external media or network dependencies.
    private static AudioClip MakeMusic()
    {
        const int rate = 22050;
        const float beat = .5f;
        int[] melody = { 64, 67, 71, 67, 62, 65, 69, 65, 60, 64, 67, 64, 62, 65, 69, 65 };
        int[] bass = { 48, 50, 45, 43 };
        float[] samples = new float[(int)(rate * beat * melody.Length)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            int n = Mathf.Min((int)(t / beat), melody.Length-1);
            float u = t - n*beat;
            float envelope = Mathf.Min(u/.025f, 1f) * Mathf.Pow(1-u/beat, 1.7f);
            float f = 440f * Mathf.Pow(2f, (melody[n]-69)/12f);
            float b = 440f * Mathf.Pow(2f, (bass[n/4]-69)/12f);
            samples[i] = envelope*(.19f*Mathf.Sin(2*Mathf.PI*f*u)+.055f*Mathf.Sin(4*Mathf.PI*f*u)+.12f*Mathf.Sin(2*Mathf.PI*b*u));
        }
        AudioClip clip = AudioClip.Create("Оригинальная музыка для кабинета", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
    private static AudioClip MakeNoise()
    {
        const int rate = 16000;
        float[] samples = new float[rate*8];
        var rng = new System.Random(7264);
        float low = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            low = .86f*low + .14f*((float)rng.NextDouble()*2-1);
            float pulse = Mathf.Pow(Mathf.Max(0, Mathf.Sin(2*Mathf.PI*3.1f*t)), .55f);
            float voice = Mathf.Sin(2*Mathf.PI*155*t + 4*Mathf.Sin(2*Mathf.PI*1.6f*t));
            float other = Mathf.Sin(2*Mathf.PI*201*t + 3*Mathf.Sin(2*Mathf.PI*2.1f*t));
            float edge = Mathf.Clamp01(t*5)*Mathf.Clamp01((8-t)*3);
            samples[i] = edge*(.16f*low + pulse*(.047f*voice+.027f*other));
        }
        AudioClip clip = AudioClip.Create("Шум группы", samples.Length, 1, rate, false);
        clip.SetData(samples,0);
        return clip;
    }
    internal void StopAudio()
    {
        if (music) music.Stop();
        if (noise) noise.Stop();
        if (alert) alert.Stop();
        speech.Stop();
    }

    internal void Dispose()
    {
        StopAudio();
        speech.Dispose();
        UnityEngine.Object.Destroy(eventCue);
        if (tune != null) UnityEngine.Object.Destroy(tune);
        UnityEngine.Object.Destroy(chatter);
    }
}

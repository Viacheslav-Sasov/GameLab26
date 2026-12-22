using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed partial class TeacherDesktopApps
{
    private ClassroomEvents audio;
    private RectTransform player;
    private readonly Image[] rows = new Image[5];
    private readonly Text[] tracks = new Text[5];
    private Image prevTrack, nextTrack, play, prevPage, nextPage, seek, fill;
    private Text nowPlaying, time, playText, count;
    private int page, shownTrack, lastSecond;
    private bool dragging;
    private float lastSeekX;

    internal void ConnectPlayer(ClassroomEvents source)
    {
        audio = source;
        player = ComputerUI.Rect(window, "Плеер", new Vector2(0,38), new Vector2(756,376));
        ComputerUI.Panel(player,"Текущий трек",Vector2.zero,new Vector2(756,132),Chrome);
        nowPlaying = Label(player,"",20,2,716,38,22,Color.white);
        Fit(nowPlaying);
        seek = ComputerUI.Panel(player,"Перемотка",new Vector2(20,40),new Vector2(716,26),Chrome);
        var bar = ComputerUI.Panel(seek.transform,"Длительность",new Vector2(0,9),new Vector2(716,8),Muted);
        fill = ComputerUI.Panel(bar.transform,"Позиция",Vector2.zero,new Vector2(0,8),new Color32(80,224,193,255));
        prevTrack = Button(player,"Предыдущий",20,76,144,40,18);
        play = Button(player,"Слушать",174,76,118,40,18);
        playText = play.GetComponentInChildren<Text>();
        nextTrack = Button(player,"Следующий",302,76,144,40,18);
        time = Label(player,"",452,76,284,40,20,Color.white,TextAnchor.MiddleRight);
        count = Label(player,"",20,136,510,36,17,Muted);
        prevPage = Button(player,"Назад",552,138,88,32,16);
        nextPage = Button(player,"Далее",648,138,88,32,16);
        for (int i=0; i<rows.Length; i++)
        {
            rows[i] = ComputerUI.Panel(player,"Трек",new Vector2(16,176+39*i),new Vector2(724,37),Color.white);
            tracks[i] = Label(rows[i].transform,"",10,0,704,37,18,Ink);
            Fit(tracks[i]);
        }
        player.gameObject.SetActive(false);
    }

    private static void Fit(Text text)
    {
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = 12;
        text.resizeTextForBestFit = true;
    }

    private string TrackName(int index)
    {
        string name = audio.Clip(index).name;
        int suffix = name.LastIndexOf(" [", System.StringComparison.Ordinal);
        return suffix > 0 && name.EndsWith("]") && name.Length - suffix == 14 ? name.Substring(0,suffix) : name;
    }

    private static string Clock(int seconds) => seconds >= 3600
        ? $"{seconds/3600}:{seconds/60%60:00}:{seconds%60:00}" : $"{seconds/60}:{seconds%60:00}";

    private void RefreshPlayer()
    {
        shownTrack = audio.Track;
        lastSecond = -1;
        nowPlaying.text = TrackName(shownTrack);
        playText.text = audio.Playing ? "Пауза" : "Слушать";
        int first = page * rows.Length;
        count.text = $"Список воспроизведения    {first+1}–{Mathf.Min(first+rows.Length,audio.TrackCount)} из {audio.TrackCount}";
        prevPage.gameObject.SetActive(page>0);
        nextPage.gameObject.SetActive(first+rows.Length<audio.TrackCount);
        for (int i=0; i<rows.Length; i++)
        {
            int index = first+i;
            rows[i].gameObject.SetActive(index<audio.TrackCount);
            if (index>=audio.TrackCount) continue;
            bool selected = index==shownTrack;
            rows[i].color = selected ? new Color32(207,239,231,255) : Color.white;
            tracks[i].color = selected ? Accent : Ink;
            tracks[i].text = $"{index+1:00}     {TrackName(index)}";
        }
    }

    private void UpdatePlayer()
    {
        if (shownTrack!=audio.Track) { page=audio.Track/rows.Length; RefreshPlayer(); }
        float length = audio.Clip(audio.Track).length;
        float position = audio.Position;
        fill.rectTransform.sizeDelta = new Vector2(seek.rectTransform.rect.width*Mathf.Clamp01(position/length),8);
        if (lastSecond==(int)position) return;
        lastSecond=(int)position;
        time.text = Clock(lastSecond)+"  /  "+Clock((int)length);
    }

    private void PlayerPointer(Vector3 point, bool pressed)
    {
        if (pressed) dragging = Hit(seek,point);
        if (dragging)
        {
            var rect = seek.rectTransform;
            if (pressed || Mouse.current?.leftButton.isPressed==true)
            {
                float x = rect.InverseTransformPoint(point).x;
                if (pressed || Mathf.Abs(x-lastSeekX) >= .25f)
                {
                    audio.Seek(Mathf.InverseLerp(rect.rect.xMin,rect.rect.xMax,x));
                    lastSeekX = x;
                }
            }
            else dragging=false;
            return;
        }
        if (!pressed) return;
        if (Hit(prevPage,point)) page--;
        else if (Hit(nextPage,point)) page++;
        else if (Hit(play,point)) audio.ToggleMusic();
        else if (Hit(prevTrack,point)) audio.PlayTrack(audio.Track-1);
        else if (Hit(nextTrack,point)) audio.PlayTrack(audio.Track+1);
        else
        {
            int row = System.Array.FindIndex(rows, item=>Hit(item,point));
            if (row<0) return;
            audio.PlayTrack(page*rows.Length+row);
        }
        if (shownTrack!=audio.Track) page=audio.Track/rows.Length;
        RefreshPlayer();
    }
}

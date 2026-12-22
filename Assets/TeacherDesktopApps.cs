using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Desktop shortcuts and local-only utilities, with the same ray-based pointer as the other apps.
internal sealed partial class TeacherDesktopApps
{
    internal enum App { Course, Veyon, Attendance, Report, Notes, Calculator, Archive, Player }
    private static readonly Color32 Ink = new(32, 48, 63, 255), Muted = new(84, 104, 118, 255),
        Accent = new(35, 109, 107, 255), Chrome = new(35, 55, 68, 255), Paper = new(244, 247, 249, 255);
    private readonly ClassroomSession session;
    private readonly Action<App> launch;
    private readonly RectTransform window, notebook, calculator, archive, archiveList, archiveDetail, shortcutRoot;
    private readonly Text title, noteText, noteTitle, calcText, archiveHeading, detailCaption;
    private readonly Image minimize, close, noteField, noteDone, noteClear, archivePrev, archiveNext, archiveBack;
    private readonly Image[] shortcuts = new Image[8], tasks = new Image[4], archiveRows = new Image[6];
    private readonly Text[] archiveLabels = new Text[6];
    private readonly Dictionary<Image,string> calcKeys = new();
    private readonly string[] notes = new string[ClassroomSession.LabCount];
    private readonly StudentScreenView archiveScreen;
    private readonly Font font;
    private readonly DesktopCalculator arithmetic = new();
    private Keyboard keyboard;
    private bool typing;
    private int noteLab, archivePage, archiveIndex = -1;
    private App active;
    public bool Visible => window.gameObject.activeSelf;
    public bool Typing => Visible && typing;
    public App Active => active;

    public TeacherDesktopApps(Transform desktop, Font font, ClassroomSession session, Action<App> launch)
    {
        this.session = session; this.font = font; this.launch = launch;
        string[] names = { "Classroom", "Veyon", "Журнал", "Отчёт", "Блокнот", "Калькулятор", "Снимки", "Плеер" };
        string[] iconNames = { "classroom", "veyon", "journal", "report", "notes", "calculator", "archive", "play" };
        shortcutRoot = ComputerUI.Rect(desktop, "Ярлыки", Vector2.zero, new Vector2(956,448));
        for (int i = 0; i < names.Length; i++)
        {
            int col = i % 2, row = i / 2;
            var shortcut = ComputerUI.Panel(shortcutRoot, names[i], new Vector2(18+col*140, 15+row*104), new Vector2(132,98), new Color32(0,0,0,0));
            shortcuts[i] = shortcut;
            DesktopIcon(shortcut.transform, iconNames[i], 34, 2, 64);
            Text caption = Label(shortcut.transform,names[i],2,66,128,28,17,Color.white,TextAnchor.MiddleCenter);
            var shadow = caption.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0,0,0,.9f);
            shadow.effectDistance = new Vector2(1.5f,-1.5f);
        }
        for (int i=0; i<3; i++)
        {
            tasks[i] = Button(desktop,names[i+4], 478+i*122,454,116,44,15);
            DesktopIcon(tasks[i].transform, iconNames[i+4], 5, 9, 26);
            Text caption = tasks[i].GetComponentInChildren<Text>();
            caption.rectTransform.anchoredPosition = new Vector2(32,0);
            caption.rectTransform.sizeDelta = new Vector2(81,44);
        }
        tasks[3] = ComputerUI.Panel(desktop, "Плеер", new Vector2(844,454), new Vector2(38,44), Chrome);
        DesktopIcon(tasks[3].transform, "play", 5, 8, 28);
        window = ComputerUI.Panel(desktop, "Приложения", new Vector2(100,18), new Vector2(756,414), Paper).rectTransform;
        ComputerUI.Panel(window,"Заголовок",Vector2.zero,new Vector2(756,38),Chrome);
        title = Label(window,"",14,0,600,38,22,Color.white);
        minimize = Button(window,"−",660,4,42,30,21);
        close = Button(window,"×",708,4,42,30,21);
        notebook = ComputerUI.Rect(window,"Блокнот", new Vector2(0,38),new Vector2(756,376));
        noteTitle = Label(notebook,"",16,8,710,30,20,Ink);
        noteField = ComputerUI.Panel(notebook,"Лист",new Vector2(16,44),new Vector2(724,244),Color.white);
        noteText = Label(noteField.transform,"",12,9,700,226,18,Ink,TextAnchor.UpperLeft);
        noteText.supportRichText = false;
        noteText.horizontalOverflow = HorizontalWrapMode.Wrap;
        noteDone = Button(notebook,"Готово",16,300,150,38,19);
        noteClear = Button(notebook,"Очистить",176,300,150,38,19);
        Label(notebook,"ЛКМ по листу — писать · Enter — новая строка · Esc — выйти",16,342,724,28,15,Muted);

        calculator = ComputerUI.Rect(window,"Калькулятор",new Vector2(0,38),new Vector2(756,376));
        calcText = Label(calculator,"0",26,12,704,58,38,Ink,TextAnchor.MiddleRight);
        ComputerUI.Panel(calculator,"Разделитель",new Vector2(24,76),new Vector2(708,2),new Color32(211,223,225,255));
        string[] keys = { "C","⌫","÷","×","7","8","9","−","4","5","6","+","1","2","3","=","0",".","±" };
        for (int i=0;i<keys.Length;i++)
        {
            int row=i/4,col=i%4;
            Image button=Button(calculator,keys[i],24+col*178,88+row*53,170,47,23);
            calcKeys.Add(button,keys[i]);
        }
        archive = ComputerUI.Rect(window,"Снимки",new Vector2(0,38),new Vector2(756,376));
        archiveList = ComputerUI.Rect(archive,"Файлы",Vector2.zero,new Vector2(756,376));
        archiveHeading = Label(archiveList,"",16,4,440,40,20,Ink);
        archivePrev=Button(archiveList,"‹",622,8,52,32,24);
        archiveNext=Button(archiveList,"›",682,8,52,32,24);
        for(int i=0;i<6;i++)
        {
            archiveRows[i]=ComputerUI.Panel(archiveList,"Снимок",new Vector2(16,48+i*50),new Vector2(724,44),Color.white);
            archiveLabels[i]=Label(archiveRows[i].transform,"",12,0,700,44,18,Ink);
        }
        archiveDetail = ComputerUI.Rect(archive,"Просмотр",Vector2.zero,new Vector2(756,376));
        detailCaption = Label(archiveDetail,"",16,4,560,38,18,Ink);
        archiveBack=Button(archiveDetail,"← Файлы",584,8,150,32,17);
        archiveScreen = new StudentScreenView(archiveDetail,font,new Vector2(16,48),new Vector2(724,308),false);
        window.gameObject.SetActive(false);
    }
    internal static RawImage DesktopIcon(Transform parent, string name, float x, float y, float size)
    {
        RawImage icon = ComputerUI.Rect(parent, "Значок " + name, new Vector2(x,y), new Vector2(size,size)).gameObject.AddComponent<RawImage>();
        icon.texture = Resources.Load<Texture2D>("DesktopIcons/" + name);
        icon.enabled = icon.texture != null;
        icon.raycastTarget = false;
        return icon;
    }

    private Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
    {
        Text t=ComputerUI.Label(parent,font,value,new Vector2(x,y),new Vector2(w,h),size,color);
        t.alignment=align;
        return t;
    }
    private Image Button(Transform parent,string value,float x,float y,float w,float h,int size)
    {
        Image b=ComputerUI.Panel(parent,value,new Vector2(x,y),new Vector2(w,h),Accent);
        Label(b.transform,value,4,0,w-8,h,size,Color.white,TextAnchor.MiddleCenter);
        return b;
    }
    private static bool Hit(Image image, Vector3 point) => image.gameObject.activeInHierarchy &&
        image.rectTransform.rect.Contains(image.rectTransform.InverseTransformPoint(point));

    public bool HandleLauncher(Vector3 point,bool pressed,bool desktopVisible)
    {
        for(int i=0;i<tasks.Length;i++)
        {
            bool hit=Hit(tasks[i],point);
            tasks[i].color=hit?new Color32(51,146,140,255):Visible && (int)active==i+4?Accent:Chrome;
            if(hit && pressed){launch((App)(i+4));return true;}
        }
        if(!desktopVisible) return false;
        for(int i=0;i<shortcuts.Length;i++)
        {
            bool hit=Hit(shortcuts[i],point);
            shortcuts[i].color=hit?new Color32(79,114,151,95):new Color32(0,0,0,0);
            if(hit && pressed){launch((App)i);return true;}
        }
        return false;
    }
    public void Show(App app)
    {
        active=app; typing=false; dragging=false;
        window.gameObject.SetActive(true); window.SetAsLastSibling();
        notebook.gameObject.SetActive(app==App.Notes);
        calculator.gameObject.SetActive(app==App.Calculator);
        archive.gameObject.SetActive(app==App.Archive);
        title.text=app==App.Notes?"Блокнот преподавателя":app==App.Calculator?"Калькулятор":"Архив снимков";
        player.gameObject.SetActive(app==App.Player);
        if(app==App.Player){title.text="Плеер"; page=audio.Track / rows.Length; RefreshPlayer();}
        if(app==App.Notes){noteLab=session.Lab; RefreshNote();}
        if(app==App.Calculator)calcText.text=arithmetic.Display;
        if(app==App.Archive){archiveIndex=-1;archivePage=0;RefreshArchive();}
    }
    public void SetDesktopVisible(bool visible) => shortcutRoot.gameObject.SetActive(visible);
    public void Hide(){typing=false;window.gameObject.SetActive(false);}
    public void CancelTyping(){typing=false;RefreshNote();}
    public void Pointer(Vector3 point,bool pressed)
    {
        if(!Visible)return;
        if(pressed && (Hit(close,point)||Hit(minimize,point))){Hide();return;}
        if(active==App.Player) PlayerPointer(point,pressed);
        else if(active==App.Notes && pressed)
        {
            if(Hit(noteField,point)){typing=true;RefreshNote();}
            else if(Hit(noteClear,point)){notes[noteLab-1]="";RefreshNote();}
            else if(Hit(noteDone,point)){CancelTyping();}
        }
        else if(active==App.Calculator && pressed)
        {
            foreach(var pair in calcKeys) if(Hit(pair.Key,point)){arithmetic.Press(pair.Value);calcText.text=arithmetic.Display;break;}
        }
        else if(active==App.Archive)
        {
            if(archiveIndex<0)RefreshArchive();
            if(!pressed)return;
            if(archiveIndex>=0){if(Hit(archiveBack,point)){archiveIndex=-1;RefreshArchive();}return;}
            if(Hit(archivePrev,point)){archivePage=Math.Max(0,archivePage-1);RefreshArchive();return;}
            if(Hit(archiveNext,point)){archivePage++;RefreshArchive();return;}
            for(int i=0;i<archiveRows.Length;i++)
                if(Hit(archiveRows[i],point))
                {
                    archiveIndex=session.CapturedScreens.Count-1-archivePage*6-i;
                    RefreshArchive();return;
                }
        }
    }
    private void RefreshArchive()
    {
        var items=session.CapturedScreens;
        archiveList.gameObject.SetActive(archiveIndex<0);
        archiveDetail.gameObject.SetActive(archiveIndex>=0);
        if(archiveIndex>=0)
        {
            var item=items[archiveIndex];
            detailCaption.text=$"ПК-{item.StudentIndex+1:00} · ЛР № {item.Lab} · {item.ActivityName}";
            archiveScreen.ShowEvidence(item);return;
        }
        archivePage=Mathf.Clamp(archivePage,0,Mathf.Max(0,(items.Count-1)/6));
        archiveHeading.text=items.Count==0?"Снимков нет — сделайте снимок в Veyon":$"Снимки: {items.Count}  ·  Страница {archivePage+1}";
        archiveHeading.fontSize=items.Count==0?16:20;
        archivePrev.gameObject.SetActive(archivePage>0);
        archiveNext.gameObject.SetActive((archivePage+1)*6<items.Count);
        for(int i=0;i<6;i++)
        {
            int index=items.Count-1-archivePage*6-i;
            archiveRows[i].gameObject.SetActive(index>=0);
            if(index<0)continue;
            var item=items[index];
            archiveLabels[i].text=$"ПК-{item.StudentIndex+1:00} · ЛР {item.Lab} · {item.ActivityName} · {item.CapturedAt:0} с · {(item.Reported?"Оформлен":"Сохранён")}";
        }
    }
    private void RefreshNote()
    {
        if(noteLab<=0)return;
        string value=notes[noteLab-1]??"";
        noteTitle.text=$"Лабораторная № {noteLab}  ·  {value.Length}/600";
        noteText.text=value.Length==0?(typing?"|":"Нажмите на лист, чтобы записать заметку.") : value+(typing?"|":"");
        noteText.color=value.Length==0&&!typing?Muted:Ink;
    }
    public void Tick()
    {
        if(Visible && active==App.Player) UpdatePlayer();
        if(keyboard!=Keyboard.current)
        {
            if(keyboard!=null)keyboard.onTextInput-=OnText;
            keyboard=Keyboard.current;
            if(keyboard!=null)keyboard.onTextInput+=OnText;
        }
        if(Visible && active==App.Notes && noteLab!=session.Lab){noteLab=session.Lab;typing=false;RefreshNote();}
        if(Visible && active==App.Calculator && keyboard!=null)
        {
            string key=CalculatorKey(keyboard);
            if(key!=null){arithmetic.Press(key);calcText.text=arithmetic.Display;}
        }
        if(!Typing||keyboard==null)return;
        string value=notes[noteLab-1]??"";
        if(keyboard.backspaceKey.wasPressedThisFrame && value.Length>0){notes[noteLab-1]=value.Substring(0,value.Length-1);RefreshNote();}
        if(keyboard.enterKey.wasPressedThisFrame||keyboard.numpadEnterKey.wasPressedThisFrame)Append('\n');
    }
    private static string CalculatorKey(Keyboard k)
    {
        if(k.backspaceKey.wasPressedThisFrame)return "⌫";
        if(k.deleteKey.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame)return "C";
        if(k.numpadPlusKey.wasPressedThisFrame||(k.equalsKey.wasPressedThisFrame&&k.leftShiftKey.isPressed))return "+";
        if(k.minusKey.wasPressedThisFrame||k.numpadMinusKey.wasPressedThisFrame)return "−";
        if(k.numpadMultiplyKey.wasPressedThisFrame||(k.digit8Key.wasPressedThisFrame&&k.leftShiftKey.isPressed))return "×";
        if(k.slashKey.wasPressedThisFrame||k.numpadDivideKey.wasPressedThisFrame)return "÷";
        if(k.equalsKey.wasPressedThisFrame||k.numpadEqualsKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)return "=";
        if(k.periodKey.wasPressedThisFrame||k.numpadPeriodKey.wasPressedThisFrame)return ".";
        if(k.digit0Key.wasPressedThisFrame||k.numpad0Key.wasPressedThisFrame)return "0";
        if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame)return "1";
        if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame)return "2";
        if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame)return "3";
        if(k.digit4Key.wasPressedThisFrame||k.numpad4Key.wasPressedThisFrame)return "4";
        if(k.digit5Key.wasPressedThisFrame||k.numpad5Key.wasPressedThisFrame)return "5";
        if(k.digit6Key.wasPressedThisFrame||k.numpad6Key.wasPressedThisFrame)return "6";
        if(k.digit7Key.wasPressedThisFrame||k.numpad7Key.wasPressedThisFrame)return "7";
        if(k.digit8Key.wasPressedThisFrame||k.numpad8Key.wasPressedThisFrame)return "8";
        if(k.digit9Key.wasPressedThisFrame||k.numpad9Key.wasPressedThisFrame)return "9";
        return null;
    }
    private void OnText(char c){if(Typing&&!char.IsControl(c))Append(c);}
    private void Append(char c)
    {
        string value=notes[noteLab-1]??"";
        if(value.Length>=600 || (c=='\n' && value.Split('\n').Length>=10))return;
        notes[noteLab-1]=value+c;RefreshNote();
    }
    public void Dispose(){if(keyboard!=null)keyboard.onTextInput-=OnText;}
}

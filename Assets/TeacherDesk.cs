using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public sealed class TeacherDesk : MonoBehaviour
{
    [SerializeField] private Transform classroomRoot;
    [SerializeField] private Transform phoneTrayPhones;
    [SerializeField] private MeshRenderer display;
    [SerializeField] private MeshRenderer indicator;
    [SerializeField] private MeshRenderer powerButton;
    [SerializeField] private Transform powerCuePoint;
    [SerializeField] private TeacherDeskComputer computerInterface;
    [SerializeField] private Material screenOff;
    [SerializeField] private Material screenBoot;
    [SerializeField] private Material indicatorOff;
    [SerializeField] private Material indicatorOn;
    [SerializeField] private Material powerOnHover;
    [SerializeField] private Material deskWood;
    [SerializeField] private Material deskMetal;
    [SerializeField] private Material monitorCase;
    [SerializeField] private Material chairMaterial;
    [SerializeField] private Material columnMaterial;
    [SerializeField] private Texture2D lockWallpaper;
    [SerializeField] private AudioClip[] classroomMusic;

    private static readonly int PowerGlow = Shader.PropertyToID("_TeacherDeskPowerGlow");
    private static readonly int BootElapsed = Shader.PropertyToID("_TeacherDeskBootElapsed");
    private const float BootDuration = 2.2f;
    private const float FocusDuration = 0.5f;
    private const float FocusFill = 0.88f;
    private Camera view;
    private InputAction toggleFocusAction;
    private GameObject classroomFurniture;
    private Quaternion homeRotation;
    private Vector3 homePosition;
    private float homePitch;
    private Material buttonOff;
    private GUIStyle textStyle;
    private Texture2D powerGlow;
    private Texture2D wallpaper;
    private bool ownsWallpaper;
    private float yaw;
    private float pitch;
    private float bootEnds;
    private float focusBlend;
    private bool powered;
    private bool wasBooting;
    private bool focusOnMonitor;
    private bool hovered;
    private Vector2 powerCue;
    private PhoneCountSequence phoneCount;
    private RollCallSequence rollCall;
    private ClassroomEvents classroomEvents;
    private ClassroomGameScreens gameScreens;

    private void Awake()
    {
        view = GetComponent<Camera>();
        homeRotation = transform.localRotation;
        homePosition = transform.localPosition;
        homePitch = Mathf.DeltaAngle(0f, transform.localEulerAngles.x);
        buttonOff = powerButton.sharedMaterial;
        wallpaper = LoadLockWallpaper();
        computerInterface.Initialize(wallpaper);
        classroomFurniture = TeacherDeskRoom.BuildClassroom(classroomRoot, deskWood, deskMetal, monitorCase, chairMaterial, columnMaterial,
            computerInterface.ScreenFont, out StudentComputer[] students);
        computerInterface.ConnectStudents(students);
        phoneCount = new PhoneCountSequence(view, phoneTrayPhones, computerInterface.Session,
            computerInterface.ScreenFont, computerInterface.RefreshJournal);
        classroomEvents = new ClassroomEvents(computerInterface.Session, computerInterface.ScreenFont,
            gameObject, computerInterface.RefreshJournal, classroomMusic);
        computerInterface.ConnectPlayer(classroomEvents);
        rollCall = new RollCallSequence(view, students, computerInterface.Session, computerInterface.ScreenFont,
            computerInterface.RefreshJournal, classroomEvents.CallStudent, classroomEvents.StopRollCallSpeech);
        computerInterface.StartRollCall = rollCall.Start;
        gameScreens = new ClassroomGameScreens(computerInterface.ScreenFont, gameObject.scene.buildIndex, computerInterface.Session);
        powerGlow = CreatePowerGlow();
        toggleFocusAction = new InputAction("Переключить вид моноблока", InputActionType.Button, "<Keyboard>/escape");
        toggleFocusAction.performed += ToggleMonitorFocus;
    }

    private void OnEnable()
    {
        toggleFocusAction.Enable();
    }

    private void OnDisable()
    {
        toggleFocusAction?.Disable();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        if (gameScreens.OverlayVisible)
        {
            gameScreens.HandleInput(mouse, keyboard);
            return;
        }
        float now = Time.unscaledTime;
        bool booting = powered && now < bootEnds;
        if (wasBooting && powered && !booting)
            focusOnMonitor = true;

        computerInterface.Tick();

        phoneCount?.SyncLesson();
        Vector2 pointer = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
        bool rollWasActive = rollCall.Active;
        bool overRollCall = !phoneCount.Active && mouse != null && rollCall.HandlePointer(pointer,
            mouse.leftButton.wasPressedThisFrame, !computerInterface.Typing);
        if (rollCall.Active) { rollCall.Tick(); rollCall.KeyboardInput(keyboard); }
        bool overPhonePrompt = !overRollCall && !rollCall.Active && !rollWasActive && mouse != null && phoneCount.HandlePointer(pointer,
            mouse.leftButton.wasPressedThisFrame, !computerInterface.Typing);
        overPhonePrompt |= overRollCall;
        classroomEvents?.Tick(phoneCount.Active || rollCall.Active || rollWasActive);
        if (!overPhonePrompt && !rollCall.Active && !rollWasActive && phoneCount != null && !phoneCount.Active && mouse != null && classroomEvents != null)
            overPhonePrompt = classroomEvents.HandlePointer(pointer, mouse.leftButton.wasPressedThisFrame, !computerInterface.Typing);
        if (phoneCount.Active || rollCall.Active || rollWasActive)
        {
            if (phoneCount.Active) phoneCount.Tick();
            hovered = false;
            powerButton.sharedMaterial = buttonOff;
            Shader.SetGlobalVector(PowerGlow, Vector4.zero);
            wasBooting = booting;
            if (booting) Shader.SetGlobalFloat(BootElapsed, now - (bootEnds - BootDuration));
            display.sharedMaterial = booting ? screenBoot : screenOff;
            indicator.sharedMaterial = powered ? indicatorOn : indicatorOff;
            computerInterface.SetScreen(powered, booting);
            return;
        }

        if (!focusOnMonitor && keyboard != null && !computerInterface.Typing)
        {
            float step = 90f * Time.unscaledDeltaTime;
            yaw += ((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0)) * step;
            pitch += ((keyboard.sKey.isPressed ? 1 : 0) - (keyboard.wKey.isPressed ? 1 : 0)) * step;
            if (keyboard.homeKey.wasPressedThisFrame)
            {
                yaw = 0f;
                pitch = 0f;
            }
        }

        UpdateView();

        // Project both the rear switch and the edge you can reach from the chair.
        Vector3 position = powerButton.transform.position;
        Vector3 edge = view.WorldToScreenPoint(powerCuePoint.position);
        Vector3 button = view.WorldToScreenPoint(position);
        powerCue = new Vector2(edge.x, edge.y);
        float hoverRadius = Mathf.Clamp(Screen.height * 0.04f, 18f, 42f);
        hovered = mouse != null && !overPhonePrompt && view.pixelRect.Contains(pointer) &&
            (IsNearPowerPoint(edge, pointer, hoverRadius) || IsNearPowerPoint(button, pointer, hoverRadius));

        if (hovered && mouse.leftButton.wasPressedThisFrame)
        {
            powered = !powered;
            bootEnds = now + BootDuration;
            if (!powered)
                focusOnMonitor = false;
        }

        booting = powered && now < bootEnds;
        wasBooting = booting;
        powerButton.sharedMaterial = hovered ? powerOnHover : buttonOff;
        Shader.SetGlobalVector(PowerGlow, new Vector4(position.x, position.y, position.z, hovered ? 1.5f : 0f));
        if (booting)
            Shader.SetGlobalFloat(BootElapsed, now - (bootEnds - BootDuration));
        display.sharedMaterial = booting ? screenBoot : screenOff;
        indicator.sharedMaterial = powered ? indicatorOn : indicatorOff;
        computerInterface.SetScreen(powered, booting);
        if (mouse != null && !overPhonePrompt && view.pixelRect.Contains(pointer))
            computerInterface.UpdatePointer(view.ScreenPointToRay(pointer), !hovered && mouse.leftButton.wasPressedThisFrame);

        if (gameScreens.ShowVictoryIfComplete()) classroomEvents.StopAudio();
    }

    private void UpdateView()
    {
        yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
        pitch = Mathf.Clamp(pitch, -85f - homePitch, 85f - homePitch);
        Quaternion seatRotation = Quaternion.AngleAxis(yaw, Vector3.up) * homeRotation *
            Quaternion.AngleAxis(pitch, Vector3.right);
        focusBlend = Mathf.MoveTowards(focusBlend, focusOnMonitor ? 1f : 0f, Time.unscaledDeltaTime / FocusDuration);
        if (focusBlend == 0f)
        {
            transform.SetLocalPositionAndRotation(homePosition, seatRotation);
            return;
        }

        Transform screen = display.transform;
        // Fit the whole monitor and leave room for the power status and control hints.
        Vector3 size = Vector3.Scale(display.localBounds.size, screen.lossyScale);
        float heightFill = Mathf.Clamp(1f - 108f / Mathf.Max(1, view.pixelHeight), 0.55f, FocusFill);
        float fitHeight = Mathf.Max(size.y / heightFill, size.x / (view.aspect * FocusFill));
        float distance = size.z * 0.5f + fitHeight / (2f * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f));
        Vector3 targetPosition = screen.position - screen.forward * distance;
        Quaternion targetRotation = Quaternion.LookRotation(screen.forward, screen.up);
        Transform parent = transform.parent;
        if (parent != null)
        {
            targetPosition = parent.InverseTransformPoint(targetPosition);
            targetRotation = Quaternion.Inverse(parent.rotation) * targetRotation;
        }

        float blend = Mathf.SmoothStep(0f, 1f, focusBlend);
        transform.SetLocalPositionAndRotation(Vector3.Lerp(homePosition, targetPosition, blend),
            Quaternion.Slerp(seatRotation, targetRotation, blend));
    }

    private bool IsNearPowerPoint(Vector3 projection, Vector2 pointer, float radius) =>
        projection.z > view.nearClipPlane && ((Vector2)projection - pointer).sqrMagnitude <= radius * radius;

    private void ToggleMonitorFocus(InputAction.CallbackContext _)
    {
        if (gameScreens.OverlayVisible) return;
        if (rollCall != null && rollCall.Active) { rollCall.Cancel(); return; }
        if (phoneCount != null && phoneCount.Active) return;
        if (computerInterface.Typing)
        {
            computerInterface.CancelTyping();
            return;
        }
        if (powered && Time.unscaledTime >= bootEnds && !wasBooting)
            focusOnMonitor = !focusOnMonitor;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        if (gameScreens != null && gameScreens.OverlayVisible)
        {
            gameScreens.Draw(Mouse.current);
            return;
        }

        Vector2 pointer = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        if (rollCall != null && rollCall.Active) { rollCall.Draw(pointer); return; }
        if (phoneCount != null && phoneCount.Active)
        {
            phoneCount.Draw(pointer);
            return;
        }

        textStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color32(233, 242, 249, 255) }
        };

        string controls = computerInterface.TypingNotebook ? "Блокнот · Enter — новая строка · Esc — выйти"
            : computerInterface.Typing
            ? "Печатайте замечание   ·   Enter — отправить   ·   Esc — отмена"
            : focusOnMonitor ? "Esc — отойти от монитора" : "WASD — обзор   ·   ЛКМ — действие";
        if (powered && !wasBooting && !focusOnMonitor && !computerInterface.Typing)
            controls += "   ·   Esc — к монитору";
        float controlsWidth = textStyle.CalcSize(new GUIContent(controls)).x + 24f;
        Rect controlsRect = new((Screen.width - controlsWidth) * 0.5f, Screen.height - 46f, controlsWidth, 30f);
        Panel(controlsRect, new Color32(17, 28, 39, 235));
        GUI.Label(controlsRect, controls, textStyle);

        phoneCount?.Draw(pointer);
        classroomEvents?.Draw(pointer);
        rollCall?.Draw(pointer);

        if (!hovered)
            return;

        Vector2 guiPoint = new(powerCue.x, Screen.height - powerCue.y);
        float glowSize = Mathf.Clamp(Screen.height * 0.075f, 31f, 66f);
        GUI.DrawTexture(new Rect(guiPoint.x - glowSize / 2f, guiPoint.y - glowSize / 2f, glowSize, glowSize), powerGlow);

        string action = powered ? "Выключить моноблок" : "Включить моноблок";
        float width = textStyle.CalcSize(new GUIContent(action)).x + 24f;
        float labelY = guiPoint.y >= 60f ? guiPoint.y - 50f : guiPoint.y + 23f;
        Rect tooltip = new(Mathf.Clamp(guiPoint.x - width * 0.5f, 6f, Mathf.Max(6f, Screen.width - width - 6f)),
            labelY, width, 26f);
        Panel(tooltip, new Color32(17, 28, 39, 245));
        GUI.Label(tooltip, action, textStyle);
    }

    private void OnDestroy()
    {
        gameScreens?.ReleasePause();
        classroomEvents?.Dispose();
        toggleFocusAction?.Dispose();
        Shader.SetGlobalVector(PowerGlow, Vector4.zero);
        if (classroomFurniture != null)
            Destroy(classroomFurniture);
        if (powerGlow != null)
            Destroy(powerGlow);
        if (ownsWallpaper && wallpaper != null)
            Destroy(wallpaper);
    }

    private static void Panel(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private Texture2D LoadLockWallpaper()
    {
        Texture2D rug = Resources.Load<Texture2D>("kovrik");
        if (rug != null)
            return rug;

        if (lockWallpaper != null)
            return lockWallpaper;

        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (string.IsNullOrEmpty(windows))
            return null;

        string path = Path.Combine(windows, "Web", "Screen", "img100.jpg");
        if (!File.Exists(path))
            return null;

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        Texture2D texture = new(2, 2, TextureFormat.RGB24, false) { name = "Стандартные обои экрана входа" };
        if (texture.LoadImage(bytes, true))
        {
            ownsWallpaper = true;
            return texture;
        }

        Destroy(texture);
        return null;
    }

    private static Texture2D CreatePowerGlow()
    {
        const int size = 48;
        Texture2D icon = new(size, size, TextureFormat.RGBA32, false)
        {
            name = "Красная подсветка кнопки",
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                float radius = point.magnitude / (size * 0.5f);
                float halo = Mathf.Pow(Mathf.Clamp01(1f - radius), 2.6f);
                byte green = (byte)Mathf.Lerp(12f, 180f, Mathf.Clamp01(1f - radius * 8f));
                pixels[y * size + x] = new Color32(255, green, green, (byte)(halo * 255f));
            }
        }

        icon.SetPixels32(pixels);
        icon.Apply(false, true);
        return icon;
    }
}

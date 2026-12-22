using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

// Offline speech on Windows. No network calls, and no copied voice of the real teacher.
internal sealed class ClassroomSpeech : IDisposable
{
    private object voice;
    private readonly AudioSource recordedVoice;
    private readonly System.Random random = new();
    private bool unavailable, nativeUnavailable;
    private System.Diagnostics.Process speechProcess;

    internal ClassroomSpeech(GameObject owner)
    {
        recordedVoice = owner.AddComponent<AudioSource>();
        recordedVoice.playOnAwake = false;
        recordedVoice.spatialBlend = 0f;
        recordedVoice.volume = .9f;
    }

    internal bool Speak(string text, string key = "")
    {
        // Optional human-recorded, generic lines override system TTS, with no network dependency.
        if (recordedVoice != null) recordedVoice.Stop();
        AudioClip clip = string.IsNullOrEmpty(key) ? null : Resources.Load<AudioClip>("TeacherVoice/" + key);
        if (clip != null)
        {
            StopHelper();
            if (voice != null)
                try { Invoke(voice, "Speak", BindingFlags.InvokeMethod, "", 3); } catch (Exception) { }
            recordedVoice.clip = clip;
            recordedVoice.Play();
            return true;
        }
        int rate = random.Next(0, 2);
        int pitch = random.Next(-1, 1);
        string escaped = System.Security.SecurityElement.Escape(text ?? "");
        string sapi = $"<sapi><rate absspeed='{rate}'><pitch absmiddle='{pitch}'>{escaped}</pitch></rate></sapi>";
        string ssml = $"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='ru-RU'><prosody rate='+{rate * 7 + 3}%' pitch='{pitch * 4}%'>{escaped}</prosody></speak>";
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (unavailable || string.IsNullOrWhiteSpace(text)) return false;
        if (!nativeUnavailable) try
        {
            if (voice == null)
            {
                Type type = Type.GetTypeFromProgID("SAPI.SpVoice");
                if (type == null) throw new NotSupportedException("Windows SAPI is unavailable");
                voice = Activator.CreateInstance(type);
                object tokens = Invoke(voice, "GetVoices", BindingFlags.InvokeMethod, "Language=419", "Gender=Female");
                try
                {
                    int count = Convert.ToInt32(Invoke(tokens, "Count", BindingFlags.GetProperty));
                    if (count == 0) throw new NotSupportedException("No Russian system voice");
                    object token = Invoke(tokens, "Item", BindingFlags.InvokeMethod, 0);
                    try { Invoke(voice, "Voice", BindingFlags.SetProperty, token); }
                    finally { Release(token); }
                }
                finally { Release(tokens); }
                Invoke(voice, "Rate", BindingFlags.SetProperty, 0);
                Invoke(voice, "Volume", BindingFlags.SetProperty, 90);
            }
            // Async, replacing the preceding announcement instead of queuing a second voice.
            try { Invoke(voice, "Speak", BindingFlags.InvokeMethod, sapi, 11); }
            catch (Exception) { Invoke(voice, "Speak", BindingFlags.InvokeMethod, text, 3); }
            return true;
        }
        catch (Exception error)
        {
            nativeUnavailable = true;
            Release(voice);
            voice = null;
            Debug.Log("Прямой SAPI недоступен, используется системный синтезатор речи: " + error.GetBaseException().Message);
        }
        // Unity's Mono runtime may not expose COM automation. Use the Windows
        // Framework speech API in a local, hidden helper instead, without network.
        try
        {
            StopHelper();
            const string script = "$ErrorActionPreference='Stop'; Add-Type -AssemblyName System.Speech; " +
                "$s=New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                "$v=$s.GetInstalledVoices() | Where-Object { $_.Enabled -and $_.VoiceInfo.Culture.Name -eq 'ru-RU' -and $_.VoiceInfo.Gender -eq 'Female' } | Select-Object -First 1; " +
                "if (!$v) { exit 2 }; $s.SelectVoice($v.VoiceInfo.Name); $s.Rate=0; $s.Volume=87; " +
                "try { $s.SpeakSsml([Environment]::GetEnvironmentVariable('LAB26_CLASSROOM_SSML')) } catch { $s.Speak([Environment]::GetEnvironmentVariable('LAB26_CLASSROOM_ANNOUNCEMENT')) }; $s.Dispose()";
            var info = new System.Diagnostics.ProcessStartInfo
            {
                FileName = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
                Arguments = "-NoProfile -NonInteractive -EncodedCommand " +
                    Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script)),
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
            };
            // Text is passed as data, never interpolated into script or arguments.
            info.EnvironmentVariables["LAB26_CLASSROOM_ANNOUNCEMENT"] = text;
            info.EnvironmentVariables["LAB26_CLASSROOM_SSML"] = ssml;
            speechProcess = System.Diagnostics.Process.Start(info);
            return speechProcess != null;
        }
        catch (Exception error)
        {
            unavailable = true;
            Debug.LogWarning("Озвучка замечаний недоступна; текст продолжит отображаться. " + error.GetBaseException().Message);
        }
#endif
        return false;
    }

    internal void Tick()
    {
        if (speechProcess == null) return;
        try
        {
            if (!speechProcess.HasExited) return;
            if (speechProcess.ExitCode != 0)
            {
                unavailable = true;
                Debug.LogWarning("Русский системный голос недоступен; замечания будут показаны текстом.");
            }
        }
        catch (Exception) { unavailable = true; }
        speechProcess.Dispose();
        speechProcess = null;
    }

    private void StopHelper()
    {
        if (speechProcess == null) return;
        try { if (!speechProcess.HasExited) speechProcess.Kill(); } catch (Exception) { }
        speechProcess.Dispose();
        speechProcess = null;
    }

    private static object Invoke(object target, string member, BindingFlags action, params object[] args) =>
        target.GetType().InvokeMember(member, action | BindingFlags.Public | BindingFlags.Instance, null, target, args);

    private static void Release(object value)
    {
        if (value != null && Marshal.IsComObject(value))
            try { Marshal.ReleaseComObject(value); } catch (Exception) { }
    }

    internal void Stop()
    {
        if (recordedVoice != null) recordedVoice.Stop();
        StopHelper();
        if (voice != null)
            try { Invoke(voice, "Speak", BindingFlags.InvokeMethod, "", 3); } catch (Exception) { }
    }

    public void Dispose()
    {
        Stop();
        if (voice != null)
        {
            Release(voice);
            voice = null;
        }
    }
}

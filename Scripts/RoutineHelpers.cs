using Godot;
using Godot.Collections;

namespace BabbleCalibration.Scripts;

public static class RoutineHelpers
{
    /// <summary>
    /// Text for a timer's remaining seconds. By default every second is shown, rounded down. With
    /// <paramref name="countdownFrom"/> set, only the last seconds are: 3 shows nothing until "3", "2", "1".
    /// </summary>
    public static string CountdownText(double timeLeft, int countdownFrom = 0)
    {
        if (countdownFrom <= 0) return Mathf.FloorToInt(timeLeft).ToString();

        var seconds = Mathf.CeilToInt(timeLeft);
        return seconds > 0 && seconds <= countdownFrom ? seconds.ToString() : "";
    }

    public static Dictionary LabelRoutineArgs(string text, bool head = false, Transform3D? transform = null, bool sounds = false)
    {
        return new Dictionary
        {
            {"text", text },
            {"head", head },
            {"transform", transform ?? Transform3D.Identity.TranslatedLocal(Vector3.Forward + Vector3.Up) },
            {"sounds", sounds }
        };
    }
    
    public static Dictionary FilePathRoutineArgs(string filePath, string text, bool head = false, Transform3D? transform = null, bool sounds = false)
    {
        return new Dictionary
        {
            {"path", filePath },
            {"text", text },
            {"head", head },
            {"transform", transform ?? Transform3D.Identity.TranslatedLocal(Vector3.Forward + Vector3.Up) },
            {"sounds", sounds },
        };
    }
    
    public static Dictionary FilePathTimeRoutineArgs(string filePath, string text, float time, bool head = false, Transform3D? transform = null, bool sounds = false, int countdownFrom = 0)
    {
        return new Dictionary
        {
            {"path", filePath },
            {"text", text },
            {"head", head },
            {"time", time },
            {"transform", transform ?? Transform3D.Identity.TranslatedLocal(Vector3.Forward + Vector3.Up) },
            {"sounds", sounds },
            {"countdownFrom", countdownFrom },
        };
    }
    
    public static Dictionary LabelTimerRoutineArgs(string text, float time, bool head = false, Transform3D? transform = null, bool sounds = false, int countdownFrom = 0)
    {
        return new Dictionary
        {
            {"text", text },
            {"head", head },
            {"transform", transform ?? Transform3D.Identity.TranslatedLocal(Vector3.Forward + Vector3.Up) },
            {"time", time },
            {"sounds", sounds },
            {"countdownFrom", countdownFrom },
        };
    }
    
    public static Dictionary TimeArgs(float time, bool sounds = false)
    {
        return new Dictionary
        {
            {"time", time },
            {"sounds", sounds },
        };
    }
}
using System.Collections.Generic;
using BabbleCalibration.Scripts.Routines;
using Godot;

namespace BabbleCalibration.Scripts;

/// <summary>
/// Routines for Baballonia's guided face data capture (a port of Project-Babble/Babble-Guided-Dataset-Capture).
/// Baballonia owns the sequence, timing and labels (Baballonia.Desktop/Calibration/FaceCapture/FaceCaptureSession.cs)
/// and starts every phase by name, so the names here have to match what it sends. There is no user input:
/// each routine reports back when its time is up, or for the tutorials when the video ends.
/// </summary>
public static class FaceCaptureRoutines
{
    private const string AssetDirectory = "res://Assets/FaceCapture/";
    private const int CountdownFrom = 3;

    private enum Kind { Text, Image, Video }

    /// <param name="Text">Translation key. <c>{pose}</c> is replaced by <paramref name="Pose"/>, <c>{0}</c> by the seconds left.</param>
    /// <param name="Asset">File in <see cref="AssetDirectory"/>, unused for text.</param>
    /// <param name="Sounds">Play a tone at the start and end, for users who can't see the overlay with their eyes closed.</param>
    /// <param name="Step">Position shown as "Step 3/37". 0 for phases shared between steps, which keep showing the current one.</param>
    /// <param name="Steps">Number of steps in the whole capture.</param>
    private readonly record struct Entry(Kind Kind, string Text, string Asset = null, string Pose = null,
        bool Sounds = false, int Step = 0, int Steps = 0);

    private static (int Step, int Steps) _progress;

    // In the order Baballonia runs them, which the step counter relies on. Step id in Baballonia (also the image name) -> translation key of the instruction
    private static readonly (string Step, string Text)[] MouthPoses =
    [
        ("jaw_open", "FaceJawOpen"),
        ("jaw_open_lips_closed", "FaceJawOpenLipsClosed"),
        ("open_upper_lip_raise", "FaceOpenUpperLipRaise"),
        ("ajar_upper_lip_raise", "FaceAjarUpperLipRaise"),
        ("ajar_both_lips_apart", "FaceAjarBothLipsApart"),
        ("both_lips_apart", "FaceBothLipsApart"),
        ("smile_lips_apart", "FaceSmileLipsApart"),
        ("smile_upper_lip_raise", "FaceSmileUpperLipRaise"),
        ("smile_open_upper_lip_raise", "FaceSmileOpenUpperLipRaise"),
        ("smile_open", "FaceSmileOpen"),
        ("smile", "FaceSmile"),
        ("smile_right", "FaceSmileRight"),
        ("smile_left", "FaceSmileLeft"),
        ("mouth_press", "FaceMouthPress"),
        ("lip_pucker", "FaceLipPucker"),
        ("lip_funnel", "FaceLipFunnel"),
        ("lip_funnel_open", "FaceLipFunnelOpen"),
        ("lip_suck_open", "FaceLipSuckOpen"),
        ("lip_suck", "FaceLipSuck"),
        ("smile_pucker", "FaceSmilePucker"),
        ("frown_stretch_lips_apart", "FaceFrownStretchLipsApart"),
        ("frown_stretch_open", "FaceFrownStretchOpen"),
        ("jaw_open_half", "FaceJawOpenHalf"),
        ("pucker_funnel", "FacePuckerFunnel"),
        ("cheek_puff", "FaceCheekPuff"),
        ("cheek_puff_right", "FaceCheekPuffRight"),
        ("cheek_puff_left", "FaceCheekPuffLeft"),
        ("nostril_flare", "FaceNostrilFlare"),
        ("mouth_right", "FaceMouthRight"),
        ("mouth_left", "FaceMouthLeft"),
        ("tongue_out", "FaceTongueOut"),
        ("tongue_up", "FaceTongueUp"),
        ("tongue_down", "FaceTongueDown"),
        ("tongue_right", "FaceTongueRight"),
        ("tongue_left", "FaceTongueLeft"),
        ("chin_raise", "FaceChinRaise"),
    ];

    // Same order as Baballonia too. Each expression is held while shifting the headset, then alternated with a neutral face
    private static readonly (string Expression, string Text)[] EyePoses =
    [
        ("eye_closed", "FaceEyeClosed"),
        ("eye_squint", "FaceEyeSquint"),
        ("eye_wide", "FaceEyeWide"),
        ("brow_down", "FaceBrowDown"),
    ];

    private const int MouthFreeformPrompts = 12;
    private const int EyeFreeformPrompts = 4;

    private static readonly Dictionary<string, Entry> Table = Build();

    private static Dictionary<string, Entry> Build()
    {
        // Freeform is the last step of each routine, and eye expressions are two steps each
        var mouthSteps = MouthPoses.Length + 1;
        var eyeSteps = EyePoses.Length * 2 + 1;

        var table = new Dictionary<string, Entry>
        {
            ["facetutorial_mouth"] = new(Kind.Video, "FaceTutorialMouth", "tutorial_mouth.ogv"),
            ["facetutorial_eye"] = new(Kind.Video, "FaceTutorialEye", "tutorial_eye.ogv"),
            ["face_relax"] = new(Kind.Image, "FaceRelax", "neutral.webp"),
            ["face_alt_off"] = new(Kind.Image, "FaceAltOff", "neutral.webp"),
            ["face_freeform_mouth_prep"] = new(Kind.Text, "FaceFreeformMouthPrep", Step: mouthSteps, Steps: mouthSteps),
            ["face_freeform_eye_prep"] = new(Kind.Text, "FaceFreeformEyePrep", Step: eyeSteps, Steps: eyeSteps),
        };

        for (var i = 0; i < MouthPoses.Length; i++)
        {
            var (step, text) = MouthPoses[i];
            table[$"face_{step}_prep"] = new(Kind.Image, "FacePrep", $"{step}.webp", text, false, i + 1, mouthSteps);
            table[$"face_{step}"] = new(Kind.Image, "FaceHold", $"{step}.webp", text, true, i + 1, mouthSteps);
        }

        for (var i = 0; i < EyePoses.Length; i++)
        {
            var (expression, text) = EyePoses[i];
            var image = $"{expression}.webp";
            var shift = i * 2 + 1;
            var alt = shift + 1;
            table[$"face_{expression}_shift_prep"] = new(Kind.Image, "FacePrep", image, $"{text}Shift", false, shift, eyeSteps);
            table[$"face_{expression}_shift"] = new(Kind.Image, "FaceHold", image, $"{text}Shift", true, shift, eyeSteps);
            table[$"face_{expression}_alt_prep"] = new(Kind.Image, "FacePrep", image, $"{text}Alt", false, alt, eyeSteps);
            table[$"face_{expression}_alt_on"] = new(Kind.Image, text, image, null, true, alt, eyeSteps);
        }

        for (var i = 1; i <= MouthFreeformPrompts; i++)
            table[$"face_freeform_mouth_{i}"] = new(Kind.Text, $"FaceFreeformMouth{i}", Step: mouthSteps, Steps: mouthSteps);
        for (var i = 1; i <= EyeFreeformPrompts; i++)
            table[$"face_freeform_eye_{i}"] = new(Kind.Text, $"FaceFreeformEye{i}", Step: eyeSteps, Steps: eyeSteps);

        return table;
    }

    /// <summary>Starts the face capture routine called <paramref name="name"/>. Returns false if it isn't one.</summary>
    public static bool TryStart(MainScene main, string name, float time)
    {
        if (!Table.TryGetValue(name, out var entry))
            return false;

        var text = main.Tr(entry.Text);
        if (entry.Pose != null)
            text = text.Replace("{pose}", main.Tr(entry.Pose));

        if (entry.Step > 0)
            _progress = (entry.Step, entry.Steps);
        if (entry.Kind != Kind.Video && _progress.Step > 0)
            text = main.Tr("FaceStep").Replace("{step}", _progress.Step.ToString())
                .Replace("{steps}", _progress.Steps.ToString()) + "\n" + text;

        var path = AssetDirectory + entry.Asset;
        var transform = Transform3D.Identity.TranslatedLocal(Vector3.Forward);

        switch (entry.Kind)
        {
            case Kind.Text:
                main.StartRoutine<TextTimerRoutine>(
                    RoutineHelpers.LabelTimerRoutineArgs(text, time, true, transform, entry.Sounds, CountdownFrom));
                break;
            case Kind.Image:
                main.StartRoutine<ImageTimerRoutine>(
                    RoutineHelpers.FilePathTimeRoutineArgs(path, text, time, true, transform, entry.Sounds, CountdownFrom));
                break;
            case Kind.Video:
                main.StartRoutine<VideoRoutine>(
                    RoutineHelpers.FilePathRoutineArgs(path, text, true, transform));
                break;
        }

        return true;
    }
}

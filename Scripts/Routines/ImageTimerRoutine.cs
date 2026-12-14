using BabbleCalibration.Scripts.RoutineInterfaces;
using Godot;
using Godot.Collections;

namespace BabbleCalibration.Scripts.Routines;

public class ImageTimerRoutine : RoutineBase
{
    public string Text = "{0}";
    public TextureTimerRoutineInterface Interface;
    private bool _playSounds;
    private int _countdownFrom;
    public override bool PlaySounds => _playSounds;
    public override void Initialize(IBackend backend, Dictionary args = null)
    {
        // The base class plays the start sound, so this has to be known first
        if (args is not null && args.TryGetValue("sounds", out var sounds) && sounds.VariantType is Variant.Type.Bool)
            _playSounds = sounds.AsBool();

        base.Initialize(backend, args);
        
        if (args is not null)
        {
            var head = false;
            var transform = Transform3D.Identity.TranslatedLocal(Vector3.Forward + Vector3.Up);
            var imagePath = "res://Assets/PlaceholderTexture.tres";
            var time = 10f;
            
            if (args.TryGetValue("text", out var value) && value.VariantType is Variant.Type.String) 
                Text = value.AsString();
            if (args.TryGetValue("path", out value) && value.VariantType is Variant.Type.String) 
                imagePath = value.AsString();
            if (args.TryGetValue("head", out value) && value.VariantType is Variant.Type.Bool) 
                head = value.AsBool();
            if (args.TryGetValue("transform", out value) && value.VariantType is Variant.Type.Transform3D) 
                transform = value.AsTransform3D();
            if (args.TryGetValue("time", out value) && value.VariantType is Variant.Type.Float)
                time = value.AsSingle();
            if (args.TryGetValue("countdownFrom", out value) && value.VariantType is Variant.Type.Int)
                _countdownFrom = value.AsInt32();
            
            (var element, Interface) = this.Load<TextureTimerRoutineInterface>("res://Scenes/Routines/ImageTimerRoutine.tscn", head);
            if (ResourceLoader.Exists(imagePath)) Interface.TextureRect.Texture = ResourceLoader.Load<Texture2D>(imagePath);
            element.ElementTransform = (head ? Transform3D.Identity : OriginOffset) * transform;
            
            Interface.Timer.WaitTime = time;
            Interface.Timer.Start();

            MainScene.Instance.TimerEndConnect(Interface.Timer);
            
            UpdateText();
        }
    }
    
    public override void Update(float delta)
    {
        base.Update(delta);
        UpdateText();
    }
    
    private void UpdateText()
    {
        Interface.Label.Text = string.Format(Text, RoutineHelpers.CountdownText(Interface.Timer.TimeLeft, _countdownFrom));
    }
}
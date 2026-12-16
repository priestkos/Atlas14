namespace Atlas14.Rendering;

public partial class MapDrawingConfig {
    public InterfaceAnimationMode InterfaceAnimations = InterfaceAnimationMode.Full;
    public float AnimationSpeed = 1;
    public InterfaceAnimationMode EffectiveInterfaceMotion => !IsAtlas
        || InterfaceAnimations == InterfaceAnimationMode.Off
        ? InterfaceAnimationMode.Off : InterfaceAnimations;
}

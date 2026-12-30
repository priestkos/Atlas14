using System;
using System.Globalization;
using System.Numerics;

namespace Atlas14.Rendering;

public enum PlayerArrowDirection {
    Camera = 0, Character = 1, CharacterWithCameraCone = 2
}

public readonly record struct PlayerAngleSelection(float Character, float? Camera, float Raw,
    PlayerArrowDirection Source, bool Fallback, float? NativeConeDegrees, float? ManagerYaw, float CharacterRotation);

public sealed class PlayerOrientation {
    public PlayerHeading Smoothing { get; private set; } = new();
    private PlayerHeading? cameraCone;
    private bool Split => Preference == PlayerArrowDirection.CharacterWithCameraCone;
    private PlayerArrowDirection ConeSource => cameraCone is null ? Selection.Source : PlayerArrowDirection.Camera;
    private bool ConeFallback => Selection.Fallback || (Split && !Selection.Camera.HasValue);
    public PlayerAngleSelection Selection { get; private set; }
    public float Angle { get; private set; }
    public float ConeAngle { get; private set; }
    public PlayerArrowDirection Preference { get; private set; }
    public long LastFrame { get; private set; } = -1;
    public static float CameraAngle(float yaw) => (float)PlayerHeading.Wrap(yaw - Math.PI / 2);
    public static float NativeConeAngle(float degrees) =>
        (float)PlayerHeading.Wrap(-degrees * Math.PI / 180 - Math.PI / 2);
    public static float CharacterAngle(float rotation) => (float)PlayerHeading.Wrap(-rotation + Math.PI / 2);
    public static PlayerAngleSelection Select(PlayerArrowDirection preference, float characterRotation,
        float? cameraYaw, float? nativeConeDegrees = null) {
        var character = CharacterAngle(float.IsFinite(characterRotation) ? characterRotation : 0);
        float? cone = nativeConeDegrees is { } value && float.IsFinite(value) ? value : null;
        float? camera = cone is { } degrees ? NativeConeAngle(degrees) : null;
        var useCamera = preference == PlayerArrowDirection.Camera && camera.HasValue;
        return new(character, camera, useCamera ? camera!.Value : character,
            useCamera ? PlayerArrowDirection.Camera : PlayerArrowDirection.Character,
            preference == PlayerArrowDirection.Camera && !useCamera, cone,
            cameraYaw is { } yaw && float.IsFinite(yaw) ? yaw : null, characterRotation);
    }

    public float Advance(MapDrawingConfig config, float characterRotation, float? cameraYaw, double now, long frame,
        ulong map, Vector3 position, float? nativeConeDegrees = null) {
        var changed = Preference != config.ArrowPoints;
        var reduced = config.InterfaceAnimations == InterfaceAnimationMode.Off;
        if (!changed && frame >= 0 && LastFrame == frame) {
            Smoothing.Advance(Selection.Raw, now, config.PlayerArrowSmoothing, map, position, reduced, frame);
            return Angle;
        }
        Preference = config.ArrowPoints;
        var next = Select(Preference, characterRotation, cameraYaw, nativeConeDegrees);
        if (changed || next.Source != Selection.Source)
            Smoothing = new();
        Selection = next;
        LastFrame = frame;
        Angle = Smoothing.Advance(Selection.Raw, now, config.PlayerArrowSmoothing, map, position, reduced, frame);
        if (Split && Selection.Camera is { } camera) {
            cameraCone ??= new();
            ConeAngle = cameraCone.Advance(camera, now, config.PlayerArrowSmoothing, map, position, reduced, frame);
        } else {
            // Discard stale camera history on fallback or leaving split mode.
            cameraCone = null;
            ConeAngle = Angle;
        }
        return Angle;
    }

    public string CameraDiagnostics(string readState) {
        var estimate = Selection.ManagerYaw is { } yaw ? CameraAngle(yaw) : (float?)null;
        var mismatch = estimate is { } manager && Selection.Camera is { } camera
            ? (float?)PlayerHeading.Wrap(manager - camera) : null;
        return $"nativeConeRotation={Selection.NativeConeDegrees?.ToString("0.##", CultureInfo.InvariantCulture) ?? "unavailable"}deg "
            + $"cameraManagerYaw={Degrees(Selection.ManagerYaw)}deg "
            + $"managerEstimate={Degrees(estimate)}deg managerVsCone={Degrees(mismatch)}deg "
            + $"characterRotation={Degrees(Selection.CharacterRotation)}deg "
            + $"cameraAngle={Degrees(Selection.Camera)} characterAngle={Degrees(Selection.Character)} "
            + $"finalArrowAngle={Degrees(Angle)} requested={Preference} "
            + $"source={Selection.Source} fallback={Selection.Fallback} "
            + $"finalConeAngle={Degrees(ConeAngle)} coneSource={ConeSource} coneFallback={ConeFallback} "
            + $"cameraRead={readState} cameraContract=native-map-cone lastDrawFrame={LastFrame} "
            + "(map angles: degrees, east=0 clockwise)";
    }

    public string MotionDiagnostics(MapDrawingConfig config, string clock = "host") => Smoothing.Diagnostics()
        + $" source={Selection.Source} fallback={Selection.Fallback} "
        + $"coneSource={ConeSource} coneFallback={ConeFallback} finalConeAngle={Degrees(ConeAngle)} "
        + $"reduceMotion={(config.InterfaceAnimations == InterfaceAnimationMode.Off)} bypass={SmoothingBypass(config)} "
        + $"clock={clock}";
    private static string SmoothingBypass(MapDrawingConfig config) {
        if (config.InterfaceAnimations == InterfaceAnimationMode.Off) return "ReduceMotion";
        return config.PlayerArrowSmoothing == PlayerArrowSmoothing.Off ? "Off" : "none";
    }

    private static string Degrees(float? value) => value is { } angle
        ? (angle * 180 / MathF.PI).ToString("0.##", CultureInfo.InvariantCulture) : "unavailable";
}
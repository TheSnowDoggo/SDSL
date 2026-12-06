namespace SDSL.Native;

public static class GlobalEnums
{
    public static NativeClass KeyCodeClass { get; } = NativeClass.CreateCustom("KeyCode", ObjectClass.Class);
    public static NativeClass ConsoleColorClass { get; } = NativeClass.CreateCustom("ConsoleColor", ObjectClass.Class);
}
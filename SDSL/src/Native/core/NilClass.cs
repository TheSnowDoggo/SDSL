namespace SDSL.Native;

public static class NilClass
{
	public static NativeClass Class { get; } = new NativeClass("Nil", VariantType.Nil, ObjectClass.Class);
}
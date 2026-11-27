using SDSL.Native;

namespace SDSL;

public partial class VariantClass
{
    public static NativeClass Class { get; } = NativeClass.InheritObject("Type");

    public override VariantClass ObjectClass => Class;
    
    [PropertyExport("String", Name = "name")]
    public Variant _name => Name;

    [FunctionExport]
    public Variant get_members()
    {
        return new PackedStringArray(ObjectClass.MemberNames.ToArray());
    }
    
    [FunctionExport]
    public Variant get_constants()
    {
        return new PackedStringArray(ObjectClass.ConstantMap.Keys.ToArray());
    }
    
    [FunctionExport]
    public Variant get_properties()
    {
        return new PackedStringArray(ObjectClass.PropertyMap.Keys.ToArray());
    }
    
    [FunctionExport]
    public Variant get_functions()
    {
        return new PackedStringArray(ObjectClass.FunctionMap.Keys.ToArray());
    }
    
    [FunctionExport("String")]
    public Variant get_constant(Variant[] args)
    {
        return ObjectClass.ConstantMap.TryGetValue(args[0].AsString(),
            out Constant constant) ? constant.Value : Variant.Nil;
    }
	
    [FunctionExport("String")]
    public Variant get_function(Variant[] args)
    {
        return ObjectClass.FunctionMap.TryGetValue(args[0].AsString(),
            out Function function) ? function : Variant.Nil;
    }
}
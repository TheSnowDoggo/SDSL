using SDSL.Native;

namespace SDSL;

public partial class VariantClass
{
    public static NativeClass Class { get; } = NativeClass.InheritObject("Type");

    public override VariantClass ObjectClass => Class;
    
    [PropertyExport("String", Name = "name")]
    public Variant _name => Name;

    [FunctionInfo("name")]
    [FunctionExport("String")]
    public static Variant get_type(Variant[] args)
    {
        return Class.Assembly.Classes.TryGetValue(args[0].AsString(),
            out VariantClass variantClass) ? variantClass : Variant.Nil;
    }
    
    [FunctionExport]
    public Variant get_members()
    {
        return new PackedStringArray(MemberNames.ToArray());
    }
    
    [FunctionExport]
    public Variant get_constants()
    {
        return new PackedStringArray(ConstantMap.Keys.ToArray());
    }
    
    [FunctionExport]
    public Variant get_properties()
    {
        return new PackedStringArray(PropertyMap.Keys.ToArray());
    }
    
    [FunctionExport]
    public Variant get_functions()
    {
        return new PackedStringArray(FunctionMap.Keys.ToArray());
    }
    
    [FunctionInfo("name")]
    [FunctionExport("String")]
    public Variant get_constant_value(Variant[] args)
    {
        return ConstantMap.TryGetValue(args[0].AsString(),
            out Constant constant) ? constant.Value : Variant.Nil;
    }
	
    [FunctionInfo("name")]
    [FunctionExport("String")]
    public Variant get_function(Variant[] args)
    {
        return FunctionMap.TryGetValue(args[0].AsString(),
            out Function function) ? function : Variant.Nil;
    }
}
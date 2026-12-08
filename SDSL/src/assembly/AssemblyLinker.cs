using System.Collections.Frozen;
using SDSL.Native;

namespace SDSL;

public class AssemblyLinker
{
	private const string EntryPointName = "main";
	
	private readonly VariantAssembly _assembly;

	public AssemblyLinker(VariantAssembly assembly)
	{
		_assembly = assembly;
	}
	
	public void LinkNativeClasses()
	{
		foreach (NativeClass variantClass in _assembly.NativeClasses)
		{
			LinkNativeFunctions(variantClass);

			LinkProperties(variantClass);
			
			// Linking every function first is not necessary
			BuildInheritanceTree(variantClass);
		}
	}

	public void LinkUserClasses()
	{
		foreach (UserClass variantClass in _assembly.UserClasses)
		{
			LinkUserFunctions(variantClass);
			
			LinkProperties(variantClass);
			
			BuildInheritanceTree(variantClass);
		}
	}
	
	private void BuildInheritanceTree(VariantClass rootClass)
	{
		// Inheritance set
		HashSet<VariantClass> baseClassSet = [];
		
		// Class member maps
		Dictionary<string, Function> functionMap = [];
		Dictionary<string, Property> propertyMap = [];
		Dictionary<string, Constant> constantMap = [];
		
		// User inheritance stack
		Stack<UserClass> userClassStack = [];

		VariantClass currentClass = rootClass;

		while (currentClass != null)
		{
			if (!baseClassSet.Add(currentClass))
			{
				throw new NativeFactoryException(
					$"Class {rootClass} : Found recursive base class {currentClass}.");
			}
			
			// Both Static and Instance functions declared in a higher class will shadow
			// any function with the same name in a base class allowing for virtual and shadowed functions
			foreach (Function function in currentClass.LocalFunctions)
			{
				functionMap.TryAdd(function.Name, function);
			}

			foreach (Property property in currentClass.LocalProperties)
			{
				bool success = propertyMap.TryAdd(property.Name, property);
				
				if (property.IsStatic)
				{
					continue;
				}

				if (!success)
				{
					throw new NativeFactoryException(
						$"Class {rootClass} : Found duplicate instance property {property.Name}, virtual instance properties are disallowed.");
				}
			}

			foreach (Constant constant in currentClass.LocalConstants)
			{
				constantMap.TryAdd(constant.Name, constant);
			}
			
			// Is the class a user class and has not been allocated yet
			if (currentClass is UserClass { InstanceFields: null } userClass)
			{
				// Resolve prototype base class type
				userClass.BaseClass = ResolveClass(
					userClass,
					userClass.Location,
					userClass.BaseClassName
				) ?? ObjectClass.Class;
				
				// Add to the allocation stack
				userClassStack.Push(userClass);
			}
			
			currentClass = currentClass.BaseClass;
		}

		rootClass.InheritanceTree = baseClassSet.ToFrozenSet();
		
		rootClass.FunctionMap = functionMap.ToFrozenDictionary();
		rootClass.PropertyMap = propertyMap.ToFrozenDictionary();
		rootClass.ConstantMap = constantMap.ToFrozenDictionary();

		if (rootClass is not UserClass userRootClass)
		{
			return;
		}
		
		if (rootClass.BaseClass is NativeClass { Constructor: not null } compositeClass)
		{
			if (compositeClass.VariantType != VariantType.Object)
			{
				throw new NativeFactoryException(
					$"Class {rootClass} : Cannot inherit from primative type {compositeClass.VariantType}.");
			}
			
			userRootClass.UserConstructor.NativeBase = compositeClass;
		}
			
		if (userClassStack.Count != 0)
		{
			AllocateInstanceFields(userClassStack);
		}
	}

	private static void AllocateInstanceFields(Stack<UserClass> userClassStack)
	{
		UserClass firstClass = userClassStack.Peek();

		var instanceFields = new List<UserInstanceProperty>();

		// If the first class in the stack is a user class, it must have already been allocated
		// We need to offset the field location from the base clase
		if (firstClass.BaseClass is UserClass baseClass)
		{
			instanceFields.AddRange(baseClass.InstanceFields);
		}

		while (userClassStack.TryPop(out UserClass userClass))
		{
			foreach (UserProperty property in userClass.LocalUserProperties)
			{
				if (property.IsStatic)
				{
					continue;
				}

				var userProperty = (UserInstanceProperty)property;

				userProperty.FieldIndex = instanceFields.Count;
				
				instanceFields.Add(userProperty);
			}
			
			// Each class gets its own array with the instance fields
			userClass.InstanceFields = instanceFields.ToArray();
		}
	}

	private void LinkNativeFunctions(NativeClass nativeClass)
	{
		Function constructor = nativeClass.Constructor;
		
		if (constructor != null)
		{
			LinkFunction(nativeClass, constructor);
		}
		
		foreach (NativeFunction function in nativeClass.LocalNativeFunctions)
		{
			LinkFunction(nativeClass, function);
		}
	}
	
	private void LinkUserFunctions(UserClass userClass)
	{
		Function constructor = userClass.Constructor;
		
		if (constructor != null)
		{
			LinkFunction(userClass, constructor);
		}
		
		foreach (UserFunction function in userClass.LocalUserFunctions)
		{
			LinkFunction(userClass, function);

			if (IsFunctionValidEntryPoint(function))
			{
				_assembly.EntryPoint = function;
			}
		}
	}

	private bool IsFunctionValidEntryPoint(UserFunction function)
	{
		// Function cannot be a entry point
		if (!function.IsStatic || function.Name != EntryPointName)
		{
			return false;
		}
			
		if (_assembly.EntryPoint != null)
		{
			throw new ParserException(function,
				$"Duplicate entry point {function.FullName} declared, already registered {_assembly.EntryPoint.FullName}.");
		}
		
		FunctionArgument[] arguments = function.Signature.Arguments;

		int count = arguments.Length;

		// Empty arguments is valid
		if (count == 0)
		{
			return true;
		}

		if (count != 1)
		{
			throw new ParserException(function,
				$"Entry point must contain 0 or 1 arguments, got {count}.");
		}
		
		VariantClass argumentClass = arguments[0].ValueClass;
					
		if (!PackedStringArray.Class.IsAssignableTo(argumentClass))
		{
			throw new ParserException(function,
				$"Entry point argument must be assignable to {PackedStringArray.Class}, got {argumentClass}.");
		}

		return true;
	}
	
	private void LinkFunction(
		VariantClass parentClass,
		Function function)
	{
		// Link arguments
		foreach (FunctionArgument argument in function.Signature.Arguments)
		{
			VariantClass valueClass = ResolveClass(
				parentClass,
				argument.SourceLocation,
				argument.PrototypeClass
			);

			argument.SetValueClass(valueClass);
		}
		
		// Link return type
		FunctionSignature signature = function.Signature;

		VariantClass returnType = ResolveClass(
			parentClass,
			function.Location,
			signature.PrototypeReturnType
		);
		
		signature.SetReturnType(returnType);
	}

	private void LinkProperties(VariantClass variantClass)
	{
		foreach (Property property in variantClass.LocalProperties)
		{
			VariantClass valueClass = ResolveClass(
				variantClass,
				property.Location,
				property.ValueClassName
			);

			property.SetValueClass(valueClass);
		}
	}
	
	private VariantClass ResolveClass(
		VariantClass parentClass,
		SourceLocation location,
		string className)
	{
		if (className is null or VariantClass.Any)
		{
			return null;
		}

		if (parentClass.IsNative)
		{
			return _assembly.NativeGetClass(className);
		}

		return _assembly.UserGetClass(location, className);
	}
}
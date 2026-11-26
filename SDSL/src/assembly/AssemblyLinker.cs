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
				LinkBaseClass(userClass);
				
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
			
			userRootClass.UserConstructor.CompositeClass = compositeClass;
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

				userProperty.FieldLocation = instanceFields.Count;
				
				instanceFields.Add(userProperty);
			}
			
			// Each class gets its own array with the instance fields
			userClass.InstanceFields = instanceFields.ToArray();
		}
	}

	private void LinkNativeFunctions(NativeClass nativeClass)
	{
		if (nativeClass.Constructor != null)
		{
			LinkFunction(nativeClass.Constructor);
		}
		
		foreach (NativeFunction function in nativeClass.LocalNativeFunctions)
		{
			LinkFunction(function);
		}
	}
	
	private void LinkUserFunctions(UserClass userClass)
	{
		if (userClass.Constructor != null)
		{
			LinkFunction(userClass.Constructor);
		}
		
		foreach (UserFunction function in userClass.LocalUserFunctions)
		{
			LinkFunction(function);

			if (function.IsStatic && function.Name == EntryPointName)
			{
				if (_assembly.EntryPoint != null)
				{
					throw new ParserException(function,
						$"Duplicate entry point {function.FullName} declared, already registered {_assembly.EntryPoint.FullName}.");
				}

				ValidateEntryPoint(function);

				_assembly.EntryPoint = function;
			}
		}
	}

	private static void ValidateEntryPoint(UserFunction entryPoint)
	{
		FunctionArgument[] arguments = entryPoint.Signature.Arguments;

		switch (arguments.Length)
		{
			case 0:
				break;
			case 1:
				VariantClass argumentClass = arguments[0].VariantClass;
				
				if (!PackedStringArray.Class.IsAssignableTo(argumentClass))
				{
					throw new ParserException(entryPoint,
						$"Entry point argument must be assignable to {PackedStringArray.Class}, got {argumentClass}.");
				}
				
				break;
			default:
				throw new ParserException(entryPoint,
					$"Entry point must contain 0 or 1 arguments, got {arguments.Length}.");
		}
	}

	private void LinkArguments(Function function)
	{
		FunctionArgument[] arguments = function.Signature.Arguments;
			
		for (int i = 0; i < arguments.Length; i++)
		{
			FunctionArgument argument = arguments[i];

			string className = argument.PrototypeClass;

			VariantClass argumentClass;

			if (className is null or "Any")
			{
				argumentClass = null;
			}
			else if (!_assembly.Classes.TryGetValue(className, out argumentClass))
			{
				throw new NativeFactoryException(
					$"Function {function.FullName} : Argument {i + 1} had unknown native type '{className}'.");
			}

			argument.VariantClass = argumentClass;
			argument.PrototypeClass = null;
		}
	}

	private void LinkReturnType(Function function)
	{
		FunctionSignature signature = function.Signature;

		string pReturnType = signature.PrototypeReturnType;
			
		VariantClass returnType;

		if (pReturnType is null or "Any")
		{
			returnType = null;
		}
		else if (!_assembly.Classes.TryGetValue(pReturnType, out returnType))
		{
			throw new NativeFactoryException(
				$"Function {function.FullName} : Return type '{pReturnType}' not found.");
		}

		signature.ReturnType = returnType;
		signature.PrototypeReturnType = null;
	}

	private void LinkFunction(Function function)
	{
		LinkArguments(function);
		LinkReturnType(function);
	}

	private void LinkProperties(VariantClass variantClass)
	{
		foreach (Property property in variantClass.LocalProperties)
		{
			string pValueClass = property.PrototypeValueClass;
			
			VariantClass valueClass;

			switch (pValueClass)
			{
			case "Any":
			case null:
				valueClass = null;
				break;
			case IncompleteClass.ImplicitName:
				valueClass = IncompleteClass.Implicit;
				break;
			default:
				if (!_assembly.Classes.TryGetValue(pValueClass, out valueClass))
				{
					throw new NativeFactoryException(
						$"Property {property.FullName} : Had unknown native value type '{pValueClass}'.");
				}
				break;
			}

			property.ValueClass = valueClass;

			// No longer needed
			property.PrototypeValueClass = null;
		}
	}

	private void LinkBaseClass(UserClass userClass)
	{
		string pBaseClass = userClass.PrototypeBaseClass;
		
		VariantClass baseClass;

		if (pBaseClass is null or "Any")
		{
			baseClass = ObjectClass.Class;
		}
		else if (!_assembly.Classes.TryGetValue(pBaseClass, out baseClass))
		{
			throw new NativeFactoryException(
				$"Class {userClass.Name} : Base class '{pBaseClass}' not found.");
		}

		userClass.BaseClass = baseClass;
		userClass.PrototypeBaseClass = null;
	}
}
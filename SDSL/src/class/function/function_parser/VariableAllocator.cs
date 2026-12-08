namespace SDSL;

public class VariableAllocator
{
	// Maps all the variables currently defined to their stack location
	private readonly Dictionary<string, int> _variableMap = [];
	
	// A stack containing the sets of the variable names defined in the current scope
	private readonly Stack<List<string>> _scopes = [];
	
	// All the locations which are currently not in use
	private readonly Stack<int> _freeLocations = [];

	private int _variableLength;
	
	// Useful for error locations
	private TokenStream _stream;

	public int VariableLength => _variableLength;

	public void SetStreamContext(TokenStream stream)
	{
		_stream = stream;
	}

	public void OpenScope()
	{
		_scopes.Push([]);
	}

	public void CloseScope()
	{
		if (!_scopes.TryPop(out List<string> variableNames))
		{
			throw new ParserException(_stream,
				"No scopes have been open.");
		}

		for (int i = 0; i < variableNames.Count; i++)
		{
			string name = variableNames[i];
            
			if (!_variableMap.Remove(name, out int location))
			{
				throw new ParserException(_stream,
					$"Failed to delete variable '{name}'.");
			}
            
			_freeLocations.Push(location);
		}
	}
	
	public int DefineVariable(string name)
	{
		if (_variableMap.ContainsKey(name))
		{
			throw new ParserException(_stream,
				$"Variable '{name}' has already been defined.");
		}
        
		if (!_scopes.TryPeek(out List<string> variableNames))
		{
			throw new ParserException(_stream,
				"No scopes have been defined.");
		}
        
		variableNames.Add(name);

		if (!_freeLocations.TryPop(out int variableIndex))
		{
			variableIndex = _variableLength++;
		}

		_variableMap.Add(name, variableIndex);

		return variableIndex;
	}
	
	public bool TryGetVariableLocation(string name, out int location)
	{
		return _variableMap.TryGetValue(name, out location);
	}

	public void ClearContext()
	{
		_variableMap.Clear();
		_scopes.Clear();
		_freeLocations.Clear();
		
		_variableLength = 0;

		_stream = null;
	}
}
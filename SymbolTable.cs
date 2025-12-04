namespace CheckMemParser;

/// <summary>
/// シンボルの種別
/// </summary>
public enum SymbolKind
{
    Variable,
    Function,
    Parameter
}

/// <summary>
/// シンボルエントリ
/// メモリ計算: 識別子名（固定長 16byte）+ 型情報 2byte + スコープ情報 2byte = 20byte
/// </summary>
public class Symbol
{
    public const int MemorySize = 20; // 固定サイズ

    public string Name { get; }
    public string TypeName { get; }
    public SymbolKind Kind { get; }
    public int ScopeLevel { get; }

    public Symbol(string name, string typeName, SymbolKind kind, int scopeLevel)
    {
        Name = name;
        TypeName = typeName;
        Kind = kind;
        ScopeLevel = scopeLevel;
    }

    public override string ToString()
    {
        return $"{Kind}: {Name} : {TypeName} (scope={ScopeLevel})";
    }
}

/// <summary>
/// シンボルテーブル
/// スコープ管理と変数名・型のマッピングを提供
/// </summary>
public class SymbolTable
{
    private readonly List<Dictionary<string, Symbol>> _scopes = new();
    private int _currentScopeLevel = 0;

    /// <summary>
    /// 登録されたシンボルの総数
    /// </summary>
    public int SymbolCount { get; private set; }

    /// <summary>
    /// パース中の最大シンボル数（スコープ終了で減らない）
    /// </summary>
    public int MaxSymbolCount { get; private set; }

    public SymbolTable()
    {
        // グローバルスコープを作成
        EnterScope();
    }

    /// <summary>
    /// 新しいスコープに入る
    /// </summary>
    public void EnterScope()
    {
        _scopes.Add(new Dictionary<string, Symbol>());
        _currentScopeLevel++;
    }

    /// <summary>
    /// 現在のスコープから出る
    /// </summary>
    public void ExitScope()
    {
        if (_scopes.Count > 1)
        {
            var exitingScope = _scopes[^1];
            SymbolCount -= exitingScope.Count;
            _scopes.RemoveAt(_scopes.Count - 1);
            _currentScopeLevel--;
        }
    }

    /// <summary>
    /// シンボルを登録
    /// </summary>
    public bool Define(string name, string typeName, SymbolKind kind)
    {
        var currentScope = _scopes[^1];
        if (currentScope.ContainsKey(name))
        {
            return false; // 既に定義済み
        }

        var symbol = new Symbol(name, typeName, kind, _currentScopeLevel);
        currentScope[name] = symbol;
        SymbolCount++;
        
        if (SymbolCount > MaxSymbolCount)
        {
            MaxSymbolCount = SymbolCount;
        }

        return true;
    }

    /// <summary>
    /// シンボルを検索（内側のスコープから外側へ）
    /// </summary>
    public Symbol? Lookup(string name)
    {
        for (int i = _scopes.Count - 1; i >= 0; i--)
        {
            if (_scopes[i].TryGetValue(name, out var symbol))
            {
                return symbol;
            }
        }
        return null;
    }

    /// <summary>
    /// 現在のスコープでのみシンボルを検索
    /// </summary>
    public Symbol? LookupLocal(string name)
    {
        return _scopes[^1].TryGetValue(name, out var symbol) ? symbol : null;
    }

    /// <summary>
    /// シンボルテーブルのメモリ使用量を計算（バイト単位）
    /// </summary>
    public int CalculateMemorySize()
    {
        return SymbolCount * Symbol.MemorySize;
    }

    /// <summary>
    /// 最大メモリ使用量を計算（バイト単位）
    /// </summary>
    public int CalculateMaxMemorySize()
    {
        return MaxSymbolCount * Symbol.MemorySize;
    }

    /// <summary>
    /// 全シンボルを列挙
    /// </summary>
    public IEnumerable<Symbol> GetAllSymbols()
    {
        foreach (var scope in _scopes)
        {
            foreach (var symbol in scope.Values)
            {
                yield return symbol;
            }
        }
    }
}

namespace CheckMemParser;

/// <summary>
/// メモリアロケータ
/// 32KB のバッファを管理し、ノード/シンボル生成時のメモリ使用量を追跡
/// </summary>
public class MemoryAllocator
{
    public const int DefaultLimit = 32 * 1024; // 32KB

    private readonly int _limit;
    private int _currentUsage;
    private int _maxUsage;
    private int _nodeCount;
    private int _symbolCount;
    private readonly List<string> _warnings = new();

    public int CurrentUsage => _currentUsage;
    public int MaxUsage => _maxUsage;
    public int NodeCount => _nodeCount;
    public int SymbolCount => _symbolCount;
    public int Limit => _limit;
    public IReadOnlyList<string> Warnings => _warnings;

    public MemoryAllocator(int limit = DefaultLimit)
    {
        _limit = limit;
        _currentUsage = 0;
        _maxUsage = 0;
        _nodeCount = 0;
        _symbolCount = 0;
    }

    /// <summary>
    /// メモリを割り当て（シミュレーション）
    /// </summary>
    /// <param name="size">割り当てサイズ（バイト）</param>
    /// <param name="description">割り当ての説明（警告メッセージ用）</param>
    /// <returns>割り当て成功時 true、上限超過時 false（ただし実行は継続）</returns>
    public bool Allocate(int size, string description = "")
    {
        _currentUsage += size;
        
        if (_currentUsage > _maxUsage)
        {
            _maxUsage = _currentUsage;
        }

        if (_currentUsage > _limit)
        {
            string warning = $"メモリ上限超過: {_currentUsage} / {_limit} bytes";
            if (!string.IsNullOrEmpty(description))
            {
                warning += $" ({description})";
            }
            _warnings.Add(warning);
            return false;
        }

        return true;
    }

    /// <summary>
    /// メモリを解放（シミュレーション）
    /// </summary>
    public void Free(int size)
    {
        _currentUsage -= size;
        if (_currentUsage < 0)
        {
            _currentUsage = 0;
        }
    }

    /// <summary>
    /// ASTノードの割り当てを記録
    /// </summary>
    /// <param name="node">割り当てるノード</param>
    public bool AllocateNode(AstNode node)
    {
        _nodeCount++;
        int size = node.CalculateMemorySize();
        return Allocate(size, $"Node: {node.NodeType}");
    }

    /// <summary>
    /// シンボルの割り当てを記録
    /// </summary>
    public bool AllocateSymbol(Symbol symbol)
    {
        _symbolCount++;
        return Allocate(Symbol.MemorySize, $"Symbol: {symbol.Name}");
    }

    /// <summary>
    /// 統計情報をリセット
    /// </summary>
    public void Reset()
    {
        _currentUsage = 0;
        _maxUsage = 0;
        _nodeCount = 0;
        _symbolCount = 0;
        _warnings.Clear();
    }

    /// <summary>
    /// 統計情報を文字列で取得
    /// </summary>
    public string GetStatistics()
    {
        double usagePercent = (double)_maxUsage / _limit * 100;
        return $"""
            === メモリ使用量統計 ===
            上限: {_limit:N0} bytes ({_limit / 1024.0:F1} KB)
            最大使用量: {_maxUsage:N0} bytes ({_maxUsage / 1024.0:F1} KB)
            使用率: {usagePercent:F1}%
            ノード数: {_nodeCount}
            シンボル数: {_symbolCount}
            警告数: {_warnings.Count}
            """;
    }
}

/// <summary>
/// パース結果の統計情報
/// </summary>
public class ParseResult
{
    public string LanguageName { get; set; } = "";
    public ProgramNode? Ast { get; set; }
    public SymbolTable? SymbolTable { get; set; }
    public int AstMemorySize { get; set; }
    public int SymbolTableMemorySize { get; set; }
    public int TotalMemorySize => AstMemorySize + SymbolTableMemorySize;
    public int NodeCount { get; set; }
    public int SymbolCount { get; set; }
    public int MaxMemoryDuringParse { get; set; }
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();

    public string GetSummary()
    {
        return $"""
            === {LanguageName} パース結果 ===
            AST メモリ: {AstMemorySize:N0} bytes
            シンボルテーブル メモリ: {SymbolTableMemorySize:N0} bytes
            合計メモリ: {TotalMemorySize:N0} bytes ({TotalMemorySize / 1024.0:F2} KB)
            ノード数: {NodeCount}
            シンボル数: {SymbolCount}
            パース中最大メモリ: {MaxMemoryDuringParse:N0} bytes
            エラー数: {Errors.Count}
            警告数: {Warnings.Count}
            """;
    }
}

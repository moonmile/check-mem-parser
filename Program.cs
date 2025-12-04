using CheckMemParser;

// テストコード（C言語スタイル - 前置型）
string cCode = """
    int x, y;
    int sum;

    x = 10;
    y = 20;
    sum = x + y;

    int func(int a, int b) {
        return a + b;
    }
    """;

// テストコード（Pascalスタイル - 後置型）
string pascalCode = """
    var x, y: Integer;
    var sum: Integer;
    x := 10;
    y := 20;
    sum := x + y;

    function func(a: Integer; b: Integer): Integer;
    begin
        return a + b;
    end;
    """;

Console.WriteLine("=".PadRight(60, '='));
Console.WriteLine("前置型 vs 後置型 コンパイル時メモリ使用量比較");
Console.WriteLine("=".PadRight(60, '='));
Console.WriteLine();

// C言語（前置型）のパース
var cResult = ParseCCode(cCode);
Console.WriteLine(cResult.GetSummary());
Console.WriteLine();

// Pascal（後置型）のパース
var pascalResult = ParsePascalCode(pascalCode);
Console.WriteLine(pascalResult.GetSummary());
Console.WriteLine();

// 比較結果
PrintComparison(cResult, pascalResult);

// エラーと警告の出力
PrintErrorsAndWarnings("C言語", cResult);
PrintErrorsAndWarnings("Pascal", pascalResult);

// ===== ヘルパー関数 =====

static ParseResult ParseCCode(string code)
{
    var lexer = new CLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new CParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "C言語（前置型）",
        Ast = ast,
        SymbolTable = symbolTable,
        AstMemorySize = ast.CalculateMemorySize(),
        SymbolTableMemorySize = symbolTable.CalculateMemorySize(),
        NodeCount = allocator.NodeCount,
        SymbolCount = allocator.SymbolCount,
        MaxMemoryDuringParse = allocator.MaxUsage,
        Errors = { },
        Warnings = { }
    };
}

static ParseResult ParsePascalCode(string code)
{
    var lexer = new PascalLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new PascalParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "Pascal（後置型）",
        Ast = ast,
        SymbolTable = symbolTable,
        AstMemorySize = ast.CalculateMemorySize(),
        SymbolTableMemorySize = symbolTable.CalculateMemorySize(),
        NodeCount = allocator.NodeCount,
        SymbolCount = allocator.SymbolCount,
        MaxMemoryDuringParse = allocator.MaxUsage,
        Errors = { },
        Warnings = { }
    };
}

static void PrintComparison(ParseResult cResult, ParseResult pascalResult)
{
    Console.WriteLine("=".PadRight(60, '='));
    Console.WriteLine("比較結果");
    Console.WriteLine("=".PadRight(60, '='));
    Console.WriteLine();

    Console.WriteLine($"{"項目",-25} {"C言語",12} {"Pascal",12} {"差分",12}");
    Console.WriteLine("-".PadRight(60, '-'));

    PrintComparisonRow("AST メモリ (bytes)", cResult.AstMemorySize, pascalResult.AstMemorySize);
    PrintComparisonRow("シンボルテーブル (bytes)", cResult.SymbolTableMemorySize, pascalResult.SymbolTableMemorySize);
    PrintComparisonRow("合計メモリ (bytes)", cResult.TotalMemorySize, pascalResult.TotalMemorySize);
    PrintComparisonRow("パース中最大 (bytes)", cResult.MaxMemoryDuringParse, pascalResult.MaxMemoryDuringParse);
    PrintComparisonRow("ノード数", cResult.NodeCount, pascalResult.NodeCount);
    PrintComparisonRow("シンボル数", cResult.SymbolCount, pascalResult.SymbolCount);

    Console.WriteLine();

    // 仮説の検証
    Console.WriteLine("=".PadRight(60, '='));
    Console.WriteLine("仮説の検証");
    Console.WriteLine("=".PadRight(60, '='));
    Console.WriteLine();

    int memoryDiff = pascalResult.MaxMemoryDuringParse - cResult.MaxMemoryDuringParse;
    if (memoryDiff > 0)
    {
        Console.WriteLine($"結果: 後置型（Pascal）は前置型（C）より {memoryDiff} bytes 多くメモリを使用");
        Console.WriteLine("→ 仮説 a を支持: 前置型の方がメモリ効率が良い");
    }
    else if (memoryDiff < 0)
    {
        Console.WriteLine($"結果: 前置型（C）は後置型（Pascal）より {-memoryDiff} bytes 多くメモリを使用");
        Console.WriteLine("→ 仮説 b を支持: 型指定の位置はメモリ使用量に影響しない（または後置型が有利）");
    }
    else
    {
        Console.WriteLine("結果: メモリ使用量に差はない");
        Console.WriteLine("→ 仮説 b を支持: 型指定の位置はメモリ使用量に影響しない");
    }

    Console.WriteLine();
    Console.WriteLine("注: 後置型では識別子を一時的にバッファリングする必要があるため、");
    Console.WriteLine("    理論上はパース中の最大メモリ使用量が増加する可能性がある。");
}

static void PrintComparisonRow(string label, int cValue, int pascalValue)
{
    int diff = pascalValue - cValue;
    string diffStr = diff >= 0 ? $"+{diff}" : diff.ToString();
    Console.WriteLine($"{label,-25} {cValue,12:N0} {pascalValue,12:N0} {diffStr,12}");
}

static void PrintErrorsAndWarnings(string language, ParseResult result)
{
    if (result.Errors.Count > 0)
    {
        Console.WriteLine($"\n{language} エラー:");
        foreach (var error in result.Errors)
        {
            Console.WriteLine($"  - {error}");
        }
    }

    if (result.Warnings.Count > 0)
    {
        Console.WriteLine($"\n{language} 警告:");
        foreach (var warning in result.Warnings)
        {
            Console.WriteLine($"  - {warning}");
        }
    }
}

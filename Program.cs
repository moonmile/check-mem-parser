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

// テストコード（Fortran - 前置型）
string fortranCode = """
    INTEGER x, y
    INTEGER sum
    x = 10
    y = 20
    sum = x + y

    INTEGER FUNCTION func(a, b)
        INTEGER a, b
        func = a + b
    END FUNCTION func
    """;

// テストコード（COBOL - 後置型）
string cobolCode = """
    IDENTIFICATION DIVISION.
    PROGRAM-ID. SAMPLE.

    DATA DIVISION.
    WORKING-STORAGE SECTION.
    01 X        PIC 9(4) VALUE 0.
    01 Y        PIC 9(4) VALUE 0.
    01 SUM      PIC 9(4) VALUE 0.
    01 A        PIC 9(4) VALUE 0.
    01 B        PIC 9(4) VALUE 0.
    01 RESULT   PIC 9(4) VALUE 0.

    PROCEDURE DIVISION.
    MAIN-PARA.
        MOVE 10 TO X.
        MOVE 20 TO Y.
        ADD X TO Y GIVING SUM.

        MOVE 5 TO A.
        MOVE 7 TO B.
        PERFORM FUNC-PARA.

        DISPLAY "SUM = " SUM.
        DISPLAY "FUNC(A,B) = " RESULT.

        STOP RUN.

    FUNC-PARA.
        ADD A TO B GIVING RESULT.
        EXIT.
    """;

// テストコード（Ada - 後置型）
string adaCode = """
    X : Integer;
    Y : Integer;
    SUM : Integer;
    X := 10;
    Y := 20;
    SUM := X + Y;
    function Func(A : Integer; B : Integer) return Integer is
    begin
        return A + B;
    end Func;
    """;

// テストコード（Java - 前置型）
string javaCode = """
    int x, y;
    int sum;
    x = 10;
    y = 20;
    sum = x + y;

    int func(int a, int b) {
        return a + b;
    }
    """;

// テストコード（Kotlin - 後置型）
string kotlinCode = """
    var x: Int
    var y: Int
    var sum: Int
    x = 10
    y = 20
    sum = x + y
    fun func(a: Int, b: Int): Int {
        return a + b
    }
    """;

// テストコード（Lisp - 前置型）
string lispCode = """
    (declaim (type 'int x))
    (declaim (type 'int y))
    (declaim (type 'int sum))
    (setf x 10)
    (setf y 20)
    (setf sum (+ x y))
    (defun func (a b)
      (+ a b))
    """;

Console.WriteLine("=".PadRight(70, '='));
Console.WriteLine("前置型 vs 後置型 コンパイル時メモリ使用量比較");
Console.WriteLine("8言語比較: C, Fortran, Java, Lisp (前置型) vs Pascal, COBOL, Ada, Kotlin (後置型)");
Console.WriteLine("=".PadRight(70, '='));
Console.WriteLine();

// 各言語のパース結果を収集
var results = new List<ParseResult>
{
    ParseCCode(cCode),
    ParseFortranCode(fortranCode),
    ParseJavaCode(javaCode),
    ParseLispCode(lispCode),
    ParsePascalCode(pascalCode),
    ParseCobolCode(cobolCode),
    ParseAdaCode(adaCode),
    ParseKotlinCode(kotlinCode)
};

// 各言語の結果を出力
foreach (var result in results)
{
    Console.WriteLine(result.GetSummary());
    Console.WriteLine();
}

// 全言語の比較結果
PrintAllComparison(results);

// エラーと警告の出力
foreach (var result in results)
{
    PrintErrorsAndWarnings(result.LanguageName, result);
}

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

static ParseResult ParseFortranCode(string code)
{
    var lexer = new FortranLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new FortranParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "Fortran（前置型）",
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

static ParseResult ParseCobolCode(string code)
{
    var lexer = new CobolLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new CobolParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "COBOL（後置型）",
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

static ParseResult ParseAdaCode(string code)
{
    var lexer = new AdaLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new AdaParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "Ada（後置型）",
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

static ParseResult ParseJavaCode(string code)
{
    var lexer = new JavaLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new JavaParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "Java（前置型）",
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

static ParseResult ParseKotlinCode(string code)
{
    var lexer = new KotlinLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new KotlinParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "Kotlin（後置型）",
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

static ParseResult ParseLispCode(string code)
{
    var lexer = new LispLexer(code);
    var tokens = lexer.Tokenize();
    var symbolTable = new SymbolTable();
    var allocator = new MemoryAllocator();

    var parser = new LispParser(tokens, symbolTable, allocator);
    var ast = parser.Parse();

    return new ParseResult
    {
        LanguageName = "Lisp（前置型）",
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

static void PrintAllComparison(List<ParseResult> results)
{
    Console.WriteLine("=".PadRight(120, '='));
    Console.WriteLine("8言語比較結果");
    Console.WriteLine("=".PadRight(120, '='));
    Console.WriteLine();

    // ヘッダー
    Console.Write($"{"項目",-20}");
    foreach (var r in results)
    {
        string shortName = r.LanguageName.Split('（')[0];
        Console.Write($"{shortName,12}");
    }
    Console.WriteLine();
    Console.WriteLine("-".PadRight(120, '-'));

    // AST メモリ
    Console.Write($"{"AST (bytes)",-20}");
    foreach (var r in results)
    {
        Console.Write($"{r.AstMemorySize,12:N0}");
    }
    Console.WriteLine();

    // シンボルテーブル
    Console.Write($"{"Symbol (bytes)",-20}");
    foreach (var r in results)
    {
        Console.Write($"{r.SymbolTableMemorySize,12:N0}");
    }
    Console.WriteLine();

    // 合計
    Console.Write($"{"合計 (bytes)",-20}");
    foreach (var r in results)
    {
        Console.Write($"{r.TotalMemorySize,12:N0}");
    }
    Console.WriteLine();

    // パース中最大
    Console.Write($"{"最大 (bytes)",-20}");
    foreach (var r in results)
    {
        Console.Write($"{r.MaxMemoryDuringParse,12:N0}");
    }
    Console.WriteLine();

    // ノード数
    Console.Write($"{"ノード数",-20}");
    foreach (var r in results)
    {
        Console.Write($"{r.NodeCount,12:N0}");
    }
    Console.WriteLine();

    // シンボル数
    Console.Write($"{"シンボル数",-20}");
    foreach (var r in results)
    {
        Console.Write($"{r.SymbolCount,12:N0}");
    }
    Console.WriteLine();

    Console.WriteLine();

    // 前置型 vs 後置型 の平均比較
    var prefixResults = results.Where(r => r.LanguageName.Contains("前置型")).ToList();
    var postfixResults = results.Where(r => r.LanguageName.Contains("後置型")).ToList();

    double prefixAvg = prefixResults.Average(r => r.MaxMemoryDuringParse);
    double postfixAvg = postfixResults.Average(r => r.MaxMemoryDuringParse);

    Console.WriteLine("=".PadRight(70, '='));
    Console.WriteLine("仮説の検証（前置型 vs 後置型 の平均比較）");
    Console.WriteLine("=".PadRight(70, '='));
    Console.WriteLine();
    Console.WriteLine($"前置型（C, Fortran, Java, Lisp）平均パース中最大メモリ: {prefixAvg:N1} bytes");
    Console.WriteLine($"後置型（Pascal, COBOL, Ada, Kotlin）平均パース中最大メモリ: {postfixAvg:N1} bytes");
    Console.WriteLine();

    double diff = postfixAvg - prefixAvg;
    if (diff > 10) // 有意な差として10バイト以上
    {
        Console.WriteLine($"結果: 後置型は前置型より平均 {diff:N1} bytes 多くメモリを使用");
        Console.WriteLine("→ 仮説 a を支持: 前置型の方がメモリ効率が良い可能性");
    }
    else if (diff < -10)
    {
        Console.WriteLine($"結果: 前置型は後置型より平均 {-diff:N1} bytes 多くメモリを使用");
        Console.WriteLine("→ 仮説 b を支持: 型指定の位置はメモリ使用量に影響しない（または後置型が有利）");
    }
    else
    {
        Console.WriteLine("結果: 両者のメモリ使用量にほぼ差はない");
        Console.WriteLine("→ 仮説 b を支持: 型指定の位置はメモリ使用量に大きな影響を与えない");
    }

    Console.WriteLine();
    Console.WriteLine("注: 後置型では識別子を一時的にバッファリングする必要がありますが、");
    Console.WriteLine("    このサンプルコードの規模では顕著な差は見られません。");
    Console.WriteLine("    より大規模なコード（多数の変数宣言）で差が出る可能性があります。");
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

namespace CheckMemParser;

/// <summary>
/// Adaパーサー（後置型指定）
/// 文法:
///   program: statement*
///   statement: declaration | function | assignment
///   declaration: identifier ':' type_specifier ';'
///   function: 'function' identifier '(' params ')' 'return' type_specifier 'is' 'begin' statements 'end' identifier ';'
///   assignment: identifier ':=' expression ';'
/// 
/// Ada は後置型で、識別子の後に型を指定
/// X : Integer;  → 識別子 X の後に型 Integer
/// </summary>
public class AdaParser : ParserBase
{
    // 後置型: 識別子を先に読み、型は後から確定
    private readonly List<string> _pendingIdentifiers = new();

    public AdaParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
        : base(tokens, symbolTable, allocator) { }

    public override ProgramNode Parse()
    {
        var program = new ProgramNode();
        _allocator.AllocateNode(program);

        while (!IsAtEnd)
        {
            var stmt = ParseStatement();
            if (stmt != null)
            {
                program.Statements.Add(stmt);
            }
        }

        return program;
    }

    private AstNode? ParseStatement()
    {
        // function で始まる場合は関数宣言
        if (Match(TokenType.Function))
        {
            return ParseFunction();
        }

        // return 文
        if (Match(TokenType.Return))
        {
            return ParseReturn();
        }

        // end キーワード（関数本体の終了）
        if (Check(TokenType.End))
        {
            return null;
        }

        // 識別子で始まる場合は宣言または代入
        if (Check(TokenType.Identifier))
        {
            return ParseDeclarationOrAssignment();
        }

        // 不明な文はスキップ
        if (!IsAtEnd)
        {
            Advance();
        }
        return null;
    }

    /// <summary>
    /// 識別子で始まる文を解析
    /// X : Integer;  → 宣言
    /// X := 10;      → 代入
    /// </summary>
    private AstNode ParseDeclarationOrAssignment()
    {
        string identifier = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier");

        // := なら代入
        if (Check(TokenType.Assign))
        {
            return ParseAssignment(identifier);
        }

        // : なら宣言
        if (Check(TokenType.Colon))
        {
            return ParseDeclaration(identifier);
        }

        Error($"Expected ':' or ':=' after identifier '{identifier}'");
        return new LiteralNode("0");
    }

    /// <summary>
    /// 変数宣言のパース（後置型）
    /// Ada: X : Integer;
    /// 識別子を先に読み、: の後で型が確定
    /// </summary>
    private DeclarationNode ParseDeclaration(string firstName)
    {
        _pendingIdentifiers.Clear();
        _pendingIdentifiers.Add(firstName);

        // 識別子を一時バッファ（後置型の特徴）
        _allocator.Allocate(16, "Pending Ada identifier");

        Consume(TokenType.Colon, "Expected ':' after identifier");

        // 型を読む
        string typeName = GetTypeName();

        // 型が確定したのでシンボル登録
        foreach (var id in _pendingIdentifiers)
        {
            _symbolTable.Define(id, typeName, SymbolKind.Variable);
            _allocator.AllocateSymbol(new Symbol(id, typeName, SymbolKind.Variable, 0));
        }

        // バッファ解放
        _allocator.Free(16 * _pendingIdentifiers.Count);

        Consume(TokenType.Semicolon, "Expected ';' after declaration");

        var node = new DeclarationNode(typeName, new List<string>(_pendingIdentifiers));
        _allocator.AllocateNode(node);
        return node;
    }

    private string GetTypeName()
    {
        if (Match(TokenType.TypeInt, TokenType.TypeFloat, TokenType.TypeChar))
        {
            return Previous.Value;
        }
        // 識別子としての型名も許可
        if (Match(TokenType.Identifier))
        {
            return Previous.Value;
        }
        Error("Expected type specifier");
        return "unknown";
    }

    /// <summary>
    /// 代入文のパース
    /// </summary>
    private AssignmentNode ParseAssignment(string identifier)
    {
        Consume(TokenType.Assign, "Expected ':='");

        var expr = ParseExpression();

        Consume(TokenType.Semicolon, "Expected ';' after assignment");

        var node = new AssignmentNode(identifier, expr);
        _allocator.AllocateNode(node);
        return node;
    }

    /// <summary>
    /// 関数宣言のパース（後置型）
    /// function Func(A : Integer; B : Integer) return Integer is
    /// begin
    ///     ...
    /// end Func;
    /// </summary>
    private FunctionNode ParseFunction()
    {
        string name = Current.Value;
        Consume(TokenType.Identifier, "Expected function name");

        Consume(TokenType.LeftParen, "Expected '(' after function name");

        _symbolTable.EnterScope();

        var parameters = ParseParameters();

        Consume(TokenType.RightParen, "Expected ')' after parameters");
        Consume(TokenType.Return, "Expected 'return' after parameters");

        // 戻り値の型は後置
        string returnType = GetTypeName();

        // 関数をシンボルテーブルに登録（型が確定してから）
        _symbolTable.Define(name, returnType, SymbolKind.Function);
        _allocator.AllocateSymbol(new Symbol(name, returnType, SymbolKind.Function, 0));

        Consume(TokenType.Is, "Expected 'is' after return type");
        Consume(TokenType.Begin, "Expected 'begin'");

        var func = new FunctionNode(name, returnType, parameters);
        func.Body = ParseBlock(name);

        _symbolTable.ExitScope();

        _allocator.AllocateNode(func);
        return func;
    }

    /// <summary>
    /// パラメータのパース（後置型）
    /// Ada: (A : Integer; B : Integer)
    /// </summary>
    private List<ParameterNode> ParseParameters()
    {
        var parameters = new List<ParameterNode>();

        if (Check(TokenType.RightParen))
            return parameters;

        do
        {
            string paramName = Current.Value;
            Consume(TokenType.Identifier, "Expected parameter name");

            // 一時的にパラメータ名をバッファ
            _allocator.Allocate(16, "Pending Ada parameter name");

            Consume(TokenType.Colon, "Expected ':' after parameter name");

            string typeName = GetTypeName();

            // 型が確定したのでシンボル登録
            var param = new ParameterNode(paramName, typeName);
            parameters.Add(param);
            _allocator.AllocateNode(param);

            _symbolTable.Define(paramName, typeName, SymbolKind.Parameter);
            _allocator.AllocateSymbol(new Symbol(paramName, typeName, SymbolKind.Parameter, 0));

            // バッファ解放
            _allocator.Free(16);

        } while (Match(TokenType.Semicolon) && !Check(TokenType.RightParen));

        return parameters;
    }

    private BlockNode ParseBlock(string funcName)
    {
        var block = new BlockNode();

        while (!Check(TokenType.End) && !IsAtEnd)
        {
            var stmt = ParseStatement();
            if (stmt != null)
            {
                block.Statements.Add(stmt);
            }
        }

        Consume(TokenType.End, "Expected 'end'");
        Match(TokenType.Identifier); // 関数名（オプション）
        Match(TokenType.Semicolon);

        _allocator.AllocateNode(block);
        return block;
    }

    private ReturnNode ParseReturn()
    {
        AstNode? expr = null;
        if (!Check(TokenType.Semicolon))
        {
            expr = ParseExpression();
        }
        Consume(TokenType.Semicolon, "Expected ';' after return");

        var node = new ReturnNode(expr);
        _allocator.AllocateNode(node);
        return node;
    }

    private AstNode ParseExpression()
    {
        var left = ParseTerm();

        while (Match(TokenType.Plus, TokenType.Minus))
        {
            string op = Previous.Value;
            var right = ParseTerm();
            var binExpr = new BinaryExpressionNode(left, op, right);
            _allocator.AllocateNode(binExpr);
            left = binExpr;
        }

        return left;
    }

    private AstNode ParseTerm()
    {
        var left = ParseFactor();

        while (Match(TokenType.Multiply, TokenType.Divide))
        {
            string op = Previous.Value;
            var right = ParseFactor();
            var binExpr = new BinaryExpressionNode(left, op, right);
            _allocator.AllocateNode(binExpr);
            left = binExpr;
        }

        return left;
    }

    private AstNode ParseFactor()
    {
        if (Match(TokenType.Number))
        {
            var node = new LiteralNode(Previous.Value);
            _allocator.AllocateNode(node);
            return node;
        }

        if (Match(TokenType.Identifier))
        {
            var node = new IdentifierNode(Previous.Value);
            _allocator.AllocateNode(node);
            return node;
        }

        if (Match(TokenType.LeftParen))
        {
            var expr = ParseExpression();
            Consume(TokenType.RightParen, "Expected ')' after expression");
            return expr;
        }

        Error("Expected expression");
        return new LiteralNode("0");
    }
}

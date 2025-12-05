namespace CheckMemParser;

/// <summary>
/// Kotlinパーサー（後置型指定）
/// 文法:
///   program: statement*
///   statement: declaration | function | assignment
///   declaration: 'var' identifier ':' type_specifier
///   function: 'fun' identifier '(' params ')' ':' type_specifier '{' statement* '}'
///   assignment: identifier '=' expression
/// 
/// Kotlin は後置型
/// var x: Int → 識別子が先、型が後
/// </summary>
public class KotlinParser : ParserBase
{
    // 後置型: 識別子を先に読み、型は後から確定
    private readonly List<string> _pendingIdentifiers = new();

    public KotlinParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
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
        // var で始まる場合は変数宣言
        if (Match(TokenType.Var) || Match(TokenType.Val))
        {
            return ParseDeclaration();
        }

        // fun で始まる場合は関数宣言
        if (Match(TokenType.Fun))
        {
            return ParseFunction();
        }

        // return 文
        if (Match(TokenType.Return))
        {
            return ParseReturn();
        }

        // 識別子で始まる場合は代入文
        if (Check(TokenType.Identifier))
        {
            return ParseAssignment();
        }

        // } キーワード（関数本体の終了）
        if (Check(TokenType.RightBrace))
        {
            return null;
        }

        // 不明な文はスキップ
        if (!IsAtEnd)
        {
            Advance();
        }
        return null;
    }

    /// <summary>
    /// 変数宣言のパース（後置型）
    /// Kotlin: var x: Int
    /// 識別子を先に読み、: の後で型が確定
    /// </summary>
    private DeclarationNode ParseDeclaration()
    {
        _pendingIdentifiers.Clear();

        // 識別子を読む（型はまだ不明）
        string identifier = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier after 'var'");
        _pendingIdentifiers.Add(identifier);

        // 後置型: 識別子を一時バッファ
        _allocator.Allocate(16, "Pending Kotlin identifier");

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
    /// 関数宣言のパース（後置型）
    /// Kotlin: fun func(a: Int, b: Int): Int { ... }
    /// 戻り値の型は最後
    /// </summary>
    private FunctionNode ParseFunction()
    {
        string name = Current.Value;
        Consume(TokenType.Identifier, "Expected function name");

        Consume(TokenType.LeftParen, "Expected '(' after function name");

        _symbolTable.EnterScope();

        var parameters = ParseParameters();

        Consume(TokenType.RightParen, "Expected ')' after parameters");
        Consume(TokenType.Colon, "Expected ':' before return type");

        // 戻り値の型は後置
        string returnType = GetTypeName();

        // 関数をシンボルテーブルに登録（型が確定してから）
        _symbolTable.Define(name, returnType, SymbolKind.Function);
        _allocator.AllocateSymbol(new Symbol(name, returnType, SymbolKind.Function, 0));

        Consume(TokenType.LeftBrace, "Expected '{' before function body");

        var func = new FunctionNode(name, returnType, parameters);
        func.Body = ParseBlock();

        _symbolTable.ExitScope();

        _allocator.AllocateNode(func);
        return func;
    }

    /// <summary>
    /// パラメータのパース（後置型）
    /// Kotlin: (a: Int, b: Int)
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
            _allocator.Allocate(16, "Pending Kotlin parameter name");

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

        } while (Match(TokenType.Comma));

        return parameters;
    }

    private BlockNode ParseBlock()
    {
        var block = new BlockNode();

        while (!Check(TokenType.RightBrace) && !IsAtEnd)
        {
            var stmt = ParseStatement();
            if (stmt != null)
            {
                block.Statements.Add(stmt);
            }
        }

        Consume(TokenType.RightBrace, "Expected '}' after block");

        _allocator.AllocateNode(block);
        return block;
    }

    private AssignmentNode ParseAssignment()
    {
        string id = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier");
        Consume(TokenType.Assign, "Expected '='");

        var expr = ParseExpression();

        var node = new AssignmentNode(id, expr);
        _allocator.AllocateNode(node);
        return node;
    }

    private ReturnNode ParseReturn()
    {
        AstNode? expr = null;
        if (!Check(TokenType.RightBrace) && !IsAtEnd)
        {
            expr = ParseExpression();
        }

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

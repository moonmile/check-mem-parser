namespace CheckMemParser;

/// <summary>
/// Javaパーサー（前置型指定）
/// 文法:
///   program: statement*
///   statement: declaration | function | assignment
///   declaration: type_specifier identifier (',' identifier)* ';'
///   function: type_specifier identifier '(' params ')' '{' statement* '}'
///   assignment: identifier '=' expression ';'
/// 
/// Java は C言語と同様の前置型
/// int x, y; → 型が先、識別子が後
/// </summary>
public class JavaParser : ParserBase
{
    public JavaParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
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
        // 型指定子で始まる場合は宣言または関数
        if (IsTypeSpecifier(Current.Type))
        {
            return ParseDeclarationOrFunction();
        }

        // 識別子で始まる場合は代入文
        if (Check(TokenType.Identifier))
        {
            return ParseAssignment();
        }

        // return 文
        if (Match(TokenType.Return))
        {
            return ParseReturn();
        }

        // 不明な文はスキップ
        if (!IsAtEnd)
        {
            Error($"Unexpected token: {Current.Type}");
            Advance();
        }
        return null;
    }

    private bool IsTypeSpecifier(TokenType type)
    {
        return type == TokenType.TypeInt || type == TokenType.TypeFloat || type == TokenType.TypeChar;
    }

    private AstNode ParseDeclarationOrFunction()
    {
        string typeName = Current.Value;
        Advance(); // 型を消費

        string name = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier");

        // 関数定義の場合
        if (Check(TokenType.LeftParen))
        {
            return ParseFunction(typeName, name);
        }

        // 変数宣言の場合
        return ParseDeclaration(typeName, name);
    }

    /// <summary>
    /// 変数宣言（前置型）
    /// Java: int x, y;
    /// 型を先に知っているので、識別子を読み取ったらすぐにシンボル登録可能
    /// </summary>
    private DeclarationNode ParseDeclaration(string typeName, string firstName)
    {
        var identifiers = new List<string> { firstName };

        // 前置型: 型が既知なので即座にシンボル登録（バッファリング不要）
        _symbolTable.Define(firstName, typeName, SymbolKind.Variable);
        _allocator.AllocateSymbol(new Symbol(firstName, typeName, SymbolKind.Variable, 0));

        // カンマ区切りで複数の識別子
        while (Match(TokenType.Comma))
        {
            string id = Current.Value;
            Consume(TokenType.Identifier, "Expected identifier after ','");
            identifiers.Add(id);

            // 同じ型で即座に登録
            _symbolTable.Define(id, typeName, SymbolKind.Variable);
            _allocator.AllocateSymbol(new Symbol(id, typeName, SymbolKind.Variable, 0));
        }

        Consume(TokenType.Semicolon, "Expected ';' after declaration");

        var node = new DeclarationNode(typeName, identifiers);
        _allocator.AllocateNode(node);
        return node;
    }

    private FunctionNode ParseFunction(string returnType, string name)
    {
        Consume(TokenType.LeftParen, "Expected '(' after function name");

        _symbolTable.Define(name, returnType, SymbolKind.Function);
        _allocator.AllocateSymbol(new Symbol(name, returnType, SymbolKind.Function, 0));

        _symbolTable.EnterScope();

        var parameters = ParseParameters();

        Consume(TokenType.RightParen, "Expected ')' after parameters");
        Consume(TokenType.LeftBrace, "Expected '{' before function body");

        var func = new FunctionNode(name, returnType, parameters);
        func.Body = ParseBlock();

        _symbolTable.ExitScope();

        _allocator.AllocateNode(func);
        return func;
    }

    /// <summary>
    /// パラメータ（前置型）
    /// Java: (int a, int b)
    /// 型が先なので即座にシンボル登録可能
    /// </summary>
    private List<ParameterNode> ParseParameters()
    {
        var parameters = new List<ParameterNode>();

        if (Check(TokenType.RightParen))
            return parameters;

        do
        {
            if (!IsTypeSpecifier(Current.Type))
            {
                Error("Expected type specifier in parameter");
                break;
            }

            string typeName = Current.Value;
            Advance();

            string paramName = Current.Value;
            Consume(TokenType.Identifier, "Expected parameter name");

            // 前置型: 型が既知なので即座に登録
            var param = new ParameterNode(paramName, typeName);
            parameters.Add(param);
            _allocator.AllocateNode(param);

            _symbolTable.Define(paramName, typeName, SymbolKind.Parameter);
            _allocator.AllocateSymbol(new Symbol(paramName, typeName, SymbolKind.Parameter, 0));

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

        Consume(TokenType.Semicolon, "Expected ';' after assignment");

        var node = new AssignmentNode(id, expr);
        _allocator.AllocateNode(node);
        return node;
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

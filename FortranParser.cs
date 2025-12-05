namespace CheckMemParser;

/// <summary>
/// Fortranパーサー（前置型指定）
/// 文法:
///   program: statement*
///   statement: declaration | function | assignment
///   declaration: type_specifier identifier_list
///   function: type_specifier 'FUNCTION' identifier '(' params ')' statement* 'END' 'FUNCTION' identifier
///   assignment: identifier '=' expression
/// 
/// Fortran は行ベースで、セミコロン不要
/// 型指定は前置（C言語と同様）
/// </summary>
public class FortranParser : ParserBase
{
    public FortranParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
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

        // END キーワード（関数本体の終了）
        if (Check(TokenType.End))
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

    private bool IsTypeSpecifier(TokenType type)
    {
        return type == TokenType.TypeInt || type == TokenType.TypeFloat || type == TokenType.TypeChar;
    }

    private AstNode ParseDeclarationOrFunction()
    {
        string typeName = Current.Value;
        Advance(); // 型を消費

        // FUNCTION キーワードの場合は関数定義
        if (Check(TokenType.Function))
        {
            Advance(); // FUNCTION を消費
            string funcName = Current.Value;
            Consume(TokenType.Identifier, "Expected function name");
            return ParseFunction(typeName, funcName);
        }

        // 変数宣言の場合
        string firstName = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier");
        return ParseDeclaration(typeName, firstName);
    }

    /// <summary>
    /// 変数宣言（前置型）
    /// Fortran: INTEGER x, y
    /// 型を先に知っているので、識別子を読み取ったらすぐにシンボル登録可能
    /// </summary>
    private DeclarationNode ParseDeclaration(string typeName, string firstName)
    {
        var identifiers = new List<string> { firstName };

        // 前置型: 型が既知なので即座にシンボル登録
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

        var func = new FunctionNode(name, returnType, parameters);
        func.Body = ParseFunctionBody(name);

        _symbolTable.ExitScope();

        _allocator.AllocateNode(func);
        return func;
    }

    /// <summary>
    /// Fortran の関数パラメータ
    /// パラメータ名のみを先に宣言し、型は後で関数本体内で宣言される
    /// （このシンプル版では型も一緒に宣言）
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

            // Fortran ではパラメータの型は本体で宣言されるが、シンプル化のため unknown とする
            var param = new ParameterNode(paramName, "unknown");
            parameters.Add(param);
            _allocator.AllocateNode(param);

            // パラメータは後で型が決まるまで保留
            _allocator.Allocate(16, "Pending Fortran parameter");

        } while (Match(TokenType.Comma));

        return parameters;
    }

    private BlockNode ParseFunctionBody(string funcName)
    {
        var block = new BlockNode();

        while (!IsAtEnd)
        {
            // END FUNCTION name で終了
            if (Check(TokenType.End))
            {
                Advance(); // END
                if (Check(TokenType.Function))
                {
                    Advance(); // FUNCTION
                    if (Check(TokenType.Identifier))
                    {
                        Advance(); // function name
                    }
                }
                break;
            }

            var stmt = ParseStatement();
            if (stmt != null)
            {
                block.Statements.Add(stmt);
            }
        }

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

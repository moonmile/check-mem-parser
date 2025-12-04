namespace CheckMemParser;

/// <summary>
/// Pascalパーサー（後置型指定）
/// 文法:
///   program: statement*
///   statement: declaration | function | assignment
///   declaration: 'var' identifier (',' identifier)* ':' type_specifier ';'
///   function: 'function' identifier '(' params ')' ':' type_specifier ';' 'begin' statement* 'end' ';'
///   assignment: identifier ':=' expression ';'
///   expression: term (('+' | '-') term)*
///   term: factor (('*' | '/') factor)*
///   factor: identifier | number | '(' expression ')'
/// </summary>
public class PascalParser : ParserBase
{
    // 後置型では、型が確定するまで識別子を一時保持する必要がある
    // これが前置型との大きな違い
    private readonly List<string> _pendingIdentifiers = new();

    public PascalParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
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
        if (Match(TokenType.Var))
        {
            return ParseDeclaration();
        }

        // function で始まる場合は関数宣言
        if (Match(TokenType.Function))
        {
            return ParseFunction();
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

        // end キーワード（関数本体の終了）
        if (Check(TokenType.End))
        {
            return null;
        }

        // 不明な文はスキップ
        Error($"Unexpected token: {Current.Type}");
        Advance();
        return null;
    }

    /// <summary>
    /// 変数宣言のパース（後置型）
    /// 識別子を先に読み、型は後から確定する
    /// → 一時的に識別子をバッファリングする必要がある
    /// </summary>
    private DeclarationNode ParseDeclaration()
    {
        _pendingIdentifiers.Clear();

        // 識別子リストを収集（型はまだ不明）
        string firstName = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier after 'var'");
        _pendingIdentifiers.Add(firstName);

        // 一時的なメモリ使用: 識別子のバッファリング
        // 後置型では型が確定するまでシンボルを登録できない
        _allocator.Allocate(16, "Pending identifier buffer"); // 識別子1つ分

        while (Match(TokenType.Comma))
        {
            string id = Current.Value;
            Consume(TokenType.Identifier, "Expected identifier after ','");
            _pendingIdentifiers.Add(id);
            _allocator.Allocate(16, "Pending identifier buffer"); // 追加の識別子
        }

        Consume(TokenType.Colon, "Expected ':' before type");

        // ここで初めて型が確定
        string typeName = GetTypeName();

        // 型が確定したので、保留していた識別子をすべてシンボルテーブルに登録
        foreach (var id in _pendingIdentifiers)
        {
            _symbolTable.Define(id, typeName, SymbolKind.Variable);
            _allocator.AllocateSymbol(new Symbol(id, typeName, SymbolKind.Variable, 0));
        }

        // バッファを解放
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
        Error("Expected type specifier");
        return "unknown";
    }

    /// <summary>
    /// 関数宣言のパース（後置型）
    /// 戻り値の型は最後に来る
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

        // 戻り値の型は最後（後置型）
        string returnType = GetTypeName();

        // 関数をシンボルテーブルに登録（型が確定してから）
        _symbolTable.Define(name, returnType, SymbolKind.Function);
        _allocator.AllocateSymbol(new Symbol(name, returnType, SymbolKind.Function, 0));

        Consume(TokenType.Semicolon, "Expected ';' after function signature");
        Consume(TokenType.Begin, "Expected 'begin'");

        var func = new FunctionNode(name, returnType, parameters);
        func.Body = ParseBlock();

        _symbolTable.ExitScope();

        _allocator.AllocateNode(func);
        return func;
    }

    /// <summary>
    /// パラメータのパース（後置型）
    /// Pascal: (a: Integer; b: Integer)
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
            _allocator.Allocate(16, "Pending parameter name");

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

    private BlockNode ParseBlock()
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
        Match(TokenType.Semicolon); // 末尾のセミコロンはオプション

        _allocator.AllocateNode(block);
        return block;
    }

    private AssignmentNode ParseAssignment()
    {
        string id = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier");
        Consume(TokenType.Assign, "Expected ':='");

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

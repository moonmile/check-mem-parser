namespace CheckMemParser;

/// <summary>
/// パーサーの基底クラス
/// 共通のトークン操作とエラー処理を提供
/// </summary>
public abstract class ParserBase
{
    protected readonly List<Token> _tokens;
    protected int _position;
    protected readonly SymbolTable _symbolTable;
    protected readonly MemoryAllocator _allocator;
    protected readonly List<string> _errors = new();

    protected Token Current => _position < _tokens.Count ? _tokens[_position] : _tokens[^1];
    protected Token Previous => _position > 0 ? _tokens[_position - 1] : _tokens[0];
    protected bool IsAtEnd => Current.Type == TokenType.Eof;

    protected ParserBase(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
    {
        _tokens = tokens;
        _position = 0;
        _symbolTable = symbolTable;
        _allocator = allocator;
    }

    protected Token Advance()
    {
        if (!IsAtEnd) _position++;
        return Previous;
    }

    protected bool Check(TokenType type) => !IsAtEnd && Current.Type == type;

    protected bool Match(params TokenType[] types)
    {
        foreach (var type in types)
        {
            if (Check(type))
            {
                Advance();
                return true;
            }
        }
        return false;
    }

    protected Token Consume(TokenType type, string message)
    {
        if (Check(type)) return Advance();
        _errors.Add($"Error at {Current.Line}:{Current.Column}: {message}, got {Current.Type}");
        return Current;
    }

    protected void Error(string message)
    {
        _errors.Add($"Error at {Current.Line}:{Current.Column}: {message}");
    }

    public IReadOnlyList<string> Errors => _errors;

    public abstract ProgramNode Parse();
}

/// <summary>
/// C言語パーサー（前置型指定）
/// 文法:
///   program: statement*
///   statement: declaration | function | assignment
///   declaration: type_specifier identifier (',' identifier)* ';'
///   function: type_specifier identifier '(' params ')' '{' statement* '}'
///   assignment: identifier '=' expression ';'
///   expression: term (('+' | '-') term)*
///   term: factor (('*' | '/') factor)*
///   factor: identifier | number | '(' expression ')'
/// </summary>
public class CParser : ParserBase
{
    public CParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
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
        Error($"Unexpected token: {Current.Type}");
        Advance();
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

    private DeclarationNode ParseDeclaration(string typeName, string firstName)
    {
        var identifiers = new List<string> { firstName };

        // シンボル登録（前置型: 型を先に知っているので即座に登録可能）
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

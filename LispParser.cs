namespace CheckMemParser;

/// <summary>
/// Lisp用構文解析器（前置型）
/// S式ベースの構文で、型宣言は (declaim (type 'int x)) 形式
/// 前置型: 型が識別子より先に来る
/// </summary>
public class LispParser : ParserBase
{
    public LispParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
        : base(tokens, symbolTable, allocator) { }

    public override ProgramNode Parse()
    {
        var program = new ProgramNode();
        _allocator.AllocateNode(program);

        while (!IsAtEnd)
        {
            var sexp = ParseSExpression();
            if (sexp != null)
            {
                program.Statements.Add(sexp);
            }
        }

        return program;
    }

    /// <summary>
    /// S式をパース
    /// sexp: '(' form ')' | atom
    /// </summary>
    private AstNode? ParseSExpression()
    {
        if (Match(TokenType.LeftParen))
        {
            return ParseForm();
        }
        return null;
    }

    /// <summary>
    /// フォームをパース（括弧の中身）
    /// </summary>
    private AstNode ParseForm()
    {
        if (Match(TokenType.Declaim))
        {
            return ParseDeclaim();
        }
        else if (Match(TokenType.Setf))
        {
            return ParseSetf();
        }
        else if (Match(TokenType.Defun))
        {
            return ParseDefun();
        }
        else if (Match(TokenType.Plus))
        {
            return ParseBinaryOp("+");
        }
        else if (Match(TokenType.Minus))
        {
            return ParseBinaryOp("-");
        }
        else if (Match(TokenType.Multiply))
        {
            return ParseBinaryOp("*");
        }
        else if (Match(TokenType.Divide))
        {
            return ParseBinaryOp("/");
        }

        // 不明なフォームはスキップ
        while (!Check(TokenType.RightParen) && !IsAtEnd)
        {
            Advance();
        }
        Consume(TokenType.RightParen, "Expected ')'");
        
        var block = new BlockNode();
        _allocator.AllocateNode(block);
        return block;
    }

    /// <summary>
    /// declaim をパース（型宣言）
    /// (declaim (type 'int x))
    /// 前置型: 型 'int が識別子 x より先に来る
    /// </summary>
    private AstNode ParseDeclaim()
    {
        Consume(TokenType.LeftParen, "Expected '(' after declaim");
        Consume(TokenType.Type, "Expected 'type' in declaim");

        // クォート + 型
        Consume(TokenType.Quote, "Expected quote before type");
        
        string typeName = "int";
        if (Match(TokenType.TypeInt))
            typeName = "int";
        else if (Match(TokenType.TypeFloat))
            typeName = "float";
        else if (Match(TokenType.TypeChar))
            typeName = "char";
        else
            Error($"Expected type specifier at {Current.Line}:{Current.Column}");

        // 前置型: 型が先に来るので、すぐにシンボルを確定できる
        
        // 識別子
        string identName = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier");

        // シンボルテーブルに登録（前置型: 即座に登録可能）
        _symbolTable.Define(identName, typeName, SymbolKind.Variable);
        _allocator.AllocateSymbol(new Symbol(identName, typeName, SymbolKind.Variable, 0));

        // 宣言ノードを作成
        var declNode = new DeclarationNode(typeName, new List<string> { identName });
        _allocator.AllocateNode(declNode);

        Consume(TokenType.RightParen, "Expected ')' after type declaration");
        Consume(TokenType.RightParen, "Expected ')' after declaim");

        return declNode;
    }

    /// <summary>
    /// setf をパース（代入）
    /// (setf x 10)
    /// </summary>
    private AstNode ParseSetf()
    {
        string identName = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier after setf");

        AstNode valueNode;
        
        if (Check(TokenType.LeftParen))
        {
            // 式 (+ x y) など
            Advance();
            valueNode = ParseForm();
        }
        else if (Check(TokenType.Number))
        {
            var numToken = Advance();
            valueNode = new LiteralNode(numToken.Value);
            _allocator.AllocateNode(valueNode);
        }
        else
        {
            string valName = Current.Value;
            Consume(TokenType.Identifier, "Expected value");
            valueNode = new IdentifierNode(valName);
            _allocator.AllocateNode(valueNode);
        }

        var assignNode = new AssignmentNode(identName, valueNode);
        _allocator.AllocateNode(assignNode);

        Consume(TokenType.RightParen, "Expected ')' after setf");

        return assignNode;
    }

    /// <summary>
    /// defun をパース（関数定義）
    /// (defun func (a b) (+ a b))
    /// </summary>
    private AstNode ParseDefun()
    {
        string funcName = Current.Value;
        Consume(TokenType.Identifier, "Expected function name");

        // 関数名をシンボルテーブルに登録
        _symbolTable.Define(funcName, "any", SymbolKind.Function);
        _allocator.AllocateSymbol(new Symbol(funcName, "any", SymbolKind.Function, 0));

        _symbolTable.EnterScope();

        // パラメータリスト
        Consume(TokenType.LeftParen, "Expected '(' for parameters");
        
        var parameters = new List<ParameterNode>();
        while (!Check(TokenType.RightParen) && !IsAtEnd)
        {
            string paramName = Current.Value;
            Consume(TokenType.Identifier, "Expected parameter name");

            // Lispではパラメータに型注釈がないことが多い（any型として扱う）
            var param = new ParameterNode(paramName, "any");
            parameters.Add(param);
            _allocator.AllocateNode(param);

            _symbolTable.Define(paramName, "any", SymbolKind.Parameter);
            _allocator.AllocateSymbol(new Symbol(paramName, "any", SymbolKind.Parameter, 0));
        }

        Consume(TokenType.RightParen, "Expected ')' after parameters");

        var funcNode = new FunctionNode(funcName, "any", parameters);
        _allocator.AllocateNode(funcNode);

        // 関数本体（1つのS式）
        var bodyNode = new BlockNode();
        _allocator.AllocateNode(bodyNode);

        if (Check(TokenType.LeftParen))
        {
            Advance();
            var bodyExpr = ParseForm();
            
            // 暗黙のreturn
            var returnNode = new ReturnNode(bodyExpr);
            _allocator.AllocateNode(returnNode);
            bodyNode.Statements.Add(returnNode);
        }

        funcNode.Body = bodyNode;

        Consume(TokenType.RightParen, "Expected ')' after defun");

        _symbolTable.ExitScope();

        return funcNode;
    }

    /// <summary>
    /// 二項演算をパース
    /// (+ a b)
    /// </summary>
    private AstNode ParseBinaryOp(string op)
    {
        AstNode leftNode;
        AstNode rightNode;

        // 左オペランド
        if (Check(TokenType.LeftParen))
        {
            Advance();
            leftNode = ParseForm();
        }
        else if (Check(TokenType.Number))
        {
            var token = Advance();
            leftNode = new LiteralNode(token.Value);
            _allocator.AllocateNode(leftNode);
        }
        else
        {
            string name = Current.Value;
            Consume(TokenType.Identifier, "Expected operand");
            leftNode = new IdentifierNode(name);
            _allocator.AllocateNode(leftNode);
        }

        // 右オペランド
        if (Check(TokenType.LeftParen))
        {
            Advance();
            rightNode = ParseForm();
        }
        else if (Check(TokenType.Number))
        {
            var token = Advance();
            rightNode = new LiteralNode(token.Value);
            _allocator.AllocateNode(rightNode);
        }
        else
        {
            string name = Current.Value;
            Consume(TokenType.Identifier, "Expected operand");
            rightNode = new IdentifierNode(name);
            _allocator.AllocateNode(rightNode);
        }

        var binNode = new BinaryExpressionNode(leftNode, op, rightNode);
        _allocator.AllocateNode(binNode);

        Consume(TokenType.RightParen, "Expected ')' after binary operation");

        return binNode;
    }
}

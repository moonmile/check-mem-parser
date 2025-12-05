namespace CheckMemParser;

/// <summary>
/// COBOLパーサー（後置型指定）
/// 文法:
///   program: division*
///   division: identification_division | data_division | procedure_division
///   declaration: level_number identifier 'PIC' type_pattern ['VALUE' value] '.'
///   move: 'MOVE' expression 'TO' identifier '.'
///   add: 'ADD' expression 'TO' expression 'GIVING' identifier '.'
///   perform: 'PERFORM' paragraph_name '.'
///   display: 'DISPLAY' expression+ '.'
/// 
/// COBOL は後置型で、識別子の後に PIC で型を指定
/// 01  X  PIC 9(4) VALUE 0.  → 識別子 X の後に型 PIC 9(4)
/// </summary>
public class CobolParser : ParserBase
{
    // 後置型: 識別子を先に読み、型は後から確定
    private readonly List<string> _pendingIdentifiers = new();

    public CobolParser(List<Token> tokens, SymbolTable symbolTable, MemoryAllocator allocator)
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
        // IDENTIFICATION DIVISION
        if (Check(TokenType.Identification))
        {
            SkipDivisionHeader();
            return null;
        }

        // PROGRAM-ID
        if (Match(TokenType.ProgramId))
        {
            Match(TokenType.Dot); // skip .
            if (Check(TokenType.Identifier))
            {
                Advance(); // skip program name
            }
            Match(TokenType.Dot);
            return null;
        }

        // DATA DIVISION
        if (Check(TokenType.Data))
        {
            SkipDivisionHeader();
            return null;
        }

        // WORKING-STORAGE SECTION
        if (Check(TokenType.WorkingStorage))
        {
            Advance();
            Match(TokenType.Section);
            Match(TokenType.Dot);
            return null;
        }

        // PROCEDURE DIVISION
        if (Check(TokenType.Procedure))
        {
            SkipDivisionHeader();
            return null;
        }

        // パラグラフ名（識別子 + ドット）
        if (Check(TokenType.Identifier) && PeekNext().Type == TokenType.Dot)
        {
            // パラグラフ名をスキップ
            Advance(); // identifier
            Advance(); // .
            return null;
        }

        // レベル番号で始まる場合は変数宣言
        if (Check(TokenType.LevelNumber))
        {
            return ParseDeclaration();
        }

        // MOVE 文
        if (Match(TokenType.Move))
        {
            return ParseMove();
        }

        // ADD 文
        if (Match(TokenType.Add))
        {
            return ParseAdd();
        }

        // PERFORM 文
        if (Match(TokenType.Perform))
        {
            return ParsePerform();
        }

        // DISPLAY 文
        if (Match(TokenType.Display))
        {
            return ParseDisplay();
        }

        // STOP RUN
        if (Match(TokenType.Stop))
        {
            Match(TokenType.Run);
            Match(TokenType.Dot);
            return null;
        }

        // EXIT
        if (Match(TokenType.Exit))
        {
            Match(TokenType.Dot);
            return null;
        }

        // 不明なトークンはスキップ
        if (!IsAtEnd)
        {
            Advance();
        }
        return null;
    }

    private Token PeekNext()
    {
        if (_position + 1 < _tokens.Count)
            return _tokens[_position + 1];
        return _tokens[^1];
    }

    private void SkipDivisionHeader()
    {
        // IDENTIFICATION DIVISION. や DATA DIVISION. などをスキップ
        while (!IsAtEnd && Current.Type != TokenType.Dot)
        {
            Advance();
        }
        Match(TokenType.Dot);
    }

    /// <summary>
    /// 変数宣言のパース（後置型）
    /// COBOL: 01 X PIC 9(4) VALUE 0.
    /// 識別子を先に読み、PIC の後で型が確定
    /// </summary>
    private DeclarationNode ParseDeclaration()
    {
        _pendingIdentifiers.Clear();

        // レベル番号を消費
        Advance(); // 01 など

        // 識別子を読む（型はまだ不明）
        string identifier = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier after level number");
        _pendingIdentifiers.Add(identifier);

        // 識別子を一時バッファ（後置型の特徴）
        _allocator.Allocate(16, "Pending COBOL identifier");

        // PIC キーワードを期待
        Consume(TokenType.Pic, "Expected 'PIC' after identifier");

        // 型パターン (9, X, 9(4) など) を読む
        string typeName = ParsePicType();

        // VALUE 句（オプション）
        if (Match(TokenType.Value))
        {
            // VALUE の値をスキップ
            if (Check(TokenType.Number) || Check(TokenType.Identifier))
            {
                Advance();
            }
        }

        // ピリオドで終了
        Match(TokenType.Dot);

        // 型が確定したのでシンボル登録
        _symbolTable.Define(identifier, typeName, SymbolKind.Variable);
        _allocator.AllocateSymbol(new Symbol(identifier, typeName, SymbolKind.Variable, 0));

        // バッファ解放
        _allocator.Free(16);

        var node = new DeclarationNode(typeName, new List<string> { identifier });
        _allocator.AllocateNode(node);
        return node;
    }

    /// <summary>
    /// PIC 型パターンをパース
    /// 例: 9, X, 9(4), X(10) など
    /// </summary>
    private string ParsePicType()
    {
        string typeName = "";
        
        // 型文字 (9, X など)
        if (Check(TokenType.Number) || Check(TokenType.Identifier))
        {
            typeName = Current.Value;
            Advance();
        }

        // 桁数指定 (4) など
        if (Match(TokenType.LeftParen))
        {
            if (Check(TokenType.Number))
            {
                typeName += "(" + Current.Value + ")";
                Advance();
            }
            Match(TokenType.RightParen);
        }

        return typeName;
    }

    /// <summary>
    /// MOVE 文 (代入)
    /// MOVE 10 TO X.
    /// </summary>
    private AssignmentNode ParseMove()
    {
        var expr = ParseSimpleExpression();

        Consume(TokenType.To, "Expected 'TO' after MOVE expression");

        string id = Current.Value;
        Consume(TokenType.Identifier, "Expected identifier after 'TO'");
        
        Match(TokenType.Dot);

        var node = new AssignmentNode(id, expr);
        _allocator.AllocateNode(node);
        return node;
    }

    /// <summary>
    /// ADD 文
    /// ADD X TO Y GIVING SUM.
    /// </summary>
    private AssignmentNode ParseAdd()
    {
        var left = ParseSimpleExpression();

        Consume(TokenType.To, "Expected 'TO' after ADD expression");

        var right = ParseSimpleExpression();

        Consume(TokenType.Giving, "Expected 'GIVING' after second expression");

        string resultId = Current.Value;
        Consume(TokenType.Identifier, "Expected result identifier after 'GIVING'");

        Match(TokenType.Dot);

        // ADD X TO Y GIVING SUM は SUM = X + Y と等価
        var addExpr = new BinaryExpressionNode(left, "+", right);
        _allocator.AllocateNode(addExpr);

        var node = new AssignmentNode(resultId, addExpr);
        _allocator.AllocateNode(node);
        return node;
    }

    /// <summary>
    /// PERFORM 文
    /// PERFORM FUNC-PARA.
    /// </summary>
    private AstNode ParsePerform()
    {
        string paraName = Current.Value;
        Consume(TokenType.Identifier, "Expected paragraph name after PERFORM");
        Match(TokenType.Dot);

        // PERFORM は関数呼び出しとして扱う（簡略化）
        var identNode = new IdentifierNode(paraName);
        _allocator.AllocateNode(identNode);
        return identNode;
    }

    /// <summary>
    /// DISPLAY 文
    /// DISPLAY "SUM = " SUM.
    /// </summary>
    private AstNode ParseDisplay()
    {
        var block = new BlockNode();
        _allocator.AllocateNode(block);

        // DISPLAY の引数を読む（複数可）
        while (!Check(TokenType.Dot) && !IsAtEnd)
        {
            var expr = ParseSimpleExpression();
            block.Statements.Add(expr);
        }

        Match(TokenType.Dot);

        return block;
    }

    private AstNode ParseSimpleExpression()
    {
        if (Match(TokenType.Number))
        {
            var node = new LiteralNode(Previous.Value);
            _allocator.AllocateNode(node);
            return node;
        }

        if (Match(TokenType.StringLiteral))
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

        Error("Expected expression");
        return new LiteralNode("0");
    }
}

namespace CheckMemParser;

/// <summary>
/// 字句解析器の基底クラス
/// C言語とPascal で共通の処理を提供
/// </summary>
public abstract class LexerBase
{
    protected readonly string _source;
    protected int _position;
    protected int _line;
    protected int _column;

    protected LexerBase(string source)
    {
        _source = source;
        _position = 0;
        _line = 1;
        _column = 1;
    }

    protected char Current => _position < _source.Length ? _source[_position] : '\0';
    protected char Peek(int offset = 1) => _position + offset < _source.Length ? _source[_position + offset] : '\0';
    protected bool IsAtEnd => _position >= _source.Length;

    protected void Advance()
    {
        if (Current == '\n')
        {
            _line++;
            _column = 1;
        }
        else
        {
            _column++;
        }
        _position++;
    }

    protected void SkipWhitespace()
    {
        while (!IsAtEnd && char.IsWhiteSpace(Current))
        {
            Advance();
        }
    }

    protected Token ReadNumber()
    {
        int startLine = _line;
        int startColumn = _column;
        int start = _position;

        while (!IsAtEnd && (char.IsDigit(Current) || Current == '.'))
        {
            Advance();
        }

        string value = _source.Substring(start, _position - start);
        return new Token(TokenType.Number, value, startLine, startColumn);
    }

    protected Token ReadIdentifierOrKeyword()
    {
        int startLine = _line;
        int startColumn = _column;
        int start = _position;

        while (!IsAtEnd && (char.IsLetterOrDigit(Current) || Current == '_'))
        {
            Advance();
        }

        string value = _source.Substring(start, _position - start);
        TokenType type = GetKeywordType(value);
        return new Token(type, value, startLine, startColumn);
    }

    /// <summary>
    /// キーワードの種別を返す（言語ごとにオーバーライド）
    /// </summary>
    protected abstract TokenType GetKeywordType(string value);

    /// <summary>
    /// 次のトークンを取得
    /// </summary>
    public abstract Token NextToken();

    /// <summary>
    /// すべてのトークンを取得
    /// </summary>
    public List<Token> Tokenize()
    {
        var tokens = new List<Token>();
        Token token;
        do
        {
            token = NextToken();
            tokens.Add(token);
        } while (token.Type != TokenType.Eof);
        return tokens;
    }
}

/// <summary>
/// C言語用字句解析器
/// </summary>
public class CLexer : LexerBase
{
    public CLexer(string source) : base(source) { }

    protected override TokenType GetKeywordType(string value)
    {
        return value switch
        {
            "int" => TokenType.TypeInt,
            "float" => TokenType.TypeFloat,
            "char" => TokenType.TypeChar,
            "return" => TokenType.Return,
            _ => TokenType.Identifier
        };
    }

    public override Token NextToken()
    {
        SkipWhitespace();

        if (IsAtEnd)
            return new Token(TokenType.Eof, "", _line, _column);

        int startLine = _line;
        int startColumn = _column;

        // 数値
        if (char.IsDigit(Current))
            return ReadNumber();

        // 識別子またはキーワード
        if (char.IsLetter(Current) || Current == '_')
            return ReadIdentifierOrKeyword();

        // 演算子と区切り記号
        char c = Current;
        Advance();

        return c switch
        {
            '=' => new Token(TokenType.Assign, "=", startLine, startColumn),
            '+' => new Token(TokenType.Plus, "+", startLine, startColumn),
            '-' => new Token(TokenType.Minus, "-", startLine, startColumn),
            '*' => new Token(TokenType.Multiply, "*", startLine, startColumn),
            '/' => new Token(TokenType.Divide, "/", startLine, startColumn),
            ';' => new Token(TokenType.Semicolon, ";", startLine, startColumn),
            ',' => new Token(TokenType.Comma, ",", startLine, startColumn),
            '(' => new Token(TokenType.LeftParen, "(", startLine, startColumn),
            ')' => new Token(TokenType.RightParen, ")", startLine, startColumn),
            '{' => new Token(TokenType.LeftBrace, "{", startLine, startColumn),
            '}' => new Token(TokenType.RightBrace, "}", startLine, startColumn),
            _ => new Token(TokenType.Unknown, c.ToString(), startLine, startColumn)
        };
    }
}

/// <summary>
/// Pascal用字句解析器
/// </summary>
public class PascalLexer : LexerBase
{
    public PascalLexer(string source) : base(source) { }

    protected override TokenType GetKeywordType(string value)
    {
        // Pascal はキーワードが大文字小文字を区別しないが、ここでは区別する実装
        return value switch
        {
            "var" => TokenType.Var,
            "Integer" => TokenType.TypeInt,
            "Real" => TokenType.TypeFloat,
            "Char" => TokenType.TypeChar,
            "function" => TokenType.Function,
            "begin" => TokenType.Begin,
            "end" => TokenType.End,
            "return" => TokenType.Return,
            _ => TokenType.Identifier
        };
    }

    public override Token NextToken()
    {
        SkipWhitespace();

        if (IsAtEnd)
            return new Token(TokenType.Eof, "", _line, _column);

        int startLine = _line;
        int startColumn = _column;

        // 数値
        if (char.IsDigit(Current))
            return ReadNumber();

        // 識別子またはキーワード
        if (char.IsLetter(Current) || Current == '_')
            return ReadIdentifierOrKeyword();

        // := (代入演算子)
        if (Current == ':' && Peek() == '=')
        {
            Advance();
            Advance();
            return new Token(TokenType.Assign, ":=", startLine, startColumn);
        }

        // 演算子と区切り記号
        char c = Current;
        Advance();

        return c switch
        {
            ':' => new Token(TokenType.Colon, ":", startLine, startColumn),
            '+' => new Token(TokenType.Plus, "+", startLine, startColumn),
            '-' => new Token(TokenType.Minus, "-", startLine, startColumn),
            '*' => new Token(TokenType.Multiply, "*", startLine, startColumn),
            '/' => new Token(TokenType.Divide, "/", startLine, startColumn),
            ';' => new Token(TokenType.Semicolon, ";", startLine, startColumn),
            ',' => new Token(TokenType.Comma, ",", startLine, startColumn),
            '(' => new Token(TokenType.LeftParen, "(", startLine, startColumn),
            ')' => new Token(TokenType.RightParen, ")", startLine, startColumn),
            _ => new Token(TokenType.Unknown, c.ToString(), startLine, startColumn)
        };
    }
}

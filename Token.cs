namespace CheckMemParser;

/// <summary>
/// トークン種別の列挙
/// C言語とPascal両方で使用する共通トークン + 各言語固有トークン
/// </summary>
public enum TokenType
{
    // 共通トークン
    Identifier,     // 識別子
    Number,         // 数値リテラル
    
    // 型指定子（共通概念、値は言語依存）
    TypeInt,        // int / Integer
    TypeFloat,      // float / Real
    TypeChar,       // char / Char
    
    // C言語キーワード
    Return,         // return
    
    // Pascal キーワード
    Var,            // var
    Function,       // function
    Begin,          // begin
    End,            // end
    
    // 演算子
    Assign,         // = (C) または := (Pascal)
    Colon,          // :
    Plus,           // +
    Minus,          // -
    Multiply,       // *
    Divide,         // /
    
    // 区切り記号
    Semicolon,      // ;
    Comma,          // ,
    LeftParen,      // (
    RightParen,     // )
    LeftBrace,      // {
    RightBrace,     // }
    
    // 終端
    Eof,            // ファイル終端
    Unknown         // 不明なトークン
}

/// <summary>
/// トークンを表すクラス
/// </summary>
public class Token
{
    public TokenType Type { get; }
    public string Value { get; }
    public int Line { get; }
    public int Column { get; }

    public Token(TokenType type, string value, int line, int column)
    {
        Type = type;
        Value = value;
        Line = line;
        Column = column;
    }

    public override string ToString()
    {
        return $"[{Type}] '{Value}' at {Line}:{Column}";
    }
}

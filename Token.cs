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
    
    // Fortran キーワード
    Integer,        // INTEGER (Fortran の型指定子)
    Real,           // REAL
    Character,      // CHARACTER
    EndFunction,    // END FUNCTION
    
    // COBOL キーワード
    Pic,            // PIC
    Move,           // MOVE
    To,             // TO
    Add,            // ADD
    Giving,         // GIVING
    LevelNumber,    // 01, 77 など
    Procedure,      // PROCEDURE
    Division,       // DIVISION
    Section,        // SECTION
    Using,          // USING
    Returning,      // RETURNING
    Exit,           // EXIT
    Identification, // IDENTIFICATION
    ProgramId,      // PROGRAM-ID
    Data,           // DATA
    WorkingStorage, // WORKING-STORAGE
    Value,          // VALUE
    Perform,        // PERFORM
    Display,        // DISPLAY
    Stop,           // STOP
    Run,            // RUN
    StringLiteral,  // "..." 文字列リテラル
    
    // Ada キーワード
    Is,             // is
    
    // Kotlin キーワード
    Fun,            // fun
    Val,            // val (読み取り専用)
    
    // Lisp キーワード
    Declaim,        // declaim
    Type,           // type
    Setf,           // setf
    Defun,          // defun
    Quote,          // ' (quote)
    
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
    Dot,            // .
    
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

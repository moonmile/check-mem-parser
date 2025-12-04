namespace CheckMemParser;

/// <summary>
/// ASTノードの種別
/// </summary>
public enum AstNodeType
{
    Program,
    Declaration,
    Function,
    Parameter,
    Block,
    Assignment,
    Return,
    BinaryExpression,
    Identifier,
    Literal
}

/// <summary>
/// ASTノードの基底クラス
/// メモリ計算: 基底部分 8byte + 子ノード参照 4byte × 子数
/// </summary>
public abstract class AstNode
{
    public AstNodeType NodeType { get; }
    
    protected AstNode(AstNodeType nodeType)
    {
        NodeType = nodeType;
    }

    /// <summary>
    /// このノードのメモリ使用量を計算（バイト単位）
    /// 基底: 8byte、子ノード参照: 4byte × 子数
    /// </summary>
    public abstract int CalculateMemorySize();

    /// <summary>
    /// 子ノードの数を返す
    /// </summary>
    public abstract int GetChildCount();
}

/// <summary>
/// プログラム全体を表すルートノード
/// </summary>
public class ProgramNode : AstNode
{
    public List<AstNode> Statements { get; } = new();

    public ProgramNode() : base(AstNodeType.Program) { }

    public override int CalculateMemorySize()
    {
        int size = 8 + 4 * Statements.Count; // 基底 + 子ノード参照
        foreach (var stmt in Statements)
        {
            size += stmt.CalculateMemorySize();
        }
        return size;
    }

    public override int GetChildCount() => Statements.Count;
}

/// <summary>
/// 変数宣言ノード
/// </summary>
public class DeclarationNode : AstNode
{
    public string TypeName { get; }
    public List<string> Identifiers { get; }

    public DeclarationNode(string typeName, List<string> identifiers) 
        : base(AstNodeType.Declaration)
    {
        TypeName = typeName;
        Identifiers = identifiers;
    }

    public override int CalculateMemorySize()
    {
        // 基底 8byte + 型名参照 4byte + 識別子リスト参照 4byte
        return 8 + 4 + 4;
    }

    public override int GetChildCount() => 0; // リーフノード
}

/// <summary>
/// 関数宣言ノード
/// </summary>
public class FunctionNode : AstNode
{
    public string Name { get; }
    public string ReturnType { get; }
    public List<ParameterNode> Parameters { get; }
    public BlockNode? Body { get; set; }

    public FunctionNode(string name, string returnType, List<ParameterNode> parameters)
        : base(AstNodeType.Function)
    {
        Name = name;
        ReturnType = returnType;
        Parameters = parameters;
    }

    public override int CalculateMemorySize()
    {
        int size = 8 + 4 * (Parameters.Count + (Body != null ? 1 : 0));
        foreach (var param in Parameters)
        {
            size += param.CalculateMemorySize();
        }
        if (Body != null)
        {
            size += Body.CalculateMemorySize();
        }
        return size;
    }

    public override int GetChildCount() => Parameters.Count + (Body != null ? 1 : 0);
}

/// <summary>
/// パラメータノード
/// </summary>
public class ParameterNode : AstNode
{
    public string Name { get; }
    public string TypeName { get; }

    public ParameterNode(string name, string typeName) : base(AstNodeType.Parameter)
    {
        Name = name;
        TypeName = typeName;
    }

    public override int CalculateMemorySize() => 8; // 基底のみ
    public override int GetChildCount() => 0;
}

/// <summary>
/// ブロック（複数の文）ノード
/// </summary>
public class BlockNode : AstNode
{
    public List<AstNode> Statements { get; } = new();

    public BlockNode() : base(AstNodeType.Block) { }

    public override int CalculateMemorySize()
    {
        int size = 8 + 4 * Statements.Count;
        foreach (var stmt in Statements)
        {
            size += stmt.CalculateMemorySize();
        }
        return size;
    }

    public override int GetChildCount() => Statements.Count;
}

/// <summary>
/// 代入文ノード
/// </summary>
public class AssignmentNode : AstNode
{
    public string Identifier { get; }
    public AstNode Expression { get; }

    public AssignmentNode(string identifier, AstNode expression) 
        : base(AstNodeType.Assignment)
    {
        Identifier = identifier;
        Expression = expression;
    }

    public override int CalculateMemorySize()
    {
        return 8 + 4 + Expression.CalculateMemorySize(); // 基底 + 識別子参照 + 式
    }

    public override int GetChildCount() => 1;
}

/// <summary>
/// return文ノード
/// </summary>
public class ReturnNode : AstNode
{
    public AstNode? Expression { get; }

    public ReturnNode(AstNode? expression) : base(AstNodeType.Return)
    {
        Expression = expression;
    }

    public override int CalculateMemorySize()
    {
        return 8 + (Expression?.CalculateMemorySize() ?? 0);
    }

    public override int GetChildCount() => Expression != null ? 1 : 0;
}

/// <summary>
/// 二項演算式ノード
/// </summary>
public class BinaryExpressionNode : AstNode
{
    public AstNode Left { get; }
    public string Operator { get; }
    public AstNode Right { get; }

    public BinaryExpressionNode(AstNode left, string op, AstNode right)
        : base(AstNodeType.BinaryExpression)
    {
        Left = left;
        Operator = op;
        Right = right;
    }

    public override int CalculateMemorySize()
    {
        return 8 + 4 * 2 + Left.CalculateMemorySize() + Right.CalculateMemorySize();
    }

    public override int GetChildCount() => 2;
}

/// <summary>
/// 識別子ノード
/// </summary>
public class IdentifierNode : AstNode
{
    public string Name { get; }

    public IdentifierNode(string name) : base(AstNodeType.Identifier)
    {
        Name = name;
    }

    public override int CalculateMemorySize() => 8 + 4; // 基底 + 名前参照
    public override int GetChildCount() => 0;
}

/// <summary>
/// リテラル値ノード
/// </summary>
public class LiteralNode : AstNode
{
    public string Value { get; }

    public LiteralNode(string value) : base(AstNodeType.Literal)
    {
        Value = value;
    }

    public override int CalculateMemorySize() => 8 + 4; // 基底 + 値参照
    public override int GetChildCount() => 0;
}

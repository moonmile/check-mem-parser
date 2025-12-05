# コンパイル時の使用メモリ量をチェックする

プログラム言語には、型指定を前置と後置するものがある。

例えば、C言語やJavaは前置型指定であり、変数宣言時に型を指定する。

```c
int x = 10;
```

一方、Pascal や Kotlin などは後置型指定となる。

```pascal
var x: Integer;
x := 10;
```

プログラム言語の歴史上、前置型指定が主流であったが、後置型指定も徐々に普及してきている。
前置型指定は、コンパイルするときに型の指定が前置のほうがメモリ使用量が少なかったのではないか？と仮説を立てる。
これを検証する。

C 言語以前には、Ada が後置型であるので、Pascal 以前にも後置型があってもおかしくはない

```Ada
X : Integer := 10;
```

## 登場時期

- Fortran 1957 年  前置型
- COBOL 1959 年    後置型
- Pascal 1970 年代  後置型
- C 言語 1972 年   前置型
- Ada 1980 年代    後置型
- Java 1995 年     前置型

## 仮説

a. 前置型指定のほうがコンパイル時のメモリ使用量が少ない。このため、前置型が主流であり、メモリが増えるときに後置型が発生した
b. 前置型指定は慣習であり、メモリ使用量には影響しない。C 言語前後で前置型が作られたのは偶然である

a/b を検証する。

## 検証方法

1. 前置型指定言語と後置型指定言語で、同じアルゴリズムを実装する
2. コンパイル時のメモリ使用量を測定する

比較対象は、

- 構文木のメモリ使用量
- シンボルテーブルのメモリ使用量

利用メモリは、32KB 以下とする。

## 実装

- 字句解析の実装
- 構文解析の実装
- シンボルテーブルのメモリ容量を比較
- 構文解析時の構文木のメモリ容量を比較

## 文法

以下の文法を解析できるコードを作成する。

### C 言語（前置型指定）

```C
type_specifier: "int" | "float" | "char" ;
declaration: type_specifier identifier ";" ;
```

```C
int x, y;
int sum ;

x = 10 ;
y = 20 ;
sum = x + y ;

int func(int a, int b) {
    return a + b ;
}
```

### Pascal（後置型指定）

```pascal
type_specifier: "Integer" | "Real" | "Char" ;
declaration: "var" identifier ":" type_specifier ";" ;
```

```pascal
var x, y: Integer;
var sum: Integer;
x := 10 ;
y := 20 ;
sum := x + y ;

function func(a: Integer; b: Integer): Integer;
begin
    return a + b ;
end;
```

### Fortran（前置型指定）

```fortran
type_specifier: "INTEGER" | "REAL" | "CHARACTER" ;
declaration: type_specifier identifier_list ";" ;
```

```fortran
INTEGER x, y
INTEGER sum
x = 10
y = 20
sum = x + y

INTEGER FUNCTION func(a, b)
    INTEGER a, b
    func = a + b
END FUNCTION func
```
### COBOL（後置型指定）

```cobol
type_specifier: "PIC 9" | "PIC X" ;
declaration: "01" identifier "PIC" type_specifier "." ;
```

```cobol
IDENTIFICATION DIVISION.
PROGRAM-ID. SAMPLE.

DATA DIVISION.
WORKING-STORAGE SECTION.
01 X        PIC 9(4) VALUE 0.
01 Y        PIC 9(4) VALUE 0.
01 SUM      PIC 9(4) VALUE 0.
01 A        PIC 9(4) VALUE 0.
01 B        PIC 9(4) VALUE 0.
01 RESULT   PIC 9(4) VALUE 0.

PROCEDURE DIVISION.
MAIN-PARA.
    MOVE 10 TO X.
    MOVE 20 TO Y.
    ADD X TO Y GIVING SUM.

    MOVE 5 TO A.
    MOVE 7 TO B.
    PERFORM FUNC-PARA.

    DISPLAY "SUM = " SUM.
    DISPLAY "FUNC(A,B) = " RESULT.

    STOP RUN.

FUNC-PARA.
    ADD A TO B GIVING RESULT.
    EXIT.
```

### Ada（後置型指定）

```ada
type_specifier: "Integer" | "Float" | "Character" ;
declaration: identifier ":" type_specifier ";" ;
```

```ada
X : Integer;
Y : Integer;
SUM : Integer;
X := 10;
Y := 20;
SUM := X + Y;
function Func(A : Integer; B : Integer) return Integer is
begin
    return A + B;
end Func;
``` 

### Java （前置型指定）

```java
type_specifier: "int" | "float" | "char" ;
declaration: type_specifier identifier ";" ;
```

```java
int x, y;
int sum;
x = 10;
y = 20;
sum = x + y;
int func(int a, int b) {
    return a + b;
}
```

### Kotlin（後置型指定）

```kotlin
type_specifier: "Int" | "Float" | "Char" ;
declaration: "var" identifier ":" type_specifier ;
```

```kotlin
var x: Int
var y: Int
var sum: Int
x = 10
y = 20
sum = x + y
fun func(a: Int, b: Int): Int {
    return a + b
}
```

### Lisp（前置型指定）

```lisp
type_specifier: 'int | 'float | 'char ;
declaration: (declaim (type type_specifier identifier)) ;
```

```lisp
(declaim (type 'int x))
(declaim (type 'int y))
(declaim (type 'int sum))
(setf x 10)
(setf y 20)
(setf sum (+ x y))
(defun func (a b)
  (+ a b))
```





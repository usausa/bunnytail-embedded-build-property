namespace BunnyTail.EmbeddedBuildProperty.Tests;

using Microsoft.CodeAnalysis;

public class BuildPropertyGeneratorTests
{
    //-----------------------------------------------------------------------
    // Basic
    //-----------------------------------------------------------------------

    [Fact]
    public void BasicValuesGenerateConstants()
    {
        var generated = GeneratorTestHelper.GetGeneratedSource("Value1=string:abc,Value2=int:123");

        Assert.Contains("Value1", generated, StringComparison.Ordinal);
        Assert.Contains("\"abc\"", generated, StringComparison.Ordinal);
        Assert.Contains("Value2", generated, StringComparison.Ordinal);
        Assert.Contains("123", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void BasicValuesProduceNoCompilationError()
    {
        var diagnostics = GeneratorTestHelper.GetDiagnosticsAll("Value1=string:abc,Value2=int:123");

        Assert.DoesNotContain(diagnostics, static x => x.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void ClassNameOptionIsHonored()
    {
        var generated = GeneratorTestHelper.GetGeneratedSource("Value1=string:abc", className: "MySettings");

        Assert.Contains("MySettings", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void RootNamespaceOptionIsHonored()
    {
        var generated = GeneratorTestHelper.GetGeneratedSource("Value1=string:abc", rootNamespace: "My.App");

        Assert.Contains("namespace My.App", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void GeneratedClassIsInternalByDefault()
    {
        var result = GeneratorTestHelper.Run("Value1=string:abc", "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal(Accessibility.Internal, result.OutputCompilation.GetTypeByMetadataName("EmbeddedProperty")!.DeclaredAccessibility);
    }

    [Fact]
    public void GeneratedClassFollowsUserAccessibility()
    {
        var result = GeneratorTestHelper.Run("Value1=string:abc", "public static partial class EmbeddedProperty { }");

        Assert.Empty(result.Problems);
        Assert.Equal(Accessibility.Public, result.OutputCompilation.GetTypeByMetadataName("EmbeddedProperty")!.DeclaredAccessibility);
    }

    [Theory]
    [InlineData(null, "EmbeddedProperty")]
    [InlineData("My.App", "My.App.EmbeddedProperty")]
    public void GeneratedCodeCompilesWithCSharp7(string? rootNamespace, string typeName)
    {
        const string values =
            "String=string:a\u2028b,Bool=bool:true,Char=char:',Byte=byte:1,SByte=sbyte:-1,Int16=short:-1,UInt16=ushort:1," +
            "Int32=int:-1,UInt32=uint:1,Int64=long:-1,UInt64=ulong:1,Single=float:1.5,Double=double:1.5,Decimal=decimal:1.5";

        var result = GeneratorTestHelper.RunWithCSharp7(values, rootNamespace);

        Assert.Empty(result.Problems);
        Assert.Equal(14, result.OutputCompilation.GetTypeByMetadataName(typeName)!.GetMembers().OfType<IFieldSymbol>().Count());
    }

    [Theory]
    [InlineData("My.event.App", null, "My.event.App.EmbeddedProperty")]
    [InlineData(null, "class", "class")]
    [InlineData(null, "record", "record")]
    public void KeywordCanBeUsedAsNamespaceOrClassName(string? rootNamespace, string? className, string typeName)
    {
        var result = GeneratorTestHelper.Run("Value1=string:abc", "// no user code", className, rootNamespace);

        Assert.Empty(result.Problems);
        Assert.NotNull(result.OutputCompilation.GetTypeByMetadataName(typeName));
    }

    [Theory]
    [InlineData("class")]
    [InlineData("string")]
    public void KeywordCanBeUsedAsConstName(string name)
    {
        var result = GeneratorTestHelper.Run(name + "=string:abc", "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal("abc", GeneratorTestHelper.GetConstValue(result, name));
    }

    [Fact]
    public void ValidDefinitionEmitsNoDiagnostic()
    {
        var diagnostics = GeneratorTestHelper.GetDiagnostics("Value1=string:abc,Value2=int:123,Value3=bool:true");

        Assert.Empty(diagnostics);
    }

    //-----------------------------------------------------------------------
    // Diagnostics
    //-----------------------------------------------------------------------

    [Fact]
    public void EmptyStringValueIsAllowed()
    {
        var diagnostics = GeneratorTestHelper.GetDiagnostics("Value1=string:");

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("1Invalid.Namespace", null, "BTBP0001")]
    [InlineData(null, "1Invalid", "BTBP0002")]
    public void InvalidNamespaceOrClassNameGeneratesNothing(string? rootNamespace, string? className, string id)
    {
        var result = GeneratorTestHelper.Run("Value1=string:abc", "// no user code", className, rootNamespace);

        Assert.Equal(id, Assert.Single(result.Problems).Id);
        Assert.Empty(result.GeneratedSources);
    }

    [Fact]
    public void MistakeInNextLineIsReported()
    {
        var result = GeneratorTestHelper.Run("\r\n  Out=string:C:\\work\\,\r\n  Flavor string:Dev,\r\n  Last=string:z\r\n", "// no user code");

        Assert.Equal("BTBP0102", Assert.Single(result.Problems).Id);
        Assert.Equal("C:\\work\\", GeneratorTestHelper.GetConstValue(result, "Out"));
        Assert.Equal("z", GeneratorTestHelper.GetConstValue(result, "Last"));
    }

    [Fact]
    public void UnsupportedTypeInNextEntryIsReported()
    {
        var result = GeneratorTestHelper.Run("Out=string:C:\\work\\,Day=DateTime:x,Last=string:z", "// no user code");

        Assert.Equal("BTBP0105", Assert.Single(result.Problems).Id);
        Assert.Equal("C:\\work\\", GeneratorTestHelper.GetConstValue(result, "Out"));
        Assert.Equal("z", GeneratorTestHelper.GetConstValue(result, "Last"));
    }

    [Fact]
    public void CompilationIsNotUsed()
    {
        var result = GeneratorTestHelper.RunWithTracking("Value1=int:1,Value2=int:x");
        var steps = Assert.Single(result.DriverResult.Results).TrackedSteps;

        Assert.Single(result.GeneratorDiagnostics, static x => x.Id == "BTBP0107");
        Assert.Contains(WellKnownGeneratorInputs.AnalyzerConfigOptions, steps.Keys);
        Assert.DoesNotContain(WellKnownGeneratorInputs.Compilation, steps.Keys);
    }

    //-----------------------------------------------------------------------
    // Separator
    //-----------------------------------------------------------------------

    [Theory]
    [InlineData("Out=string:C:\\work\\,Flavor=string:Dev")]
    [InlineData("Out=string:C:\\work\\, Flavor = string : Dev")]
    [InlineData("\r\n  Out=string:C:\\work\\,\r\n  Flavor=string:Dev\r\n")]
    [InlineData("\n  Out=string:C:\\work\\, \t\u3000\n  Flavor=string:Dev\n")]
    [InlineData("\n  Flavor=string:Dev,\n  Out=string:C:\\work\\,\n")]
    public void ValueEndingWithBackslashDoesNotJoinNextEntry(string values)
    {
        var result = GeneratorTestHelper.Run(values, "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal("C:\\work\\", GeneratorTestHelper.GetConstValue(result, "Out"));
        Assert.Equal("Dev", GeneratorTestHelper.GetConstValue(result, "Flavor"));
    }

    [Theory]
    [InlineData("Company=string:Foo, Inc.,Flavor=string:Dev")]
    [InlineData("Flavor=string:Dev,Company=string:Foo, Inc.")]
    [InlineData("\r\n  Company=string:Foo, Inc.,\r\n  Flavor=string:Dev\r\n")]
    [InlineData("\r\n  Flavor=string:Dev,\r\n  Company=string:Foo, Inc.\r\n")]
    public void CommaInValueIsKept(string values)
    {
        var result = GeneratorTestHelper.Run(values, "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal("Foo, Inc.", GeneratorTestHelper.GetConstValue(result, "Company"));
        Assert.Equal("Dev", GeneratorTestHelper.GetConstValue(result, "Flavor"));
    }

    [Theory]
    [InlineData("a,b")]
    [InlineData("a,b=c")]
    [InlineData("a,b=:c")]
    [InlineData("a,b=c,d:e")]
    [InlineData("a,=b:c")]
    [InlineData("a\\,b")]
    [InlineData("Dec 23, 10:30:00")]
    public void CommaNotFollowedByEntryIsKept(string value)
    {
        var result = GeneratorTestHelper.Run("Value=string:" + value + ",Last=string:z", "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal(value, GeneratorTestHelper.GetConstValue(result, "Value"));
        Assert.Equal("z", GeneratorTestHelper.GetConstValue(result, "Last"));
    }

    [Theory]
    [InlineData("Comma=char:,,Flavor=string:Dev")]
    [InlineData("\r\n  Comma=char:,,\r\n  Flavor=string:Dev\r\n")]
    [InlineData("\r\n  Flavor=string:Dev,\r\n  Comma=char:,,\r\n")]
    public void CommaBeforeSeparatorIsKept(string values)
    {
        var result = GeneratorTestHelper.Run(values, "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal(',', GeneratorTestHelper.GetConstValue(result, "Comma"));
        Assert.Equal("Dev", GeneratorTestHelper.GetConstValue(result, "Flavor"));
    }

    [Theory]
    [InlineData("\r\n  Text=string:one\r\n    two,\r\n  Flavor=string:Dev\r\n", "onetwo")]
    [InlineData("\n  Text=string:one\n    two,\n  Flavor=string:Dev\n", "onetwo")]
    [InlineData("Text=string:one, two\r\n  three=four:five,Flavor=string:Dev", "one, twothree=four:five")]
    [InlineData("Text=string:one\n  =int:two,\n  Flavor=string:Dev", "one=int:two")]
    [InlineData("Text=string:one\n  two=int,\n  Flavor=string:Dev", "onetwo=int")]
    [InlineData("Text=string:one\n  two,int:three,\n  Flavor=string:Dev", "onetwo,int:three")]
    public void LineBreakInValueIsRemoved(string values, string expected)
    {
        var result = GeneratorTestHelper.Run(values, "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal(expected, GeneratorTestHelper.GetConstValue(result, "Text"));
        Assert.Equal("Dev", GeneratorTestHelper.GetConstValue(result, "Flavor"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\r\n  ")]
    public void BlankValuesGenerateNothing(string? values)
    {
        var result = GeneratorTestHelper.Run(values, "// no user code");

        Assert.Empty(result.Problems);
        Assert.Empty(result.GeneratedSources);
    }

    //-----------------------------------------------------------------------
    // Values
    //-----------------------------------------------------------------------

    [Theory]
    [InlineData("a#b;c%25d")]
    [InlineData("say \"hi\"")]
    [InlineData("it's")]
    [InlineData("C:\\dir\\file")]
    [InlineData("\\\\server\\share\\")]
    [InlineData("a\u2028b\u0085c")]
    public void StringValueIsKept(string value)
    {
        var result = GeneratorTestHelper.Run("Value=string:" + value, "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal(value, GeneratorTestHelper.GetConstValue(result, "Value"));
    }

    [Theory]
    [InlineData('a')]
    [InlineData('\'')]
    [InlineData('"')]
    [InlineData('\\')]
    [InlineData('あ')]
    public void CharValueIsKept(char value)
    {
        var result = GeneratorTestHelper.Run("Value=char:" + value, "// no user code");

        Assert.Empty(result.Problems);
        Assert.Equal(value, GeneratorTestHelper.GetConstValue(result, "Value"));
    }

    [Theory]
    [InlineData("Value=sbyte:-128", "-128")]
    [InlineData("Value=short:-32768", "-32768")]
    [InlineData("Value=int:-2147483648", "-2147483648")]
    [InlineData("Value=long:-9223372036854775808", "-9223372036854775808L")]
    [InlineData("Value=long:1", "1L")]
    [InlineData("Value=uint:0", "0u")]
    [InlineData("Value=uint:4294967295", "4294967295u")]
    [InlineData("Value=ulong:0", "0UL")]
    [InlineData("Value=ulong:18446744073709551615", "18446744073709551615UL")]
    [InlineData("Value=float:5.", "5f")]
    [InlineData("Value=double:5.", "5d")]
    [InlineData("Value=double:1e3", "1000d")]
    [InlineData("Value=decimal:0.10", "0.10m")]
    public void NumberIsWrittenAsLiteral(string values, string literal)
    {
        var generated = GeneratorTestHelper.GetGeneratedSource(values);

        Assert.Empty(GeneratorTestHelper.GetProblemIds(values));
        Assert.Contains("Value = " + literal + ";", generated, StringComparison.Ordinal);
    }
}

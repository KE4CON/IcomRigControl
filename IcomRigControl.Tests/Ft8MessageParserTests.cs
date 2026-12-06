using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class Ft8MessageParserTests
{
    [Fact]
    public void Cq_Simple_ExtractsCallerAndGrid()
    {
        var d = Ft8MessageParser.Parse("CQ K1ABC FN42");
        Assert.True(d.IsCq);
        Assert.Equal("K1ABC", d.Call);
        Assert.Equal("FN42", d.Grid);
    }

    [Fact]
    public void Cq_Directed_SkipsQualifier()
    {
        var d = Ft8MessageParser.Parse("CQ DX K1ABC FN42");
        Assert.True(d.IsCq);
        Assert.Equal("K1ABC", d.Call);
        Assert.Equal("FN42", d.Grid);
    }

    [Fact]
    public void Cq_Pota_SkipsActivityWordAndKeepsCompoundCall()
    {
        var d = Ft8MessageParser.Parse("CQ POTA K1ABC/P FN42");
        Assert.True(d.IsCq);
        Assert.Equal("K1ABC/P", d.Call);
        Assert.Equal("FN42", d.Grid);
    }

    [Fact]
    public void Reply_WithReport_ReportsSenderAndReport()
    {
        var d = Ft8MessageParser.Parse("K1ABC W9XYZ -11");
        Assert.False(d.IsCq);
        Assert.Equal("W9XYZ", d.Call);   // sender is the 2nd call
        Assert.Equal("-11", d.Report);
        Assert.Null(d.Grid);
    }

    [Fact]
    public void Reply_WithRReport_ReadsReport()
    {
        var d = Ft8MessageParser.Parse("K1ABC W9XYZ R-09");
        Assert.Equal("W9XYZ", d.Call);
        Assert.Equal("R-09", d.Report);
    }

    [Fact]
    public void Reply_WithGrid_ReadsGridNotReport()
    {
        var d = Ft8MessageParser.Parse("K1ABC W9XYZ EN37");
        Assert.False(d.IsCq);
        Assert.Equal("W9XYZ", d.Call);
        Assert.Equal("EN37", d.Grid);
        Assert.Null(d.Report);
    }

    [Fact]
    public void Qrz_IsTreatedAsCq()
    {
        var d = Ft8MessageParser.Parse("QRZ K1ABC FN42");
        Assert.True(d.IsCq);
        Assert.Equal("K1ABC", d.Call);
    }

    [Fact]
    public void BareAcknowledgement_HasNoCall()
    {
        var d = Ft8MessageParser.Parse("K1ABC W9XYZ 73");
        Assert.False(d.IsCq);
        Assert.Equal("W9XYZ", d.Call);
    }

    [Fact]
    public void Empty_IsSafe()
    {
        var d = Ft8MessageParser.Parse("");
        Assert.False(d.IsCq);
        Assert.Null(d.Call);
        Assert.Null(d.Grid);
    }
}

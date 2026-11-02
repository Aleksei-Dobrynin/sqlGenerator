using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

public class ParserSqlTypeTests
{
    [Fact]
    public void Parse_FillsNormalizedSqlType()
    {
        var tables = SqlParser.ParsePostgresCreateTableScript(@"
CREATE TABLE demo.t (
    id SERIAL PRIMARY KEY,
    d DATE NOT NULL,
    v VARCHAR(255),
    ts TIMESTAMPTZ NOT NULL,
    n NUMERIC(10,2)
);");
        var cols = tables.Single().Columns.ToDictionary(c => c.Name, c => c.SqlType);
        Assert.Equal("serial", cols["id"]);
        Assert.Equal("date", cols["d"]);
        Assert.Equal("varchar", cols["v"]);
        Assert.Equal("timestamptz", cols["ts"]);
        Assert.Equal("numeric", cols["n"]);
    }
}

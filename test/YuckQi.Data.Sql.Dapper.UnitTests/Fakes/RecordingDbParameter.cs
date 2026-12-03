using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Fakes;

public sealed class RecordingDbParameter : DbParameter
{
    public override DbType DbType { get; set; } = DbType.Object;

    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

    public override Boolean IsNullable { get; set; }

    [AllowNull]
    public override String ParameterName { get; set; } = String.Empty;

    public override Int32 Size { get; set; }

    [AllowNull]
    public override String SourceColumn { get; set; } = String.Empty;

    public override Boolean SourceColumnNullMapping { get; set; }

    public override Object? Value { get; set; }

    public override void ResetDbType()
    {
        DbType = DbType.Object;
    }
}

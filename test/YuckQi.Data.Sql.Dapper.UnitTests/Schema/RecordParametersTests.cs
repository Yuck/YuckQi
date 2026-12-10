using System.Data;
using Dapper;
using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Fakes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Schema;

[NonParallelizable]
public class RecordParametersTests
{
    private static readonly IReadOnlyDictionary<Type, DbType> DateTimeMap = new Dictionary<Type, DbType>
    {
        { typeof(DateOnly), DbType.Date },
        { typeof(Guid), DbType.Guid },
        { typeof(TimeOnly), DbType.Time }
    };

    [Test]
    public void ForInsert_DeclaresEveryInsertableProperty()
    {
        var parameters = CreateParameters<OrderRecord>().ForInsert(CreateRecord());

        Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "Id", "Name", "DueOn", "ShippedOn", "CutoffAt", "AccessRoleIds", "CreationMoment", "RevisionMoment", "SearchText" }));
    }

    [Test]
    public void ForInsert_PassesCollectionValueUnchanged()
    {
        var record = CreateRecord();
        var parameters = CreateParameters<OrderRecord>().ForInsert(record);

        Assert.That(parameters.Get<IReadOnlyList<Guid>>("AccessRoleIds"), Is.SameAs(record.AccessRoleIds));
    }

    [Test]
    public void ForInsert_WithDbTypeMap_BindsDateOnlyAsDateTimeAtMidnight()
    {
        var bound = Bind(CreateParameters<OrderRecord>(DateTimeMap).ForInsert(CreateRecord()));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Parameter("DueOn").DbType, Is.EqualTo(DbType.Date));
            Assert.That(bound.ValueOf("DueOn"), Is.EqualTo(new DateTime(2026, 3, 14)));
        });
    }

    [Test]
    public void ForInsert_WithDbTypeMap_BindsTimeOnlyAsTimeSpan()
    {
        var bound = Bind(CreateParameters<OrderRecord>(DateTimeMap).ForInsert(CreateRecord()));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Parameter("CutoffAt").DbType, Is.EqualTo(DbType.Time));
            Assert.That(bound.ValueOf("CutoffAt"), Is.EqualTo(new TimeSpan(16, 45, 0)));
        });
    }

    [Test]
    public void ForInsert_WithDbTypeMap_BindsNullDateOnlyWithItsDbType()
    {
        var record = CreateRecord() with { ShippedOn = null };
        var bound = Bind(CreateParameters<OrderRecord>(DateTimeMap).ForInsert(record));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Parameter("ShippedOn").DbType, Is.EqualTo(DbType.Date));
            Assert.That(bound.ValueOf("ShippedOn"), Is.EqualTo(DBNull.Value));
        });
    }

    [Test]
    public void ForInsert_WithDbTypeMap_LeavesOtherValuesToDapper()
    {
        var bound = Bind(CreateParameters<OrderRecord>(DateTimeMap).ForInsert(CreateRecord()));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Parameter("Name").DbType, Is.EqualTo(DbType.String));
            Assert.That(bound.ValueOf("CreationMoment"), Is.EqualTo(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)));
        });
    }

    [Test]
    public void ForInsert_WithConvertingDbTypeMap_ConvertsGuidAndBooleanColumns()
    {
        var map = new Dictionary<Type, DbType> { { typeof(Boolean), DbType.Int16 }, { typeof(Guid), DbType.Binary } };
        var bound = Bind(CreateParameters<FlagRecord>(map).ForInsert(new FlagRecord { Id = 1, Active = true, ExternalId = OrderMapping.OrderId }));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Parameter("Active").DbType, Is.EqualTo(DbType.Int16));
            Assert.That(bound.ValueOf("Active"), Is.EqualTo((Int16) 1));
            Assert.That(bound.Parameter("ExternalId").DbType, Is.EqualTo(DbType.Binary));
            Assert.That(bound.ValueOf("ExternalId"), Is.EqualTo(OrderMapping.OrderId.ToByteArray()));
        });
    }

    [Test]
    public void ForInsert_WithNonConvertingDbTypeMap_LeavesColumnValueToDapperAndBindsKeyLikeFilterValue()
    {
        var map = new Dictionary<Type, DbType> { { typeof(Guid), DbType.String }, { typeof(Int32), DbType.Int64 } };
        var bound = Bind(CreateParameters<FlagRecord>(map).ForInsert(new FlagRecord { Id = 1, Active = true, ExternalId = OrderMapping.OrderId }));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Parameter("ExternalId").DbType, Is.EqualTo(DbType.Guid));
            Assert.That(bound.ValueOf("ExternalId"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(bound.Parameter("Id").DbType, Is.EqualTo(DbType.Int64));
        });
    }

    [Test]
    public void ForInsert_WithRegisteredTypeHandler_StillConvertsDateOnly()
    {
        try
        {
            SqlMapper.AddTypeHandler(new DateOnlyAsStringHandler());

            var bound = Bind(CreateParameters<OrderRecord>(DateTimeMap).ForInsert(CreateRecord()));

            Assert.Multiple(() =>
            {
                Assert.That(bound.Parameter("DueOn").DbType, Is.EqualTo(DbType.Date));
                Assert.That(bound.ValueOf("DueOn"), Is.EqualTo(new DateTime(2026, 3, 14)));
            });
        }
        finally
        {
            SqlMapper.ResetTypeHandlers();
        }
    }

    [Test]
    public void ForInsert_WithRegisteredTypeHandler_StillConvertsGuid()
    {
        try
        {
            SqlMapper.AddTypeHandler(new GuidAsStringHandler());

            var map = new Dictionary<Type, DbType> { { typeof(Guid), DbType.Binary } };
            var bound = Bind(CreateParameters<FlagRecord>(map).ForInsert(new FlagRecord { Id = 1, Active = true, ExternalId = OrderMapping.OrderId }));

            Assert.Multiple(() =>
            {
                Assert.That(bound.Parameter("ExternalId").DbType, Is.EqualTo(DbType.Binary));
                Assert.That(bound.ValueOf("ExternalId"), Is.EqualTo(OrderMapping.OrderId.ToByteArray()));
            });
        }
        finally
        {
            SqlMapper.ResetTypeHandlers();
        }
    }

    [Test]
    public void ForInsert_WithNullRecord_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CreateParameters<OrderRecord?>().ForInsert(null));
    }

    [Test]
    public void ForUpdate_DeclaresUpdatablePropertiesThenKey()
    {
        var parameters = CreateParameters<OrderRecord>().ForUpdate(CreateRecord());

        Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "Name", "DueOn", "ShippedOn", "CutoffAt", "AccessRoleIds", "RevisionMoment", "ArchivedAt", "SearchText", "Id" }));
    }

    [Test]
    public void ForUpdate_BindsKeyFromRecord()
    {
        var parameters = CreateParameters<OrderRecord>().ForUpdate(CreateRecord());

        Assert.That(parameters.Get<Guid>("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    [Test]
    public void ForKeyOf_DeclaresOnlyKey()
    {
        var parameters = CreateParameters<OrderRecord>().ForKeyOf(CreateRecord());

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "Id" }));
            Assert.That(parameters.Get<Guid>("Id"), Is.EqualTo(OrderMapping.OrderId));
        });
    }

    [Test]
    public void ForKeyOf_WithCompositeKey_DeclaresEveryKeyProperty()
    {
        var record = new CompositeKeyRecord { OrderId = OrderMapping.OrderId, Line = 3, Quantity = 9 };
        var parameters = CreateParameters<CompositeKeyRecord>().ForKeyOf(record);

        Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "OrderId", "Line" }));
    }

    [Test]
    public void ForKey_WithScalar_BindsItUnchanged()
    {
        var parameters = CreateParameters<OrderRecord>().ForKey(OrderMapping.OrderId);

        Assert.That(parameters.Get<Guid>("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    [Test]
    public void ForKey_WithValueObject_UnwrapsItsSingleProperty()
    {
        var parameters = CreateParameters<OrderRecord>().ForKey(new OrderKey(OrderMapping.OrderId));

        Assert.That(parameters.Get<Guid>("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    [Test]
    public void ForKey_WithNestedValueObject_UnwrapsEachLevel()
    {
        var parameters = CreateParameters<OrderRecord>().ForKey(new TenantOrderKey(new OrderKey(OrderMapping.OrderId)));

        Assert.That(parameters.Get<Guid>("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    [Test]
    public void ForKey_WithSeveralPropertiesIncludingValue_UnwrapsValue()
    {
        var parameters = CreateParameters<OrderRecord>().ForKey(new DescribedKey(OrderMapping.OrderId, "spring"));

        Assert.That(parameters.Get<Guid>("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    [Test]
    public void ForKey_WithDifferentScalarType_BindsItUnchanged()
    {
        var parameters = CreateParameters<WideKeyRecord>().ForKey(5);

        Assert.That(parameters.Get<Object>("Id"), Is.EqualTo(5));
    }

    [Test]
    public void ForKey_WithRegisteredTypeHandler_BindsValueObjectUnchanged()
    {
        try
        {
            SqlMapper.AddTypeHandler(new OrderKeyHandler());

            var key = new OrderKey(OrderMapping.OrderId);
            var parameters = CreateParameters<OrderRecord>().ForKey(key);

            Assert.That(parameters.Get<Object>("Id"), Is.EqualTo(key));
        }
        finally
        {
            SqlMapper.ResetTypeHandlers();
        }
    }

    [Test]
    public void GetGeneratedKeyProperty_WithRegisteredTypeHandler_IsStillGenerated()
    {
        try
        {
            SqlMapper.AddTypeHandler(new LedgerKeyHandler());

            Assert.That(RecordSchema<LedgerRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
        }
        finally
        {
            SqlMapper.ResetTypeHandlers();
        }
    }

    [Test]
    public void ForKey_WithUnwrappableIdentifier_ThrowsDescriptiveInvalidOperationException()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CreateParameters<OrderRecord>().ForKey(new AmbiguousKey(OrderMapping.OrderId, 2)));

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Does.Contain(nameof(AmbiguousKey)));
            Assert.That(exception?.Message, Does.Contain(nameof(OrderRecord)));
            Assert.That(exception?.Message, Does.Contain("identifier converter"));
        });
    }

    [Test]
    public void ForKey_WithDbTypeMap_ConvertsKeyLikeAFilterValue()
    {
        var map = new Dictionary<Type, DbType> { { typeof(Guid), DbType.Binary } };
        var bound = Bind(CreateParameters<OrderRecord>(map).ForKey(new OrderKey(OrderMapping.OrderId)));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Parameter("Id").DbType, Is.EqualTo(DbType.Binary));
            Assert.That(bound.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId.ToByteArray()));
        });
    }

    [Test]
    public void ForKey_WithCompositeKeyAndAnonymousObject_BindsByPropertyName()
    {
        var parameters = CreateParameters<CompositeKeyRecord>().ForKey(new { line = 3, OrderId = new OrderKey(OrderMapping.OrderId) });

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "OrderId", "Line" }));
            Assert.That(parameters.Get<Guid>("OrderId"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(parameters.Get<Int32>("Line"), Is.EqualTo(3));
        });
    }

    [Test]
    public void ForKey_WithCompositeKeyAndValueObject_BindsByPropertyName()
    {
        var parameters = CreateParameters<CompositeKeyRecord>().ForKey(new OrderLineKey(OrderMapping.OrderId, 4));

        Assert.Multiple(() =>
        {
            Assert.That(parameters.Get<Guid>("OrderId"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(parameters.Get<Int32>("Line"), Is.EqualTo(4));
        });
    }

    [Test]
    public void ForKey_WithCompositeKeyAndMissingProperty_ThrowsInvalidOperationException()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CreateParameters<CompositeKeyRecord>().ForKey(new { OrderId = OrderMapping.OrderId }));

        Assert.That(exception?.Message, Does.Contain("Line"));
    }

    [Test]
    public void ForKey_WithCompositeKeyAndNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CreateParameters<CompositeKeyRecord>().ForKey(null));
    }

    [Test]
    public void ForKey_WithoutKeyProperty_ThrowsInvalidOperationException()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CreateParameters<KeylessRecord>().ForKey(1));

        Assert.That(exception?.Message, Does.Contain("has no key property"));
    }

    [Test]
    public void ForInsert_WithEntityAsRecordAndValueObjectIdentifier_BindsUnwrappedKey()
    {
        var bound = Bind(CreateParameters<TaggedEntity>().ForInsert(new TaggedEntity { Identifier = new OrderKey(OrderMapping.OrderId), Name = "Tag" }));

        Assert.Multiple(() =>
        {
            Assert.That(bound.ParameterNames, Is.EquivalentTo(new[] { "Name", "Identifier" }));
            Assert.That(bound.ValueOf("Identifier"), Is.EqualTo(OrderMapping.OrderId));
        });
    }

    [Test]
    public void ForKeyOf_WithEntityAsRecordAndValueObjectIdentifier_BindsUnwrappedKey()
    {
        var bound = Bind(CreateParameters<TaggedEntity>().ForKeyOf(new TaggedEntity { Identifier = new OrderKey(OrderMapping.OrderId), Name = "Tag" }));

        Assert.Multiple(() =>
        {
            Assert.That(bound.ParameterNames, Is.EqualTo(new[] { "Identifier" }));
            Assert.That(bound.ValueOf("Identifier"), Is.EqualTo(OrderMapping.OrderId));
        });
    }

    [Test]
    public void ForUpdate_WithEntityAsRecordAndValueObjectIdentifier_BindsUnwrappedKey()
    {
        var bound = Bind(CreateParameters<TaggedEntity>().ForUpdate(new TaggedEntity { Identifier = new OrderKey(OrderMapping.OrderId), Name = "Tag" }));

        Assert.Multiple(() =>
        {
            Assert.That(bound.ParameterNames, Is.EqualTo(new[] { "Name", "Identifier" }));
            Assert.That(bound.ValueOf("Identifier"), Is.EqualTo(OrderMapping.OrderId));
        });
    }

    private static RecordParameters<TRecord> CreateParameters<TRecord>(IReadOnlyDictionary<Type, DbType>? map = null)
    {
        return new RecordParameters<TRecord>(RecordSchema<TRecord>.Default, map is null ? null : new DbTypeMap(map));
    }

    private static OrderRecord CreateRecord()
    {
        return OrderMapping.ToRecord(OrderMapping.CreateOrder());
    }

    private static RecordedCommand Bind(DynamicParameters parameters)
    {
        var connection = new RecordingDbConnection();

        connection.Execute("command", parameters);

        return connection.Commands.Single();
    }

    public readonly record struct TenantOrderKey(OrderKey Key);

    public record TaggedEntity : DomainEntityBase<OrderKey>
    {
        public String Name { get; set; } = String.Empty;
    }

    public readonly record struct OrderLineKey(Guid OrderId, Int32 Line);

    public sealed record DescribedKey(Guid Value, String Description);

    public sealed record AmbiguousKey(Guid OrderId, Int32 Revision);

    public class FlagRecord
    {
        [Required]
        public Int32 Id { get; set; }

        public Boolean Active { get; set; }

        public Guid ExternalId { get; set; }
    }

    public class WideKeyRecord
    {
        public Int64 Id { get; set; }
    }

    public class KeylessRecord
    {
        public String Name { get; set; } = String.Empty;
    }

    public class CompositeKeyRecord
    {
        [Key]
        public Guid OrderId { get; set; }

        [Key]
        public Int32 Line { get; set; }

        public Int32 Quantity { get; set; }
    }

    private sealed class GuidAsStringHandler : SqlMapper.TypeHandler<Guid>
    {
        public override Guid Parse(Object value)
        {
            return Guid.Parse((String) value);
        }

        public override void SetValue(IDbDataParameter parameter, Guid value)
        {
            parameter.Value = value.ToString();
        }
    }

    private sealed class DateOnlyAsStringHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(Object value)
        {
            return DateOnly.Parse((String) value);
        }

        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.Value = value.ToString("yyyy-MM-dd");
        }
    }

    private sealed class OrderKeyHandler : SqlMapper.TypeHandler<OrderKey>
    {
        public override OrderKey Parse(Object value)
        {
            return new OrderKey((Guid) value);
        }

        public override void SetValue(IDbDataParameter parameter, OrderKey value)
        {
            parameter.Value = value.Value;
        }
    }

    [Test]
    public void ForKey_WithIdentifierExposingHasValue_BindsItsOtherProperty()
    {
        var parameters = CreateParameters<NumberedRecord>().ForKey(new NumberedRecordKey(7));

        Assert.That(parameters.Get<Int32>("Id"), Is.EqualTo(7));
    }

    [Test]
    public void ForUpdate_WithDbTypeMap_BindsUnsignedValuesAsWiderSignedTypes()
    {
        var map = new Dictionary<Type, DbType> { { typeof(SByte), DbType.Int16 }, { typeof(UInt16), DbType.Int32 }, { typeof(UInt32), DbType.Int64 }, { typeof(UInt64), DbType.Decimal } };
        var record = new UnsignedRecord { Id = UInt32.MaxValue, Level = -1, Rank = UInt16.MaxValue, Total = UInt64.MaxValue };
        var bound = Bind(CreateParameters<UnsignedRecord>(map).ForUpdate(record));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bound.Parameter("Id").DbType, Is.EqualTo(DbType.Int64));
            Assert.That(bound.ValueOf("Id"), Is.TypeOf<Int64>().And.EqualTo(4294967295L));
            Assert.That(bound.Parameter("Level").DbType, Is.EqualTo(DbType.Int16));
            Assert.That(bound.ValueOf("Level"), Is.TypeOf<Int16>().And.EqualTo((Int16) (-1)));
            Assert.That(bound.Parameter("Rank").DbType, Is.EqualTo(DbType.Int32));
            Assert.That(bound.ValueOf("Rank"), Is.TypeOf<Int32>().And.EqualTo(65535));
            Assert.That(bound.Parameter("Total").DbType, Is.EqualTo(DbType.Decimal));
            Assert.That(bound.ValueOf("Total"), Is.TypeOf<Decimal>().And.EqualTo(18446744073709551615M));
        }
    }

    [Test]
    public void ForUpdate_WithUInt64MappedToInt64_ThrowsWhenValueDoesNotFit()
    {
        var map = new Dictionary<Type, DbType> { { typeof(UInt64), DbType.Int64 } };
        var parameters = CreateParameters<UnsignedRecord>(map);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(parameters.ForUpdate(new UnsignedRecord { Total = 5 }).Get<Object>("Total"), Is.TypeOf<Int64>());
            Assert.Throws<OverflowException>(() => parameters.ForUpdate(new UnsignedRecord { Total = UInt64.MaxValue }));
        }
    }

    [Test]
    public void ForUpdate_WithMapThatConvertsOffsets_BindsUtc()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType>()) { ConvertsOffsetsToUtc = true };
        var moment = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2));
        var parameters = new RecordParameters<MomentRecord>(RecordSchema<MomentRecord>.Default, map).ForUpdate(new MomentRecord { Id = 1, OccurredAt = moment });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(parameters.Get<DateTimeOffset>("OccurredAt"), Is.EqualTo(moment));
            Assert.That(parameters.Get<DateTimeOffset>("OccurredAt").Offset, Is.EqualTo(TimeSpan.Zero));
        }
    }

    [TestCase(DbType.DateTime2, DbType.DateTime2)]
    [TestCase(DbType.DateTime, DbType.Object)]
    public void ForUpdate_WithMappedDateTime_BindsDateTime2Only(DbType mapped, DbType expected)
    {
        var map = new Dictionary<Type, DbType> { { typeof(DateTime), mapped } };
        var bound = Bind(CreateParameters<MomentRecord>(map).ForUpdate(new MomentRecord { Id = 1, RecordedAt = new DateTime(2026, 1, 2) }));

        Assert.That(bound.Parameter("RecordedAt").DbType, Is.EqualTo(expected));
    }

    public readonly record struct LedgerKey(Int32 Value);

    public class LedgerRecord
    {
        public LedgerKey Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    private sealed class LedgerKeyHandler : SqlMapper.TypeHandler<LedgerKey>
    {
        public override LedgerKey Parse(Object value)
        {
            return new LedgerKey(Convert.ToInt32(value));
        }

        public override void SetValue(IDbDataParameter parameter, LedgerKey value)
        {
            parameter.Value = value.Value;
        }
    }

    public class MomentRecord
    {
        public Int32 Id { get; set; }

        public DateTimeOffset OccurredAt { get; set; }

        public DateTime RecordedAt { get; set; }
    }

    public class NumberedRecord
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public readonly record struct NumberedRecordKey(Int32 Number) : IIdentifier
    {
        public Boolean HasValue => Number > 0;
    }

    public class UnsignedRecord
    {
        public UInt32 Id { get; set; }

        public SByte Level { get; set; }

        public UInt16 Rank { get; set; }

        public UInt64 Total { get; set; }
    }
}

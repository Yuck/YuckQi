using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.MongoDb.Attributes;
using YuckQi.Data.DocumentDb.MongoDb.Extensions;

namespace YuckQi.Data.DocumentDb.MongoDb.UnitTests.Extensions;

public class DocumentModelExtensionTests
{
    private static readonly SurLaTableDocument? NullSurLaTableRecord = null;
    private static readonly Type? NullType = null;

    [OneTimeSetUp]
    public void RegisterClassMaps()
    {
        BsonClassMap.TryRegisterClassMap<ClassMappedDocument>(map =>
        {
            map.AutoMap();
            map.MapIdMember(t => t.Key);
        });
    }

    [Test]
    public void GetCollectionName_WithNullType_IsNull()
    {
        var name = NullType.GetCollectionName();

        Assert.That(name, Is.Null);
    }

    [Test]
    public async Task GetCollectionName_WithMultipleRequests_IsValid()
    {
        var type = typeof(SurLaTableDocument);
        var tasks = new[] { 1, 2, 3, 4, 5 }.Select(_ => Task.Run(() => type.GetCollectionName())).ToList();

        await Task.WhenAll(tasks);

        var first = tasks.First().Result;

        Assert.That(tasks.All(t => Equals(t.Result, first)), Is.True);
    }

    [Test]
    public void GetCollectionName_WithCollectionAttribute_ReturnsAttributeName()
    {
        var name = typeof(DecoratedDocument).GetCollectionName();

        Assert.That(name, Is.EqualTo("CustomCollection"));
    }

    [Test]
    public void GetCollectionName_WithGenericTypeAndCollectionAttribute_ReturnsAttributeName()
    {
        Assert.That(typeof(DecoratedGenericDocument<Int32>).GetCollectionName(), Is.EqualTo("Generics"));
    }

    [Test]
    public void GetCollectionName_WithGenericTypeWithoutCollectionAttribute_ThrowsInvalidOperationException()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => typeof(GenericDocument<Int32>).GetCollectionName());

        Assert.That(exception?.Message, Does.Contain("GenericDocument").And.Contain(nameof(CollectionAttribute)));
    }

    [Test]
    public void GetCollectionName_WithTypeDerivedFromGenericType_ReturnsTypeName()
    {
        Assert.That(typeof(ClosedDocument).GetCollectionName(), Is.EqualTo(nameof(ClosedDocument)));
    }

    [Test]
    public void GetCollectionName_WithoutCollectionAttribute_ReturnsTypeName()
    {
        var name = typeof(SurLaTableDocument).GetCollectionName();

        Assert.That(name, Is.EqualTo(nameof(SurLaTableDocument)));
    }

    [Test]
    public void GetDatabaseName_WithNullType_IsNull()
    {
        var name = NullType.GetDatabaseName();

        Assert.That(name, Is.Null);
    }

    [Test]
    public async Task GetDatabaseName_WithMultipleRequests_IsValid()
    {
        var type = typeof(SurLaTableDocument);
        var tasks = new[] { 1, 2, 3, 4, 5 }.Select(_ => Task.Run(() => type.GetDatabaseName())).ToList();

        await Task.WhenAll(tasks);

        var first = tasks.First().Result;

        Assert.That(tasks.All(t => Equals(t.Result, first)), Is.True);
    }

    [Test]
    public void GetDatabaseName_WithDatabaseAttribute_ReturnsAttributeName()
    {
        var name = typeof(SurLaTableDocument).GetDatabaseName();

        Assert.That(name, Is.EqualTo("Tableau"));
    }

    [Test]
    public void GetDatabaseName_WithoutDatabaseAttribute_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => typeof(UndecoratedDocument).GetDatabaseName());
    }

    [Test]
    public void GetIdentifierFieldDefinition_WithNullType_IsNull()
    {
        var name = NullType.GetIdentifierFieldDefinition<SurLaTableDocument, Int32>();

        Assert.That(name, Is.Null);
    }

    [Test]
    public async Task GetIdentifierFieldDefinition_WithMultipleRequests_IsValid()
    {
        var type = typeof(SurLaTableDocument);
        var tasks = new[] { 1, 2, 3, 4, 5 }.Select(_ => Task.Run(() => type.GetIdentifierFieldDefinition<SurLaTableDocument, Int32>())).ToList();

        await Task.WhenAll(tasks);

        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableDocument>();
        var first = tasks.First().Result;
        var arguments = new RenderArgs<SurLaTableDocument>(serializer, registry);
        var field = first?.Render(arguments).FieldName;

        Assert.That(tasks.All(t => Equals(t.Result?.Render(arguments).FieldName, field)), Is.True);
    }

    [Test]
    public void GetIdentifierFieldDefinition_WithMismatchedType_ThrowsArgumentException()
    {
        var type = typeof(SurLaTableDocument);

        Assert.Throws<ArgumentException>(() => type.GetIdentifierFieldDefinition<DecoratedDocument, Int32>());
    }

    [Test]
    public void GetIdentifier_WithNullRecord_IsNull()
    {
        var name = NullSurLaTableRecord?.GetIdentifier<SurLaTableDocument, Int32>();

        Assert.That(name, Is.Null);
    }

    [Test]
    public async Task GetIdentifier_WithMultipleRequests_IsValid()
    {
        var document = new SurLaTableDocument { Id = 1, Name = "test" };
        var tasks = new[] { 1, 2, 3, 4, 5 }.Select(_ => Task.Run(() => document.GetIdentifier<SurLaTableDocument, Int32>())).ToList();

        await Task.WhenAll(tasks);

        var first = tasks.First().Result;

        Assert.That(tasks.All(t => Equals(t.Result, first)), Is.True);
    }

    [Test]
    public void GetIdentifier_WithValidDocument_ReturnsIdentifier()
    {
        var document = new SurLaTableDocument { Id = 42, Name = "test" };

        var result = document.GetIdentifier<SurLaTableDocument, Int32>();

        Assert.That(result, Is.EqualTo(42));
    }

    [Test]
    public void GetIdentifier_WithClassMapIdMember_ReturnsIdentifier()
    {
        var document = new ClassMappedDocument { Key = 5, Name = "test" };

        var result = document.GetIdentifier<ClassMappedDocument, Int32>();

        Assert.That(result, Is.EqualTo(5));
    }

    [Test]
    public void GetIdentifier_WithIdConvention_ReturnsIdentifier()
    {
        var document = new ConventionDocument { Id = 7, Name = "test" };

        var result = document.GetIdentifier<ConventionDocument, Int32>();

        Assert.That(result, Is.EqualTo(7));
    }

    [Test]
    public void GetIdentifier_WithMismatchedIdentifierType_ThrowsInvalidOperationException()
    {
        var document = new SurLaTableDocument { Id = 1, Name = "test" };

        Assert.Throws<InvalidOperationException>(() => document.GetIdentifier<SurLaTableDocument, String>());
    }

    [Test]
    public void GetIdentifier_WithNoIdentifierProperty_ThrowsInvalidOperationException()
    {
        var document = new UndecoratedDocument { Name = "test" };

        Assert.Throws<InvalidOperationException>(() => document.GetIdentifier<UndecoratedDocument, Int32>());
    }

    [Test]
    public void GetIdentifier_WithNullIdentifierValue_IsNull()
    {
        var document = new StringIdentifierDocument { Id = null };

        var result = document.GetIdentifier<StringIdentifierDocument, String>();

        Assert.That(result, Is.Null);
    }

    [Test]
    public void GetIdentifierFieldDefinition_WithOtherIdentifierType_ThrowsInvalidOperationException()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<InvalidOperationException>(() => typeof(SurLaTableDocument).GetIdentifierFieldDefinition<SurLaTableDocument, Int64>());
            Assert.Throws<InvalidOperationException>(() => typeof(SurLaTableDocument).GetIdentifierFieldDefinition<SurLaTableDocument, String>());
        }
    }

    [Test]
    public void GetIdentifierFieldDefinition_WithNullableIdMember_Succeeds()
    {
        Assert.That(typeof(NullableIdentifierDocument).GetIdentifierFieldDefinition<NullableIdentifierDocument, Int32>(), Is.Not.Null);
    }

    [Test]
    public void GetIdentifierFieldDefinition_WithClassMapIdMember_RendersIdField()
    {
        var field = typeof(ClassMappedDocument).GetIdentifierFieldDefinition<ClassMappedDocument, Int32>();

        Assert.That(RenderFieldName(field), Is.EqualTo("_id"));
    }

    [Test]
    public void GetIdentifierFieldDefinition_WithIdConvention_RendersIdField()
    {
        var field = typeof(ConventionDocument).GetIdentifierFieldDefinition<ConventionDocument, Int32>();

        Assert.That(RenderFieldName(field), Is.EqualTo("_id"));
    }

    private static String? RenderFieldName<TDocument>(StringFieldDefinition<TDocument, Int32>? field)
    {
        var registry = BsonSerializer.SerializerRegistry;
        var arguments = new RenderArgs<TDocument>(registry.GetSerializer<TDocument>(), registry);

        return field?.Render(arguments).FieldName;
    }

    public class ClassMappedDocument
    {
        public Int32 Key { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class ConventionDocument
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    [Database("Tableau")]
    public class SurLaTableDocument
    {
        [BsonId] public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    [Database("CustomDb")]
    [Collection("CustomCollection")]
    public class DecoratedDocument
    {
        [BsonId] public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class StringIdentifierDocument
    {
        public String? Id { get; set; }
    }

    public class UndecoratedDocument
    {
        public String Name { get; set; } = String.Empty;
    }

    public class ClosedDocument : GenericDocument<Int32>;

    [Collection("Generics")]
    public class DecoratedGenericDocument<T>
    {
        public T? Value { get; set; }
    }

    public class GenericDocument<T>
    {
        public T? Value { get; set; }
    }

    public class NullableIdentifierDocument
    {
        public Int32? Id { get; set; }
    }
}

namespace Core.Domain.Tests;

public class ValueObjectTests
{
    [Test]
    public void Equals_CompareToNull_ReturnsFalse()
    {
        var valueObject = new TestValueObject();

        var result = valueObject.Equals(null);
        
        Assert.That(result, Is.False);
    }

    [Test]
    public void Equals_CompareToObjectDifferentType_ReturnsFalse()
    {
        var valueObject = new TestValueObject();

        var result = valueObject.Equals(new object());

        Assert.That(result, Is.False);
    }

    [Test]
    public void Equals_CompareToObjectEqualProps_ReturnsTrue()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject();

        var result = valueObject1.Equals(valueObject2);

        Assert.That(result, Is.True);
    }

    [Test]
    public void Equals_CompareToObjectUnequalProps_ReturnsFalse()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject() { TestProp = true };

        var result = valueObject1.Equals(valueObject2);

        Assert.That(result, Is.False);
    }

    [Test]
    public void GetHashCode_CompareToObjectUnequalProps_HashCodesNotEqual()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject() { TestProp = true };

        var hash1 = valueObject1.GetHashCode();
        var hash2 = valueObject2.GetHashCode();

        Assert.That(hash1, Is.Not.EqualTo(hash2));
    }

    [Test]
    public void GetHashCode_CompareToObjectEqualProps_HashCodesEqual()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject();

        var hash1 = valueObject1.GetHashCode();
        var hash2 = valueObject2.GetHashCode();

        Assert.That(hash1, Is.EqualTo(hash2));
    }

    [Test]
    public void EqualityOperator_TwoNulls_ReturnsTrue()
    {
        ValueObject valueObject1 = null;
        ValueObject valueObject2 = null;

        var result = valueObject1 == valueObject2;

        Assert.That(result, Is.True);
    }

    [Test]
    public void EqualityOperator_CompareNullAndNonNull_ReturnsTrue()
    {
        ValueObject valueObject1 = new TestValueObject();
        ValueObject valueObject2 = null;

        var result = valueObject1 == valueObject2;

        Assert.That(result, Is.False);
    }

    [Test]
    public void EqualityOperator_CompareToObjectEqualProps_ReturnsTrue()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject();

        var result = valueObject1 == valueObject2;

        Assert.That(result, Is.True);
    }

    [Test]
    public void EqualityOperator_CompareToObjectUnequalProps_ReturnsFalse()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject() { TestProp = true };

        var result = valueObject1 == valueObject2;
        
        Assert.That(result, Is.False);
    }

    [Test]
    public void InequalityOperator_CompareToObjectEqualProps_ReturnsFalse()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject();

        var result = valueObject1 != valueObject2;

        Assert.That(result, Is.False);
    }

    [Test]
    public void InequalityOperator_CompareToObjectUnequalProps_ReturnsTrue()
    {
        var valueObject1 = new TestValueObject();
        var valueObject2 = new TestValueObject() { TestProp = true };

        var result = valueObject1 != valueObject2;

        Assert.That(result, Is.True);
    }
}

internal class TestValueObject : ValueObject
{
    public bool TestProp { get; init; }

    protected override IEnumerable<object> GetEqualityProperties()
    {
        yield return TestProp;
    }
}
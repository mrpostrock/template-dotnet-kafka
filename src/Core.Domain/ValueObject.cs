namespace Core.Domain;

public abstract class ValueObject
{
    protected abstract IEnumerable<object> GetEqualityProperties();
    
    public override bool Equals(object? obj)
    {
        if(obj == null || GetType() != obj.GetType())
        {
            return false;
        }

        var valueObject = (ValueObject)obj;
        return GetEqualityProperties().SequenceEqual(valueObject.GetEqualityProperties());
    }
    
    public override int GetHashCode()
    {
        var props = GetEqualityProperties();
        var hashCode = new HashCode();
        foreach(var prop in props)
        {
            hashCode.Add(prop ?? 0);
        }
        return hashCode.ToHashCode();
    }

    public static bool operator ==(ValueObject? lhs, ValueObject? rhs)
    {
        if(rhs is null && lhs is null)
        {
            return true; // both null
        }
        
        if(rhs is null || lhs is null)
        {
            return false; // one not null
        }
        
        return rhs.Equals(lhs);
    }

    public static bool operator !=(ValueObject? lhs, ValueObject? rhs)
    {
        return !(lhs == rhs);
    }
}
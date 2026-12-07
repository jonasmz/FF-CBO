namespace BuenaOnda.Domain.Reports;

/// <summary>Tramo de antigüedad de una deuda, en días desde que se completó la venta (RN-11-11).</summary>
public enum AgingBucket
{
    /// <summary>0 a 7 días.</summary>
    Days0To7,

    /// <summary>8 a 30 días.</summary>
    Days8To30,

    /// <summary>31 a 60 días.</summary>
    Days31To60,

    /// <summary>Más de 60 días.</summary>
    Over60,
}

public static class AgingBuckets
{
    /// <summary>Tramo de una deuda de <paramref name="days"/> días; los negativos cuentan como 0.</summary>
    public static AgingBucket For(int days) => days switch
    {
        <= 7 => AgingBucket.Days0To7,
        <= 30 => AgingBucket.Days8To30,
        <= 60 => AgingBucket.Days31To60,
        _ => AgingBucket.Over60,
    };
}

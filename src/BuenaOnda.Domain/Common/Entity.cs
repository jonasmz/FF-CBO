namespace BuenaOnda.Domain.Common;

/// <summary>
/// Base de las entidades: dos instancias son la misma entidad si comparten tipo e identificador.
/// </summary>
/// <remarks>
/// Una entidad sin identificador asignado (aún no guardada) solo es igual a sí misma.
/// Su código hash cambia al asignarlo: no debe usarse como clave antes de guardarla.
/// </remarks>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : struct, IEquatable<TId>
{
    protected Entity()
    {
    }

    protected Entity(TId id) => Id = id;

    public TId Id { get; private set; }

    private bool IsTransient => Id.Equals(default);

    public bool Equals(Entity<TId>? other) =>
        ReferenceEquals(this, other)
        || (other is not null
            && other.GetType() == GetType()
            && !IsTransient
            && Id.Equals(other.Id));

    public override bool Equals(object? obj) => Equals(obj as Entity<TId>);

    public override int GetHashCode() => IsTransient ? base.GetHashCode() : HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) => Equals(left, right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !Equals(left, right);
}

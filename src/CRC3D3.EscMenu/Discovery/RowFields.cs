using System.Reflection;

namespace CRC3D3.EscMenu.Discovery;

/// <summary>Fields of one menu row class, found by name.</summary>
/// <remarks>
/// <para>Each plugin compiles its own copy of row class, so each copy is its own type. Fields are looked up once per type.</para>
/// <para>Missing field = default value (older row class). Field with other type = whole row class rejected.</para>
/// </remarks>
internal sealed class RowFields
{
    private static readonly Dictionary<Type, RowFields> _found = [];
    private static readonly Dictionary<Type, string> _errors = [];

    private RowFields(Type type)
    {
        Label = Field(type, "Label");
        Group = Field(type, "Group");
        Order = Field(type, "Order");
        Active = Field(type, "Active");
        Failed = Field(type, "Failed");
        KeepOpen = Field(type, "KeepOpen");
        Run = Field(type, "Run");
    }

    /// <summary>Gets row text field, or <see langword="null"/>.</summary>
    public FieldInfo Label { get; }

    /// <summary>Gets group name field, or <see langword="null"/>.</summary>
    public FieldInfo Group { get; }

    /// <summary>Gets sort key field, or <see langword="null"/>.</summary>
    public FieldInfo Order { get; }

    /// <summary>Gets plugin state field, or <see langword="null"/>.</summary>
    public FieldInfo Active { get; }

    /// <summary>Gets failed feature field, or <see langword="null"/>.</summary>
    public FieldInfo Failed { get; }

    /// <summary>Gets keep-open field, or <see langword="null"/>.</summary>
    public FieldInfo KeepOpen { get; }

    /// <summary>Gets action field, or <see langword="null"/>.</summary>
    public FieldInfo Run { get; }

    /// <summary>Gets fields of row class.</summary>
    /// <param name="rowType">Row class.</param>
    /// <param name="error">Field and type that do not match, or <see langword="null"/>.</param>
    /// <returns>Fields, or <see langword="null"/> when one field has wrong type.</returns>
    /// <remarks>Main thread only.</remarks>
    public static RowFields For(Type rowType, out string error)
    {
        if (_found.TryGetValue(rowType, out RowFields fields))
        {
            error = null;
            return fields;
        }

        if (_errors.TryGetValue(rowType, out error))
        {
            return null;
        }

        error = WrongType(rowType, "Label", typeof(string)) ?? WrongType(rowType, "Group", typeof(string))
            ?? WrongType(rowType, "Order", typeof(int)) ?? WrongType(rowType, "Active", typeof(bool))
            ?? WrongType(rowType, "Failed", typeof(bool)) ?? WrongType(rowType, "KeepOpen", typeof(bool))
            ?? WrongType(rowType, "Run", typeof(Action));
        if (error != null)
        {
            _errors[rowType] = error;
            return null;
        }

        fields = new RowFields(rowType);
        _found[rowType] = fields;
        return fields;
    }

    private static FieldInfo Field(Type type, string name) => type.GetField(name, BindingFlags.Instance | BindingFlags.Public);

    private static string WrongType(Type type, string name, Type expected)
    {
        FieldInfo f = Field(type, name);
        return f == null || f.FieldType == expected ? null : $"field {name} is {f.FieldType.Name}, expected {expected.Name}";
    }
}

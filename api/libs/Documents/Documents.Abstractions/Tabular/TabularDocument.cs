namespace Documents.Abstractions.Tabular;

public enum TabularAlign
{
    /// <summary>Los números a la derecha, el resto a la izquierda.</summary>
    Auto = 0,
    Left = 1,
    Center = 2,
    Right = 3,
}

public enum TabularTotal
{
    None = 0,
    Sum = 1,
    Count = 2,
    Average = 3,
}

public sealed record TabularColumn(
    string Header,
    DocumentValueKind Kind = DocumentValueKind.Text,
    TabularAlign Align = TabularAlign.Auto,
    TabularTotal Total = TabularTotal.None,
    double? Width = null
)
{
    public TabularAlign EffectiveAlign =>
        Align is not TabularAlign.Auto ? Align
        : Kind
            is DocumentValueKind.Integer
                or DocumentValueKind.Number
                or DocumentValueKind.Money
                or DocumentValueKind.Percent
            ? TabularAlign.Right
        : TabularAlign.Left;
}

/// <summary>
/// Una grilla exportada tal cual. Es el único modelo de documento que trae la librería, a
/// propósito: cubre el listado, que es lo repetitivo, y no pretende cubrir un documento con
/// diseño propio — para eso se escribe un renderer con la API del motor.
/// </summary>
/// <remarks>
/// <see cref="Rows"/> es <see cref="IEnumerable{T}"/> y no una lista: se recorre una sola vez,
/// mientras se escribe, para que un export de 200 mil filas no se cargue entero en memoria.
/// </remarks>
public sealed class TabularDocument
{
    public const string RendererKey = "tabular";

    public required string Title { get; init; }

    public string? Description { get; init; }

    public string? Scope { get; init; }

    public required IReadOnlyList<TabularColumn> Columns { get; init; }

    public required IEnumerable<IReadOnlyList<object?>> Rows { get; init; }

    public string EmptyMessage { get; init; } = "Sin datos para los filtros seleccionados.";

    /// <summary>Base del nombre de archivo. Por defecto sale del título.</summary>
    public string? FileBaseName { get; init; }

    public bool HasTotals => Columns.Any(column => column.Total is not TabularTotal.None);

    public static TabularBuilder<TRow> From<TRow>(IEnumerable<TRow> rows, string title) =>
        new(rows, title);
}

/// <summary>
/// Arma un <see cref="TabularDocument"/> declarando columna por columna. La proyección es
/// perezosa: los selectores se aplican mientras el renderer escribe.
/// </summary>
public sealed class TabularBuilder<TRow>(IEnumerable<TRow> rows, string title)
{
    private readonly List<TabularColumn> _columns = [];
    private readonly List<Func<TRow, object?>> _selectors = [];
    private string? _description;
    private string? _scope;
    private string? _emptyMessage;
    private string? _fileBaseName;

    public TabularBuilder<TRow> Column(
        string header,
        Func<TRow, object?> value,
        DocumentValueKind kind = DocumentValueKind.Text,
        TabularAlign align = TabularAlign.Auto,
        TabularTotal total = TabularTotal.None,
        double? width = null
    )
    {
        ArgumentNullException.ThrowIfNull(value);
        _columns.Add(new TabularColumn(header, kind, align, total, width));
        _selectors.Add(value);
        return this;
    }

    public TabularBuilder<TRow> Money(
        string header,
        Func<TRow, object?> value,
        TabularTotal total = TabularTotal.None
    ) => Column(header, value, DocumentValueKind.Money, total: total);

    public TabularBuilder<TRow> Date(string header, Func<TRow, object?> value) =>
        Column(header, value, DocumentValueKind.Date);

    public TabularBuilder<TRow> Description(string? value)
    {
        _description = value;
        return this;
    }

    public TabularBuilder<TRow> Scope(string? value)
    {
        _scope = value;
        return this;
    }

    public TabularBuilder<TRow> EmptyMessage(string value)
    {
        _emptyMessage = value;
        return this;
    }

    public TabularBuilder<TRow> FileBaseName(string value)
    {
        _fileBaseName = value;
        return this;
    }

    public TabularDocument Build()
    {
        if (_columns.Count == 0)
            throw new InvalidOperationException(
                "Un documento tabular necesita al menos una columna."
            );

        var selectors = _selectors.ToArray();

        return new TabularDocument
        {
            Title = title,
            Description = _description,
            Scope = _scope,
            Columns = _columns.ToArray(),
            FileBaseName = _fileBaseName,
            EmptyMessage = _emptyMessage ?? "Sin datos para los filtros seleccionados.",
            Rows = rows.Select(row =>
            {
                var values = new object?[selectors.Length];
                for (var index = 0; index < selectors.Length; index++)
                    values[index] = selectors[index](row);

                return (IReadOnlyList<object?>)values;
            }),
        };
    }

    public static implicit operator TabularDocument(TabularBuilder<TRow> builder) =>
        builder.Build();
}

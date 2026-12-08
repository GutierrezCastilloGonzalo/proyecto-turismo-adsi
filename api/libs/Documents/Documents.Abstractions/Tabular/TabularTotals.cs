namespace Documents.Abstractions.Tabular;

/// <summary>
/// Acumula los totales mientras las filas se escriben. Existe porque <see cref="TabularDocument"/>
/// se recorre una sola vez: hacer una segunda pasada para sumar obligaría a materializarlo todo,
/// que es justo lo que se quiere evitar.
/// </summary>
public sealed class TabularTotalsAccumulator(IReadOnlyList<TabularColumn> columns)
{
    private readonly decimal[] _sums = new decimal[columns.Count];
    private readonly int[] _counts = new int[columns.Count];

    public bool Enabled { get; } = columns.Any(column => column.Total is not TabularTotal.None);

    public int RowCount { get; private set; }

    public void Observe(IReadOnlyList<object?> values)
    {
        RowCount++;

        if (!Enabled)
            return;

        for (var index = 0; index < columns.Count && index < values.Count; index++)
        {
            if (columns[index].Total is TabularTotal.None)
                continue;

            if (DocumentValues.AsDecimal(values[index]) is not { } number)
                continue;

            _sums[index] += number;
            _counts[index]++;
        }
    }

    /// <summary>Valor a mostrar en la fila de totales, o <c>null</c> si esa columna no lleva.</summary>
    public object? ValueAt(int index) =>
        columns[index].Total switch
        {
            TabularTotal.Sum => _sums[index],
            TabularTotal.Count => _counts[index],
            TabularTotal.Average => _counts[index] == 0 ? null : _sums[index] / _counts[index],
            _ => null,
        };

    public DocumentValueKind KindAt(int index) =>
        columns[index].Total is TabularTotal.Count
            ? DocumentValueKind.Integer
            : columns[index].Kind;

    /// <summary>La primera columna sin total lleva la etiqueta "Total".</summary>
    public int LabelColumn
    {
        get
        {
            for (var index = 0; index < columns.Count; index++)
            {
                if (columns[index].Total is TabularTotal.None)
                    return index;
            }

            return -1;
        }
    }
}

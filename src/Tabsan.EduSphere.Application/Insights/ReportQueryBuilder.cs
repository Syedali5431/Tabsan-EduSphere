using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;

namespace Tabsan.EduSphere.Application.Insights;

/// <summary>
/// Turns a report's filters and sort into LINQ over a source's rows (translated to SQL by the database provider).
/// Column keys are property names, checked against the source first, so nothing the user types becomes code.
/// </summary>
public static class ReportQueryBuilder
{
    private static readonly MethodInfo StringContains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
    private static readonly MethodInfo StringStartsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;

    public static IQueryable<T> Filter<T>(IQueryable<T> query, ReportSourceDef source, IEnumerable<ReportFilter> filters, DateTime now)
    {
        foreach (var f in filters)
        {
            var column = source.Column(f.Column) ?? throw new ArgumentException($"Unknown column {f.Column}.");
            query = query.Where(Predicate<T>(column, f, now));
        }
        return query;
    }

    public static IQueryable<T> Sort<T>(IQueryable<T> query, ReportSourceDef source, string? column, bool descending)
    {
        var def = source.Column(column);
        if (def is null) return query;
        var x = Expression.Parameter(typeof(T), "x");
        var prop = Expression.Property(x, def.Key);
        var method = typeof(Queryable).GetMethods()
            .First(m => m.Name == (descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy)) && m.GetParameters().Length == 2)
            .MakeGenericMethod(typeof(T), prop.Type);
        return (IQueryable<T>)method.Invoke(null, [query, Expression.Lambda(prop, x)])!;
    }

    /// <summary>Checks a filter's value for its column (null when it is fine, else the problem).</summary>
    public static string? Check(ReportColumnDef column, ReportFilter f)
    {
        if (!ReportOperators.Allowed(column.Type, f.Op)) return $"That filter does not fit the column \"{column.Label}\".";
        if (!ReportOperators.NeedsValue(f.Op)) return null;
        var v = (f.Value ?? "").Trim();
        if (v.Length == 0) return $"Enter a value to filter \"{column.Label}\" by.";
        if (v.Length > 200) return "A filter value can be up to 200 characters.";
        return column.Type switch
        {
            ReportColumnType.Number when !decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out _) => $"Enter a number to filter \"{column.Label}\" by.",
            ReportColumnType.Date when f.Op == "lastdays" && (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days) || days < 0 || days > 3650)
                => "Enter a number of days (0 to 3650).",
            ReportColumnType.Date when f.Op != "lastdays" && !TryDate(v, out _) => $"Enter a date (year-month-day) to filter \"{column.Label}\" by.",
            _ => null
        };
    }

    private static bool TryDate(string v, out DateTime day)
        => DateTime.TryParseExact(v.Trim(), ["yyyy-MM-dd", "yyyy-M-d"], CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    private static Expression<Func<T, bool>> Predicate<T>(ReportColumnDef column, ReportFilter f, DateTime now)
    {
        var x = Expression.Parameter(typeof(T), "x");
        Expression prop = Expression.Property(x, column.Key);
        var type = prop.Type;
        var isNullable = !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;
        var value = (f.Value ?? "").Trim();
        Expression IsNull() => isNullable ? Expression.Equal(prop, Expression.Constant(null, type)) : Expression.Constant(false);
        Expression NotNull() => isNullable ? Expression.NotEqual(prop, Expression.Constant(null, type)) : Expression.Constant(true);

        Expression body;
        if (f.Op is "empty" or "notempty")
        {
            var empty = type == typeof(string) ? Expression.OrElse(IsNull(), Expression.Equal(prop, Expression.Constant(""))) : IsNull();
            body = f.Op == "empty" ? empty : Expression.Not(empty);
        }
        else switch (column.Type)
        {
            case ReportColumnType.YesNo:
                body = f.Op == "yes"
                    ? Expression.Equal(prop, Expression.Constant(true, type))
                    : isNullable ? Expression.NotEqual(prop, Expression.Constant(true, type)) : Expression.Equal(prop, Expression.Constant(false));
                break;
            case ReportColumnType.Text:
            {
                var text = Expression.Constant(value, typeof(string));
                body = f.Op switch
                {
                    "eq" => Expression.Equal(prop, text),
                    "neq" => Expression.OrElse(IsNull(), Expression.NotEqual(prop, text)),
                    "contains" => Expression.AndAlso(NotNull(), Expression.Call(prop, StringContains, text)),
                    "starts" => Expression.AndAlso(NotNull(), Expression.Call(prop, StringStartsWith, text)),
                    _ => throw new ArgumentException("Unknown filter.")
                };
                break;
            }
            case ReportColumnType.Number:
            {
                // The value in the column's own type (whole-number columns round it), so the comparison needs no conversion.
                var number = decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture);
                var underlying = Nullable.GetUnderlyingType(type) ?? type;
                var left = prop;
                var right = Expression.Constant(Convert.ChangeType(underlying == typeof(decimal) ? number : Math.Round(number), underlying, CultureInfo.InvariantCulture), type);
                body = f.Op switch
                {
                    "eq" => Expression.Equal(left, right),
                    "neq" => Expression.OrElse(IsNull(), Expression.NotEqual(left, right)),
                    "gt" => Expression.GreaterThan(left, right),
                    "gte" => Expression.GreaterThanOrEqual(left, right),
                    "lt" => Expression.LessThan(left, right),
                    "lte" => Expression.LessThanOrEqual(left, right),
                    _ => throw new ArgumentException("Unknown filter.")
                };
                break;
            }
            case ReportColumnType.Date:
            {
                var left = prop;
                Expression At(DateTime d) => Expression.Constant(d, type);
                if (f.Op == "lastdays")
                {
                    body = Expression.GreaterThanOrEqual(left, At(now.AddDays(-int.Parse(value, CultureInfo.InvariantCulture))));
                    break;
                }
                if (!TryDate(value, out var day)) throw new ArgumentException("Enter a date.");
                body = f.Op switch
                {
                    "after" => Expression.GreaterThanOrEqual(left, At(day.AddDays(1))),
                    "before" => Expression.LessThan(left, At(day)),
                    "on" => Expression.AndAlso(Expression.GreaterThanOrEqual(left, At(day)), Expression.LessThan(left, At(day.AddDays(1)))),
                    _ => throw new ArgumentException("Unknown filter.")
                };
                break;
            }
            default:
                throw new ArgumentException("Unknown filter.");
        }
        return Expression.Lambda<Func<T, bool>>(body, x);
    }
}

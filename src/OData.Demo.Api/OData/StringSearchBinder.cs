using System.Linq.Expressions;
using System.Reflection;
using Microsoft.AspNetCore.OData.Query.Expressions;
using Microsoft.OData.UriParser;

namespace OData.Demo.Api.OData;

/// <summary>
/// Implementa $search fazendo "contains" (case-insensitive) do termo em todas as
/// propriedades string da entidade. Suporta os operadores AND/OR/NOT do $search.
/// Ex.: GET /odata/Products?$search="Pro" AND "Widget"
/// </summary>
public class StringSearchBinder : ISearchBinder
{
    private static readonly MethodInfo ContainsMethod =
        typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
    private static readonly MethodInfo ToLowerMethod =
        typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;

    public Expression BindSearch(SearchClause searchClause, QueryBinderContext context)
    {
        var param = context.CurrentParameter;
        Expression body = Bind(searchClause.Expression, param);
        return Expression.Lambda(body, param);
    }

    private Expression Bind(SingleValueNode node, ParameterExpression param) => node switch
    {
        SearchTermNode term => BuildTermExpression(term.Text, param),
        BinaryOperatorNode bin when bin.OperatorKind == BinaryOperatorKind.And =>
            Expression.AndAlso(Bind(bin.Left, param), Bind(bin.Right, param)),
        BinaryOperatorNode bin when bin.OperatorKind == BinaryOperatorKind.Or =>
            Expression.OrElse(Bind(bin.Left, param), Bind(bin.Right, param)),
        UnaryOperatorNode un when un.OperatorKind == UnaryOperatorKind.Not =>
            Expression.Not(Bind(un.Operand, param)),
        _ => Expression.Constant(true)
    };

    private Expression BuildTermExpression(string term, ParameterExpression param)
    {
        var stringProps = param.Type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string))
            .ToList();

        if (stringProps.Count == 0)
            return Expression.Constant(false);

        var loweredTerm = Expression.Constant(term.ToLowerInvariant());
        Expression? combined = null;

        foreach (var prop in stringProps)
        {
            Expression access = Expression.Property(param, prop);
            // (prop != null) && prop.ToLower().Contains(term)
            var notNull = Expression.NotEqual(access, Expression.Constant(null, typeof(string)));
            var lowered = Expression.Call(access, ToLowerMethod);
            var contains = Expression.Call(lowered, ContainsMethod, loweredTerm);
            var safe = Expression.AndAlso(notNull, contains);
            combined = combined is null ? safe : Expression.OrElse(combined, safe);
        }

        return combined!;
    }
}

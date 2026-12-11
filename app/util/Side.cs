namespace App.Util;

using System.Linq.Expressions;
using System.Reflection;

public static class Side {
    public static readonly IReadOnlyList<(string Name, Expression<Func<SideConfig, string?>> Selector)> All = new List<(string, Expression<Func<SideConfig, string?>>)> {
        (nameof(SideConfig.Front),  s => s.Front),
        (nameof(SideConfig.Back),   s => s.Back),
        (nameof(SideConfig.Left),   s => s.Left),
        (nameof(SideConfig.Right),  s => s.Right),
        (nameof(SideConfig.Top),    s => s.Top),
        (nameof(SideConfig.Bottom), s => s.Bottom),
        (nameof(SideConfig.Middle), s => s.Middle)
    };

    public static string Name(Expression<Func<SideConfig, string?>> selector) {
        if(selector == null) throw new ArgumentNullException(nameof(selector));
        if(selector.Body is not MemberExpression m || m.Member is not PropertyInfo p) throw new ArgumentException("Expected a simple property acessor", nameof(selector));
        return p.Name;
    }

    public static (string Name, string? Pattern) Resolve(SideConfig sides, Expression<Func<SideConfig, string?>> selector) {
        return (Name(selector), selector.Compile()(sides));
    }
}
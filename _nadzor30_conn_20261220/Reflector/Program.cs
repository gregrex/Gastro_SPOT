using System.Reflection;
using System.Threading.RateLimiting;

void Dump(Type t)
{
    Console.WriteLine("== " + t.FullName + " (abstract=" + t.IsAbstract + ") ==");
    foreach (var c in t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
    {
        Console.WriteLine("  ctor(" + string.Join(", ", c.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ") " + (c.IsPublic ? "public" : c.IsFamily ? "protected" : "internal/other"));
    }
    foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
    {
        var get = p.GetGetMethod(true);
        Console.WriteLine("  prop " + p.PropertyType.Name + " " + p.Name + " {" + (p.GetMethod?.IsVirtual == true ? "virtual " : "") + (get?.IsAbstract == true ? "abstract " : "") + "get; set;}");
    }
    foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
    {
        if (m.IsSpecialName) continue;
        Console.WriteLine("  " + (m.IsVirtual ? "virtual " : "") + (m.IsAbstract ? "abstract " : "") + m.ReturnType.Name + " " + m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")");
    }
    Console.WriteLine();
}

Dump(typeof(RateLimiter));
Dump(typeof(RateLimitLease));
Dump(typeof(RateLimiterStatistics));
using System;
using System.Linq;
using System.Reflection;

// Minimal test runner: every static void method without parameters in a class named *Tests is a test.
static class T
{
    internal static void True(bool c, string what) { if (!c) throw new Exception("expected true: " + what); }
    internal static void False(bool c, string what) { if (c) throw new Exception("expected false: " + what); }
    internal static void Eq<V>(V want, V got, string what)
    {
        if (!Equals(want, got)) throw new Exception(what + ": want " + want + " got " + got);
    }

    static int Main(string[] args)
    {
        int run = 0, failed = 0;
        var flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;
        foreach (var type in typeof(T).Assembly.GetTypes().Where(t => t.Name.EndsWith("Tests")).OrderBy(t => t.Name))
            foreach (var m in type.GetMethods(flags).Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 0).OrderBy(m => m.Name))
            {
                if (args.Length > 0 && !(type.Name + "." + m.Name).Contains(args[0])) continue;
                run++;
                try { m.Invoke(null, null); }
                catch (TargetInvocationException e)
                {
                    failed++;
                    Console.WriteLine("FAIL " + type.Name + "." + m.Name + ": " + e.InnerException.Message);
                }
            }
        Console.WriteLine((failed == 0 ? "C# tests OK " : "C# tests FAILED ") + (run - failed) + "/" + run);
        return failed == 0 && run > 0 ? 0 : 1;
    }
}

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Typhon.Engine.Internals;

// Marshal.OffsetOf(Type, ...) has no analyzer warning, but Native AOT needs the generic call to generate layout data.
// Keep each closed delegate alive only as long as its schema type (Workbench can unload schemas).
internal static class ComponentLayout
{
    private static readonly ConditionalWeakTable<Type, Func<string, int>> Offsets = new();

    internal static void Register<T>() where T : unmanaged =>
        Offsets.GetValue(typeof(T), static _ => static field => (int)Marshal.OffsetOf<T>(field));

    internal static int OffsetOf(Type type, string name)
    {
        if (Offsets.TryGetValue(type, out var offset))
        {
            return offset(name);
        }
        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            return (int)Marshal.OffsetOf(type, name);
        }
        throw new NotSupportedException($"No static field layout for '{type}'. Register the schema using the Typhon source generator.");
    }
}

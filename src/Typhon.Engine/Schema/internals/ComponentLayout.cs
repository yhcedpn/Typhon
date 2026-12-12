using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Typhon.Engine.Internals;

// Marshal.OffsetOf(Type, ...) has no analyzer warning, but Native AOT needs the generic call to generate layout data.
internal static class ComponentLayout
{
    private static readonly ConditionalWeakTable<Type, Func<string, int>> Offsets = new();

    internal static void Register<T>() where T : unmanaged
    {
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            Offsets.GetValue(typeof(T), static _ => static field => (int)Marshal.OffsetOf<T>(field));
        }
    }

    internal static int OffsetOf(Type type, string name)
    {
        // Freeze holds the registry lock. In a JIT host a generic delegate over a schema type can wait for its
        // module initializer, which itself needs that lock. Keep the dynamic loader on the Type-based path.
        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            return (int)Marshal.OffsetOf(type, name);
        }
        if (Offsets.TryGetValue(type, out var offset))
        {
            return offset(name);
        }
        throw new NotSupportedException($"No static field layout for '{type}'. Register the schema using the Typhon source generator.");
    }
}
